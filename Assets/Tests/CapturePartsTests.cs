using GateRush.Capture.Editor;
using GateRush.Runtime;
using GateRush.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.Tests
{
    /// <summary>
    /// Every field path Capture All Screens reads resolves on the real
    /// prefabs, so a renamed field fails here instead of in a run.
    /// </summary>
    public sealed class CapturePartsTests
    {
        private const string FrontEndPrefab = "Assets/Prefabs/UI/Front End.prefab";
        private const string LevelUiPrefab = "Assets/Prefabs/UI/Level UI.prefab";
        private const string LevelButtonPrefab = "Assets/Prefabs/UI/Level Button.prefab";
        private const string GoldPackCardPrefab = "Assets/Prefabs/UI/Gold Pack Card.prefab";

        [Test]
        public void FrontEndPaths_All_ResolveOnTheFrontEndPrefab()
        {
            var frontEnd = Load<FrontEnd>(FrontEndPrefab);

            foreach (var path in CaptureParts.FrontEndPaths.All())
            {
                var isFound = CaptureParts.TryWalk(frontEnd, path, out _, out var error);

                Assert.IsTrue(isFound, error);
            }
        }

        [Test]
        public void LevelUiPaths_All_ResolveOnTheLevelUiPrefab()
        {
            var levelUi = Load<LevelUi>(LevelUiPrefab);

            foreach (var path in CaptureParts.LevelUiPaths.All())
            {
                var isFound = CaptureParts.TryWalk(levelUi, path, out _, out var error);

                Assert.IsTrue(isFound, error);
            }
        }

        [Test]
        public void InstantiatedParts_Buttons_ResolveOnTheirPrefabs()
        {
            var levelButton = Load<LevelButton>(LevelButtonPrefab);
            var goldPackCard = Load<GoldPackCard>(GoldPackCardPrefab);

            var isLevelButtonFound = CaptureParts.TryWalk(levelButton, CaptureParts.LevelButtonButton, out _, out var levelError);
            var isPackButtonFound = CaptureParts.TryWalk(goldPackCard, CaptureParts.GoldPackBuyButton, out _, out var packError);

            Assert.IsTrue(isLevelButtonFound, levelError);
            Assert.IsTrue(isPackButtonFound, packError);
        }

        [Test]
        public void BootstrapFields_All_AreObjectFieldsOfLevelBootstrap()
        {
            var holder = new GameObject("CapturePartsTests");
            try
            {
                var bootstrap = holder.AddComponent<LevelBootstrap>();
                var serialized = new SerializedObject(bootstrap);

                foreach (var field in CaptureParts.BootstrapFields)
                {
                    var property = serialized.FindProperty(field);

                    Assert.IsNotNull(property, field);
                    Assert.AreEqual(SerializedPropertyType.ObjectReference, property.propertyType, field);
                }
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        [Test]
        public void TryWalk_UnknownField_FailsNamingIt()
        {
            var frontEnd = Load<FrontEnd>(FrontEndPrefab);

            var isFound = CaptureParts.TryWalk(frontEnd, "topBar/noSuchField", out var found, out var error);

            Assert.IsFalse(isFound);
            Assert.IsNull(found);
            StringAssert.Contains("noSuchField", error);
        }

        // The card's component sits on the level's canvas, beside the HUD:
        // a button of the HUD placed before the card, or the card's backdrop
        // before its Got it, must never be the one pressed to close a card.
        [Test]
        public void TryFindCardButton_CanvasWithOtherButtonsFirst_FindsTheCardsGotItButton()
        {
            var canvas = new GameObject("Canvas");
            try
            {
                var hud = new GameObject("HUD");
                hud.transform.SetParent(canvas.transform, false);
                hud.AddComponent<Button>();
                var cardRoot = new GameObject(IntroductionCard.RootName);
                cardRoot.transform.SetParent(canvas.transform, false);
                var backdrop = new GameObject("Backdrop");
                backdrop.transform.SetParent(cardRoot.transform, false);
                backdrop.AddComponent<Button>();
                var gotIt = new GameObject(IntroductionCard.ButtonName);
                gotIt.transform.SetParent(cardRoot.transform, false);
                var cardButton = gotIt.AddComponent<Button>();

                var isFound = CaptureParts.TryFindCardButton(canvas.transform, out var button, out var error);

                Assert.IsTrue(isFound, error);
                Assert.AreSame(cardButton, button);
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }

        [Test]
        public void TryFindCardButton_NoCardChild_FailsInsteadOfTakingAnotherButton()
        {
            var canvas = new GameObject("Canvas");
            try
            {
                var hud = new GameObject("HUD");
                hud.transform.SetParent(canvas.transform, false);
                hud.AddComponent<Button>();

                var isFound = CaptureParts.TryFindCardButton(canvas.transform, out var button, out var error);

                Assert.IsFalse(isFound);
                Assert.IsNull(button);
                StringAssert.Contains(IntroductionCard.RootName, error);
            }
            finally
            {
                Object.DestroyImmediate(canvas);
            }
        }

        private static T Load<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            var component = prefab.GetComponent<T>();
            Assert.IsNotNull(component, $"{path} has no {typeof(T).Name} on its root");
            return component;
        }
    }
}
