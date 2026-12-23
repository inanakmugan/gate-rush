using GateRush.UI.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="PrefabSnapshot"/> (Module 50): two hierarchies that
    /// hold the same read the same, whatever their objects' ids; a changed
    /// value, name or active flag reads differently; and a reference inside
    /// the hierarchy is written by where it points, not by the object. A
    /// field a layout group or a fitter drives is no difference; every other
    /// field of the same object, and of an object nothing drives, is.
    /// </summary>
    public class PrefabSnapshotTests
    {
        private const string RootName = "Root";
        private const string ChildName = "Child";
        private static readonly Color Blue = new Color(0.25f, 0.5f, 1f, 1f);

        // Streak Prize's row and the laid-out place of its icon.
        private const float RowWidth = 700f;
        private const float RowHeight = 110f;
        private const float ChildWidth = 84f;
        private const float ChildHeight = 84f;
        private const float LaidOutX = 222.81f;

        private GameObject first;
        private GameObject second;

        [TearDown]
        public void DestroyHierarchies()
        {
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }

        [Test]
        public void Of_TwoHierarchiesHoldingTheSame_ReadTheSame()
        {
            first = Hierarchy(Blue);
            second = Hierarchy(Blue);

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            Assert.IsNull(difference, "the same content, though every object is new");
        }

        [Test]
        public void Of_ChangedColour_ReadsDifferently()
        {
            first = Hierarchy(Blue);
            second = Hierarchy(Color.red);

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            Assert.IsNotNull(difference);
        }

        [Test]
        public void Of_HiddenChild_ReadsDifferently()
        {
            first = Hierarchy(Blue);
            second = Hierarchy(Blue);
            second.transform.GetChild(0).gameObject.SetActive(false);

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            Assert.IsNotNull(difference);
        }

        [Test]
        public void Of_ReferenceToAnotherChild_ReadsDifferently()
        {
            first = Hierarchy(Blue);
            second = Hierarchy(Blue);
            var other = new GameObject("Other", typeof(RectTransform), typeof(Image));
            other.transform.SetParent(second.transform, false);
            var otherOfFirst = new GameObject("Other", typeof(RectTransform), typeof(Image));
            otherOfFirst.transform.SetParent(first.transform, false);
            second.GetComponent<Button>().targetGraphic = other.GetComponent<Image>();

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            Assert.IsNotNull(difference, "the button points at a different part of the hierarchy");
        }

        [Test]
        public void Of_DrivenPositionAnchorsAndSize_AreNoDifference()
        {
            // As Streak Prize: the built copy laid out, the saved one with
            // every driven field at zero.
            first = Row(true, true);
            second = Row(true, true);
            var laidOut = Child(first);
            laidOut.anchorMin = Vector2.up;
            laidOut.anchorMax = Vector2.up;
            laidOut.anchoredPosition = new Vector2(LaidOutX, -RowHeight / 2f);
            laidOut.sizeDelta = new Vector2(ChildWidth, ChildHeight);
            var saved = Child(second);
            saved.anchorMin = Vector2.zero;
            saved.anchorMax = Vector2.zero;
            saved.anchoredPosition = Vector2.zero;
            saved.sizeDelta = Vector2.zero;

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            Assert.IsNull(difference, "the group sets them again when the prefab is shown");
        }

        [Test]
        public void Of_SizeOnAnAxisTheGroupDoesNotControl_IsADifference()
        {
            // The group drives the child's position and its width, not its height.
            first = Row(true, false);
            second = Row(true, false);
            Child(second).sizeDelta = new Vector2(0f, ChildHeight);

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            StringAssert.Contains("m_SizeDelta.y", difference);
        }

        [Test]
        public void Of_PivotOfADrivenChild_IsADifference()
        {
            first = Row(true, true);
            second = Row(true, true);
            Child(second).pivot = Vector2.zero;

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            StringAssert.Contains("m_Pivot", difference);
        }

        [Test]
        public void Of_SettingsOfTheGroup_AreADifference()
        {
            first = Row(true, true);
            second = Row(true, true);
            second.GetComponent<HorizontalLayoutGroup>().spacing = ChildWidth;

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            Assert.IsNotNull(difference);
        }

        [Test]
        public void Of_AnchoredPositionOnAnObjectNothingDrives_IsADifference()
        {
            first = Hierarchy(Blue);
            second = Hierarchy(Blue);
            Child(second).anchoredPosition = new Vector2(LaidOutX, 0f);

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            StringAssert.Contains("m_AnchoredPosition.x", difference);
        }

        [Test]
        public void Of_AnchoredPositionOfAChildThatIgnoresLayout_IsADifference()
        {
            first = Row(true, true);
            second = Row(true, true);
            Child(first).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Child(second).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Child(second).anchoredPosition = new Vector2(LaidOutX, 0f);

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            StringAssert.Contains("m_AnchoredPosition.x", difference);
        }

        [Test]
        public void Of_SizeAFitterDrives_IsNoDifference()
        {
            first = Hierarchy(Blue);
            second = Hierarchy(Blue);
            foreach (var root in new[] { first, second })
            {
                Child(root).gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            var driven = Child(second);
            driven.sizeDelta = new Vector2(driven.sizeDelta.x, Child(first).sizeDelta.y + ChildHeight);

            var difference = PrefabSnapshot.FirstDifference(PrefabSnapshot.Of(first), PrefabSnapshot.Of(second));

            Assert.IsNull(difference, "the fitter sets the height");
        }

        [Test]
        public void FirstDifference_SameText_IsNull()
        {
            var difference = PrefabSnapshot.FirstDifference("a\nb", "a\nb");

            Assert.IsNull(difference);
        }

        [Test]
        public void FirstDifference_SecondLineDiffers_NamesIt()
        {
            var difference = PrefabSnapshot.FirstDifference("a\nb", "a\nc");

            StringAssert.StartsWith("line 2", difference);
        }

        /// <summary>A root with a button whose target graphic is its child's image, tinted <paramref name="colour"/>.</summary>
        private static GameObject Hierarchy(Color colour)
        {
            var root = new GameObject(RootName, typeof(RectTransform), typeof(Button));
            var child = new GameObject(ChildName, typeof(RectTransform), typeof(Image));
            child.transform.SetParent(root.transform, false);
            var image = child.GetComponent<Image>();
            image.color = colour;
            root.GetComponent<Button>().targetGraphic = image;
            return root;
        }

        /// <summary>A 700 x 110 row whose horizontal layout group lays out one child, controlling the sizes asked.</summary>
        private static GameObject Row(bool controlsWidth, bool controlsHeight)
        {
            var root = new GameObject(RootName, typeof(RectTransform));
            ((RectTransform)root.transform).sizeDelta = new Vector2(RowWidth, RowHeight);
            var group = root.AddComponent<HorizontalLayoutGroup>();
            group.childControlWidth = controlsWidth;
            group.childControlHeight = controlsHeight;
            var child = new GameObject(ChildName, typeof(RectTransform));
            child.transform.SetParent(root.transform, false);
            return root;
        }

        private static RectTransform Child(GameObject root) => (RectTransform)root.transform.GetChild(0);
    }
}
