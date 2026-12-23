using System;
using System.Linq;
using GateRush.Capture.Editor;
using GateRush.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="CodeMadeClasses"/> (Module 53): every way code makes
    /// an engine class is found, with what the class requires, scripts are
    /// not taken for engine classes, and the game's own code can be read.
    /// </summary>
    public class CodeMadeClassesTests
    {
        // Never run, only read.
        private static class Makers
        {
            public static void Add(GameObject owner) => owner.AddComponent<SpriteMask>();

            public static Material Create(Shader shader) => new Material(shader);

            public static void AddByType(GameObject owner) => owner.AddComponent(typeof(AudioSource));

            public static void InALambda(GameObject owner)
            {
                Action add = () => owner.AddComponent<SortingGroup>();
                add();
            }

            public static int AfterASwitch(GameObject owner, int choice)
            {
                switch (choice)
                {
                    case 0: return 5;
                    case 1: return 7;
                    case 2: return 11;
                    case 3: return 13;
                }

                owner.AddComponent<BoxCollider2D>();
                return 0;
            }
        }

        private static class ScriptMaker
        {
            public static void Add(GameObject owner) => owner.AddComponent<NeedsACamera>();
        }

        private static class GenericMaker
        {
            public static T Add<T>(GameObject owner) where T : Component => owner.AddComponent<T>();
        }

        [RequireComponent(typeof(Camera))]
        private sealed class NeedsACamera : MonoBehaviour
        {
        }

        [TestCase(typeof(SpriteMask))]
        [TestCase(typeof(Material))]
        [TestCase(typeof(AudioSource))]
        [TestCase(typeof(BoxCollider2D))]
        public void OfTypes_EachWayToMakeAClass_IsFound(Type made)
        {
            var classes = CodeMadeClasses.OfTypes(new[] { typeof(Makers) });

            Assert.That(classes.Types, Has.Member(made));
        }

        [Test]
        public void OfTypes_AClassMadeInALambda_IsFoundInTheTypeTheCompilerMadeForIt()
        {
            var withNested = new[] { typeof(Makers) }.Concat(typeof(Makers).GetNestedTypes(System.Reflection.BindingFlags.NonPublic));

            Assert.That(CodeMadeClasses.OfTypes(withNested).Types, Has.Member(typeof(SortingGroup)));
        }

        [Test]
        public void OfTypes_AScript_CountsForWhatItRequiresNotForItself()
        {
            var classes = CodeMadeClasses.OfTypes(new[] { typeof(ScriptMaker) });

            Assert.That(classes.Types, Has.Member(typeof(Camera)));
            Assert.That(classes.Types, Has.No.Member(typeof(NeedsACamera)));
            StringAssert.Contains(nameof(NeedsACamera), classes.MakerOf(typeof(Camera)));
        }

        [Test]
        public void OfTypes_AMethodThatMakesWhatItsCallerChooses_IsNamedUnreadable()
        {
            var classes = CodeMadeClasses.OfTypes(new[] { typeof(GenericMaker) });

            Assert.That(classes.Unreadable, Has.Some.Contains(nameof(GenericMaker)));
        }

        [Test]
        public void OfTheGame_TheBoardsClasses_AreFoundWithTheirMaker()
        {
            var classes = CodeMadeClasses.OfTheGame();

            Assert.That(classes.Types, Has.Member(typeof(SpriteRenderer)));
            Assert.That(classes.Types, Has.Member(typeof(SortingGroup)));
            Assert.That(classes.Types, Has.Member(typeof(SpriteMask)));
            Assert.That(classes.Types, Has.Member(typeof(MeshFilter)), "TextMesh Pro's, for the numbers on the board");
            StringAssert.Contains(nameof(BoardView), classes.MakerOf(typeof(SpriteMask)));
        }

        [Test]
        public void Of_TheGamesOwnCode_LeavesNothingUnread()
        {
            var classes = CodeMadeClasses.Of(new[] { typeof(BoardView).Assembly, typeof(GateRush.UI.UiConfig).Assembly });

            Assert.IsEmpty(classes.Unreadable, "it makes a type its caller chooses, so the check on the web build would not see which");
        }

        [Test]
        public void ModuleOf_AnEngineClass_IsTheModuleItsAssemblyIsNamedFor()
        {
            Assert.AreEqual("SpriteMask", CodeMadeClasses.ModuleOf(typeof(SpriteMask)));
            Assert.Throws<ArgumentException>(() => CodeMadeClasses.ModuleOf(typeof(BoardView)));
        }
    }
}
