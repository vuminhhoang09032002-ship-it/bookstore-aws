using AWS.Lambda.Powertools.Logging;
using AWS.Lambda.Powertools.Tracing;

namespace BookInventory.Api.Extensions
{
    public static class StringExtensions
    {
        public static void AddObservabilityTag(this string value, string tag)
        {
            // X-Ray rejects null annotation values (e.g. ListBooks without cursor on the first page)
            if (value is null)
            {
                return;
            }

            Logger.AppendKey(tag, value);
            Tracing.AddAnnotation(tag, value);
        }
    }
}