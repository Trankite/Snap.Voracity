using System.Collections.Concurrent;
using System.Diagnostics;

namespace Common.Source.Extension
{
    public static class StackExtension
    {
        [DebuggerStepThrough]
        public static T? PopOrDefault<T>(this Stack<T> value)
        {
            return value.TryPop(out T? result) ? result : default;
        }

        [DebuggerStepThrough]
        public static void PushRange<T>(this Stack<T> stack, IEnumerable<T> source)
        {
            foreach (T item in source)
            {
                stack.Push(item);
            }
        }

        [DebuggerStepThrough]
        public static void PushRange<T>(this ConcurrentStack<T> stack, IEnumerable<T> source)
        {
            foreach (T item in source)
            {
                stack.Push(item);
            }
        }
    }
}