using GateRush.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="BackgroundView"/> since Module 50: the sky covers the
    /// view at its own aspect, whichever side is the tighter, and the view
    /// draws the theme's sky alone, with no vignette over it.
    /// </summary>
    public class BackgroundViewTests
    {
        private const float Tolerance = 1e-5f;

        private GameObject viewObject;
        private GameObject cameraObject;
        private Texture2D texture;
        private Sprite skySprite;
        private ThemeConfig themes;

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(viewObject);
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(skySprite);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(themes);
        }

        [Test]
        public void CoverScale_ViewWiderThanTheSprite_FitsTheWidthAndOverhangsTheHeight()
        {
            var sprite = new Vector2(1.6f, 1f);
            var view = new Vector2(3.2f, 1f);

            var scale = BackgroundView.CoverScale(sprite, view);

            Assert.AreEqual(2f, scale, Tolerance);
            Assert.GreaterOrEqual(sprite.y * scale, view.y, "the height overhangs");
        }

        [Test]
        public void CoverScale_ViewTallerThanTheSprite_FitsTheHeightAndOverhangsTheWidth()
        {
            var sprite = new Vector2(1.6f, 1f);
            var view = new Vector2(1080f / 1920f * 4f, 4f);

            var scale = BackgroundView.CoverScale(sprite, view);

            Assert.AreEqual(4f, scale, Tolerance);
            Assert.GreaterOrEqual(sprite.x * scale, view.x, "the width overhangs");
        }

        [Test]
        public void Fit_ThemesSky_DrawsTheSkyAloneCoveringTheViewAtItsOwnAspect()
        {
            var view = ShownView(out var camera);

            view.Fit(camera);

            Assert.AreEqual(1, view.transform.childCount, "the sky alone: no gradient, no vignette");
            var sky = view.transform.Find(BackgroundView.SkyName);
            Assert.IsNotNull(sky);
            var renderer = sky.GetComponent<SpriteRenderer>();
            Assert.AreSame(skySprite, renderer.sprite);
            Assert.AreEqual(sky.localScale.x, sky.localScale.y, Tolerance, "never stretched");
            var drawn = Vector2.Scale(skySprite.bounds.size, sky.localScale);
            var height = camera.orthographicSize * 2f;
            Assert.GreaterOrEqual(drawn.x + Tolerance, height * camera.aspect, "covers the width");
            Assert.GreaterOrEqual(drawn.y + Tolerance, height, "covers the height");
        }

        /// <summary>A view bound to the project's Runtime Config, showing a theme whose sky is a 1.6-wide test sprite, and a portrait camera.</summary>
        private BackgroundView ShownView(out Camera camera)
        {
            var guids = AssetDatabase.FindAssets($"t:{nameof(RuntimeConfig)}");
            Assert.AreEqual(1, guids.Length, "the project has one Runtime Config");
            var config = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));

            texture = new Texture2D(16, 10);
            skySprite = Sprite.Create(texture, new Rect(0f, 0f, 16f, 10f), new Vector2(0.5f, 0.5f), 10f);
            themes = TestThemes.CreateDefaults();
            using (var serialized = new SerializedObject(themes))
            {
                serialized.FindProperty("themes").GetArrayElementAtIndex(TestThemes.Day).FindPropertyRelative("sky").objectReferenceValue = skySprite;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            cameraObject = new GameObject("Camera under test");
            camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.aspect = 1080f / 1920f;

            viewObject = new GameObject("Background view under test");
            var view = viewObject.AddComponent<BackgroundView>();
            view.Initialize(config);
            view.Show(themes.Themes[TestThemes.Day]);
            return view;
        }
    }
}
