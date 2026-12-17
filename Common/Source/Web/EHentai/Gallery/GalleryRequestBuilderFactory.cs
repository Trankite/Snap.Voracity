using Common.Source.Extension;
using Common.Source.Web.EHentai.Builder;
using Common.Source.Web.Request.Abstract;
using Common.Source.Web.Request.Builder.Abstract;
using Common.Source.Web.Request.Builder.Interface;

namespace Common.Source.Web.EHentai.Gallery
{
    public class GalleryRequestBuilderFactory : EHentaiHttpRequestMessageBuilderFactory, IHttpRequestUriBuilder
    {
        public int Page { get; set; }

        public Uri? RequestUri { get; set; }

        public GalleryRequestBuilderFactory() { }

        public GalleryRequestBuilderFactory(EHentaiToken? ehentaiToken) : base(ehentaiToken) { }

        public GalleryRequestBuilderFactory(EHentaiToken? ehentaiToken, Uri? requestUri) : this(ehentaiToken)
        {
            RequestUri = requestUri;
        }

        public override HttpRequestMessageBuilder Create()
        {
            return new EHentaiHttpRequestMessageBuilder(new GalleryHttpContentSerializer())
            .SetRequestUri(new EHentaiHttpUriBuilder(RequestUri.ThrowIfNull()).SetPage(Page))
            .SetMethod(HttpMethod.Get)
            .SetHeader(new EHentaiCookieBuilder(EHentaiToken).SetIpbMemberId().SetIpbPassHash().SetIgneous());
        }
    }
}