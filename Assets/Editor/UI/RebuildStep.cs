using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GateRush.UI.Editor
{
    /// <summary>
    /// One command of <i>Gate Rush → UI → Rebuild All UI</i> (Module 50): its
    /// name, the check of its inputs and the run. Each command's own menu
    /// item runs the same step alone (<see cref="RebuildAllUi.RunAlone"/>),
    /// so a command run by itself and run in the rebuild take one path.
    /// </summary>
    public interface IRebuildStep
    {
        /// <summary>The command's name, as its menu item shows it.</summary>
        string Name { get; }

        /// <summary>
        /// Every input this step lacks, each a sentence naming it; empty when
        /// it can run. <paramref name="willExist"/> answers true for an asset
        /// path an earlier step writes, so a first rebuild does not fail on
        /// art that is about to be drawn.
        /// </summary>
        IReadOnlyList<string> CheckInputs(Func<string, bool> willExist);

        /// <summary>The asset paths this step writes, for the steps after it to rely on.</summary>
        IReadOnlyList<string> Outputs { get; }

        /// <summary>
        /// Runs the step. It writes only whole files and compares before it
        /// writes, so a second run changes nothing.
        /// </summary>
        /// <exception cref="InvalidOperationException">An input is missing or unusable.</exception>
        void Run();
    }

    /// <summary>
    /// Writes into serialized properties only where the value differs, so a
    /// command that runs again with the same values leaves its asset as it
    /// was: the compare-before-write every Module 50 command shares.
    /// </summary>
    public static class SerializedWrites
    {
        /// <summary>Sets <paramref name="property"/> to <paramref name="value"/>; true when it changed.</summary>
        public static bool Set(SerializedProperty property, int value)
        {
            if (property.intValue == value)
            {
                return false;
            }

            property.intValue = value;
            return true;
        }

        /// <summary>Sets <paramref name="property"/> to <paramref name="value"/>, compared by ordinal; true when it changed.</summary>
        public static bool Set(SerializedProperty property, string value)
        {
            if (string.Equals(property.stringValue, value, System.StringComparison.Ordinal))
            {
                return false;
            }

            property.stringValue = value;
            return true;
        }

        /// <summary>Sets <paramref name="property"/> to <paramref name="value"/>; true when it changed.</summary>
        public static bool Set(SerializedProperty property, float value)
        {
            if (property.floatValue.Equals(value))
            {
                return false;
            }

            property.floatValue = value;
            return true;
        }

        /// <summary>Sets <paramref name="property"/> to <paramref name="value"/>; true when it changed.</summary>
        public static bool Set(SerializedProperty property, Color value)
        {
            if (property.colorValue == value)
            {
                return false;
            }

            property.colorValue = value;
            return true;
        }

        /// <summary>Sets <paramref name="property"/> to <paramref name="value"/>; true when it changed.</summary>
        public static bool Set(SerializedProperty property, Object value)
        {
            if (property.objectReferenceValue == value)
            {
                return false;
            }

            property.objectReferenceValue = value;
            return true;
        }

        /// <summary>
        /// Copies the property <paramref name="path"/> of <paramref name="source"/>,
        /// whole — an array with its elements, a struct with its fields — into
        /// the same property of <paramref name="target"/> when the two differ;
        /// true when it changed. For defaults read from a fresh instance of the
        /// target's own type.
        /// </summary>
        /// <exception cref="InvalidOperationException">Either object has no such property.</exception>
        public static bool CopyIfDifferent(SerializedObject target, SerializedObject source, string path)
        {
            var from = Find(source, path);
            if (SerializedProperty.DataEquals(Find(target, path), from))
            {
                return false;
            }

            target.CopyFromSerializedProperty(from);
            return true;
        }

        /// <summary>Sets an array's size; true when it changed.</summary>
        public static bool SetArraySize(SerializedProperty array, int size)
        {
            if (array.arraySize == size)
            {
                return false;
            }

            array.arraySize = size;
            return true;
        }

        /// <summary>
        /// Applies <paramref name="serialized"/>'s changes, without undo, and
        /// saves its asset if it has a file, when <paramref name="isChanged"/>; otherwise leaves
        /// the asset untouched. Returns <paramref name="isChanged"/>.
        /// </summary>
        public static bool SaveIfChanged(SerializedObject serialized, bool isChanged)
        {
            if (!isChanged)
            {
                return false;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            // A test's own instance has no file to save.
            if (EditorUtility.IsPersistent(serialized.targetObject))
            {
                EditorUtility.SetDirty(serialized.targetObject);
                AssetDatabase.SaveAssetIfDirty(serialized.targetObject);
            }

            return true;
        }

        /// <summary>The property <paramref name="path"/> under <paramref name="serialized"/>; throws naming it when there is none.</summary>
        /// <exception cref="InvalidOperationException">No such property: a field was renamed.</exception>
        public static SerializedProperty Find(SerializedObject serialized, string path)
        {
            var property = serialized.FindProperty(path);
            if (property == null)
            {
                throw new InvalidOperationException($"{serialized.targetObject.name} has no serialized field '{path}'.");
            }

            return property;
        }

        /// <summary>The property <paramref name="path"/> under <paramref name="parent"/>; throws naming it when there is none.</summary>
        /// <exception cref="InvalidOperationException">No such property: a field was renamed.</exception>
        public static SerializedProperty Find(SerializedProperty parent, string path)
        {
            var property = parent.FindPropertyRelative(path);
            if (property == null)
            {
                throw new InvalidOperationException($"{parent.propertyPath} has no serialized field '{path}'.");
            }

            return property;
        }
    }
}
