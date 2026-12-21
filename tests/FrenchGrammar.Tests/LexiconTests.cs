using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    public class LexiconTests
    {
        [Fact]
        public void The_mod_data_files_load_without_error()
        {
            Assert.Empty(TestData.Errors);
            Assert.True(TestData.Lexicon.GenderCount > 0);
            Assert.True(TestData.Lexicon.ElisionCount > 0);
        }

        [Theory]
        [InlineData("hache", FrenchGender.Feminine)]
        [InlineData("Hache", FrenchGender.Feminine)]
        [InlineData("HACHE", FrenchGender.Feminine)]
        [InlineData("gourdin", FrenchGender.Masculine)]
        [InlineData("paire", FrenchGender.Feminine)]
        [InlineData("poisson-lueur", FrenchGender.Masculine)]
        [InlineData("Épée", FrenchGender.Feminine)]
        public void Gender_of_a_listed_noun(string noun, FrenchGender expected)
        {
            FrenchGender gender;
            Assert.True(TestData.Lexicon.TryGetGender(noun, out gender));
            Assert.Equal(expected, gender);
        }

        [Theory]
        [InlineData("")]
        [InlineData("zzz-unknown")]
        public void An_unlisted_noun_has_no_gender(string noun)
        {
            FrenchGender gender;
            Assert.False(TestData.Lexicon.TryGetGender(noun, out gender));
        }

        [Fact]
        public void A_compound_does_not_give_its_gender_to_its_parts()
        {
            FrenchLexicon lexicon = new FrenchLexicon();
            Assert.Null(lexicon.AddGender("phalène-lueur", "f"));

            FrenchGender gender;
            Assert.True(lexicon.TryGetGender("phalène-lueur", out gender));
            Assert.False(lexicon.TryGetGender("phalène", out gender));
            Assert.False(lexicon.TryGetGender("lueur", out gender));
        }

        // Nouns of names that the tables really display, feminine without a gender
        // declared on their blueprint: the lexicon alone gives "une amibe géante".
        [Theory]
        [InlineData("amibe géante", "une ")]
        [InlineData("tortue irritable", "une ")]
        [InlineData("mouche à bande", "une ")]
        [InlineData("chien sauvage", "un ")]
        public void A_displayed_name_takes_the_gender_of_its_first_word(string name, string expected)
        {
            FrenchGender gender;
            Assert.True(TestData.Lexicon.TryGetGender(FrenchGrammar.FirstWord(name), out gender));
            Assert.Equal(expected, FrenchGrammar.IndefiniteArticle(gender, false));
        }

        [Fact]
        public void A_folder_in_place_of_a_data_file_is_reported()
        {
            string directory = Path.Combine(Path.GetTempPath(), "coq-fr-lexicon-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(directory, FrenchLexicon.GendersFile));
            try
            {
                File.WriteAllLines(Path.Combine(directory, FrenchLexicon.ElisionFile), new[] { "hibou\tno" });

                List<string> errors = new List<string>();
                FrenchLexicon lexicon = FrenchLexicon.Load(directory, errors);

                // The readable file is kept, the other one is reported once, like
                // each of the data files that are missing.
                Assert.Equal(0, lexicon.GenderCount);
                Assert.Equal(1, lexicon.ElisionCount);
                Assert.Equal(FrenchLexicon.Files.Length - 1, errors.Count);
                Assert.Single(errors, e => e.Contains(FrenchLexicon.GendersFile));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Fact]
        public void Entries_are_validated()
        {
            FrenchLexicon lexicon = new FrenchLexicon();
            Assert.Null(lexicon.AddGender("dague", "f"));
            Assert.NotNull(lexicon.AddGender("Dague", "m"));
            Assert.NotNull(lexicon.AddGender("épée", "feminine"));
            Assert.Null(lexicon.AddElision("hibou", "no"));
            Assert.NotNull(lexicon.AddElision("HIBOU", "yes"));
            Assert.NotNull(lexicon.AddElision("yeux", "oui"));
            Assert.Equal(1, lexicon.GenderCount);
            Assert.Equal(1, lexicon.ElisionCount);
        }

        [Fact]
        public void Invalid_lines_are_reported_and_skipped()
        {
            string directory = Path.Combine(Path.GetTempPath(), "coq-fr-lexicon-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllLines(Path.Combine(directory, FrenchLexicon.GendersFile), new[]
                {
                    "# comment",
                    "",
                    "dague\tf",
                    "  torche\tf  ",
                    "épée f",
                    "dague\tm",
                    "robe\tx",
                    "gourdin\tm\textra",
                });

                List<string> errors = new List<string>();
                FrenchLexicon lexicon = FrenchLexicon.Load(directory, errors);

                FrenchGender gender;
                Assert.Equal(2, lexicon.GenderCount);
                Assert.True(lexicon.TryGetGender("torche", out gender));
                // Four bad lines, and the other data files are missing.
                Assert.Equal(4 + FrenchLexicon.Files.Length - 1, errors.Count);
                Assert.Contains(errors, e => e.Contains(FrenchLexicon.GendersFile + ":5:"));
                Assert.Contains(errors, e => e.Contains(FrenchLexicon.GendersFile + ":6:") && e.Contains("duplicate"));
                Assert.Contains(errors, e => e.Contains(FrenchLexicon.ElisionFile));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Fact]
        public void A_missing_directory_gives_an_empty_lexicon()
        {
            List<string> errors = new List<string>();
            FrenchLexicon lexicon = FrenchLexicon.Load(Path.Combine(TestData.Directory, "missing"), errors);
            Assert.Equal(0, lexicon.GenderCount);
            Assert.Equal(FrenchLexicon.Files.Length, errors.Count);
        }
    }
}
