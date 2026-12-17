using Common.Source.Extension;
using System.Diagnostics;

namespace Common.Source.Web.EHentai.Gallery
{
    public static class GalleryRequestBuilderFactoryExtension
    {
        [DebuggerStepThrough]
        public static GalleryRequestBuilderFactory SetPage(this GalleryRequestBuilderFactory builder, int page)
        {
            return builder.Configure(builder.Page = page);
        }
    }
}