using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace FitQuest
{
    public static class LocalizationService
    {
        [Serializable] public class Entry { public string Key, Value; }
        [Serializable] public class Catalog { public Entry[] Entries; }
        private static readonly Dictionary<string, Dictionary<string,string>> tables = new Dictionary<string, Dictionary<string,string>>();
        public static string Language { get; private set; } = "ko";
        public static string Normalize(string language) => language == "en" || language == "ja" ? language : "ko";
        public static void SetLanguage(string language) { Language = Normalize(language); }
        public static IReadOnlyDictionary<string,string> GetTable(string language)
        {
            language = Normalize(language);
            if (!tables.TryGetValue(language, out var table))
            {
                table = new Dictionary<string,string>();
                var asset = Resources.Load<TextAsset>("Localization/" + language);
                if (asset == null) throw new InvalidOperationException("번역 파일 누락: " + language);
                foreach (var entry in JsonUtility.FromJson<Catalog>(asset.text).Entries) table.Add(entry.Key, entry.Value);
                tables.Add(language, table);
            }
            return table;
        }
        public static string Text(string key, params object[] arguments)
        {
            var table = GetTable(Language);
            if (!table.TryGetValue(key, out var value) && !GetTable("ko").TryGetValue(key, out value)) return key;
            var culture = CultureInfo.GetCultureInfo(Language == "ja" ? "ja-JP" : Language == "en" ? "en-US" : "ko-KR");
            return arguments.Length == 0 ? value : string.Format(culture, value, arguments);
        }
        public static Font Font => Resources.Load<Font>("Fonts/" + (Language == "ja" ? "NotoSansCJKjp-Regular" : "NotoSansCJKkr-Regular"));
    }
}
