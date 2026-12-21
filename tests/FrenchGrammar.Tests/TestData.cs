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
    }
}
