using System;
using UnityEngine;

namespace GateRush.Editor
{
    /// <summary>
    /// The colours a raised surface is painted in, and its shadow's: a face
    /// running evenly from high to body, or through a middle colour at a
    /// stop, and a rim line over it at a strength.
    /// </summary>
    public readonly struct SurfaceColors
    {
        /// <summary>Creates the colours of one surface whose face runs evenly from <paramref name="high"/> to <paramref name="body"/>, its rim at full strength.</summary>
        public SurfaceColors(Color rim, Color high, Color body, Color deep, Color shadow)
            : this(rim, 1.0, high, body, deep, shadow, false, body, 0.0)
        {
        }

        /// <summary>
        /// Creates the colours of one surface whose face runs from
        /// <paramref name="high"/> at its top through <paramref name="middle"/>
        /// at <paramref name="middleStop"/> of its height to
        /// <paramref name="body"/> at its foot, evenly between the stops, its
        /// rim line covering the face by <paramref name="rimStrength"/>.
        /// </summary>
        public SurfaceColors(Color rim, double rimStrength, Color high, Color middle, double middleStop, Color body, Color deep, Color shadow)
            : this(rim, rimStrength, high, body, deep, shadow, true, middle, middleStop)
        {
        }

        private SurfaceColors(
            Color rim, double rimStrength, Color high, Color body, Color deep, Color shadow, bool hasMiddle, Color middle, double middleStop)
        {
            Rim = rim;
            RimStrength = rimStrength;
            High = high;
            Body = body;
            Deep = deep;
            Shadow = shadow;
            HasMiddle = hasMiddle;
            Middle = middle;
            MiddleStop = middleStop;
        }

        /// <summary>The thin light line along the top.</summary>
        public Color Rim { get; }

        /// <summary>How strongly the rim covers the face, from 0 to 1.</summary>
        public double RimStrength { get; }

        /// <summary>The top of the gradient.</summary>
        public Color High { get; }

        /// <summary>The foot of the gradient.</summary>
        public Color Body { get; }

        /// <summary>The lip under the face.</summary>
        public Color Deep { get; }

        /// <summary>The soft shadow's colour; its strength is <see cref="UiArtRecipe.ShadowAlpha"/>.</summary>
        public Color Shadow { get; }

        /// <summary>True when the face passes <see cref="Middle"/> at <see cref="MiddleStop"/>.</summary>
        public bool HasMiddle { get; }

        /// <summary>The face's colour at <see cref="MiddleStop"/>, when <see cref="HasMiddle"/>.</summary>
        public Color Middle { get; }

        /// <summary>The share of the face, from its top, at which it is <see cref="Middle"/>.</summary>
        public double MiddleStop { get; }

        /// <summary>The face's colour at <paramref name="t"/>, 0 at its top and 1 at its foot, even between the stops.</summary>
        public Color FaceAt(double t)
        {
            if (!HasMiddle)
            {
                return Lerp(High, Body, t);
            }

            return t <= MiddleStop ? Lerp(High, Middle, t / MiddleStop) : Lerp(Middle, Body, (t - MiddleStop) / (1.0 - MiddleStop));
        }

        private static Color Lerp(Color from, Color to, double t)
        {
            var s = (float)(t < 0.0 ? 0.0 : t > 1.0 ? 1.0 : t);
            return new Color(from.r + (to.r - from.r) * s, from.g + (to.g - from.g) * s, from.b + (to.b - from.b) * s, 1f);
        }
    }

    /// <summary>
    /// Paints Module 50's interface shapes (D84): a raised surface is a
    /// rounded face with a vertical gradient from high to body, a thin rim
    /// line along its top, a solid lip in deep under it and a soft shadow; the
    /// white shapes are tinted at runtime. All measures come from
    /// <see cref="UiArtRecipe"/>, the colours from the caller.
    /// </summary>
    /// <remarks>
    /// <para><b>The tray</b> is 9-sliced. Its gradient runs in the top
    /// <see cref="UiArtRecipe.TrayGradientRows"/> rows of the stretchable
    /// middle, one even step per row, so stretched to any height it still
    /// covers about the top 30 percent and its steps stay even. Above it, in
    /// the top border, the face is high; below it, body.</para>
    /// <para><b>The cards, the buttons, the tag, the streak's fill and the
    /// fixed row</b> are baked once for each height they are drawn at, sliced
    /// side to side only: their top and bottom borders take the whole height,
    /// so drawn at that height nothing stretches, and the gradient runs over
    /// the whole face, corners included, from its top edge to the lip.</para>
    /// <para><b>The icon and joker buttons</b> are drawn at their size,
    /// unsliced, with the gradient over the whole face.</para>
    /// <para><b>Determinism.</b> Only double-precision arithmetic,
    /// <c>Math.Sqrt</c>, <c>Min</c>, <c>Max</c> and <c>Floor</c>, and for the
    /// cog's tooth directions <c>Math.Sin</c> and <c>Cos</c> and for the
    /// rays' angle <c>Math.Atan2</c>, each value
    /// rounded to a byte with an explicit midpoint rule: the same colours
    /// always paint the same bytes.</para>
    /// </remarks>
    public static class UiArtPainter
    {
        /// <summary>The 9-sliced tray of the board, in <paramref name="colors"/>.</summary>
        public static ArtImage PaintTray(SurfaceColors colors) =>
            PaintSliced(
                UiArtRecipe.ShadowPadPixels, UiArtRecipe.TrayCornerPixels, UiArtRecipe.TrayLipPixels, UiArtRecipe.TrayRimPixels,
                UiArtRecipe.TrayMiddleWidthPixels, UiArtRecipe.TrayMiddleHeightPixels, UiArtRecipe.TrayGradientRows, UiArtRecipe.ShadowAlpha,
                colors);

        /// <summary>
        /// The card in <paramref name="colors"/> baked at
        /// <paramref name="height"/>, its face and lip, with its shadow
        /// margin round it: corner 44, lip 11, high to body over the whole
        /// face (Module 50).
        /// </summary>
        public static ArtImage PaintCard(SurfaceColors colors, int height) =>
            PaintBaked(
                UiArtRecipe.ShadowPadPixels, UiArtRecipe.CardCornerPixels, UiArtRecipe.CardLipPixels, UiArtRecipe.ButtonRimPixels,
                UiArtRecipe.ShadowAlpha, colors, height);

        /// <summary>
        /// The main button in <paramref name="colors"/> baked at
        /// <paramref name="height"/>: corner 58, lip 14, with no shadow
        /// margin, so the button's rect is its face and lip.
        /// </summary>
        public static ArtImage PaintMainButton(SurfaceColors colors, int height) =>
            PaintBaked(0, UiArtRecipe.MainButtonCornerPixels, UiArtRecipe.MainButtonLipPixels, UiArtRecipe.ButtonRimPixels, 0.0, colors, height);

        /// <summary>The secondary button in <paramref name="colors"/> baked at <paramref name="height"/>: corner 50, lip 11, with no shadow margin.</summary>
        public static ArtImage PaintSecondaryButton(SurfaceColors colors, int height) =>
            PaintBaked(
                0, UiArtRecipe.SecondaryButtonCornerPixels, UiArtRecipe.SecondaryButtonLipPixels, UiArtRecipe.ButtonRimPixels, 0.0, colors, height);

        /// <summary>The tag in <paramref name="colors"/> baked at <paramref name="height"/>: corner 24, lip 5, with no shadow margin.</summary>
        public static ArtImage PaintTag(SurfaceColors colors, int height) =>
            PaintBaked(0, UiArtRecipe.TagCornerPixels, UiArtRecipe.TagLipPixels, UiArtRecipe.TagRimPixels, 0.0, colors, height);

        /// <summary>
        /// A capsule baked at <paramref name="height"/>: round ends, from
        /// <paramref name="top"/> to <paramref name="foot"/> over its whole
        /// height, with no lip, no rim and no outline. The streak track's gold
        /// fill and a switch's two tracks.
        /// </summary>
        public static ArtImage PaintCapsule(Color top, Color foot, int height) =>
            PaintBaked(0, height / 2, 0, 0, 0.0, new SurfaceColors(top, top, foot, foot, foot), height);

        /// <summary>
        /// A level's button in the Levels grid in <paramref name="colors"/>,
        /// baked at <paramref name="height"/>: the square icon button's corner,
        /// lip and rim, with no shadow margin and no outline, sliced side to
        /// side.
        /// </summary>
        public static ArtImage PaintLevelButton(SurfaceColors colors, int height) =>
            PaintBaked(
                0, UiArtRecipe.IconButtonCornerPixels, UiArtRecipe.IconButtonLipPixels, UiArtRecipe.ButtonRimPixels, 0.0, colors, height);

        /// <summary>
        /// The white chevron of the Privacy row, unsliced: two strokes of
        /// <see cref="UiArtRecipe.ChevronStrokeShare"/> meeting at a point on
        /// the right, with round ends; white where it is clear.
        /// </summary>
        public static ArtImage PaintChevronGlyph()
        {
            const int size = UiArtRecipe.ChevronGlyphPixels;
            var half = UiArtRecipe.ChevronStrokeShare * size / 2.0;
            var left = UiArtRecipe.ChevronArmLeft * size;
            var bottom = UiArtRecipe.ChevronArmBottom * size;
            var tipX = UiArtRecipe.ChevronTipRight * size;
            var tipY = size / 2.0;
            var top = size - bottom;
            return PaintWhiteSampled(size, size, (x, y) =>
                Math.Min(SegmentDistance(x, y, left, bottom, tipX, tipY), SegmentDistance(x, y, left, top, tipX, tipY)) <= half);
        }

        /// <summary>
        /// The Sound tile's white glyph, unsliced: a speaker facing right, its
        /// box and widening cone, with two round waves in front of it; white
        /// where it is clear.
        /// </summary>
        public static ArtImage PaintSpeakerGlyph()
        {
            const int size = UiArtRecipe.SettingsGlyphPixels;
            var middle = size / 2.0;
            var boxLeft = UiArtRecipe.SpeakerBoxLeft * size;
            var boxRight = UiArtRecipe.SpeakerBoxRight * size;
            var boxHalf = UiArtRecipe.SpeakerBoxHalfHeight * size;
            var coneRight = UiArtRecipe.SpeakerConeRight * size;
            var coneHalf = UiArtRecipe.SpeakerConeHalfHeight * size;
            var waveX = UiArtRecipe.SpeakerWaveCentreX * size;
            var stroke = UiArtRecipe.SpeakerWaveHalfStroke * size;
            var reach = UiArtRecipe.SpeakerWaveHalfAngleDegrees * Math.PI / 180.0;
            var radii = new[] { UiArtRecipe.SpeakerInnerWaveRadius * size, UiArtRecipe.SpeakerOuterWaveRadius * size };
            return PaintWhiteSampled(size, size, (x, y) =>
            {
                var dy = Math.Abs(y - middle);
                if (x >= boxLeft && x <= boxRight && dy <= boxHalf)
                {
                    return true;
                }

                if (x >= boxRight && x <= coneRight && dy <= boxHalf + (coneHalf - boxHalf) * (x - boxRight) / (coneRight - boxRight))
                {
                    return true;
                }

                // A wave is an arc of its radius, as thick as its stroke, with round ends.
                var angle = Math.Atan2(y - middle, x - waveX);
                foreach (var radius in radii)
                {
                    var end = Math.Min(reach, Math.Abs(angle));
                    var endX = waveX + radius * Math.Cos(end);
                    var endY = middle + Math.Sign(angle) * radius * Math.Sin(end);
                    var onArc = Math.Abs(angle) <= reach
                        ? Math.Abs(Length(x - waveX, y - middle) - radius)
                        : Length(x - endX, y - endY);
                    if (onArc <= stroke)
                    {
                        return true;
                    }
                }

                return false;
            });
        }

        /// <summary>
        /// The Haptics tile's white glyph, unsliced: a phone's rounded outline
        /// round its screen, with two upright vibration marks at each side,
        /// the outer one shorter; white where it is clear.
        /// </summary>
        public static ArtImage PaintPhoneGlyph()
        {
            const int size = UiArtRecipe.SettingsGlyphPixels;
            var middle = size / 2.0;
            var halfWidth = UiArtRecipe.PhoneHalfWidth * size;
            var halfHeight = UiArtRecipe.PhoneHalfHeight * size;
            var corner = UiArtRecipe.PhoneCorner * size;
            var wall = UiArtRecipe.PhoneWall * size;
            var markStroke = UiArtRecipe.PhoneMarkHalfStroke * size;
            var marks = new[]
            {
                (UiArtRecipe.PhoneInnerMarkOffset * size, UiArtRecipe.PhoneInnerMarkHalfHeight * size),
                (UiArtRecipe.PhoneOuterMarkOffset * size, UiArtRecipe.PhoneOuterMarkHalfHeight * size),
            };
            return PaintWhiteSampled(size, size, (x, y) =>
            {
                var px = x - middle;
                var py = y - middle;
                if (SdRoundedBox(px, py, halfWidth, halfHeight, corner) <= 0.0
                    && SdRoundedBox(px, py, halfWidth - wall, halfHeight - wall, Math.Max(0.0, corner - wall)) > 0.0)
                {
                    return true;
                }

                foreach (var (offset, half) in marks)
                {
                    if (SegmentDistance(Math.Abs(px), py, offset, -half, offset, half) <= markStroke)
                    {
                        return true;
                    }
                }

                return false;
            });
        }

        /// <summary>
        /// The Privacy tile's white glyph, unsliced: a shield, flat on top
        /// with rounded corners, its straight sides curving in below the
        /// shoulder to a point at its foot; white where it is clear.
        /// </summary>
        public static ArtImage PaintShieldGlyph()
        {
            const int size = UiArtRecipe.SettingsGlyphPixels;
            var middle = size / 2.0;
            var halfWidth = UiArtRecipe.ShieldHalfWidth * size;
            var top = UiArtRecipe.ShieldTop * size;
            var shoulder = UiArtRecipe.ShieldShoulder * size;
            var tip = UiArtRecipe.ShieldTip * size;
            var corner = UiArtRecipe.ShieldCorner * size;
            return PaintWhiteSampled(size, size, (x, y) =>
            {
                if (y > top || y < tip)
                {
                    return false;
                }

                var dx = Math.Abs(x - middle);
                if (y >= shoulder)
                {
                    // The top corners, rounded by their radius.
                    var cornerY = top - corner;
                    var reach = y <= cornerY ? halfWidth : halfWidth - corner + Math.Sqrt(Math.Max(0.0, corner * corner - (y - cornerY) * (y - cornerY)));
                    return dx <= reach;
                }

                // Below the shoulder the half width falls as 1 - t squared, to a point at the tip.
                var t = (shoulder - y) / (shoulder - tip);
                return dx <= halfWidth * (1.0 - t * t);
            });
        }

        /// <summary>
        /// The rays behind a campaign win's coin, unsliced, in
        /// <paramref name="colour"/>: <see cref="UiArtRecipe.RaysCount"/>
        /// wedges round the middle, each <see cref="UiArtRecipe.RaysAlpha"/>
        /// at the middle and fading in a straight line to nothing at the edge.
        /// </summary>
        public static ArtImage PaintRaysGlyph(Color colour)
        {
            const int size = UiArtRecipe.RaysPixels;
            const int samples = UiArtRecipe.GlyphSamplesPerSide;
            var centre = size / 2.0;
            var pixels = new Color32[size * size];
            for (var j = 0; j < size; j++)
            {
                for (var i = 0; i < size; i++)
                {
                    var inside = 0;
                    for (var sj = 0; sj < samples; sj++)
                    {
                        for (var si = 0; si < samples; si++)
                        {
                            var x = i + (si + 0.5) / samples - centre;
                            var y = j + (sj + 0.5) / samples - centre;

                            // The share of a ray's turn this angle has come
                            // through, from 0 to below 1; the ray covers its
                            // first RaysWidthShare of it.
                            var turn = (Math.Atan2(y, x) + Math.PI) / (2.0 * Math.PI) * UiArtRecipe.RaysCount;
                            if (turn - Math.Floor(turn) < UiArtRecipe.RaysWidthShare)
                            {
                                inside++;
                            }
                        }
                    }

                    var fade = 1.0 - Clamp01(Length(i + 0.5 - centre, j + 0.5 - centre) / centre);
                    var alpha = UiArtRecipe.RaysAlpha * fade * inside / (samples * samples);
                    pixels[j * size + i] = new Color32(ToByte(colour.r), ToByte(colour.g), ToByte(colour.b), ToByte(alpha));
                }
            }

            return new ArtImage(size, size, pixels, Vector4.zero);
        }

        /// <summary>
        /// The light inner panel's shape baked at <paramref name="height"/>,
        /// from <paramref name="top"/> to <paramref name="foot"/>: the player's
        /// fixed row on Ranks. Corner 36, no lip, no rim and no shadow.
        /// </summary>
        public static ArtImage PaintHighlightRow(Color top, Color foot, int height) =>
            PaintBaked(0, UiArtRecipe.LightPanelCornerPixels, 0, 0, 0.0, new SurfaceColors(top, top, foot, foot, foot), height);

        /// <summary>
        /// The 9-sliced light inner panel, from <paramref name="top"/> to
        /// <paramref name="foot"/>: corner 36, no lip, no rim and no shadow.
        /// Its gradient takes every row of its stretchable middle; drawn at
        /// many heights, it is not baked per height.
        /// </summary>
        public static ArtImage PaintLightPanel(Color top, Color foot) =>
            PaintSliced(
                0, UiArtRecipe.LightPanelCornerPixels, 0, 0, UiArtRecipe.SurfaceMiddleWidthPixels, UiArtRecipe.SurfaceMiddleHeightPixels,
                UiArtRecipe.SurfaceMiddleHeightPixels, 0.0, new SurfaceColors(top, top, foot, foot, foot));

        /// <summary>
        /// The white cog of the top bar's settings button, unsliced: a body
        /// with <see cref="UiArtRecipe.CogTeeth"/> tapering teeth, one
        /// pointing up, and a hole in its middle; white where it is clear, so
        /// filtering pulls in no dark fringe.
        /// </summary>
        public static ArtImage PaintCogGlyph()
        {
            const int size = UiArtRecipe.CogGlyphPixels;
            const double tip = UiArtRecipe.CogTipRadiusPixels;
            const double body = UiArtRecipe.CogBodyRadiusPixels;
            const double baseHalf = UiArtRecipe.CogToothBaseHalfWidthPixels;
            const double tipHalf = UiArtRecipe.CogToothTipHalfWidthPixels;
            const double hole = UiArtRecipe.CogHoleRadiusPixels;
            var centre = size / 2.0;

            // Each tooth's direction, the first straight up.
            var cos = new double[UiArtRecipe.CogTeeth];
            var sin = new double[UiArtRecipe.CogTeeth];
            for (var k = 0; k < UiArtRecipe.CogTeeth; k++)
            {
                var angle = Math.PI / 2.0 + 2.0 * Math.PI * k / UiArtRecipe.CogTeeth;
                cos[k] = Math.Cos(angle);
                sin[k] = Math.Sin(angle);
            }

            return PaintWhiteSampled(size, size, (x, y) => IsInCog(x - centre, y - centre));

            bool IsInCog(double x, double y)
            {
                var radius = Length(x, y);
                if (radius <= hole)
                {
                    return false;
                }

                if (radius <= body)
                {
                    return true;
                }

                for (var k = 0; k < cos.Length; k++)
                {
                    // The point in the tooth's own frame: along it and across it.
                    var along = x * cos[k] + y * sin[k];
                    var across = Math.Abs(y * cos[k] - x * sin[k]);
                    if (along >= 0.0 && along <= tip && across <= baseHalf + (tipHalf - baseHalf) * Clamp01((along - body) / (tip - body)))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>The round plus button in <paramref name="colors"/>, unsliced: a disc 60 across with its lip below and no shadow margin.</summary>
        public static ArtImage PaintPlusDisc(SurfaceColors colors) =>
            PaintRound(0, UiArtRecipe.PlusDiscPixels, UiArtRecipe.PlusDiscLipPixels, UiArtRecipe.TagRimPixels, 0.0, colors);

        /// <summary>
        /// The tab bar's band: <see cref="UiArtRecipe.TabBandRimPixels"/> rows
        /// of <paramref name="rim"/> at its top, then a vertical gradient
        /// from <paramref name="top"/> to <paramref name="foot"/>, one even
        /// step per row. Opaque and unsliced: drawn stretched side to side.
        /// </summary>
        public static ArtImage PaintTabBand(Color rim, Color top, Color foot)
        {
            const int width = UiArtRecipe.TabBandWidthPixels;
            const int height = UiArtRecipe.TabBandHeightPixels;
            const int rimRows = UiArtRecipe.TabBandRimPixels;
            const int gradientRows = height - rimRows;
            var pixels = new Color32[width * height];
            for (var j = 0; j < height; j++)
            {
                // Counted from the top: the rim, then the gradient's rows.
                var fromTop = height - 1 - j;
                var colour = fromTop < rimRows ? rim : Mix(top, foot, (fromTop - rimRows + 0.5) / gradientRows);
                for (var i = 0; i < width; i++)
                {
                    pixels[j * width + i] = new Color32(ToByte(colour.r), ToByte(colour.g), ToByte(colour.b), byte.MaxValue);
                }
            }

            return new ArtImage(width, height, pixels, Vector4.zero);
        }

        /// <summary>The square icon button in <paramref name="colors"/>, unsliced, with its shadow margin.</summary>
        public static ArtImage PaintIconButton(SurfaceColors colors) =>
            PaintSquare(
                UiArtRecipe.ShadowPadPixels, UiArtRecipe.IconButtonPixels, UiArtRecipe.IconButtonPixels, UiArtRecipe.IconButtonCornerPixels,
                UiArtRecipe.IconButtonLipPixels, UiArtRecipe.ShadowAlpha, colors);

        /// <summary>
        /// The red square close button in <paramref name="colors"/>, unsliced:
        /// 92 by 90, its lip included, corner 27, lip 8, with no shadow
        /// margin, so its rect is the face and the lip.
        /// </summary>
        public static ArtImage PaintCloseButton(SurfaceColors colors) =>
            PaintSquare(
                0, UiArtRecipe.CloseButtonWidthPixels, UiArtRecipe.CloseButtonHeightPixels, UiArtRecipe.CloseButtonCornerPixels,
                UiArtRecipe.CloseButtonLipPixels, 0.0, colors);

        /// <summary>
        /// A raised button drawn whole at its size, unsliced:
        /// <paramref name="width"/> by <paramref name="height"/>, its lip
        /// included, inside a margin of <paramref name="pad"/> on every side
        /// that holds its shadow at <paramref name="shadowAlpha"/>, the
        /// gradient over the face above the lip.
        /// </summary>
        private static ArtImage PaintSquare(int pad, int width, int height, int corner, int lip, double shadowAlpha, SurfaceColors colors)
        {
            var fullWidth = width + 2 * pad;
            var fullHeight = height + 2 * pad;
            double faceTop = fullHeight - pad;
            double faceHeight = height - lip;

            return PaintRaised(
                fullWidth, fullHeight, Vector4.zero, pad, corner, lip, UiArtRecipe.ButtonRimPixels, shadowAlpha, colors,
                y => Clamp01((faceTop - y) / faceHeight));
        }

        /// <summary>The round joker button in <paramref name="colors"/>, unsliced, with its shadow margin.</summary>
        public static ArtImage PaintJokerButton(SurfaceColors colors) =>
            PaintRound(
                UiArtRecipe.ShadowPadPixels, UiArtRecipe.JokerButtonPixels, UiArtRecipe.JokerButtonLipPixels, UiArtRecipe.ButtonRimPixels,
                UiArtRecipe.ShadowAlpha, colors);

        /// <summary>
        /// A round raised button, unsliced: a disc <paramref name="diameter"/>
        /// across with its <paramref name="lip"/> below, the gradient over the
        /// disc, inside a margin of <paramref name="pad"/> on every side.
        /// </summary>
        private static ArtImage PaintRound(int pad, int diameter, int lip, int rim, double shadowAlpha, SurfaceColors colors)
        {
            var width = diameter + 2 * pad;
            var height = diameter + lip + 2 * pad;
            double faceTop = height - pad;

            return PaintRaised(
                width, height, Vector4.zero, pad, diameter / 2.0, lip, rim, shadowAlpha, colors,
                y => Clamp01((faceTop - y) / diameter));
        }

        /// <summary>
        /// A raised surface baked at <paramref name="height"/>, its face and
        /// lip, inside a margin of <paramref name="pad"/> on every side. It is
        /// sliced side to side at its corners round a middle
        /// <see cref="UiArtRecipe.BakedMiddleWidthPixels"/> wide; its top and
        /// bottom borders take its whole height, so drawn at that height it
        /// does not stretch. The gradient runs over the whole face, from its
        /// top edge to the lip: every row, the corners' included, carries its
        /// own share.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="height"/> leaves no face above the lip.</exception>
        private static ArtImage PaintBaked(int pad, int corner, int lip, int rim, double shadowAlpha, SurfaceColors colors, int height)
        {
            if (height <= lip)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, $"A surface baked at {height} has no face above its lip of {lip}.");
            }

            var width = 2 * (pad + corner) + UiArtRecipe.BakedMiddleWidthPixels;
            var fullHeight = height + 2 * pad;
            var bottom = fullHeight / 2;
            var border = new Vector4(pad + corner, bottom, pad + corner, fullHeight - bottom);
            double faceTop = fullHeight - pad;
            double faceHeight = height - lip;

            return PaintRaised(width, fullHeight, border, pad, corner, lip, rim, shadowAlpha, colors, y => Clamp01((faceTop - y) / faceHeight));
        }

        /// <summary>
        /// A 9-sliced raised surface: its corners and lip in the borders, inside
        /// a margin of <paramref name="pad"/> that holds the shadow, and a
        /// stretchable middle <paramref name="middleWidth"/> by
        /// <paramref name="middleHeight"/>. Its gradient runs in the top
        /// <paramref name="gradientRows"/> rows of the middle, one even step
        /// per row; above them, in the top border, the face is high; below
        /// them, body.
        /// </summary>
        private static ArtImage PaintSliced(
            int pad, int corner, int lip, int rim, int middleWidth, int middleHeight, int gradientRows, double shadowAlpha,
            SurfaceColors colors)
        {
            var width = 2 * (pad + corner) + middleWidth;
            var top = pad + corner;
            var bottom = pad + lip + corner;
            var height = top + middleHeight + bottom;
            var border = new Vector4(pad + corner, bottom, pad + corner, top);

            // The middle's top, in pixels from the bottom.
            double middleTop = height - top;

            return PaintRaised(width, height, border, pad, corner, lip, rim, shadowAlpha, colors, y => Gradient(middleTop - y));

            // 0 at the face's top through the top border, rising one even step
            // per gradient row of the middle, then 1 (body).
            double Gradient(double belowMiddleTop)
            {
                if (belowMiddleTop <= 0.0)
                {
                    return 0.0;
                }

                var row = Math.Floor(belowMiddleTop);
                return Clamp01((row + 0.5) / gradientRows);
            }
        }

        /// <summary>A white rounded rectangle filling its square, 9-sliced at its corner.</summary>
        public static ArtImage PaintRoundedShape()
        {
            const int size = UiArtRecipe.RoundedShapePixels;
            const int corner = UiArtRecipe.RoundedShapeCornerPixels;
            var half = size / 2.0;
            return PaintWhite(size, size, new Vector4(corner, corner, corner, corner), (x, y) => SdRoundedBox(x - half, y - half, half, half, corner));
        }

        /// <summary>A white disc filling its square.</summary>
        public static ArtImage PaintCircleShape()
        {
            const int size = UiArtRecipe.CircleShapePixels;
            var half = size / 2.0;
            return PaintWhite(size, size, Vector4.zero, (x, y) => Length(x - half, y - half) - half);
        }

        /// <summary>
        /// A raised surface filling <paramref name="width"/> x
        /// <paramref name="height"/> less the margin <paramref name="pad"/> on
        /// every side: the face on top, rounded by <paramref name="corner"/>,
        /// the lip as the face moved down by <paramref name="lip"/>, and the
        /// shadow, at <paramref name="shadowAlpha"/>, as both moved down by
        /// the shadow's offset and softened. <paramref name="gradientAt"/>
        /// gives the face's mix from high (0) to body (1) for a row's centre.
        /// </summary>
        private static ArtImage PaintRaised(
            int width, int height, Vector4 border, double pad, double corner, double lip, double rim, double shadowAlpha,
            SurfaceColors colors, Func<double, double> gradientAt)
        {
            var halfWidth = (width - 2.0 * pad) / 2.0;
            var faceHalfHeight = (height - 2.0 * pad - lip) / 2.0;
            var centerX = width / 2.0;
            var faceCenterY = pad + lip + faceHalfHeight;

            double Face(double x, double y) => SdRoundedBox(x - centerX, y - faceCenterY, halfWidth, faceHalfHeight, corner);
            double Shape(double x, double y) => Math.Min(Face(x, y), Face(x, y + lip));

            var pixels = new Color32[width * height];
            for (var j = 0; j < height; j++)
            {
                for (var i = 0; i < width; i++)
                {
                    var x = i + 0.5;
                    var y = j + 0.5;

                    var shadow = shadowAlpha * Smooth(Clamp01(0.5 - Shape(x, y + UiArtRecipe.ShadowOffsetPixels) / UiArtRecipe.ShadowSoftPixels));
                    var lipCover = Coverage(Face(x, y + lip));
                    var faceCover = Coverage(Face(x, y));

                    // The rim is the band of the face that the face moved down
                    // by the rim's width no longer covers: it follows the top
                    // edge round the corners and thins away down the sides.
                    var rimShare = 1.0 - Coverage(Face(x, y + rim));
                    var face = Mix(colors.FaceAt(gradientAt(y)), colors.Rim, rimShare * colors.RimStrength);

                    var (r, g, b, a) = Over((colors.Shadow.r, colors.Shadow.g, colors.Shadow.b, shadow), colors.Deep, lipCover);
                    (r, g, b, a) = Over((r, g, b, a), face, faceCover);
                    pixels[j * width + i] = new Color32(ToByte(r), ToByte(g), ToByte(b), ToByte(a));
                }
            }

            return new ArtImage(width, height, pixels, border);
        }

        /// <summary>A white shape, its alpha the coverage of <paramref name="sd"/>; RGB stays white where it is clear, so filtering pulls in no dark fringe.</summary>
        private static ArtImage PaintWhite(int width, int height, Vector4 border, Func<double, double, double> sd)
        {
            var pixels = new Color32[width * height];
            for (var j = 0; j < height; j++)
            {
                for (var i = 0; i < width; i++)
                {
                    pixels[j * width + i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, ToByte(Coverage(sd(i + 0.5, j + 0.5))));
                }
            }

            return new ArtImage(width, height, pixels, border);
        }

        /// <summary>
        /// A white shape, its alpha the share of each pixel's
        /// <see cref="UiArtRecipe.GlyphSamplesPerSide"/> squared samples that
        /// <paramref name="isInside"/> takes, at each sample's position from
        /// the image's bottom left; white where it is clear.
        /// </summary>
        private static ArtImage PaintWhiteSampled(int width, int height, Func<double, double, bool> isInside)
        {
            const int samples = UiArtRecipe.GlyphSamplesPerSide;
            var pixels = new Color32[width * height];
            for (var j = 0; j < height; j++)
            {
                for (var i = 0; i < width; i++)
                {
                    var inside = 0;
                    for (var sj = 0; sj < samples; sj++)
                    {
                        for (var si = 0; si < samples; si++)
                        {
                            if (isInside(i + (si + 0.5) / samples, j + (sj + 0.5) / samples))
                            {
                                inside++;
                            }
                        }
                    }

                    pixels[j * width + i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, ToByte((double)inside / (samples * samples)));
                }
            }

            return new ArtImage(width, height, pixels, Vector4.zero);
        }

        /// <summary>The distance from (<paramref name="x"/>, <paramref name="y"/>) to the segment from (<paramref name="ax"/>, <paramref name="ay"/>) to (<paramref name="bx"/>, <paramref name="by"/>).</summary>
        private static double SegmentDistance(double x, double y, double ax, double ay, double bx, double by)
        {
            var dx = bx - ax;
            var dy = by - ay;
            var t = Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
            return Length(x - (ax + t * dx), y - (ay + t * dy));
        }

        /// <summary>
        /// <paramref name="top"/> at <paramref name="cover"/> over a straight
        /// alpha colour. Where nothing lay beneath, the colour is
        /// <paramref name="top"/>'s, so a clear pixel never keeps a stray RGB.
        /// </summary>
        private static (double r, double g, double b, double a) Over((double r, double g, double b, double a) under, Color top, double cover)
        {
            var a = cover + under.a * (1.0 - cover);
            if (!(a > 0.0))
            {
                return (top.r, top.g, top.b, 0.0);
            }

            var underShare = under.a * (1.0 - cover) / a;
            var topShare = cover / a;
            return (top.r * topShare + under.r * underShare, top.g * topShare + under.g * underShare, top.b * topShare + under.b * underShare, a);
        }

        private static Color Mix(Color from, Color to, double t)
        {
            var s = (float)Clamp01(t);
            return new Color(from.r + (to.r - from.r) * s, from.g + (to.g - from.g) * s, from.b + (to.b - from.b) * s, 1f);
        }

        private static double Coverage(double sd) => Clamp01(0.5 - sd / UiArtRecipe.AntiAliasPixels);

        private static double SdRoundedBox(double x, double y, double hx, double hy, double radius)
        {
            var r = Math.Min(radius, Math.Min(hx, hy));
            var dx = Math.Abs(x) - (hx - r);
            var dy = Math.Abs(y) - (hy - r);
            return Length(Math.Max(dx, 0.0), Math.Max(dy, 0.0)) + Math.Min(Math.Max(dx, dy), 0.0) - r;
        }

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);

        private static double Smooth(double t) => t * t * (3.0 - 2.0 * t);

        private static double Clamp01(double value) => value < 0.0 ? 0.0 : value > 1.0 ? 1.0 : value;

        private static byte ToByte(double value) => (byte)Math.Round(Clamp01(value) * 255.0, MidpointRounding.AwayFromZero);
    }
}
