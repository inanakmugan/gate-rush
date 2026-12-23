using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// A prefab's content as text, so <i>Build UI Prefabs</i> can tell
    /// whether a prefab it built differs from the one saved before and save
    /// only then (Module 50): every GameObject in hierarchy order with its
    /// name, active flag and layer, and every component's serialized
    /// properties, read through <see cref="SerializedObject"/>.
    /// </summary>
    /// <remarks>
    /// <para>A reference is written as what it points at, not as an id: an
    /// asset by its path, name and type; an object inside the hierarchy by
    /// its path there, and a component by its type and its index among the
    /// components of that type; anything else by its type alone. So a
    /// freshly built hierarchy and a saved prefab's loaded contents read the
    /// same when they hold the same.</para>
    /// <para>A RectTransform's vectors are written one axis at a time. An
    /// axis that a layout group, a fitter, a scroll rect, a scrollbar or a
    /// slider drives reads <c>driven</c>: Unity saves it as zero once a
    /// layout has run, and the layout sets it again when the prefab is
    /// shown, so a built prefab whose layout was forced and its saved copy
    /// read the same. Every other axis of the same object, and every value
    /// on the layout components themselves, still counts. The local
    /// position's x and y are left out, since they follow from the anchors,
    /// the anchored position, the pivot and the parent's size.</para>
    /// <para>Left out: the prefab's own bookkeeping (the instance, source
    /// object and asset links), objects that are never saved, and
    /// TextMeshPro's font-changed flag, which says only whether a font was
    /// set since the last update.</para>
    /// </remarks>
    public static class PrefabSnapshot
    {
        private static readonly HashSet<string> SkippedProperties = new HashSet<string>(StringComparer.Ordinal)
        {
            "m_PrefabInstance", "m_CorrespondingSourceObject", "m_PrefabAsset", "m_GameObject", "m_hasFontAssetChanged",
        };

        /// <summary>The snapshot of <paramref name="root"/> and everything under it.</summary>
        public static string Of(GameObject root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            var text = new StringBuilder();
            Write(root.transform, root.transform, string.Empty, ReferenceDrivers(root.transform), text);
            return text.ToString();
        }

        /// <summary>
        /// The first line where <paramref name="a"/> and <paramref name="b"/>
        /// differ, as both read it, for the log; null when they are the same.
        /// </summary>
        public static string FirstDifference(string a, string b)
        {
            if (string.Equals(a, b, StringComparison.Ordinal))
            {
                return null;
            }

            var aLines = a.Split('\n');
            var bLines = b.Split('\n');
            var count = Math.Min(aLines.Length, bLines.Length);
            for (var i = 0; i < count; i++)
            {
                if (!string.Equals(aLines[i], bLines[i], StringComparison.Ordinal))
                {
                    return $"line {i + 1}: '{aLines[i]}' against '{bLines[i]}'";
                }
            }

            return $"line {count + 1}: one has {Math.Abs(aLines.Length - bLines.Length)} more lines";
        }

        private static void Write(
            Transform root, Transform node, string path, IReadOnlyDictionary<Transform, DrivenTransformProperties> referenceDrivers,
            StringBuilder text)
        {
            var gameObject = node.gameObject;
            if ((gameObject.hideFlags & HideFlags.DontSave) != 0)
            {
                return;
            }

            text.Append("object ").Append(path).Append(' ').Append(gameObject.activeSelf ? "active" : "inactive")
                .Append(" layer ").Append(gameObject.layer.ToString(CultureInfo.InvariantCulture)).Append('\n');

            foreach (var component in gameObject.GetComponents<Component>())
            {
                if (component == null)
                {
                    text.Append("missing script\n");
                    continue;
                }

                text.Append("component ").Append(component.GetType().FullName).Append('\n');
                var rect = component as RectTransform;
                var driven = rect == null ? DrivenTransformProperties.None : DrivenOf(rect, referenceDrivers);
                using (var serialized = new SerializedObject(component))
                {
                    WriteProperties(root, serialized, rect != null, driven, text);
                }
            }

            for (var i = 0; i < node.childCount; i++)
            {
                var child = node.GetChild(i);
                Write(root, child, $"{path}/{child.name}[{i}]", referenceDrivers, text);
            }
        }

        private static void WriteProperties(
            Transform root, SerializedObject serialized, bool isRectTransform, DrivenTransformProperties driven, StringBuilder text)
        {
            var property = serialized.GetIterator();
            var enterChildren = true;
            while (property.Next(enterChildren))
            {
                enterChildren = false;
                if (SkippedProperties.Contains(property.name))
                {
                    continue;
                }

                if (isRectTransform && TryWriteRectTransformVector(property, driven, text))
                {
                    continue;
                }

                var value = ValueOf(root, property, out var isLeaf);
                if (isLeaf)
                {
                    text.Append("  ").Append(property.propertyPath).Append(" = ").Append(value).Append('\n');
                }
                else
                {
                    enterChildren = true;
                }
            }
        }

        /// <summary>
        /// Writes a RectTransform's position, rotation, scale, anchors, size
        /// or pivot one axis at a time, each driven axis as <c>driven</c> in
        /// place of its value, and returns true; false for any other property.
        /// The local position's x and y are left out on every RectTransform:
        /// they follow from the anchors, the anchored position, the pivot and
        /// the parent's size, all written on their own.
        /// </summary>
        private static bool TryWriteRectTransformVector(SerializedProperty property, DrivenTransformProperties driven, StringBuilder text)
        {
            if (property.depth != 0)
            {
                return false;
            }

            var path = property.propertyPath;
            switch (property.name)
            {
                case "m_LocalPosition":
                    WriteAxis(text, path, "z", property.vector3Value.z, driven, DrivenTransformProperties.AnchoredPositionZ);
                    return true;
                case "m_LocalRotation":
                    if ((driven & DrivenTransformProperties.Rotation) == 0)
                    {
                        return false;
                    }

                    text.Append("  ").Append(path).Append(" = driven\n");
                    return true;
                case "m_LocalScale":
                    var scale = property.vector3Value;
                    WriteAxis(text, path, "x", scale.x, driven, DrivenTransformProperties.ScaleX);
                    WriteAxis(text, path, "y", scale.y, driven, DrivenTransformProperties.ScaleY);
                    WriteAxis(text, path, "z", scale.z, driven, DrivenTransformProperties.ScaleZ);
                    return true;
                case "m_AnchorMin":
                    WriteVector2(text, path, property.vector2Value, driven, DrivenTransformProperties.AnchorMinX, DrivenTransformProperties.AnchorMinY);
                    return true;
                case "m_AnchorMax":
                    WriteVector2(text, path, property.vector2Value, driven, DrivenTransformProperties.AnchorMaxX, DrivenTransformProperties.AnchorMaxY);
                    return true;
                case "m_AnchoredPosition":
                    WriteVector2(
                        text, path, property.vector2Value, driven, DrivenTransformProperties.AnchoredPositionX, DrivenTransformProperties.AnchoredPositionY);
                    return true;
                case "m_SizeDelta":
                    WriteVector2(text, path, property.vector2Value, driven, DrivenTransformProperties.SizeDeltaX, DrivenTransformProperties.SizeDeltaY);
                    return true;
                case "m_Pivot":
                    WriteVector2(text, path, property.vector2Value, driven, DrivenTransformProperties.PivotX, DrivenTransformProperties.PivotY);
                    return true;
                default:
                    return false;
            }
        }

        private static void WriteVector2(
            StringBuilder text, string path, Vector2 value, DrivenTransformProperties driven, DrivenTransformProperties x, DrivenTransformProperties y)
        {
            WriteAxis(text, path, "x", value.x, driven, x);
            WriteAxis(text, path, "y", value.y, driven, y);
        }

        private static void WriteAxis(
            StringBuilder text, string path, string axis, float value, DrivenTransformProperties driven, DrivenTransformProperties field)
        {
            text.Append("  ").Append(path).Append('.').Append(axis).Append(" = ")
                .Append((driven & field) != 0 ? "driven" : value.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
        }

        /// <summary>
        /// The fields of <paramref name="rect"/> that a layout component
        /// drives, as uGUI's own components register them: Unity saves a
        /// driven field as zero once a layout has run, and the layout sets it
        /// again when the prefab is shown, so its value is not the prefab's
        /// data. An enabled layout group on the parent drives an active child
        /// that does not ignore layout: its anchors and both anchored-position
        /// axes, and its size along each axis the group controls (a grid: its
        /// whole size). An enabled ContentSizeFitter drives its own size along
        /// each fitted axis; an enabled AspectRatioFitter drives its width,
        /// its height, or — fitting or enveloping its parent — its anchors,
        /// position and size. Scroll rects, scrollbars and sliders drive the
        /// rects they reference (<paramref name="referenceDrivers"/>). A
        /// child's own active flag counts, not its parents', so a page saved
        /// hidden is read as it lays out when shown.
        /// </summary>
        private static DrivenTransformProperties DrivenOf(
            RectTransform rect, IReadOnlyDictionary<Transform, DrivenTransformProperties> referenceDrivers)
        {
            var driven = referenceDrivers.TryGetValue(rect, out var byReference) ? byReference : DrivenTransformProperties.None;
            var parent = rect.parent;
            if (parent != null && rect.gameObject.activeSelf && !IgnoresLayout(rect))
            {
                foreach (var group in parent.GetComponents<LayoutGroup>())
                {
                    if (group.enabled)
                    {
                        driven |= ChildFieldsDrivenBy(group);
                    }
                }
            }

            foreach (var fitter in rect.GetComponents<ContentSizeFitter>())
            {
                if (!fitter.enabled)
                {
                    continue;
                }

                if (fitter.horizontalFit != ContentSizeFitter.FitMode.Unconstrained)
                {
                    driven |= DrivenTransformProperties.SizeDeltaX;
                }

                if (fitter.verticalFit != ContentSizeFitter.FitMode.Unconstrained)
                {
                    driven |= DrivenTransformProperties.SizeDeltaY;
                }
            }

            foreach (var fitter in rect.GetComponents<AspectRatioFitter>())
            {
                if (fitter.enabled)
                {
                    driven |= FieldsDrivenBy(fitter, parent != null);
                }
            }

            return driven;
        }

        private static DrivenTransformProperties ChildFieldsDrivenBy(LayoutGroup group)
        {
            var driven = DrivenTransformProperties.Anchors | DrivenTransformProperties.AnchoredPositionX | DrivenTransformProperties.AnchoredPositionY;
            if (group is GridLayoutGroup)
            {
                return driven | DrivenTransformProperties.SizeDelta;
            }

            if (group is HorizontalOrVerticalLayoutGroup line)
            {
                if (line.childControlWidth)
                {
                    driven |= DrivenTransformProperties.SizeDeltaX;
                }

                if (line.childControlHeight)
                {
                    driven |= DrivenTransformProperties.SizeDeltaY;
                }
            }

            return driven;
        }

        private static DrivenTransformProperties FieldsDrivenBy(AspectRatioFitter fitter, bool hasParent)
        {
            switch (fitter.aspectMode)
            {
                case AspectRatioFitter.AspectMode.HeightControlsWidth:
                    return DrivenTransformProperties.SizeDeltaX;
                case AspectRatioFitter.AspectMode.WidthControlsHeight:
                    return DrivenTransformProperties.SizeDeltaY;
                case AspectRatioFitter.AspectMode.FitInParent:
                case AspectRatioFitter.AspectMode.EnvelopeParent:
                    return hasParent
                        ? DrivenTransformProperties.Anchors | DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.SizeDelta
                        : DrivenTransformProperties.None;
                default:
                    return DrivenTransformProperties.None;
            }
        }

        /// <summary>Whether a layout group skips <paramref name="rect"/>: it has a layout ignorer and every one of them ignores layout.</summary>
        private static bool IgnoresLayout(RectTransform rect)
        {
            var ignorers = rect.GetComponents<ILayoutIgnorer>();
            if (ignorers.Length == 0)
            {
                return false;
            }

            foreach (var ignorer in ignorers)
            {
                if (!ignorer.ignoreLayout)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// The rects under <paramref name="root"/> that a component drives by
        /// reference, as uGUI registers them: a scroll rect's viewport (its
        /// anchors, position and size) and its scrollbars along their length
        /// when a scrollbar expands the viewport; a scrollbar's handle and a
        /// slider's fill and handle (their anchors), each when it has a parent.
        /// </summary>
        private static Dictionary<Transform, DrivenTransformProperties> ReferenceDrivers(Transform root)
        {
            var drivers = new Dictionary<Transform, DrivenTransformProperties>();
            foreach (var scrollRect in root.GetComponentsInChildren<ScrollRect>(true))
            {
                if (!scrollRect.enabled)
                {
                    continue;
                }

                var horizontalExpands = ExpandsViewport(scrollRect, scrollRect.horizontalScrollbar, scrollRect.horizontalScrollbarVisibility);
                var verticalExpands = ExpandsViewport(scrollRect, scrollRect.verticalScrollbar, scrollRect.verticalScrollbarVisibility);
                if (horizontalExpands || verticalExpands)
                {
                    var view = scrollRect.viewport != null ? scrollRect.viewport : (RectTransform)scrollRect.transform;
                    AddDriven(
                        drivers, view, DrivenTransformProperties.Anchors | DrivenTransformProperties.SizeDelta | DrivenTransformProperties.AnchoredPosition);
                }

                if (verticalExpands && scrollRect.horizontalScrollbar != null)
                {
                    AddDriven(
                        drivers, scrollRect.horizontalScrollbar.transform,
                        DrivenTransformProperties.AnchorMinX | DrivenTransformProperties.AnchorMaxX | DrivenTransformProperties.SizeDeltaX |
                        DrivenTransformProperties.AnchoredPositionX);
                }

                if (horizontalExpands && scrollRect.verticalScrollbar != null)
                {
                    AddDriven(
                        drivers, scrollRect.verticalScrollbar.transform,
                        DrivenTransformProperties.AnchorMinY | DrivenTransformProperties.AnchorMaxY | DrivenTransformProperties.SizeDeltaY |
                        DrivenTransformProperties.AnchoredPositionY);
                }
            }

            foreach (var scrollbar in root.GetComponentsInChildren<Scrollbar>(true))
            {
                AddDrivenAnchors(drivers, scrollbar.enabled, scrollbar.handleRect);
            }

            foreach (var slider in root.GetComponentsInChildren<Slider>(true))
            {
                AddDrivenAnchors(drivers, slider.enabled, slider.fillRect);
                AddDrivenAnchors(drivers, slider.enabled, slider.handleRect);
            }

            return drivers;
        }

        private static bool ExpandsViewport(ScrollRect scrollRect, Scrollbar scrollbar, ScrollRect.ScrollbarVisibility visibility) =>
            scrollbar != null && visibility == ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport &&
            scrollbar.transform.IsChildOf(scrollRect.transform) &&
            (scrollRect.viewport == null || scrollRect.viewport.IsChildOf(scrollRect.transform));

        private static void AddDrivenAnchors(Dictionary<Transform, DrivenTransformProperties> drivers, bool isEnabled, RectTransform rect)
        {
            if (isEnabled && rect != null && rect.parent != null)
            {
                AddDriven(drivers, rect, DrivenTransformProperties.Anchors);
            }
        }

        private static void AddDriven(Dictionary<Transform, DrivenTransformProperties> drivers, Transform rect, DrivenTransformProperties fields)
        {
            drivers[rect] = (drivers.TryGetValue(rect, out var known) ? known : DrivenTransformProperties.None) | fields;
        }

        /// <summary>The property's value as text; <paramref name="isLeaf"/> is false for a property whose children carry its values.</summary>
        private static string ValueOf(Transform root, SerializedProperty property, out bool isLeaf)
        {
            isLeaf = true;
            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.Character:
                case SerializedPropertyType.ArraySize:
                case SerializedPropertyType.FixedBufferSize:
                    return property.longValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.Enum:
                    return property.intValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.Boolean:
                    return property.boolValue ? "true" : "false";
                case SerializedPropertyType.Float:
                    return property.doubleValue.ToString("R", CultureInfo.InvariantCulture);
                case SerializedPropertyType.String:
                    return property.stringValue;
                case SerializedPropertyType.Color:
                    return property.colorValue.ToString("R");
                case SerializedPropertyType.Vector2:
                    return property.vector2Value.ToString("R");
                case SerializedPropertyType.Vector3:
                    return property.vector3Value.ToString("R");
                case SerializedPropertyType.Vector4:
                    return property.vector4Value.ToString("R");
                case SerializedPropertyType.Quaternion:
                    return property.quaternionValue.ToString("R");
                case SerializedPropertyType.Rect:
                    return property.rectValue.ToString("R");
                case SerializedPropertyType.Bounds:
                    return property.boundsValue.ToString("R");
                case SerializedPropertyType.Vector2Int:
                    return property.vector2IntValue.ToString();
                case SerializedPropertyType.Vector3Int:
                    return property.vector3IntValue.ToString();
                case SerializedPropertyType.RectInt:
                    return property.rectIntValue.ToString();
                case SerializedPropertyType.BoundsInt:
                    return property.boundsIntValue.ToString();
                case SerializedPropertyType.Hash128:
                    return property.hash128Value.ToString();
                case SerializedPropertyType.ObjectReference:
                    return ReferenceOf(root, property.objectReferenceValue);
                case SerializedPropertyType.ExposedReference:
                    return ReferenceOf(root, property.exposedReferenceValue);
                case SerializedPropertyType.ManagedReference:
                    isLeaf = false;
                    return property.managedReferenceFullTypename;
                case SerializedPropertyType.Generic:
                    isLeaf = false;
                    return string.Empty;
                default:
                    // Curves, gradients and the like: their type alone. None
                    // of the built prefabs sets one.
                    return property.propertyType.ToString();
            }
        }

        private static string ReferenceOf(Transform root, Object value)
        {
            if (value == null)
            {
                return "null";
            }

            if (EditorUtility.IsPersistent(value))
            {
                return $"asset {AssetDatabase.GetAssetPath(value)} {value.name} {value.GetType().FullName}";
            }

            var gameObject = value as GameObject;
            var component = value as Component;
            var transform = gameObject != null ? gameObject.transform : component != null ? component.transform : null;
            if (transform == null || (transform != root && !transform.IsChildOf(root)))
            {
                return $"outside {value.GetType().FullName}";
            }

            var path = PathOf(root, transform);
            if (gameObject != null)
            {
                return $"object {path}";
            }

            var index = Array.IndexOf(transform.GetComponents(component.GetType()), component);
            return $"component {path} {component.GetType().FullName}#{index.ToString(CultureInfo.InvariantCulture)}";
        }

        private static string PathOf(Transform root, Transform node)
        {
            var parts = new List<string>();
            for (var current = node; current != root; current = current.parent)
            {
                parts.Add($"{current.name}[{current.GetSiblingIndex().ToString(CultureInfo.InvariantCulture)}]");
            }

            parts.Reverse();
            return parts.Count == 0 ? string.Empty : "/" + string.Join("/", parts);
        }
    }
}
