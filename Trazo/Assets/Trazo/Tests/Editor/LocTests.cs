using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Trazo.Game;
using UnityEngine;

namespace Trazo.Tests
{
    public class LocTests
    {
        static readonly Language[] Languages = (Language[])Enum.GetValues(typeof(Language));

        [Test]
        public void EveryTextExistsInEveryLanguage()
        {
            // Un texto que falta se vería en pantalla como su clave: mejor fallar aquí.
            var gaps = new List<string>();
            foreach (string key in Loc.Keys)
            {
                if (Loc.ColumnsOf(key) != Languages.Length)
                {
                    gaps.Add($"{key}: {Loc.ColumnsOf(key)} de {Languages.Length} idiomas");
                    continue;
                }

                foreach (var language in Languages)
                {
                    if (string.IsNullOrWhiteSpace(Loc.In(language, key)))
                        gaps.Add($"{key} / {language}");
                }
            }

            Assert.IsEmpty(gaps, string.Join("; ", gaps));
            Assert.Greater(Loc.Keys.Count(), 30, "la tabla parece vacía");
        }

        [Test]
        public void EveryLanguageHasItsOwnName()
        {
            Assert.AreEqual(Languages.Length, Loc.NativeNames.Length);
            foreach (string name in Loc.NativeNames)
                Assert.IsFalse(string.IsNullOrWhiteSpace(name));
        }

        static List<string> Placeholders(string text)
        {
            return Regex.Matches(text, @"\{\d+\}").Cast<Match>().Select(m => m.Value).OrderBy(v => v).ToList();
        }

        [Test]
        public void TranslationsFillTheSameBlanks()
        {
            // «NIVEL {0}» y «LEVEL {0}»: si una traducción pierde el hueco, el número no sale.
            foreach (string key in Loc.Keys)
            {
                var reference = Placeholders(Loc.In(Languages[0], key));
                foreach (var language in Languages)
                    CollectionAssert.AreEqual(reference, Placeholders(Loc.In(language, key)), $"{key} / {language}");
            }
        }

        [Test]
        public void TranslationsKeepTheSameLineBreaks()
        {
            // Los saltos de línea están puestos a mano para que cada texto quepa en su sitio.
            foreach (string key in Loc.Keys)
            {
                int lines = Loc.In(Languages[0], key).Split('\n').Length;
                foreach (var language in Languages)
                    Assert.AreEqual(lines, Loc.In(language, key).Split('\n').Length, $"{key} / {language}");
            }
        }

        [Test]
        public void TheGameIsActuallyTranslated()
        {
            // Un texto idéntico en dos idiomas es una traducción olvidada, salvo «No», que se
            // escribe igual en los dos.
            int same = Loc.Keys.Count(key =>
                key != "confirm.no" && Loc.In(Language.Spanish, key) == Loc.In(Language.English, key));
            Assert.AreEqual(0, same, "hay textos iguales en español y en inglés");
        }

        [Test]
        public void TheFirstLanguageFollowsThePhone()
        {
            Assert.AreEqual(Language.Spanish, Loc.FromSystem(SystemLanguage.Spanish));
            Assert.AreEqual(Language.English, Loc.FromSystem(SystemLanguage.English));
            // Cualquier otro idioma del teléfono cae en inglés.
            Assert.AreEqual(Language.English, Loc.FromSystem(SystemLanguage.German));
            Assert.AreEqual(Language.English, Loc.FromSystem(SystemLanguage.Japanese));
            Assert.AreEqual(Language.English, Loc.FromSystem(SystemLanguage.Unknown));
        }

        [Test]
        public void BlanksAreFilledWithTheNumber()
        {
            StringAssert.Contains("7", Loc.In(Language.Spanish, "play.level").Replace("{0}", "7"));
            foreach (var language in Languages)
                StringAssert.DoesNotContain("{", string.Format(Loc.In(language, "over.reached"), 12));
        }

        [Test]
        public void TheNameAndTheDifficultiesAreNeverTranslated()
        {
            Assert.AreEqual("EASY", Difficulty.Easy.Label());
            Assert.AreEqual("MEDIUM", Difficulty.Medium.Label());
            Assert.AreEqual("HARD", Difficulty.Hard.Label());
            foreach (string key in Loc.Keys)
                foreach (var language in Languages)
                    StringAssert.DoesNotContain("TRAZO", Loc.In(language, key), $"{key}: el nombre no va en la tabla");
        }
    }
}
