using System;
using System.Collections.Generic;
using DG.Tweening;
using GateRush.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.Runtime
{
    /// <summary>
    /// The card that introduces a mechanic the first time the player meets it
    /// (Module 19), in the popup's shape (Module 50): a dim over the board in
    /// the level theme's ink; the body, the theme's tray, with the mechanic's
    /// name in white in its band; the light panel inside a deep line,
    /// holding the gold tag, the mechanic drawn in the game's own art over a
    /// soft glow in the theme's high colour and among twinkling sparkles,
    /// and one sentence in ink; and under the panel the
    /// green Got it button. Several mechanics show one card after another,
    /// and after them a New Joker card for each joker the level unlocks
    /// (Module 43): the joker's name, its tag, its icon among the sparkles in
    /// place of a drawing, and one sentence. Builds its hierarchy from code
    /// and holds no rules — the bootstrap decides which mechanics and jokers
    /// to show and what follows the last card.
    /// </summary>
    /// <remarks>
    /// <para>Put this component on the screen-space canvas, which stays
    /// active; it builds one <c>Introduction</c> child under its own transform
    /// and shows and hides that child. <see cref="Initialize"/> puts the child
    /// last among the canvas's children, after the level's interface, so the
    /// card draws over the HUD, the joker bar and the level's panels — which
    /// are never open together with it.</para>
    /// <para><b>The look.</b> It stays in <c>Runtime</c> because its
    /// drawings are the game's own art (D46). Its measures are the popups'
    /// (<see cref="PopupArt"/>), its shapes the Theme Config's, and the
    /// theme's tray, deep and ink are the level's, given to
    /// <see cref="Show"/>; nothing of them is drawn by hand.</para>
    /// <para><b>Sizes.</b> The panel holds the tag, the picture box and
    /// <see cref="RuntimeConfig.IntroSentenceLines"/> lines of the sentence,
    /// with the popup's insets and row spacing, so the card's height follows
    /// the config. A drawing larger than the picture box is shrunk to fit;
    /// one that fits keeps its size. A long sentence shrinks down to
    /// <see cref="RuntimeConfig.IntroSentenceMinFontSize"/>.</para>
    /// <para><b>Closing.</b> The backdrop covers the whole screen, swallows
    /// every press, and is itself a button, and nothing else on the card but
    /// Got it takes a press: a tap anywhere closes the card.
    /// <see cref="IsOpen"/> holds from <see cref="Show"/> until the last
    /// card's fade has finished.</para>
    /// <para><b>Tweens.</b> The pop, the fade and the twinkle run on unscaled
    /// time, carry this component as their id, and are killed by
    /// <see cref="Hide"/>, by the next card, and when this component is
    /// disabled or destroyed. A card left open through a disable is snapped to
    /// its resting look, a close in progress included: the queue never
    /// advances, and the callback never runs, while disabled.</para>
    /// </remarks>
    public sealed class IntroductionCard : MonoBehaviour
    {
        /// <summary>
        /// The name of the child <see cref="Initialize"/> builds under this
        /// component's transform: the card's backdrop, body and button all
        /// sit under it, and nothing else of the canvas does.
        /// </summary>
        public const string RootName = "Introduction";

        /// <summary>The name of the card's main button, which closes it: tools find it by this name.</summary>
        public const string ButtonName = "Got it";

        /// <summary>The name of the soft glow behind the picture: tests find it by this name.</summary>
        public const string GlowName = "Glow";

        private static readonly Vector2 TopMiddle = new Vector2(0.5f, 1f);
        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        // The shapes are drawn in their own colours, as the popups' prefabs
        // draw them: not a tunable.
        private static readonly Color Untinted = Color.white;

        private readonly List<LevelMechanic> queue = new List<LevelMechanic>();

        // The jokers' cards, shown after every mechanic's in queue.
        private readonly List<JokerKind> jokerQueue = new List<JokerKind>();
        private readonly List<RectTransform> sparkles = new List<RectTransform>();
        private readonly List<Image> sparkleImages = new List<Image>();

        // Each built sparkle's phase, kept as built: the config's list may be
        // edited in the Inspector while a card is open.
        private readonly List<float> sparklePhases = new List<float>();

        private RuntimeConfig config;
        private ThemeConfig themes;
        private MechanicIllustration illustrator;
        private float referencePixelsPerUnit;
        private RectTransform root;
        private CanvasGroup group;
        private RectTransform safe;
        private RectTransform fit;
        private RectTransform card;
        private Vector2 cardSize;
        private Vector2 fittedSafeSize;
        private Image dim;
        private Image tray;
        private Image deepLine;
        private TMP_Text title;
        private TMP_Text tagLabel;
        private TMP_Text text;
        private RectTransform picture;
        private Image glow;
        private RectTransform art;
        private Button backdropButton;
        private Button gotItButton;
        private bool isSubscribed;

        private Theme theme;
        private int shownIndex;
        private int clockBonusSeconds;
        private Action onAllClosed;
        private bool isClosing;

        /// <summary>
        /// True from <see cref="Show"/> with at least one card until the
        /// last card has closed and faded, or <see cref="Hide"/>. While it
        /// holds, the level's countdown and input wait.
        /// </summary>
        public bool IsOpen { get; private set; }

        /// <summary>
        /// True from a press that closes a card until its fade has ended and
        /// the next card has opened or the last has closed. Read-only, for
        /// tools that press the card and must know it moved on.
        /// </summary>
        public bool IsClosing => isClosing;

        /// <summary>
        /// Raised when a press closes a card — on Got it or anywhere on the
        /// backdrop — as its fade starts (Module 25). A press while a card is
        /// already fading closes nothing and raises nothing.
        /// </summary>
        public event Action ButtonPressed;

        /// <summary>
        /// The height of the sentence's box: <see cref="RuntimeConfig.IntroSentenceLines"/>
        /// lines of <paramref name="font"/> at <see cref="RuntimeConfig.IntroSentenceFontSize"/>,
        /// by the font's own line height at its face's scale, as TextMeshPro
        /// advances its lines.
        /// </summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static float SentenceHeight(RuntimeConfig config, TMP_FontAsset font)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            var face = font.faceInfo;
            return config.IntroSentenceLines * face.lineHeight * face.scale / face.pointSize * config.IntroSentenceFontSize;
        }

        /// <summary>
        /// The light panel's height: its insets, the tag, the picture box and
        /// the sentence's box (<see cref="SentenceHeight"/>), with the
        /// popup's spacing between them.
        /// </summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static float PanelHeight(RuntimeConfig config, TMP_FontAsset font) =>
            SentenceHeight(config, font) + config.IntroTagSizeUnits.y + config.IntroPictureSizeUnits.y
            + 2f * PopupArt.PanelInset + 2f * PopupArt.RowSpacing;

        /// <summary>
        /// A message saying this card is not on or under a canvas; empty when
        /// it is.
        /// </summary>
        public string MissingCanvas() =>
            GetComponentInParent<Canvas>() != null
                ? string.Empty
                : $"{name}: IntroductionCard must sit on a Canvas or under one.";

        /// <summary>
        /// Builds the card from <paramref name="config"/> and its Theme
        /// Config, hidden, replacing any card built before, and puts it last
        /// among its siblings. The first theme dresses it until
        /// <see cref="Show"/> gives the level's.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="config"/> has no Theme Config or no Intro Font.</exception>
        public void Initialize(RuntimeConfig config)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            themes = config.ThemeConfig;
            if (themes == null || themes.Themes.Count == 0)
            {
                throw new ArgumentException($"{config.name} has no Theme Config with a theme; run Gate Rush → UI → Apply Theme Defaults.", nameof(config));
            }

            if (config.IntroFont == null)
            {
                throw new ArgumentException($"{config.name} has no Intro Font.", nameof(config));
            }

            DOTween.Kill(this);
            Unsubscribe();
            Forget();
            if (root != null)
            {
                Destroy(root.gameObject);
            }

            sparkles.Clear();
            sparkleImages.Clear();
            sparklePhases.Clear();
            art = null;
            theme = themes.Themes[0];

            referencePixelsPerUnit = GetComponentInParent<Canvas>().referencePixelsPerUnit;
            illustrator = new MechanicIllustration(config, referencePixelsPerUnit);

            root = UiBuilder.CreateRect(RootName, transform);
            UiBuilder.Stretch(root);
            root.SetAsLastSibling();
            group = root.gameObject.AddComponent<CanvasGroup>();

            var backdrop = UiBuilder.CreateRect("Backdrop", root);
            UiBuilder.Stretch(backdrop);
            dim = backdrop.gameObject.AddComponent<Image>();
            backdropButton = UiBuilder.AddButton(backdrop, dim);

            // The dim must not flash as it is pressed.
            backdropButton.transition = Selectable.Transition.None;

            safe = UiBuilder.CreateRect("Safe", root);
            UiBuilder.Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();

            // The body's height, from its top: the band, the deep line round
            // the panel, the gap, the button and the foot.
            var panelSize = new Vector2(PopupArt.PanelWidth(PopupArt.Width), PanelHeight(config, config.IntroFont));
            var frameSize = panelSize + 2f * PopupArt.DeepLine * Vector2.one;
            cardSize = new Vector2(
                PopupArt.Width,
                PopupArt.BandHeight + frameSize.y + PopupArt.ButtonsGap + PopupArt.ButtonHeight + PopupArt.FootHeight);

            // Fit scales the card down to the safe area; the pop scales Card.
            fit = UiBuilder.CreateRect("Fit", safe);
            card = UiBuilder.CreateRect("Card", fit);
            UiBuilder.PlaceCentered(fit, cardSize);
            UiBuilder.PlaceCentered(card, cardSize);

            BuildTray();
            BuildTitle();
            var panel = BuildPanel(frameSize, panelSize);
            BuildTag(panel);
            BuildPicture(panel);
            BuildSentence(panel, panelSize.x);
            BuildButton(PopupArt.BandHeight + frameSize.y + PopupArt.ButtonsGap);

            ApplyTheme();
            fittedSafeSize = Vector2.negativeInfinity;
            root.gameObject.SetActive(false);

            if (isActiveAndEnabled)
            {
                Subscribe();
            }
        }

        /// <summary>
        /// Shows one card per mechanic of <paramref name="mechanics"/>, in
        /// order, then one New Joker card per joker of
        /// <paramref name="jokers"/>, in order, its sentence formatted with
        /// <paramref name="clockBonusSeconds"/>, all in
        /// <paramref name="theme"/>, the level's; each opens when the one
        /// before it has closed, and <paramref name="onAllClosed"/> is called
        /// once the last has closed and faded. Cards still showing from an
        /// earlier call are dropped without their callback. With no card,
        /// nothing shows and <paramref name="onAllClosed"/> is called at once.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="theme"/>, <paramref name="mechanics"/> or <paramref name="jokers"/> is null.</exception>
        /// <exception cref="InvalidOperationException"><see cref="Initialize"/> has not been called.</exception>
        public void Show(
            Theme theme, IReadOnlyList<LevelMechanic> mechanics, IReadOnlyList<JokerKind> jokers, int clockBonusSeconds,
            Action onAllClosed)
        {
            if (theme == null)
            {
                throw new ArgumentNullException(nameof(theme));
            }

            if (mechanics == null)
            {
                throw new ArgumentNullException(nameof(mechanics));
            }

            if (jokers == null)
            {
                throw new ArgumentNullException(nameof(jokers));
            }

            if (root == null)
            {
                throw new InvalidOperationException($"{name}: IntroductionCard.Show was called before Initialize.");
            }

            Hide();
            if (mechanics.Count == 0 && jokers.Count == 0)
            {
                onAllClosed?.Invoke();
                return;
            }

            this.theme = theme;
            ApplyTheme();
            queue.AddRange(mechanics);
            jokerQueue.AddRange(jokers);
            this.clockBonusSeconds = clockBonusSeconds;
            shownIndex = 0;
            this.onAllClosed = onAllClosed;
            IsOpen = true;
            root.gameObject.SetActive(true);
            ShowCurrent();
        }

        /// <summary>
        /// Hides the card and drops every card still to come, without calling
        /// the callback <see cref="Show"/> was given. Does nothing before
        /// <see cref="Initialize"/>.
        /// </summary>
        public void Hide()
        {
            if (root == null)
            {
                return;
            }

            DOTween.Kill(this);
            Forget();
            ShowAtRest();
            root.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            Subscribe();

            // Disabling killed the twinkle of a card left open.
            if (IsOpen)
            {
                PlayTwinkle();
            }
        }

        private void OnDisable()
        {
            DOTween.Kill(this);
            if (root != null)
            {
                // A close that was fading is undone: the card is open again,
                // whole, and the player closes it once more.
                isClosing = false;
                ShowAtRest();
            }

            Unsubscribe();
        }

        private void OnDestroy()
        {
            DOTween.Kill(this);
        }

        /// <summary>
        /// Scales the card down to the safe area when the safe area's size has
        /// changed. Its size in canvas units follows the canvas scaler as well
        /// as the screen, so it is compared on its own.
        /// </summary>
        private void LateUpdate()
        {
            if (!IsOpen)
            {
                return;
            }

            var safeSize = safe.rect.size;
            if (safeSize == fittedSafeSize)
            {
                return;
            }

            fittedSafeSize = safeSize;
            var scale = ScreenBands.ContentScale(safeSize, cardSize);
            fit.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>
        /// Dresses the card in <see cref="theme"/>: the dim in its ink, the
        /// body in its tray, the line round the panel in its deep, the
        /// sentence in its ink, and the glow in its high colour at the
        /// config's alpha.
        /// </summary>
        private void ApplyTheme()
        {
            var scrim = theme.Ink;
            scrim.a = config.IntroScrimAlpha;
            dim.color = scrim;
            tray.sprite = theme.Tray;
            tray.type = SlicedOrSimple(tray.sprite);
            deepLine.color = theme.Deep;
            text.color = theme.Ink;
            var glowTint = theme.High;
            glowTint.a = config.IntroGlowAlpha;
            glow.color = glowTint;
        }

        /// <summary>
        /// Fills the card at <see cref="shownIndex"/> — a mechanic's while the
        /// index is within <see cref="queue"/>, a joker's after — and opens it
        /// with the pop.
        /// </summary>
        private void ShowCurrent()
        {
            if (art != null)
            {
                Destroy(art.gameObject);
            }

            if (shownIndex < queue.Count)
            {
                var mechanic = queue[shownIndex];
                title.text = config.IntroductionTitle(mechanic);
                tagLabel.text = config.IntroductionSubtitle(mechanic);
                text.text = config.IntroductionText(mechanic);
                art = illustrator.Build(picture, mechanic, theme.Ink);
            }
            else
            {
                var joker = jokerQueue[shownIndex - queue.Count];
                title.text = config.NewJokerTitle(joker);
                tagLabel.text = config.NewJokerSubtitle;
                text.text = config.NewJokerText(joker, clockBonusSeconds);
                art = BuildJokerArt(joker);
            }

            // The picture draws over the glow, and the sparkles over the picture.
            art.SetSiblingIndex(glow.transform.GetSiblingIndex() + 1);

            PlayPop();
            PlayTwinkle();
        }

        /// <summary>The opening pop: the whole card fades in while it grows to its size.</summary>
        private void PlayPop()
        {
            DOTween.Kill(this);
            group.alpha = 0f;
            card.localScale = Vector3.one * config.IntroPopStartScale;

            DOTween.To(() => group.alpha, alpha => group.alpha = alpha, 1f, config.IntroPopSeconds)
                .SetEase(config.IntroPopEase)
                .SetUpdate(true)
                .SetId(this);
            card.DOScale(1f, config.IntroPopSeconds)
                .SetEase(config.IntroPopEase)
                .SetUpdate(true)
                .SetId(this);
        }

        /// <summary>
        /// Every sparkle pulses between its faint and its full look along one
        /// cosine, each from its own phase. One looping tween drives them all.
        /// </summary>
        private void PlayTwinkle()
        {
            DOVirtual.Float(0f, 1f, config.SparkleTwinkleSeconds, ApplyTwinkle)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Restart)
                .SetUpdate(true)
                .SetId(this);
        }

        private void ApplyTwinkle(float time)
        {
            var color = themes.GoldTop;
            for (var i = 0; i < sparkles.Count; i++)
            {
                var strength = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (time + sparklePhases[i]));
                var scale = Mathf.Lerp(config.SparkleMinScale, 1f, strength);
                sparkles[i].localScale = new Vector3(scale, scale, 1f);

                var tint = color;
                tint.a *= Mathf.Lerp(config.SparkleMinAlpha, 1f, strength);
                sparkleImages[i].color = tint;
            }
        }

        /// <summary>
        /// A press on the backdrop or Got it: the card fades out while it
        /// shrinks a little to <see cref="RuntimeConfig.IntroCloseScale"/>,
        /// as every overlay's close does (Module 47), then the next one opens
        /// or the callback runs. A press while a card is already fading does
        /// nothing.
        /// </summary>
        private void OnCloseClicked()
        {
            if (!IsOpen || isClosing)
            {
                return;
            }

            isClosing = true;
            DOTween.Kill(this);
            card.localScale = Vector3.one;

            DOTween.To(() => group.alpha, alpha => group.alpha = alpha, 0f, config.IntroCloseSeconds)
                .SetEase(config.IntroCloseEase)
                .SetUpdate(true)
                .SetId(this)
                .OnComplete(OnClosed);
            card.DOScale(config.IntroCloseScale, config.IntroCloseSeconds)
                .SetEase(config.IntroCloseEase)
                .SetUpdate(true)
                .SetId(this);

            ButtonPressed?.Invoke();
        }

        private void OnClosed()
        {
            isClosing = false;
            shownIndex++;
            if (shownIndex < queue.Count + jokerQueue.Count)
            {
                ShowCurrent();
                return;
            }

            // Forgotten before the callback runs, so a callback that shows
            // cards again starts from a closed card.
            var done = onAllClosed;
            Forget();
            ShowAtRest();
            root.gameObject.SetActive(false);
            done?.Invoke();
        }

        /// <summary>Drops the queue and the callback: the card is no longer open.</summary>
        private void Forget()
        {
            queue.Clear();
            jokerQueue.Clear();
            shownIndex = 0;
            onAllClosed = null;
            isClosing = false;
            IsOpen = false;
        }

        /// <summary>The card's look once its pop has finished, with every sparkle at its full look.</summary>
        private void ShowAtRest()
        {
            group.alpha = 1f;
            card.localScale = Vector3.one;
            for (var i = 0; i < sparkles.Count; i++)
            {
                sparkles[i].localScale = Vector3.one;
                sparkleImages[i].color = themes.GoldTop;
            }
        }

        /// <summary>
        /// The body: the theme's tray, its shadow margin outside the card. It
        /// takes no press, so a tap on the body closes the card too.
        /// </summary>
        private void BuildTray()
        {
            var rect = UiBuilder.CreateRect("Tray", card);
            UiBuilder.Stretch(rect);
            rect.offsetMin = -TrayArt.ShadowPadPixels * Vector2.one;
            rect.offsetMax = TrayArt.ShadowPadPixels * Vector2.one;
            tray = rect.gameObject.AddComponent<Image>();
            tray.color = Untinted;
            tray.raycastTarget = false;
            tray.pixelsPerUnitMultiplier = OwnScale(theme.Tray);
        }

        /// <summary>The title in the band: one line, centred, shrinking to fit the band's width.</summary>
        private void BuildTitle()
        {
            var rect = UiBuilder.CreateRect("Title", card);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = TopMiddle;
            rect.offsetMin = new Vector2(PopupArt.TitleInset, -PopupArt.TitleTop - PopupArt.TitleHeight);
            rect.offsetMax = new Vector2(-PopupArt.TitleInset, -PopupArt.TitleTop);
            title = UiBuilder.AddLabel(rect, config.IntroFont, PopupArt.TitleFontSize, config.IntroTitleColor, false);
            title.enableAutoSizing = true;
            title.fontSizeMin = PopupArt.TitleMinFontSize;
            title.fontSizeMax = PopupArt.TitleFontSize;
        }

        /// <summary>
        /// The deep line under the band — the white rounded shape, its corner
        /// the panel's and the line's together — and the light panel inside
        /// it. Returns the panel. Neither takes a press.
        /// </summary>
        private RectTransform BuildPanel(Vector2 frameSize, Vector2 panelSize)
        {
            var frame = UiBuilder.CreateRect("Frame", card);
            UiBuilder.Place(frame, TopMiddle, new Vector2(0f, -PopupArt.BandHeight), frameSize);
            deepLine = frame.gameObject.AddComponent<Image>();
            deepLine.sprite = themes.RoundedShape;
            deepLine.type = Image.Type.Sliced;
            deepLine.raycastTarget = false;
            deepLine.pixelsPerUnitMultiplier = UiBuilder.SlicedPixelsPerUnitMultiplier(
                themes.RoundedShape.border.x, themes.RoundedShape.pixelsPerUnit, referencePixelsPerUnit,
                PopupArt.LightPanelCornerPixels + PopupArt.DeepLine, frameSize);

            var panel = UiBuilder.CreateRect("Panel", frame);
            UiBuilder.PlaceCentered(panel, panelSize);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = themes.LightPanel;
            panelImage.type = SlicedOrSimple(themes.LightPanel);
            panelImage.color = Untinted;
            panelImage.raycastTarget = false;
            panelImage.pixelsPerUnitMultiplier = OwnScale(themes.LightPanel);
            return panel;
        }

        /// <summary>The gold tag at the top of the panel, its text on the face above the lip.</summary>
        private void BuildTag(RectTransform panel)
        {
            var rect = UiBuilder.CreateRect("Tag", panel);
            UiBuilder.Place(rect, TopMiddle, new Vector2(0f, -PopupArt.PanelInset), config.IntroTagSizeUnits);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = themes.GoldTag;
            image.type = SlicedOrSimple(themes.GoldTag);
            image.color = Untinted;
            image.raycastTarget = false;
            image.pixelsPerUnitMultiplier = OwnScale(themes.GoldTag);

            var label = UiBuilder.CreateRect("Label", rect);
            UiBuilder.Stretch(label);
            label.offsetMin = new Vector2(0f, PopupArt.TagLipPixels);
            tagLabel = UiBuilder.AddLabel(label, config.IntroFont, config.IntroTagFontSize, themes.TagText, false);
        }

        /// <summary>
        /// The picture box under the tag: the soft glow in its middle, under
        /// everything, and the sparkles round it. The glow is the config's
        /// white round sprite, tinted by <see cref="ApplyTheme"/>.
        /// </summary>
        private void BuildPicture(RectTransform panel)
        {
            var top = PopupArt.PanelInset + config.IntroTagSizeUnits.y + PopupArt.RowSpacing;
            picture = UiBuilder.CreateRect("Picture", panel);
            UiBuilder.Place(picture, TopMiddle, new Vector2(0f, -top), config.IntroPictureSizeUnits);

            var rect = UiBuilder.CreateRect(GlowName, picture);
            UiBuilder.PlaceCentered(rect, config.IntroGlowSizeUnits);
            glow = UiBuilder.AddIcon(rect, config.IntroGlowSprite, Untinted);
            glow.preserveAspect = false;
            BuildSparkles();
        }

        /// <summary>
        /// The sentence under the picture, in the theme's ink, as wide as the
        /// picture box and <see cref="SentenceHeight"/> high, shrinking to
        /// <see cref="RuntimeConfig.IntroSentenceMinFontSize"/> when it is long.
        /// </summary>
        private void BuildSentence(RectTransform panel, float panelWidth)
        {
            var top = PopupArt.PanelInset + config.IntroTagSizeUnits.y + config.IntroPictureSizeUnits.y + 2f * PopupArt.RowSpacing;
            var size = new Vector2(Mathf.Min(config.IntroPictureSizeUnits.x, panelWidth), SentenceHeight(config, config.IntroFont));
            var rect = UiBuilder.CreateRect("Text", panel);
            UiBuilder.Place(rect, TopMiddle, new Vector2(0f, -top), size);
            text = UiBuilder.AddLabel(rect, config.IntroFont, config.IntroSentenceFontSize, theme.Ink, true);
            text.enableAutoSizing = true;
            text.fontSizeMin = config.IntroSentenceMinFontSize;
            text.fontSizeMax = config.IntroSentenceFontSize;
        }

        /// <summary>
        /// Got it, <paramref name="top"/> below the body's top: the main
        /// button as wide as the panel, its white label on the face above
        /// the lip. It closes the card as the backdrop does.
        /// </summary>
        private void BuildButton(float top)
        {
            var sprite = themes.MainButtonOf(Mathf.RoundToInt(PopupArt.ButtonHeight));
            var rect = UiBuilder.CreateRect(ButtonName, card);
            UiBuilder.Place(rect, TopMiddle, new Vector2(0f, -top), new Vector2(PopupArt.PanelWidth(PopupArt.Width), PopupArt.ButtonHeight));
            var face = rect.gameObject.AddComponent<Image>();
            face.sprite = sprite;
            face.type = SlicedOrSimple(sprite);
            face.color = Untinted;
            face.pixelsPerUnitMultiplier = OwnScale(sprite);
            gotItButton = UiBuilder.AddButton(rect, face);

            // The face keeps its colours as it is pressed.
            gotItButton.transition = Selectable.Transition.None;

            var label = UiBuilder.CreateRect("Label", rect);
            UiBuilder.Stretch(label);
            label.offsetMin = new Vector2(0f, PopupArt.MainButtonLipPixels);
            UiBuilder.AddLabel(label, config.IntroFont, config.IntroButtonFontSize, Untinted, false).text = config.IntroButtonLabel;
        }

        /// <summary>
        /// A New Joker card's picture: the joker's icon from the config's Joker
        /// Icons, centred in the picture box at its configured size and
        /// colour, where a mechanic's drawing would be.
        /// </summary>
        private RectTransform BuildJokerArt(JokerKind joker)
        {
            var icon = UiBuilder.CreateRect("Joker Icon", picture);
            UiBuilder.PlaceCentered(icon, Vector2.one * config.NewJokerIconUnits);
            UiBuilder.AddIcon(icon, config.JokerIcons.IconOf(joker), config.NewJokerIconColor);
            return icon;
        }

        /// <summary>The sparkles, in the gold tag's colour: each sits where its placement says, over the picture.</summary>
        private void BuildSparkles()
        {
            var area = config.IntroPictureSizeUnits;
            var placements = config.IntroSparkles;
            for (var i = 0; i < placements.Count; i++)
            {
                var placement = placements[i];
                var rect = UiBuilder.CreateRect($"Sparkle {i}", picture);
                UiBuilder.Place(rect, Middle, Vector2.Scale(placement.Position, area), Vector2.one * placement.SizeUnits);
                sparkles.Add(rect);
                sparkleImages.Add(UiBuilder.AddIcon(rect, config.SparkleSprite, themes.GoldTop));
                sparklePhases.Add(placement.Phase);
            }
        }

        /// <summary>The multiplier at which one of <paramref name="sprite"/>'s pixels draws one canvas unit, as the popups' prefabs draw their shapes.</summary>
        private float OwnScale(Sprite sprite) =>
            UiBuilder.TiledPixelsPerUnitMultiplier(1f, sprite.pixelsPerUnit, referencePixelsPerUnit, 1f);

        /// <summary>Sliced when <paramref name="sprite"/> has a border to slice by, so it can take any size; whole when it has none.</summary>
        private static Image.Type SlicedOrSimple(Sprite sprite) =>
            sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;

        /// <summary>
        /// Listens to both buttons once. Called from <see cref="Initialize"/>
        /// as well as <see cref="OnEnable"/>: the buttons do not exist until
        /// Initialize, which the bootstrap may call after this component was
        /// enabled.
        /// </summary>
        private void Subscribe()
        {
            if (isSubscribed || backdropButton == null || gotItButton == null)
            {
                return;
            }

            backdropButton.onClick.AddListener(OnCloseClicked);
            gotItButton.onClick.AddListener(OnCloseClicked);
            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed)
            {
                return;
            }

            if (backdropButton != null)
            {
                backdropButton.onClick.RemoveListener(OnCloseClicked);
            }

            if (gotItButton != null)
            {
                gotItButton.onClick.RemoveListener(OnCloseClicked);
            }

            isSubscribed = false;
        }
    }
}
