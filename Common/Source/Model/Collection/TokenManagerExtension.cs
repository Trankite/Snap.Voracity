using System.Diagnostics;

namespace Common.Source.Model.Collection
{
    public static class TokenManagerExtension
    {
        [DebuggerStepThrough]
        public static void UpsertAndSave<T>(this TokenManager<T> manager, T token)
        {
            manager.Upsert(token);
            manager.Save();
        }
    }
}