using System;
using System.Linq;
using GateRush.Meta;
using GateRush.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="IntroductionCard"/> in the popup's shape (Module 50),
    /// built from the project's Runtime Config: the light panel holds the
    /// gold tag, the picture box and the sentence's lines at the popup's
    /// insets, and the body is the band, the framed panel, Got it and the
    /// foot; every mechanic's drawing keeps its own size or touches the
    /// picture box on one axis; every title fits the band and every sentence
    /// three lines at the smallest size; the sparkles are the tag's gold and
    /// the dim is the theme's ink at the config's alpha; the glow behind
    /// the picture is the white round sprite in the theme's high; a joker's
    /// picture is 320 high; and no title ends in "!".
    /// </summary>
    /// <remarks>
    /// <para>These read the project's Runtime Config and the Theme Config it
    /// links, so they fail until the owner has run <i>Gate Rush → UI → Apply
    /// Theme Defaults</i> and <i>Build UI Art</i>.</para>
    /// <para>Opening and closing a card run on DOTween, which these Edit Mode
    /// tests do not start: that Got it and a tap on the backdrop each close
    /// a card and raise <see cref="IntroductionCard.ButtonPressed"/> once is
    /// checked by hand in Play Mode, and by the capture, which presses Got
    /// it on every card.</para>
    /// </remarks>
    public class IntroductionCardTests
    {
        private const string RuntimeConfigPath = "Assets/Config/RuntimeConfig.asset";

        // The Clock's seconds the specified sentence is written with: two
        // digits, as the shipped rules give.
        private const int ClockSeconds = 20;

        // Comparisons of laid-out sizes, in canvas units.
        private const float Tolerance = 0.01f;

        private const string PanelPath = "Safe/Fit/Card/Frame/Panel";

        // Module 50's last corrections (ice_card.png, rocket_card.png): a
        // joker's picture 320 high, the glow the joker bar's white round
        // sprite, and two or three sparkles more than the five before, larger
        // than the largest of them, 64.
        private const float NewJokerIconHeight = 320f;
        private const string GlowSpritePath = "Assets/Art/Generated/RoundGlow.png";
        private const int EarlierSparkleCount = 5;
        private const float EarlierLargestSparkle = 64f;

        private RuntimeConfig config;
        private GameObject canvas;
        private IntroductionCard card;
        private Transform root;

        [SetUp]
        public void SetUp()
        {
            config = AssetDatabase.LoadAssetAtPath<RuntimeConfig>(RuntimeConfigPath);
            Assert.IsNotNull(config, RuntimeConfigPath);
            Assert.IsNotNull(config.ThemeConfig, "Run Gate Rush → UI → Apply Theme Defaults");

            canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            card = canvas.AddComponent<IntroductionCard>();
            card.Initialize(config);
            root = canvas.transform.Find(IntroductionCard.RootName);
            root.gameObject.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(canvas);
        }

        [Test]
        public void Initialize_ProjectConfig_PanelIsItsTagItsPictureBoxAndItsSentenceAtTheInsets()
        {
            var panel = (RectTransform)root.Find(PanelPath);
            var tag = (RectTransform)panel.Find("Tag");
            var picture = (RectTransform)panel.Find("Picture");
            var text = (RectTransform)panel.Find("Text");

            var panelHeight = panel.rect.height;

            Assert.AreEqual(IntroductionCard.PanelHeight(config, config.IntroFont), panelHeight, Tolerance);
            Assert.AreEqual(PopupArt.PanelInset, TopOf(tag), Tolerance, "the tag at the panel's inset");
            Assert.AreEqual(config.IntroTagSizeUnits, tag.rect.size);
            Assert.AreEqual(BottomOf(tag) + PopupArt.RowSpacing, TopOf(picture), Tolerance, "the picture box under the tag");
            Assert.AreEqual(config.IntroPictureSizeUnits, picture.rect.size);
            Assert.AreEqual(BottomOf(picture) + PopupArt.RowSpacing, TopOf(text), Tolerance, "the sentence under the picture box");
            Assert.AreEqual(IntroductionCard.SentenceHeight(config, config.IntroFont), text.rect.height, Tolerance);
            Assert.AreEqual(panelHeight - PopupArt.PanelInset, BottomOf(text), Tolerance, "the panel's inset under the sentence");
        }

        [Test]
        public void SentenceHeight_ProjectConfig_HoldsItsLinesAtTheLargestSize()
        {
            var face = config.IntroFont.faceInfo;
            var line = face.lineHeight * face.scale / face.pointSize * config.IntroSentenceFontSize;

            var height = IntroductionCard.SentenceHeight(config, config.IntroFont);

            Assert.AreEqual(config.IntroSentenceLines * line, height, Tolerance);
        }

        [Test]
        public void Initialize_ProjectConfig_BodyIsTheBandTheFramedPanelGotItAndTheFoot()
        {
            var body = (RectTransform)root.Find("Safe/Fit/Card");
            var frame = (RectTransform)body.Find("Frame");
            var panel = (RectTransform)frame.Find("Panel");
            var button = (RectTransform)body.Find(IntroductionCard.ButtonName);

            var height = body.rect.height;

            Assert.AreEqual(PopupArt.Width, body.rect.width, Tolerance);
            Assert.AreEqual(PopupArt.BandHeight, TopOf(frame), Tolerance, "the deep line under the band");
            Assert.AreEqual(panel.rect.size + 2f * PopupArt.DeepLine * Vector2.one, frame.rect.size, "the deep line round the panel");
            Assert.AreEqual(PopupArt.PanelWidth(PopupArt.Width), panel.rect.width, Tolerance);
            Assert.AreEqual(BottomOf(frame) + PopupArt.ButtonsGap, TopOf(button), Tolerance, "Got it under the panel");
            Assert.AreEqual(panel.rect.width, button.rect.width, Tolerance, "Got it as wide as the panel");
            Assert.AreEqual(PopupArt.ButtonHeight, button.rect.height, Tolerance);
            Assert.AreEqual(height - PopupArt.FootHeight, BottomOf(button), Tolerance, "the foot under Got it");
        }

        [Test]
        public void Initialize_ProjectConfig_GotItIsAButtonLabelledFromTheConfig()
        {
            var button = root.Find("Safe/Fit/Card/" + IntroductionCard.ButtonName);

            var label = button.GetComponentInChildren<TMP_Text>();

            Assert.IsNotNull(button.GetComponent<Button>());
            Assert.AreEqual(config.IntroButtonLabel, label.text);
        }

        [Test]
        public void Initialize_ProjectConfig_SparklesAreTheTagsGoldAndTheDimIsTheThemesInk()
        {
            var themes = config.ThemeConfig;
            var picture = root.Find(PanelPath + "/Picture");
            var dim = root.Find("Backdrop").GetComponent<Image>();
            var expectedDim = themes.Themes[0].Ink;
            expectedDim.a = config.IntroScrimAlpha;

            var sparkles = picture.GetComponentsInChildren<Image>().Where(image => image.name != IntroductionCard.GlowName).ToList();

            Assert.That(sparkles.Count, Is.EqualTo(config.IntroSparkles.Count));
            foreach (var sparkle in sparkles)
            {
                Assert.AreEqual(themes.GoldTop, sparkle.color, sparkle.name);
            }

            Assert.AreEqual(expectedDim, dim.color);
        }

        [Test]
        public void Initialize_ProjectConfig_GlowIsTheWhiteRoundSpriteTintedTheThemesHighBehindEverything()
        {
            var picture = root.Find(PanelPath + "/Picture");
            var expected = config.ThemeConfig.Themes[0].High;
            expected.a = config.IntroGlowAlpha;

            var glow = picture.Find(IntroductionCard.GlowName).GetComponent<Image>();

            Assert.AreEqual(GlowSpritePath, AssetDatabase.GetAssetPath(glow.sprite), "the small white radial sprite the joker bar's glow uses");
            Assert.AreEqual(expected, glow.color, "the theme's high colour at the config's alpha");
            Assert.AreEqual(0, glow.transform.GetSiblingIndex(), "under the picture and the sparkles");
            Assert.AreEqual(config.IntroGlowSizeUnits, ((RectTransform)glow.transform).rect.size);
            Assert.AreEqual(Vector2.zero, ((RectTransform)glow.transform).anchoredPosition, "in the picture's middle");
            Assert.AreSame(glow.defaultMaterial, glow.material, "no new material: the glow draws with uGUI's default");
        }

        [Test]
        public void Defaults_ProjectConfig_JokerPictureIs320HighAndTheSparklesAreMoreAndLarger()
        {
            var sizes = config.IntroSparkles.Select(sparkle => sparkle.SizeUnits).ToList();

            Assert.AreEqual(NewJokerIconHeight, config.NewJokerIconUnits, Tolerance, "a joker's picture 320 high");
            Assert.That(sizes.Count, Is.InRange(EarlierSparkleCount + 2, EarlierSparkleCount + 3), "two or three more sparkles");
            Assert.That(sizes.Max(), Is.GreaterThan(EarlierLargestSparkle), "larger sparkles");
        }

        [Test]
        public void Defaults_EveryTitle_HasNoExclamationMark()
        {
            var titles = LevelMechanics.All.Select(config.IntroductionTitle)
                .Concat(Enum.GetValues(typeof(JokerKind)).Cast<JokerKind>().Select(config.NewJokerTitle))
                .ToList();

            foreach (var title in titles)
            {
                Assert.That(title, Does.Not.Contain("!"), title);
            }
        }

        [Test]
        public void Build_EveryMechanic_DrawsAtItsOwnSizeOrTouchesThePictureBoxOnOneAxis()
        {
            var illustrator = new MechanicIllustration(config, canvas.GetComponent<Canvas>().referencePixelsPerUnit);
            var box = config.IntroPictureSizeUnits;
            var area = (RectTransform)root.Find(PanelPath + "/Picture");

            foreach (var mechanic in LevelMechanics.All)
            {
                var art = illustrator.Build(area, mechanic, Color.black);
                var own = art.sizeDelta;
                var scale = art.localScale.x;
                var drawn = own * scale;

                Assert.That(drawn.x, Is.LessThanOrEqualTo(box.x + Tolerance), $"{mechanic}: inside the box's width");
                Assert.That(drawn.y, Is.LessThanOrEqualTo(box.y + Tolerance), $"{mechanic}: inside the box's height");
                if (own.x <= box.x && own.y <= box.y)
                {
                    Assert.AreEqual(1f, scale, $"{mechanic}: it fits, so it keeps its own size");
                }
                else
                {
                    var touches = Math.Max(drawn.x / box.x, drawn.y / box.y);
                    Assert.AreEqual(1f, touches, Tolerance, $"{mechanic}: shrunk until it touches the box on one axis");
                }

                Object.DestroyImmediate(art.gameObject);
            }
        }

        [Test]
        public void Title_EveryCardsTitle_FitsTheBandOnOneLineAtTheSmallestSize()
        {
            var title = root.Find("Safe/Fit/Card/Title").GetComponent<TMP_Text>();
            var width = title.rectTransform.rect.width;

            foreach (var mechanic in LevelMechanics.All)
            {
                AssertFitsOneLine(title, config.IntroductionTitle(mechanic), width);
            }

            foreach (JokerKind joker in Enum.GetValues(typeof(JokerKind)))
            {
                AssertFitsOneLine(title, config.NewJokerTitle(joker), width);
            }
        }

        [Test]
        public void Sentence_EveryCardsSentence_TakesAtMostItsLinesAtTheSmallestSizeOrMore()
        {
            var text = root.Find(PanelPath + "/Text").GetComponent<TMP_Text>();

            foreach (var mechanic in LevelMechanics.All)
            {
                AssertFitsItsLines(text, config.IntroductionText(mechanic));
            }

            foreach (JokerKind joker in Enum.GetValues(typeof(JokerKind)))
            {
                AssertFitsItsLines(text, config.NewJokerText(joker, ClockSeconds));
            }
        }

        private static void AssertFitsOneLine(TMP_Text title, string text, float width)
        {
            var size = title.fontSize;
            title.enableAutoSizing = false;
            title.fontSize = PopupArt.TitleMinFontSize;

            var needed = title.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity).x;

            title.fontSize = size;
            title.enableAutoSizing = true;
            Assert.That(needed, Is.LessThanOrEqualTo(width), $"'{text}' on one line at {PopupArt.TitleMinFontSize}");
        }

        // The card's own label, as it shrinks: the size it settles at is the
        // smallest allowed or more, and its lines are at most the config's.
        private void AssertFitsItsLines(TMP_Text label, string text)
        {
            label.text = text;
            label.ForceMeshUpdate(true, true);

            var size = label.fontSize;
            var lines = label.textInfo.lineCount;

            Assert.That(size, Is.GreaterThanOrEqualTo(config.IntroSentenceMinFontSize), $"'{text}' at {size}");
            Assert.That(lines, Is.InRange(1, config.IntroSentenceLines), $"'{text}' at {size}");
            Assert.IsFalse(label.isTextOverflowing, $"'{text}' inside its box");
        }

        // A child's top and bottom edges, measured down from its parent's top:
        // the card places every row by its top-middle.
        private static float TopOf(RectTransform rect) => -rect.anchoredPosition.y;

        private static float BottomOf(RectTransform rect) => TopOf(rect) + rect.rect.height;
    }
}
