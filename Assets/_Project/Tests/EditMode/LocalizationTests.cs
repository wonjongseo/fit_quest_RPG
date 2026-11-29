using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
namespace FitQuest.Tests
{
    public class LocalizationTests
    {
        [TearDown] public void RestoreLanguage() => LocalizationService.SetLanguage("ko");
        [Test] public void CatalogsHaveSameKeysAndValidPlaceholders()
        {
            var korean=LocalizationService.GetTable("ko");
            foreach(var code in new[]{"ko","en","ja"})
            {
                var table=LocalizationService.GetTable(code);
                CollectionAssert.AreEquivalent(korean.Keys,table.Keys);
                LocalizationService.SetLanguage(code);
                foreach(var key in table.Keys)
                {
                    Assert.IsNotEmpty(table[key]);
                    Assert.DoesNotThrow(()=>LocalizationService.Text(key,Enumerable.Repeat<object>(1,12).ToArray()));
                }
            }
        }
        [TestCase("ko", "전투")][TestCase("en", "Battle")][TestCase("ja", "バトル")]
        public void SelectedLanguageTranslatesAndSurvivesSave(string code,string expected)
        {
            string directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
            try
            {
                var data=new GameData();data.Settings.Language=code;
                var save=new JsonSaveService(directory);Assert.IsTrue(save.Save(data));
                LocalizationService.SetLanguage(save.Load().Settings.Language);
                Assert.AreEqual(expected,LocalizationService.Text("Battle"));
            }
            finally { Directory.Delete(directory,true); }
        }
        [Test] public void OldSettingsAndInvalidLanguageFallBackToKorean()
        {
            var settings=JsonUtility.FromJson<UserSettings>("{\"SoundEnabled\":true}");
            LocalizationService.SetLanguage(settings.Language);Assert.AreEqual("ko",LocalizationService.Language);
            LocalizationService.SetLanguage("invalid");Assert.AreEqual("ko",LocalizationService.Language);
        }
        [Test] public void BundledFontsContainAllTranslatedGlyphs()
        {
            foreach(var code in new[]{"ko","en","ja"})
            {
                LocalizationService.SetLanguage(code);var font=LocalizationService.Font;Assert.IsNotNull(font);
                string characters=string.Concat(LocalizationService.GetTable(code).Values)+"한국어English日本語";
                foreach(char c in characters.Distinct().Where(c=>!char.IsWhiteSpace(c)))
                    Assert.IsTrue(font.HasCharacter(c),code+" 글리프 누락: "+c);
            }
        }
    }
}
