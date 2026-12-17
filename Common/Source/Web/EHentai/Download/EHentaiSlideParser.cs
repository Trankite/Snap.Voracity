using Common.Source.Extension;
using Common.Source.Resource.Localization;
using Common.Source.Service.Gradual.Abstract;
using Common.Source.Service.Gradual.Metadata;
using Common.Source.Service.Helper.Dispose.Delay.Abstract;
using Common.Source.Service.Helper.Dispose.Delay.Interface;
using Common.Source.Service.Streams.Text.Abstract;
using Common.Source.Service.Streams.Text.Interface;
using Common.Source.Web.EHentai.Builder;
using Common.Source.Web.EHentai.Gallery;
using Common.Source.Web.Request.Abstract;
using Common.Source.Web.Response;
using System.Collections;

namespace Common.Source.Web.EHentai.Download
{
    public class EHentaiSlideParser : AsyncGradualTask, IReadOnlyList<string>, IDelayable, ITextStreamable
    {
        private readonly List<string> Tickets = [];

        private readonly GalleryRequestBuilderFactory Builder;

        public int Count => Tickets.Count;

        public int Index { get; private set; }

        public IDelayer Delayer { get; set; } = Delayable.Default;

        public ITextStream? TextStream { get; set; }

        public string this[int index] => Tickets[index];

        private EHentaiSlideParser(GalleryRequestBuilderFactory builder, ITextStream? textStream)
        {
            Builder = builder;
            TextStream = textStream;
        }

        public static EHentaiSlideParser Create(Uri galleryUri, EHentaiToken? ehentaiToken = default, ITextStream? textStream = default)
        {
            return new EHentaiSlideParser(new GalleryRequestBuilderFactory(ehentaiToken, galleryUri), textStream);
        }

        protected override ValueTask<GradualStatus> RetryAsyncOverride(CancellationToken cancellationToken = default)
        {
            return GalleryParse(cancellationToken);
        }

        protected override void RefreshOverride()
        {
            Index = default;
            Tickets.Clear();
        }

        private async ValueTask<GradualStatus> GalleryParse(CancellationToken cancellationToken = default)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                Delayer.Start();
                Builder.SetPage(Index);
                using HttpRequestMessageBuilder builder = Builder.Create();
                TextStream?.WriteLine($"[{Index + 1}]\x20{builder.RequestUri}");
                HttpResponse<GalleryFragment> response = await builder.SendAsync<GalleryFragment>(cancellationToken).ConfigureAwait(false);
                await Delayer.WaitAsync(cancellationToken).ConfigureAwait(false);
                if (response.Body.IsNull())
                {
                    return GradualFaulted(response.CapturedException);
                }
                if (response.Body.Images.Count == 0)
                {
                    return GradualFaulted(new InvalidOperationException(LocalString.WebEHentaiDownloadSlideParserEmpty).DispatchCapture(true));
                }
                Index++;
                Tickets.AddRange(response.Body.Images);
                if (response.Body.IsEndOfPage)
                {
                    return GradualStatus.Completed;
                }
            }
            return GradualFaulted(new OperationCanceledException(cancellationToken).DispatchCapture(true));
        }

        public IEnumerator<string> GetEnumerator()
        {
            return Tickets.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}