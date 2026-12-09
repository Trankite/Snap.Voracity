using Common.Source.Extension;
using Common.Source.Service.Streams.Open;

namespace Common.Source.Model.Collection
{
    public class TokenManager<T>
    {
        private T[]? Table;

        private readonly string FilePath;

        private readonly IEqualityComparer<T>? Comparer;

        public T[] Tokens
        {
            get
            {
                if (Table.IsNotNull())
                {
                    return Table;
                }
                try
                {
                    return Table = Load();
                }
                catch
                {
                    return [];
                }
            }
            set => Table = value;
        }

        public TokenManager(string filePath, IEqualityComparer<T>? comparer = default)
        {
            FilePath = filePath;
            Comparer = comparer;
        }

        public T[] Load()
        {
            using FileOpenRead fileRead = FileOpenRead.Create(FilePath);
            fileRead.ThrowIfFailed();
            return JsonSerializerExtension.Deserialize<T[]>(fileRead.Stream) ?? [];
        }

        public void Save()
        {
            ArgumentNullException.ThrowIfNull(Table);
            using FileOpenWrite fileWrite = FileOpenWrite.Create(FilePath);
            fileWrite.ThrowIfFailed();
            JsonSerializerExtension.Serialize(fileWrite.Stream, Table);
        }

        public void Upsert(T token)
        {
            if (Table.IsNull())
            {
                Table = Load();
            }
            if (Table.TryGetIndex(token, out int index, Comparer))
            {
                Table[index] = token;
            }
            else
            {
                Table = [.. Table, token];
            }
        }
    }
}