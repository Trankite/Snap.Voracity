using System.Diagnostics;
using System.Threading.Channels;

namespace Common.Source.Extension
{
    public static class ChannelExtension
    {
        [DebuggerStepThrough]
        public static IEnumerable<T> ReadAll<T>(this ChannelReader<T> channelReader)
        {
            while (channelReader.TryRead(out T? result))
            {
                yield return result;
            }
        }
    }
}