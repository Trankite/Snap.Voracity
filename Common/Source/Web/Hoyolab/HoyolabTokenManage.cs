using Common.Source.Core.Setting;
using Common.Source.Extension;
using Common.Source.Model.Collection;
using System.Diagnostics.CodeAnalysis;

namespace Common.Source.Web.Hoyolab
{
    public static class HoyolabTokenManage
    {
        public static TokenManager<HoyolabToken> Manager { get; }

        public static HoyolabToken[] Tokens
        {
            get => Manager.Tokens;
            set => Manager.Tokens = value;
        }

        public static HoyolabToken[] Load() => Manager.Load();

        public static void Save() => Manager.Save();

        public static void Upsert(HoyolabToken token) => Manager.Upsert(token);

        public static bool TryGetTokenOrFirst(string? aid, [NotNullWhen(true)] out HoyolabToken? hoyolabToken)
        {
            if (string.IsNullOrEmpty(aid))
            {
                return Manager.Tokens.TryGetFirst(out hoyolabToken);
            }
            else
            {
                return TryGetToken(aid, out hoyolabToken);
            }
        }

        public static bool TryGetToken(string aid, [NotNullWhen(true)] out HoyolabToken? hoyolabToken)
        {
            return Manager.Tokens.TryGetFirst(token => token.Aid == aid, out hoyolabToken);
        }

        public static string GetGuid()
        {
            return Manager.Tokens.FirstOrDefault()?.Guid ?? Guid.NewGuid().ToString();
        }

        public static string GetFilePath()
        {
            return Path.Combine(LocalSetting.LocalPath, "HoyolabToken.json");
        }

        static HoyolabTokenManage()
        {
            Manager = new TokenManager<HoyolabToken>(GetFilePath());
        }
    }
}