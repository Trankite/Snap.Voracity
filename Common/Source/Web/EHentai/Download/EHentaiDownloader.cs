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

        private readonly Queue<int> SlideQueue = [];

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
                    SlideQueue.Enqueue(index);
                }
                if (Parser.CapturedException.IsNotNull())
                {
                    TextStream?.WriteLine(Parser.CapturedException.GetExceptionMessage());
                }
            }
            Channel<EHentaiDownloadInfo> channel = Channel.CreateBounded<EHentaiDownloadInfo>(MaximumTaskCount);
            IAsyncEnumerable<EHentaiDownloadInfo> source = channel.Reader.ReadAllAsync(CancellationToken.None);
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
                int index = SlideQueue.Dequeue();
                QueueTicket<string> ticket = QueueTicket.Create(index + 1, Parser[index]);
                TicketMessageWrite(ticket);
                try
                {
                    await DownloadFromSlideTicket(channel.Writer, ticket, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    SlideQueue.Enqueue(index);
                    TicketMessageWrite(ticket, exception.GetExceptionMessage());
                }
                await Delayer.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            channel.Writer.Complete();
            await downloadTask.ConfigureAwait(false);
            return SlideQueue.Count == 0 && DownloadQueue.IsEmpty ? Parser.Status : GradualFaulted();
        }

        private async ValueTask DownloadFromSlideTicket(ChannelWriter<EHentaiDownloadInfo> channelWriter, QueueTicket<string> slideTicket, CancellationToken cancellationToken = default)
        {
            using HttpRequestMessageBuilder request = Builder.SetRequestUri(slideTicket.Ticket).Create();
            HttpResponse<SlideInfo> response = await request.SendAsync<SlideInfo>(cancellationToken).ConfigureAwait(false);
            response.ThrowIfFailed();
            FolderPath ??= GetFolderPath(WebUtility.HtmlDecode(response.Body.Title));
            QueueTicket<string> imageTicket = QueueTicket.Create(slideTicket.Index, response.Body.ImageUrl);
            string filePath = GetFilePath(FolderPath, imageTicket);
            HttpRequestMessageBuilderFactory builder = new HttpRequestMessageBuilderFactory().SetRequestUri(imageTicket.Ticket);
            HttpDownloader downloader = HttpDownloader.Create(filePath, builder);
            await CreateDownloadTask(channelWriter, new EHentaiDownloadInfo(downloader, imageTicket), cancellationToken).ConfigureAwait(false);
        }

        private ValueTask CreateDownloadTask(ChannelWriter<EHentaiDownloadInfo> channelWriter, EHentaiDownloadInfo downloadInfo, CancellationToken cancellationToken = default)
        {
            TicketMessageWrite(downloadInfo.ImageTicket);
            return channelWriter.WriteAsync(downloadInfo, cancellationToken);
        }

        private async ValueTask DownloadFormDownloadInfo(EHentaiDownloadInfo downloadInfo, CancellationToken cancellationToken = default)
        {
            await downloadInfo.Downloader.StartOrRetryAsync(cancellationToken).ConfigureAwait(false);
            if (downloadInfo.Downloader.Status.IsRunnable())
            {
                DownloadQueue.Enqueue(downloadInfo);
                TicketMessageWrite(downloadInfo.ImageTicket, downloadInfo.Downloader.GetExceptionMessage());
            }
        }

        private static string GetFolderPath(string folderName)
        {
            return Path.Combine(LocalSetting.LocalPath, nameof(EHentai), FileHelper.GetSafeFileName(folderName));
        }

        private static string GetFilePath(string folderPath, QueueTicket<string> ticket)
        {
            return Path.Combine(folderPath, $"{ticket.Index}{new Uri(ticket.Ticket).GetExtension()}");
        }

        private void TicketMessageWrite(QueueTicket<string> ticket, string? message = default)
        {
            TextStream?.WriteLine($"[{ticket.Index}/{Count}]\x20{(message ?? ticket.Ticket)}");
        }
    }
}