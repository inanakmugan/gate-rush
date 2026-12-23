using System;
using System.Collections.Generic;
using GateRush.Runtime;
using UnityEditor;
using UnityEngine;

namespace GateRush.Editor
{
    /// <summary>
    /// <i>Gate Rush → Dev → Add Missing Sound Cues</i> (Module 51): gives the
    /// project's Sound Config the cues of the Rocket and the Broom, and their
    /// clips the import settings short effects play with.
    /// </summary>
    /// <remarks>
    /// <para><b>Only what is missing.</b> A cue with no entry is added with
    /// its clip and the levels a new Sound Config starts with; an entry
    /// without a clip gets its clip and keeps its levels; an entry with a clip
    /// is not touched, so a volume tuned by hand stays. A second run changes
    /// nothing.</para>
    /// <para><b>All or nothing.</b> With a clip file missing, nothing is
    /// written and every missing file is named.</para>
    /// </remarks>
    public static class SoundCueCommand
    {
        private const string MenuPath = "Gate Rush/Dev/Add Missing Sound Cues";
        private const string LogPrefix = "Add Missing Sound Cues";
        private const string SoundConfigPath = "Assets/Config/SoundConfig.asset";

        // SoundConfig's serialized fields.
        private const string CuesField = "cues";
        private const string CueField = "cue";
        private const string ClipsField = "clips";
        private const string VolumeField = "volume";
        private const string PitchMinField = "pitchMin";
        private const string PitchMaxField = "pitchMax";

        /// <summary>The cues the command adds, each with the path of its clip.</summary>
        public static IReadOnlyList<(SoundCue cue, string clipPath)> Cues { get; } = Array.AsReadOnly(new[]
        {
            (SoundCue.RocketLaunch, "Assets/Audio/Sfx/rocket_launch.wav"),
            (SoundCue.RocketImpact, "Assets/Audio/Sfx/rocket_impact.wav"),
            (SoundCue.BroomSweep, "Assets/Audio/Sfx/broom_sweep.wav")
        });

        /// <summary>
        /// Gives <paramref name="config"/> what it misses of
        /// <paramref name="additions"/>, and answers one line for each change,
        /// empty when there was nothing to do. The asset is not saved here.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="config"/>, <paramref name="additions"/> or one of its clips is null.</exception>
        public static IReadOnlyList<string> AddMissing(
            SoundConfig config, IReadOnlyList<(SoundCue cue, AudioClip clip)> additions)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (additions == null)
            {
                throw new ArgumentNullException(nameof(additions));
            }

            foreach (var (cue, clip) in additions)
            {
                if (clip == null)
                {
                    throw new ArgumentNullException(nameof(additions), $"The clip of {cue} is null.");
                }
            }

            var changes = new List<string>();
            var serialized = new SerializedObject(config);
            var entries = serialized.FindProperty(CuesField);

            // The starting levels stand once, in a new Sound Config.
            var starting = ScriptableObject.CreateInstance<SoundConfig>();
            try
            {
                foreach (var (cue, clip) in additions)
                {
                    var index = IndexOf(entries, cue);
                    if (index < 0)
                    {
                        AddEntry(entries, cue, clip, starting);
                        changes.Add($"{cue}: added with '{clip.name}'");
                    }
                    else if (!HasClip(entries.GetArrayElementAtIndex(index)))
                    {
                        SetClip(entries.GetArrayElementAtIndex(index), clip);
                        changes.Add($"{cue}: '{clip.name}' assigned, levels kept");
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(starting);
            }

            if (changes.Count > 0)
            {
                serialized.ApplyModifiedProperties();
            }

            return changes;
        }

        [MenuItem(MenuPath)]
        private static void Run()
        {
            var config = AssetDatabase.LoadAssetAtPath<SoundConfig>(SoundConfigPath);
            if (config == null)
            {
                Debug.LogError($"{LogPrefix}: there is no Sound Config at {SoundConfigPath}. Nothing was changed.");
                return;
            }

            // Every file is looked for before the first is written to.
            var importers = new List<AudioImporter>();
            var missing = new List<string>();
            foreach (var (_, clipPath) in Cues)
            {
                if (AssetImporter.GetAtPath(clipPath) is AudioImporter importer)
                {
                    importers.Add(importer);
                }
                else
                {
                    missing.Add(clipPath);
                }
            }

            if (missing.Count > 0)
            {
                Debug.LogError($"{LogPrefix}: no audio clip at {string.Join(", ", missing)}. Nothing was changed.");
                return;
            }

            var changes = new List<string>();
            foreach (var importer in importers)
            {
                if (ApplyImportSettings(importer))
                {
                    changes.Add($"{importer.assetPath}: import settings set");
                }
            }

            // Loaded after the reimports, which replace the clip objects.
            var additions = new List<(SoundCue cue, AudioClip clip)>();
            foreach (var (cue, clipPath) in Cues)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
                if (clip == null)
                {
                    Debug.LogError($"{LogPrefix}: {clipPath} could not be imported as an audio clip. The Sound Config was not changed.");
                    return;
                }

                additions.Add((cue, clip));
            }

            var cueChanges = AddMissing(config, additions);
            if (cueChanges.Count > 0)
            {
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssetIfDirty(config);
                changes.AddRange(cueChanges);
            }

            Debug.Log(changes.Count == 0
                ? $"{LogPrefix}: nothing to add; every cue has its clip."
                : $"{LogPrefix}: {string.Join("; ", changes)}.");
        }

        /// <summary>
        /// Decompress On Load, PCM and preloaded, so a short effect starts
        /// without a delay in the browser. Reimports, and answers true, only
        /// when a setting differs.
        /// </summary>
        private static bool ApplyImportSettings(AudioImporter importer)
        {
            var settings = importer.defaultSampleSettings;
            if (settings.loadType == AudioClipLoadType.DecompressOnLoad
                && settings.compressionFormat == AudioCompressionFormat.PCM
                && settings.preloadAudioData)
            {
                return false;
            }

            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return true;
        }

        private static void AddEntry(SerializedProperty entries, SoundCue cue, AudioClip clip, SoundConfig starting)
        {
            if (!starting.TryGetCue(cue, out _, out var volume, out var pitchMin, out var pitchMax))
            {
                throw new InvalidOperationException($"A new Sound Config has no entry for {cue}, so it has no starting levels.");
            }

            // A new array element starts as a copy of the last one, so every
            // field is set.
            entries.arraySize++;
            var entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            entry.FindPropertyRelative(CueField).intValue = (int)cue;
            entry.FindPropertyRelative(VolumeField).floatValue = volume;
            entry.FindPropertyRelative(PitchMinField).floatValue = pitchMin;
            entry.FindPropertyRelative(PitchMaxField).floatValue = pitchMax;
            SetClip(entry, clip);
        }

        private static void SetClip(SerializedProperty entry, AudioClip clip)
        {
            var clips = entry.FindPropertyRelative(ClipsField);
            clips.arraySize = 1;
            clips.GetArrayElementAtIndex(0).objectReferenceValue = clip;
        }

        private static bool HasClip(SerializedProperty entry)
        {
            var clips = entry.FindPropertyRelative(ClipsField);
            for (var i = 0; i < clips.arraySize; i++)
            {
                if (clips.GetArrayElementAtIndex(i).objectReferenceValue != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static int IndexOf(SerializedProperty entries, SoundCue cue)
        {
            for (var i = 0; i < entries.arraySize; i++)
            {
                if (entries.GetArrayElementAtIndex(i).FindPropertyRelative(CueField).intValue == (int)cue)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
