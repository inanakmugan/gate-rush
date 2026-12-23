using System;
using System.Collections.Generic;
using GateRush.Runtime;
using UnityEditor;
using UnityEngine;

namespace GateRush.Editor
{
    /// <summary>
    /// <i>Gate Rush → Dev → Add Missing Sound Cues</i> (Module 51): gives the
    /// project's Sound Config the cues of the Rocket and the Broom, and every
    /// clip it uses the import settings short effects play with (Module 52),
    /// leaving the compression of a clip it did not add as it is.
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
                if (ApplyImportSettings(importer, true))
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

            // Every other clip the config uses (Module 52), the added cues'
            // files being set above.
            foreach (var clipPath in ClipPaths(config))
            {
                if (!IsAddedClip(clipPath) && AssetImporter.GetAtPath(clipPath) is AudioImporter importer
                    && ApplyImportSettings(importer, false))
                {
                    changes.Add($"{clipPath}: import settings set, compression kept");
                }
            }

            Debug.Log(changes.Count == 0
                ? $"{LogPrefix}: nothing to change; every cue has its clip and every clip its import settings."
                : $"{LogPrefix}: {string.Join("; ", changes)}.");
        }

        private static bool IsAddedClip(string path)
        {
            foreach (var (_, clipPath) in Cues)
            {
                if (clipPath == path)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The settings a short effect plays with: Decompress On Load and
        /// preloaded, so it starts without a delay in the browser. A clip the
        /// command adds itself (<paramref name="isAdded"/>) is PCM too; any
        /// other keeps the compression it was given (Module 52). Everything
        /// else stays as in <paramref name="settings"/>.
        /// </summary>
        public static AudioImporterSampleSettings Wanted(AudioImporterSampleSettings settings, bool isAdded)
        {
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.preloadAudioData = true;
            if (isAdded)
            {
                settings.compressionFormat = AudioCompressionFormat.PCM;
            }

            return settings;
        }

        /// <summary>
        /// The paths of the clip files <paramref name="config"/> uses, each
        /// once, in the config's order. An empty slot, and a clip that is not
        /// a file of the project, is left out.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> is null.</exception>
        public static IReadOnlyList<string> ClipPaths(SoundConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            var paths = new List<string>();
            var entries = new SerializedObject(config).FindProperty(CuesField);
            for (var i = 0; i < entries.arraySize; i++)
            {
                var clips = entries.GetArrayElementAtIndex(i).FindPropertyRelative(ClipsField);
                for (var c = 0; c < clips.arraySize; c++)
                {
                    var path = AssetDatabase.GetAssetPath(clips.GetArrayElementAtIndex(c).objectReferenceValue);
                    if (!string.IsNullOrEmpty(path) && !paths.Contains(path))
                    {
                        paths.Add(path);
                    }
                }
            }

            return paths;
        }

        /// <summary>Gives <paramref name="importer"/> the <see cref="Wanted"/> settings. Reimports, and answers true, only when one differs.</summary>
        private static bool ApplyImportSettings(AudioImporter importer, bool isAdded)
        {
            var settings = importer.defaultSampleSettings;
            var wanted = Wanted(settings, isAdded);
            if (settings.loadType == wanted.loadType
                && settings.compressionFormat == wanted.compressionFormat
                && settings.preloadAudioData == wanted.preloadAudioData)
            {
                return false;
            }

            importer.defaultSampleSettings = wanted;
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
