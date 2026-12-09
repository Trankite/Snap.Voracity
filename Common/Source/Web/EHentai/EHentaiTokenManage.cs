using Common.Source.Core.Setting;
using Common.Source.Extension;
using Common.Source.Model.Collection;
using System.Diagnostics.CodeAnalysis;

namespace Common.Source.Web.EHentai
{
    public static class EHentaiTokenManage
    {
        public static TokenManager<EHentaiToken> Manager { get; }

        public static EHentaiToken[] Tokens
        {
            get => Manager.Tokens;
            set => Manager.Tokens = value;
        }

        public static EHentaiToken[] Load() => Manager.Load();

        public static void Save() => Manager.Save();

        public static void Upsert(EHentaiToken token) => Manager.Upsert(token);

        public static bool TryGetTokenOrFirst(string? id, [NotNullWhen(true)] out EHentaiToken? ehentaiToken)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Manager.Tokens.TryGetFirst(out ehentaiToken);
            }
            else
            {
                return TryGetToken(id, out ehentaiToken);
            }
        }

        public static bool TryGetToken(string id, [NotNullWhen(true)] out EHentaiToken? ehentaiToken)
        {
            return Manager.Tokens.TryGetFirst(token => token.IpbMemberId == id, out ehentaiToken);
        }

        public static string GetFilePath()
        {
            return Path.Combine(LocalSetting.LocalPath, "EHentaiToken.json");
        }

        static EHentaiTokenManage()
        {
            Manager = new TokenManager<EHentaiToken>(GetFilePath());
        }
    }
}