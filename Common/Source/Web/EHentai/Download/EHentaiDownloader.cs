using Common.Source.Core.Setting;
using Common.Source.Extension;
using Common.Source.Model.DataStruct.Ticket;
using Common.Source.Service;
using Common.Source.Service.Gradual.Abstract;
using Common.Source.Service.Gradual.Metadata;
using Common.Source.Service.Helper;
using Common.Source.Service.Helper.Dispose.Delay.Interface;
using Common.Source.Service.Streams.Text.Abstract;
using Common.Source.Service.Streams.Text.Interface;
using Common.Source.Web.EHentai.Slide;
using Common.Source.Web.Request.Abstract;
using Common.Source.Web.Request.Builder.Abstract;
using Common.Source.Web.Response;
using System.Collections.Concurrent;
using System.Net;
using System.Threading.Channels;

namespace Common.Source.Web.EHentai.Download
{
    public sealed class EHentaiDownloader : AsyncGradualTask, IDelayable, ITextStreamable
    {
        private const int MaximumTaskCount = 5;

        private readonly EHentaiSlideParser Parser;

        private readonly SlideRequestBuilderFactory Builder;

        private readonly ConcurrentQueue<EHentaiDownloadInfo> DownloadQueue = [];

        private readonly Queue<QueueTicket<string>> SlideQueue = [];

        public IDelayer Delayer
        {
            get => Parser.Delayer;
            set => Parser.Delayer = value;
        }

        public ITextStream? TextStream
        {
            get => Parser.TextStream;
            set => Parser.TextStream = value;
        }

        public int Count => Parser.Count;

        public string? FolderPath { get; private set; }

        private EHentaiDownloader(EHentaiSlideParser parser, SlideRequestBuilderFactory builder)
        {
            Parser = parser;
            Builder = builder;
        }

        public static EHentaiDownloader Create(Uri galleryUri, EHentaiToken? ehentaiToken = default, ITextStream? textStream = default)
        {
            return new EHentaiDownloader(EHentaiSlideParser.Create(galleryUri, ehentaiToken, textStream), new SlideRequestBuilderFactory(ehentaiToken));
        }

        protected override ValueTask<GradualStatus> RetryAsyncOverride(CancellationToken cancellationToken = default)
        {
            return Download(cancellationToken);
        }

        protected override void RefreshOverride()
        {
            Parser.Refresh();
            SlideQueue.Clear();
            DownloadQueue.Clear();
            FolderPath = default;
        }

        private async ValueTask<GradualStatus> Download(CancellationToken cancellationToken = default)
        {
            if (Parser.Status.IsRunnable())
            {
                int index = Parser.Count - 1;
                await Parser.StartOrRetryAsync(cancellationToken).ConfigureAwait(false);
                while (++index < Parser.Count)
                {
                    SlideQueue.Enqueue(QueueTicket.Create(index + 1, Parser[index]));
                }
                if (Parser.CapturedException.IsNotNull())
                {
                    TextStream?.WriteLine(Parser.CapturedException.GetExceptionMessage());
                }
            }
            Channel<EHentaiDownloadInfo> channel = Channel.CreateBounded<EHentaiDownloadInfo>(MaximumTaskCount);
            IAsyncEnumerable<EHentaiDownloadInfo> source = channel.Reader.ReadAllAsync(cancellationToken);
            ParallelOptions options = ParallelHelper.CreateOptions(MaximumTaskCount, default, cancellationToken);
            Task downloadTask = Parallel.ForEachAsync(source, options, DownloadFormDownloadInfo);
            for (int i = DownloadQueue.Count; i > 0 && !cancellationToken.IsCancellationRequested; i--)
            {
                if (DownloadQueue.TryDequeue(out EHentaiDownloadInfo? downloadInfo))
                {
                    await CreateDownloadTask(channel.Writer, downloadInfo, cancellationToken).ConfigureAwait(false);
                }
            }
            for (int i = SlideQueue.Count; i > 0 && !cancellationToken.IsCancellationRequested; i--)
            {
                Delayer.Start();
                QueueTicket<string> ticket = SlideQueue.Dequeue();
                TicketMessageWrite(ticket);
                try
                {
                    await DownloadFromSlideTicket(channel.Writer, ticket, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    AppendSlideTicketWithMessage(ticket, exception.GetExceptionMessage());
                }
                await Delayer.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            channel.Writer.Complete();
            try
            {
                await downloadTask.ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                return GradualFaulted(exception);
            }
            finally
            {
                DownloadQueue.EnqueueRange(channel.Reader.ReadAll());
            }
            return SlideQueue.Count == 0 && DownloadQueue.IsEmpty ? Parser.Status : GradualFaulted();
        }

        private async ValueTask DownloadFromSlideTicket(ChannelWriter<EHentaiDownloadInfo> channelWriter, QueueTicket<string> ticket, CancellationToken cancellationToken = default)
        {
            using HttpRequestMessageBuilder request = Builder.SetRequestUri(ticket.Ticket).Create();
            HttpResponse<SlideInfo> response = await request.SendAsync<SlideInfo>(cancellationToken).ConfigureAwait(false);
            response.ThrowIfFailed();
            Uri imageUri = new(response.Body.ImageUrl);
            HttpRequestMessageBuilderFactory builder = new(imageUri);
            string filePath = GetFilePath(response.Body.Title, ticket.Index, imageUri.GetExtension());
            HttpDownloader downloader = HttpDownloader.Create(filePath, builder);
            QueueTicket<string> imageTicket = QueueTicket.Create(ticket.Index, response.Body.ImageUrl);
            EHentaiDownloadInfo downloadInfo = new(downloader, imageTicket);
            await CreateDownloadTask(channelWriter, downloadInfo, cancellationToken).ConfigureAwait(false);
        }

        private async ValueTask CreateDownloadTask(ChannelWriter<EHentaiDownloadInfo> channelWriter, EHentaiDownloadInfo downloadInfo, CancellationToken cancellationToken = default)
        {
            TicketMessageWrite(downloadInfo.ImageTicket);
            try
            {
                await channelWriter.WriteAsync(downloadInfo, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                AppendDownloadInfoWithMessage(downloadInfo, exception.GetExceptionMessage());
            }
        }

        private async ValueTask DownloadFormDownloadInfo(EHentaiDownloadInfo downloadInfo, CancellationToken cancellationToken = default)
        {
            await downloadInfo.Downloader.StartOrRetryAsync(cancellationToken).ConfigureAwait(false);
            if (downloadInfo.Downloader.Status.IsRunnable())
            {
                AppendDownloadInfoWithMessage(downloadInfo, downloadInfo.Downloader.GetExceptionMessage());
            }
        }

        private void AppendSlideTicketWithMessage(QueueTicket<string> slideTicket, string message)
        {
            SlideQueue.Enqueue(slideTicket);
            TicketMessageWrite(slideTicket, message);
        }

        private void AppendDownloadInfoWithMessage(EHentaiDownloadInfo downloadInfo, string message)
        {
            DownloadQueue.Enqueue(downloadInfo);
            TicketMessageWrite(downloadInfo.ImageTicket, message);
        }

        private string GetFolderPath(string title)
        {
            return Path.Combine(LocalSetting.LocalPath, nameof(EHentai), FileHelper.GetSafeFileName(WebUtility.HtmlDecode(title)));
        }

        private string GetFilePath(string title, int index, string extension)
        {
            return Path.Combine(FolderPath ??= GetFolderPath(title), $"{index}{extension}");
        }

        private void TicketMessageWrite(QueueTicket<string> ticket, string? message = default)
        {
            try { TextStream?.WriteLine($"[{ticket.Index}/{Count}]\x20{(message ?? ticket.Ticket)}"); } catch { }
        }
    }
}