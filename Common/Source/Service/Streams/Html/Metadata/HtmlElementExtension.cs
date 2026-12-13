using Common.Source.Extension;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Common.Source.Service.Streams.Html.Metadata
{
    public static class HtmlElementExtension
    {
        [DebuggerStepThrough]
        public static HtmlElement SetAttribute(this HtmlElement htmlElement, HtmlAttribute attribute, string value)
        {
            return htmlElement.Configure(htmlElement.Attributes[attribute.GetDescription()] = value);
        }

        [DebuggerStepThrough]
        public static bool RemoveAttribute(this HtmlElement htmlElement, HtmlAttribute attribute)
        {
            return htmlElement.Attributes.Remove(attribute.GetDescription());
        }

        [DebuggerStepThrough]
        public static bool TryGetAttribute(this HtmlElement htmlElement, HtmlAttribute attribute, [NotNullWhen(true)] out string? value)
        {
            return htmlElement.Attributes.TryGetValue(attribute.GetDescription(), out value);
        }

        [DebuggerStepThrough]
        public static string? GetAttributeOrDefault(this HtmlElement htmlElement, HtmlAttribute attribute)
        {
            return htmlElement.Attributes.GetValueOrDefault(attribute.GetDescription());
        }

        [DebuggerStepThrough]
        public static string GetAttributeOrDefault(this HtmlElement htmlElement, HtmlAttribute attribute, string defaultValue)
        {
            return GetAttributeOrDefault(htmlElement, attribute) ?? defaultValue;
        }

        [DebuggerStepThrough]
        public static bool EqualsMarkup(this HtmlElement htmlElement, HtmlMarkup htmlMarkup)
        {
            return htmlElement.Name.EqualsIgnoreCase(htmlMarkup.GetDescription());
        }
    }
}