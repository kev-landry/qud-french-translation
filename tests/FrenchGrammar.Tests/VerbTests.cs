using System.Collections.Generic;
using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    public class VerbTests
    {
        private static string Conjugate(string infinitive, FrenchPerson person)
        {
            string form;
            Assert.True(FrenchVerbs.TryConjugate(infinitive, person, TestData.Lexicon, out form), infinitive);
            return form;
        }

        private static string Phrase(string phrase, FrenchPerson person, string adverb = null)
        {
            string result;
            Assert.True(FrenchVerbs.TryConjugatePhrase(phrase, person, adverb, TestData.Lexicon, out result), phrase);
            return result;
        }

        // il, ils, vous
        [Theory]
        // Regular verbs in -er, with their spelling changes.
        [InlineData("glisser", "glisse", "glissent", "glissez")]
        [InlineData("manquer", "manque", "manquent", "manquez")]
        [InlineData("lever", "lève", "lèvent", "levez")]
        [InlineData("préférer", "préfère", "préfèrent", "préférez")]
        [InlineData("acheter", "achète", "achètent", "achetez")]
        [InlineData("geler", "gèle", "gèlent", "gelez")]
        [InlineData("régler", "règle", "règlent", "réglez")]
        [InlineData("léguer", "lègue", "lèguent", "léguez")]
        [InlineData("sécher", "sèche", "sèchent", "séchez")]
        [InlineData("nettoyer", "nettoie", "nettoient", "nettoyez")]
        [InlineData("essuyer", "essuie", "essuient", "essuyez")]
        [InlineData("créer", "crée", "créent", "créez")]
        [InlineData("entrer", "entre", "entrent", "entrez")]
        [InlineData("installer", "installe", "installent", "installez")]
        [InlineData("commencer", "commence", "commencent", "commencez")]
        // Doubling consonant, listed.
        [InlineData("appeler", "appelle", "appellent", "appelez")]
        [InlineData("rappeler", "rappelle", "rappellent", "rappelez")]
        [InlineData("jeter", "jette", "jettent", "jetez")]
        // Regular verbs in -ir and -dre.
        [InlineData("finir", "finit", "finissent", "finissez")]
        [InlineData("rougir", "rougit", "rougissent", "rougissez")]
        [InlineData("attendre", "attend", "attendent", "attendez")]
        [InlineData("mordre", "mord", "mordent", "mordez")]
        // Irregular verbs and their derivatives.
        [InlineData("être", "est", "sont", "êtes")]
        [InlineData("avoir", "a", "ont", "avez")]
        [InlineData("aller", "va", "vont", "allez")]
        [InlineData("faire", "fait", "font", "faites")]
        [InlineData("pouvoir", "peut", "peuvent", "pouvez")]
        [InlineData("venir", "vient", "viennent", "venez")]
        [InlineData("devenir", "devient", "deviennent", "devenez")]
        [InlineData("prendre", "prend", "prennent", "prenez")]
        [InlineData("comprendre", "comprend", "comprennent", "comprenez")]
        [InlineData("couvrir", "couvre", "couvrent", "couvrez")]
        [InlineData("écrire", "écrit", "écrivent", "écrivez")]
        [InlineData("inscrire", "inscrit", "inscrivent", "inscrivez")]
        [InlineData("détruire", "détruit", "détruisent", "détruisez")]
        [InlineData("disparaître", "disparaît", "disparaissent", "disparaissez")]
        [InlineData("éteindre", "éteint", "éteignent", "éteignez")]
        [InlineData("recevoir", "reçoit", "reçoivent", "recevez")]
        [InlineData("voir", "voit", "voient", "voyez")]
        [InlineData("dire", "dit", "disent", "dites")]
        [InlineData("interdire", "interdit", "interdisent", "interdisez")]
        [InlineData("répartir", "répartit", "répartissent", "répartissez")]
        [InlineData("luire", "luit", "luisent", "luisez")]
        [InlineData("acquérir", "acquiert", "acquièrent", "acquérez")]
        [InlineData("asseoir", "assied", "asseyent", "asseyez")]
        [InlineData("piéger", "piège", "piègent", "piégez")]
        [InlineData("assiéger", "assiège", "assiègent", "assiégez")]
        [InlineData("aérer", "aère", "aèrent", "aérez")]
        [InlineData("rapiécer", "rapièce", "rapiècent", "rapiécez")]
        [InlineData("frire", "frit", "font frire", "faites frire")]
        public void Present_tense(string infinitive, string il, string ils, string vous)
        {
            Assert.Equal(il, Conjugate(infinitive, FrenchPerson.ThirdSingular));
            Assert.Equal(ils, Conjugate(infinitive, FrenchPerson.ThirdPlural));
            Assert.Equal(vous, Conjugate(infinitive, FrenchPerson.SecondPlural));
        }

        [Theory]
        [InlineData("traduire")]
        [InlineData("Glisser")]
        public void Case_does_not_prevent_a_lookup(string infinitive)
        {
            Assert.True(FrenchVerbs.IsKnown(infinitive, TestData.Lexicon));
        }

        [Theory]
        [InlineData("prier devant", "prié devant")]
        [InlineData("ouvrir", "ouvert")]
        [InlineData("prendre place sur", "pris place sur")]
        [InlineData("mettre quelque chose dans", "mis quelque chose dans")]
        [InlineData("dormir dans", "dormi dans")]
        [InlineData("boire dans", "bu dans")]
        [InlineData("attendre", "attendu")]
        [InlineData("souffrir", "souffert")]
        [InlineData("éteindre", "éteint")]
        [InlineData("read", "read")]
        [InlineData("", "")]
        public void The_past_participle_of_a_verb_phrase(string phrase, string expected)
        {
            Assert.Equal(expected, FrenchVerbs.PastParticiple(phrase));
        }

        [Theory]
        [InlineData("miss")]
        [InlineData("clore2")]
        [InlineData("")]
        public void An_unknown_verb_is_reported_and_returned_unchanged(string verb)
        {
            string form;
            Assert.False(FrenchVerbs.TryConjugate(verb, FrenchPerson.ThirdSingular, TestData.Lexicon, out form));
            Assert.Equal(verb, form);
        }

        [Theory]
        [InlineData("se glisser", FrenchPerson.ThirdSingular, "se glisse")]
        [InlineData("se glisser", FrenchPerson.SecondPlural, "vous glissez")]
        [InlineData("s’écrouler", FrenchPerson.ThirdSingular, "s\u2019écroule")]
        [InlineData("s'écrouler", FrenchPerson.ThirdPlural, "s\u2019écroulent")]
        [InlineData("s’écrouler", FrenchPerson.SecondPlural, "vous écroulez")]
        [InlineData("vous manquer", FrenchPerson.ThirdSingular, "vous manque")]
        [InlineData("ne pas pouvoir", FrenchPerson.ThirdSingular, "ne peut pas")]
        [InlineData("ne pas avoir", FrenchPerson.ThirdSingular, "n\u2019a pas")]
        [InlineData("ne plus vous voir", FrenchPerson.ThirdPlural, "ne vous voient plus")]
        [InlineData("ne pas s’en aller", FrenchPerson.ThirdSingular, "ne s\u2019en va pas")]
        [InlineData("ne jamais se lever", FrenchPerson.SecondPlural, "ne vous levez jamais")]
        [InlineData("faire semblant", FrenchPerson.ThirdSingular, "fait semblant")]
        [InlineData("avoir besoin", FrenchPerson.SecondPlural, "avez besoin")]
        [InlineData("le frapper", FrenchPerson.ThirdSingular, "le frappe")]
        [InlineData("l’attaquer", FrenchPerson.ThirdSingular, "l\u2019attaque")]
        [InlineData("se tenir debout", FrenchPerson.ThirdSingular, "se tient debout")]
        [InlineData("ne plus jamais frapper", FrenchPerson.ThirdSingular, "ne frappe plus jamais")]
        [InlineData("n’avoir rien", FrenchPerson.ThirdSingular, "n\u2019a rien")]
        [InlineData("ne pas s’en aller", FrenchPerson.SecondPlural, "ne vous en allez pas")]
        [InlineData("se hâter", FrenchPerson.ThirdSingular, "se hâte")]
        [InlineData("se heurter", FrenchPerson.ThirdPlural, "se heurtent")]
        [InlineData("le hacher", FrenchPerson.ThirdPlural, "le hachent")]
        [InlineData("s’habiller", FrenchPerson.ThirdSingular, "s\u2019habille")]
        [InlineData("Se glisser", FrenchPerson.ThirdSingular, "Se glisse")]
        [InlineData("Glisser", FrenchPerson.ThirdSingular, "Glisse")]
        public void Verb_phrase(string phrase, FrenchPerson person, string expected)
        {
            Assert.Equal(expected, Phrase(phrase, person));
        }

        [Theory]
        [InlineData("avoir", "déjà", "a déjà")]
        [InlineData("ne plus frapper", "jamais", "ne frappe plus jamais")]
        [InlineData("cliquer", "simplement", "clique simplement")]
        [InlineData("faire semblant", "encore", "fait encore semblant")]
        public void The_adverb_follows_the_verb(string phrase, string adverb, string expected)
        {
            Assert.Equal(expected, Phrase(phrase, FrenchPerson.ThirdSingular, adverb));
        }

        [Fact]
        public void An_unknown_verb_in_a_phrase_is_left_as_written()
        {
            string result;
            Assert.False(FrenchVerbs.TryConjugatePhrase("se shloop", FrenchPerson.ThirdSingular, null, TestData.Lexicon, out result));
            Assert.Equal("se shloop", result);
        }

        [Fact]
        public void Every_english_verb_translates_into_a_phrase_that_conjugates()
        {
            List<string> failures = new List<string>();
            foreach (string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(TestData.Directory, FrenchLexicon.EnglishVerbsFile)))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                string english = line.Split('\t')[0];
                string french;
                Assert.True(TestData.Lexicon.TryGetEnglishVerb(english, out french));
                string result;
                foreach (FrenchPerson person in new[] { FrenchPerson.ThirdSingular, FrenchPerson.ThirdPlural, FrenchPerson.SecondPlural })
                {
                    if (!FrenchVerbs.TryConjugatePhrase(french, person, null, TestData.Lexicon, out result))
                        failures.Add(english + " -> " + french);
                }
            }
            Assert.Empty(failures);
        }
    }
}
