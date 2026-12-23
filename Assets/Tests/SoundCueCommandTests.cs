using System;
using System.Linq;
using GateRush.Editor;
using GateRush.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 51's Add Missing Sound Cues
    /// (<see cref="SoundCueCommand.AddMissing"/>), on a config of the test's
    /// own: a missing cue is added with its clip and the starting levels, one
    /// without a clip gets it and keeps its levels, one with a clip is left
    /// alone, and a second run changes nothing.
    /// </summary>
    public class SoundCueCommandTests
    {
        private const string CuesField = "cues";

        private SoundConfig config;
        private AudioClip clip;
        private AudioClip otherClip;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<SoundConfig>();
            clip = AudioClip.Create("new clip", 1, 1, 44100, false);
            otherClip = AudioClip.Create("tuned clip", 1, 1, 44100, false);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(config);
            UnityEngine.Object.DestroyImmediate(clip);
            UnityEngine.Object.DestroyImmediate(otherClip);
        }

        [Test]
        public void AddMissing_ConfigOfBeforeTheModule_AddsEveryCueWithItsClipAndStartingLevels()
        {
            var fresh = ScriptableObject.CreateInstance<SoundConfig>();
            try
            {
                foreach (var (cue, _) in SoundCueCommand.Cues)
                {
                    DeleteEntry(cue);
                }

                var changes = SoundCueCommand.AddMissing(config, Additions());

                Assert.AreEqual(SoundCueCommand.Cues.Count, changes.Count);
                foreach (var (cue, _) in SoundCueCommand.Cues)
                {
                    Assert.IsTrue(config.TryGetCue(cue, out var clips, out var volume, out var pitchMin, out var pitchMax), $"{cue}");
                    Assert.IsTrue(fresh.TryGetCue(cue, out _, out var startVolume, out var startMin, out var startMax));
                    CollectionAssert.AreEqual(new[] { clip }, clips, $"{cue}'s clip, not a copy of the last entry's");
                    Assert.AreEqual(startVolume, volume, $"{cue}");
                    Assert.AreEqual(startMin, pitchMin, $"{cue}");
                    Assert.AreEqual(startMax, pitchMax, $"{cue}");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fresh);
            }
        }

        [Test]
        public void AddMissing_EntryWithoutAClip_GetsTheClipAndKeepsItsLevels()
        {
            const float tuned = 0.123f;
            SetVolume(SoundCue.BroomSweep, tuned);

            SoundCueCommand.AddMissing(config, Additions());

            config.TryGetCue(SoundCue.BroomSweep, out var clips, out var volume, out _, out _);
            CollectionAssert.AreEqual(new[] { clip }, clips);
            Assert.AreEqual(tuned, volume);
        }

        [Test]
        public void AddMissing_EntryWithAClip_IsNotTouched()
        {
            const float tuned = 0.123f;
            SetVolume(SoundCue.RocketImpact, tuned);
            SoundCueCommand.AddMissing(config, new[] { (SoundCue.RocketImpact, otherClip) });

            var changes = SoundCueCommand.AddMissing(config, Additions());

            config.TryGetCue(SoundCue.RocketImpact, out var clips, out var volume, out _, out _);
            CollectionAssert.AreEqual(new[] { otherClip }, clips);
            Assert.AreEqual(tuned, volume);
            Assert.That(changes, Has.None.Contains(nameof(SoundCue.RocketImpact)));
        }

        [Test]
        public void AddMissing_SecondRun_ChangesNothing()
        {
            SoundCueCommand.AddMissing(config, Additions());
            var before = EditorJsonUtility.ToJson(config);

            var changes = SoundCueCommand.AddMissing(config, Additions());

            Assert.IsEmpty(changes);
            Assert.AreEqual(before, EditorJsonUtility.ToJson(config));
        }

        [Test]
        public void AddMissing_ANullClip_ThrowsAndChangesNothing()
        {
            var before = EditorJsonUtility.ToJson(config);

            Assert.Throws<ArgumentNullException>(() => SoundCueCommand.AddMissing(
                config, new[] { (SoundCue.RocketLaunch, clip), (SoundCue.RocketImpact, (AudioClip)null) }));

            Assert.AreEqual(before, EditorJsonUtility.ToJson(config));
        }

        [Test]
        public void Cues_Default_AreTheThreeOfTheModuleWithClipsInTheProject()
        {
            CollectionAssert.AreEquivalent(
                new[] { SoundCue.RocketLaunch, SoundCue.RocketImpact, SoundCue.BroomSweep }, SoundCueCommand.Cues.Select(entry => entry.cue));
            foreach (var (cue, clipPath) in SoundCueCommand.Cues)
            {
                Assert.IsInstanceOf<AudioImporter>(AssetImporter.GetAtPath(clipPath), $"{cue}: {clipPath}");
            }
        }

        private (SoundCue cue, AudioClip clip)[] Additions() =>
            SoundCueCommand.Cues.Select(entry => (entry.cue, clip)).ToArray();

        private void DeleteEntry(SoundCue cue)
        {
            var serialized = new SerializedObject(config);
            var entries = serialized.FindProperty(CuesField);
            entries.DeleteArrayElementAtIndex(IndexOf(entries, cue));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private void SetVolume(SoundCue cue, float volume)
        {
            var serialized = new SerializedObject(config);
            var entries = serialized.FindProperty(CuesField);
            entries.GetArrayElementAtIndex(IndexOf(entries, cue)).FindPropertyRelative("volume").floatValue = volume;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static int IndexOf(SerializedProperty entries, SoundCue cue)
        {
            for (var i = 0; i < entries.arraySize; i++)
            {
                if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("cue").intValue == (int)cue)
                {
                    return i;
                }
            }

            Assert.Fail($"the config has no entry for {cue}");
            return -1;
        }
    }
}
