using System;
using System.Collections.Generic;
using System.IO;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>The mod's real grammar data, copied next to the test assembly by the project file.</summary>
    internal static class TestData
    {
        public static readonly string Directory = Path.Combine(AppContext.BaseDirectory, "GRAMMAR");

        public static readonly List<string> Errors = new List<string>();

        public static readonly FrenchLexicon Lexicon = FrenchLexicon.Load(Directory, Errors);

        /// <summary>The mod's translation tables, found from the test assembly up to the repository.</summary>
        public static string TablesDirectory
        {
            get
            {
                for (DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
                {
                    string tables = Path.Combine(dir.FullName, "languages", "lang-fr");
                    if (System.IO.Directory.Exists(tables)) return tables;
                }
                throw new DirectoryNotFoundException("languages/lang-fr not found above " + AppContext.BaseDirectory);
            }
        }
    }
}
