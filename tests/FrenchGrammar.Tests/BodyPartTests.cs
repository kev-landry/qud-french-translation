using System.Collections.Generic;
using Xunit;

namespace LanguagesOfQudFrench.Tests
{
    /// <summary>Names of body parts and equipment slots, with the mod's real data files.</summary>
    public class BodyPartTests
    {
        [Theory]
        // Nouns that only body-parts.tsv lists: the lexicon takes their gender from it.
        [InlineData("oreille gauche", FrenchGender.Feminine)]
        [InlineData("petite fissure", FrenchGender.Feminine)]
        [InlineData("mains", FrenchGender.Feminine)]
        [InlineData("visage", FrenchGender.Masculine)]
        public void The_lexicon_knows_the_gender_of_body_parts(string name, FrenchGender expected)
        {
            FrenchGender gender;
            Assert.True(TestData.Lexicon.TryGetGender(FrenchNames.HeadNoun(name, TestData.Lexicon), out gender));
            Assert.Equal(expected, gender);
        }

        private static readonly List<string> Errors = new List<string>();

        private static readonly FrenchBodyParts BodyParts = FrenchBodyParts.Load(TestData.Directory, TestData.Lexicon, Errors);

        [Fact]
        public void DataLoadsWithoutError()
        {
            Assert.Empty(Errors);
            Assert.True(BodyParts.PartCount > 150);
        }

        [Theory]
        // GetCardinalName: lower case, position among parts of the same name.
        [InlineData("head", "tête")]
        [InlineData("left hand", "main gauche")]
        [InlineData("left hand (2)", "main gauche (2)")]
        [InlineData("right missile weapon", "arme de tir droite")]
        [InlineData("floating nearby", "flottant à proximité")]
        // GetCardinalDescription: capitalised, in the colour of the category.
        [InlineData("Face", "Visage")]
        [InlineData("Right Arm", "Bras droit")]
        [InlineData("{{y|Left Hand}}", "{{y|Main gauche}}")]
        [InlineData("{{G|Left Missile Weapon (2)}}", "{{G|Arme de tir gauche (2)}}")]
        [InlineData("Thrown Weapon", "Arme de jet")]
        [InlineData("Root System", "Système racinaire")]
        // Several positions: the closest to the noun first.
        [InlineData("Upper Right Arm", "Bras droit supérieur")]
        [InlineData("Lower Left Tentacle", "Tentacule gauche inférieur")]
        [InlineData("upper left hand", "main gauche supérieure")]
        [InlineData("Right Hind Fungal Outcrop", "Excroissance fongique arrière droite")]
        [InlineData("Left Pincers", "Pinces gauches")]
        // "fore", "hind" and "mid" are joined to a one-word name.
        [InlineData("Forefeet", "Pieds avant")]
        [InlineData("Hindfeet", "Pieds arrière")]
        [InlineData("hindfoot", "pied arrière")]
        [InlineData("Right Forefoot", "Pied avant droit")]
        [InlineData("Mid-Hindfoot", "Pied postéro-médian")]
        [InlineData("Mid-Hindlegs", "Pattes postéro-médianes")]
        [InlineData("Mid-Forefeet", "Pieds antéro-médians")]
        [InlineData("Midleg", "Patte médiane")]
        // Slots.
        [InlineData("Worn on Hands", "Porté sur les mains")]
        [InlineData("Worn on Back", "Porté sur le dos")]
        [InlineData("Worn across Breadth", "Porté en travers de la largeur")]
        [InlineData("Worn about Chassis", "Porté autour du châssis")]
        [InlineData("Worn as Case", "Porté comme boîtier")]
        // GetOrdinalName and GetOrdinalDescription: the ordinal is already French.
        [InlineData("deuxième left hand", "deuxième main gauche")]
        [InlineData("premier left hand", "première main gauche")]
        [InlineData("{{y|Premier Right Arm}}", "{{y|Premier bras droit}}")]
        [InlineData("vingt et unième tentacle", "vingt et unième tentacule")]
        [InlineData("Deuxième Worn on Hands", "Porté sur les deuxièmes mains")]
        public void NameIsTranslated(string name, string expected)
        {
            string french;
            Assert.True(BodyParts.TryTranslate(name, out french));
            Assert.Equal(expected, french);
            Assert.Equal(expected, BodyParts.Translate(name));
        }

        [Theory]
        [InlineData("Left Wing")]
        [InlineData("Cinquième Left Wing")]
        [InlineData("Worn on Wings")]
        [InlineData("main gauche")]
        [InlineData("{{y|Left {{r|Hand}}}}")]
        [InlineData("")]
        public void UnknownNameIsLeftAlone(string name)
        {
            string french;
            Assert.False(BodyParts.TryTranslate(name, out french));
            Assert.Equal(name, french);
        }

        [Fact]
        public void NameThatIsTheSameInFrenchIsKnown()
        {
            string french;
            Assert.True(BodyParts.TryTranslate("armature", out french));
            Assert.Equal("armature", french);
        }
    }
}
