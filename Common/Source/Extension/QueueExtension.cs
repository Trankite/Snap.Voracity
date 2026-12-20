using System.Collections.Concurrent;
using System.Diagnostics;

namespace Common.Source.Extension
{
    public static class QueueExtension
    {
        [DebuggerStepThrough]
        public static void EnqueueRange<T>(this Queue<T> queue, IEnumerable<T> source)
        {
            foreach (T item in source)
            {
                queue.Enqueue(item);
            }
        }

        [DebuggerStepThrough]
        public static void EnqueueRange<T>(this ConcurrentQueue<T> queue, IEnumerable<T> source)
        {
            foreach (T item in source)
            {
                queue.Enqueue(item);
            }
        }
    }
}