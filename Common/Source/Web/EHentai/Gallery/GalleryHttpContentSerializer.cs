using Common.Source.Extension;
using Common.Source.Service.Streams.Html;
using Common.Source.Service.Streams.Html.Metadata;
using Common.Source.Web.Request.Abstract;

namespace Common.Source.Web.EHentai.Gallery
{
    public class GalleryHttpContentSerializer : HttpContentSerializer<GalleryFragment>
    {
        public override async ValueTask<GalleryFragment?> DeserializeAsync(HttpContent httpContent, CancellationToken cancellationToken = default)
        {
            GalleryFragment galleryFragment = new();
            using HtmlReader reader = new(httpContent.ReadAsStream(cancellationToken));
            await using IAsyncEnumerator<HtmlElement> asyncEnumerator = reader.GetAsyncEnumerator(cancellationToken);
            while ((await asyncEnumerator.TryMoveNextAsync().ConfigureAwait(false)).TryGetValue(out HtmlElement? htmlElement))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (htmlElement.GetAttributeOrDefault(HtmlAttribute.Id) == "gdt")
                {
                    foreach (HtmlElement current in htmlElement.Elements)
                    {
                        galleryFragment.Images.Add(current.GetAttributeOrDefault(HtmlAttribute.Href).NotNull());
                    }
                }
                if (htmlElement.GetAttributeOrDefault(HtmlAttribute.Class) == "ptt")
                {
                    HtmlElement? tableElement = htmlElement;
                    while (tableElement.Elements.TryGetFirst(out tableElement))
                    {
                        if (tableElement.EqualsMarkup(HtmlMarkup.TableRow))
                        {
                            if (tableElement.Elements.TryGetLast(out HtmlElement? lastElement))
                            {
                                galleryFragment.IsEndOfPage = lastElement.GetAttributeOrDefault(HtmlAttribute.Class) == "ptdd";
                            }
                        }
                    }
                }
            }
            return galleryFragment;
        }
    }
}