using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using MetroSort.Game;
using NUnit.Framework;
using UnityEngine;

namespace MetroSort.Tests
{
    /// <summary>
    /// Every language translates everything the Turkish table does (Turkish is the reference: it has been kept
    /// complete since the start), keeps the {n} placeholders of each text, and gives every level a name of its own.
    /// </summary>
    public class LocalisationTests
    {
        private static readonly Regex Placeholder = new Regex(@"\{\d+(:[^}]*)?\}");

        private static Dictionary<string, string> Table(string language)
        {
            string field = language == Loc.Turkish ? "Tr" : char.ToUpperInvariant(language[0]) + language.Substring(1);
            FieldInfo info = typeof(Loc).GetField(field, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(info, "No translation table for " + language);
            return (Dictionary<string, string>)info.GetValue(null);
        }

        private static IEnumerable<string> Translated()
        {
            foreach (string language in Loc.Languages)
                if (language != Loc.English) yield return language;
        }

        private static List<string> Placeholders(string text)
        {
            var found = new List<string>();
            foreach (Match m in Placeholder.Matches(text)) found.Add(m.Value);
            found.Sort();
            return found;
        }

        [Test]
        public void EveryLanguage_TranslatesEveryText()
        {
            Dictionary<string, string> reference = Table(Loc.Turkish);
            foreach (string language in Translated())
            {
                Dictionary<string, string> table = Table(language);
                var missing = new List<string>();
                foreach (string key in reference.Keys)
                    if (!table.ContainsKey(key)) missing.Add(key);
                Assert.IsEmpty(missing, language + " is missing: " + string.Join(" | ", missing));
            }
        }

        [Test]
        public void Translations_KeepTheirPlaceholders()
        {
            foreach (string language in Translated())
            {
                foreach (KeyValuePair<string, string> pair in Table(language))
                {
                    string where = language + ": \"" + pair.Key + "\" -> \"" + pair.Value + "\"";
                    Assert.IsFalse(string.IsNullOrWhiteSpace(pair.Value), where);
                    List<string> wanted = Placeholders(pair.Key);
                    CollectionAssert.AreEquivalent(wanted, Placeholders(pair.Value), where);
                    if (wanted.Count > 0) Assert.DoesNotThrow(() => string.Format(pair.Value, 1, 2, 3, 4), where);
                }
            }
        }

        [Test]
        public void EveryLevel_GetsANameInEveryLanguage()
        {
            var levels = new LevelManager();
            levels.Load();
            Assert.Greater(levels.Count, 1);
            try
            {
                foreach (string language in Translated())
                {
                    Loc.Init(language);
                    for (int id = 1; id <= levels.Count; id++)
                    {
                        string english = levels.Get(id).Name;
                        string name = Loc.LevelName(english);
                        Assert.AreNotEqual(english, name, language + ": level " + id + " keeps its English name");
                        // The name shares the menu line with "Level 123  -  ".
                        Assert.LessOrEqual(name.Length, 28, language + ": level " + id + " name is too long: " + name);
                    }
                }
            }
            finally
            {
                Loc.Init(Loc.English);
            }
        }

        [Test]
        public void PickedLanguage_Wins()
        {
            try
            {
                foreach (string language in Loc.Languages)
                {
                    Loc.Init(language);
                    Assert.AreEqual(language, Loc.Language);
                }
                // Never picked: the device language when the game speaks it, otherwise English.
                Loc.Init("");
                CollectionAssert.Contains(Loc.Languages, Loc.Language);
            }
            finally
            {
                Loc.Init(Loc.English);
            }
        }

        [Test]
        public void LanguagePicker_ShowsDistinctNativeNames()
        {
            var names = new HashSet<string>();
            foreach (string language in Loc.Languages)
                Assert.IsTrue(names.Add(Loc.NativeName(language)), "Two languages share the name " + Loc.NativeName(language));
        }

        private static readonly Regex Call = new Regex("Loc\\.(?:T|F)\\(\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");

        [Test]
        public void EveryTextCalledInCode_HasATurkishTranslation()
        {
            Dictionary<string, string> turkish = Table(Loc.Turkish);
            string root = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "MetroSort", "Scripts", "Game");
            var missing = new List<string>();
            foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
                foreach (Match m in Call.Matches(File.ReadAllText(file)))
                {
                    string key = Regex.Unescape(m.Groups[1].Value);
                    if (!turkish.ContainsKey(key)) missing.Add(Path.GetFileName(file) + ": " + key);
                }
            Assert.IsEmpty(missing, "missing Turkish: " + string.Join(" | ", missing));
        }

        [Test]
        public void DeviceLanguage_PicksTheGameLanguage()
        {
            Assert.AreEqual(Loc.Turkish, Loc.DeviceLanguage(SystemLanguage.Turkish));
            Assert.AreEqual(Loc.German, Loc.DeviceLanguage(SystemLanguage.German));
            Assert.AreEqual(Loc.French, Loc.DeviceLanguage(SystemLanguage.French));
            Assert.AreEqual(Loc.Spanish, Loc.DeviceLanguage(SystemLanguage.Spanish));
            Assert.AreEqual(Loc.Portuguese, Loc.DeviceLanguage(SystemLanguage.Portuguese));
            Assert.AreEqual(Loc.Italian, Loc.DeviceLanguage(SystemLanguage.Italian));
            Assert.AreEqual(Loc.English, Loc.DeviceLanguage(SystemLanguage.English));
            Assert.AreEqual(Loc.English, Loc.DeviceLanguage(SystemLanguage.Japanese), "a language the game does not speak opens in English");
        }

        [Test]
        public void Numbers_AreGroupedTheWayEachLanguageWritesThem()
        {
            try
            {
                Loc.Init(Loc.English);
                Assert.AreEqual("2,350", Loc.Number(2350));
                Assert.AreEqual("500", Loc.Number(500));
                Loc.Init(Loc.German);
                Assert.AreEqual("2.350", Loc.Number(2350));
                Loc.Init(Loc.Turkish);
                Assert.AreEqual("1.000.000", Loc.Number(1000000));
                Loc.Init(Loc.French);
                Assert.AreEqual("2 350", Loc.Number(2350));
            }
            finally
            {
                Loc.Init(Loc.English);
            }
        }

        [Test]
        public void GameFont_HasEveryLetterTheLanguagesUse()
        {
            // Font.HasCharacter also answers for the system fallback fonts, so read the font file's own cmap.
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "MetroSort", "Resources", "Fonts", "Baloo2-ExtraBold.ttf");
            HashSet<int> glyphs = MappedCodePoints(File.ReadAllBytes(path));
            Assert.IsTrue(glyphs.Contains('A') && glyphs.Contains('\u00E7'), "the cmap reader must find basic letters");
            Assert.IsFalse(glyphs.Contains('\u96FB'), "the check must be able to fail: a Latin font has no kanji");
            var letters = new SortedSet<char> { '\u00A0' };
            foreach (string language in Translated())
                foreach (string text in Table(language).Values)
                    foreach (char c in text)
                        if (c > 126) letters.Add(c);
            var missing = new List<string>();
            foreach (char c in letters)
                if (!glyphs.Contains(c)) missing.Add(c + " U+" + ((int)c).ToString("X4"));
            Assert.IsEmpty(missing, "the font lacks: " + string.Join(", ", missing));
        }

        /// <summary>Code points a TrueType font maps to a real glyph (cmap subtables of format 4 and 12).</summary>
        private static HashSet<int> MappedCodePoints(byte[] d)
        {
            System.Func<int, int> u16 = o => (d[o] << 8) | d[o + 1];
            System.Func<int, long> u32 = o => ((long)d[o] << 24) | ((long)d[o + 1] << 16) | ((long)d[o + 2] << 8) | d[o + 3];
            var found = new HashSet<int>();
            int cmap = -1;
            for (int t = 0, n = u16(4); t < n; t++)
                if (d[12 + 16 * t] == 'c' && d[13 + 16 * t] == 'm' && d[14 + 16 * t] == 'a' && d[15 + 16 * t] == 'p')
                    cmap = (int)u32(12 + 16 * t + 8);
            Assert.GreaterOrEqual(cmap, 0, "no cmap table");
            for (int t = 0, n = u16(cmap + 2); t < n; t++)
            {
                int o = cmap + (int)u32(cmap + 4 + 8 * t + 4);
                int format = u16(o);
                if (format == 4)
                {
                    int segs = u16(o + 6) / 2;
                    int ends = o + 14, starts = ends + 2 * segs + 2, deltas = starts + 2 * segs, offsets = deltas + 2 * segs;
                    for (int s = 0; s < segs; s++)
                    {
                        int start = u16(starts + 2 * s), end = u16(ends + 2 * s), delta = u16(deltas + 2 * s), range = u16(offsets + 2 * s);
                        for (int c = start; c <= end && c != 0xFFFF; c++)
                        {
                            int glyph = range == 0 ? (c + delta) & 0xFFFF : u16(offsets + 2 * s + range + 2 * (c - start));
                            if (range != 0 && glyph != 0) glyph = (glyph + delta) & 0xFFFF;
                            if (glyph != 0) found.Add(c);
                        }
                    }
                }
                else if (format == 12)
                {
                    for (long g = 0, groups = u32(o + 12); g < groups; g++)
                    {
                        int at = o + 16 + 12 * (int)g;
                        long start = u32(at), end = u32(at + 4);
                        for (long c = start; c <= end; c++) found.Add((int)c);
                    }
                }
            }
            return found;
        }
    }
}
