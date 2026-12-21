using System;
using System.Collections.Generic;
using GateRush.Meta;
using GateRush.Platform;
using GateRush.Runtime;
using GateRush.Serialization;
using NUnit.Framework;
using UnityEditor;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers <see cref="DevSaveOverride"/>, the editor-only save Capture All
    /// Screens starts each Level scene from: with an override the bootstrap's
    /// store is one in memory, seeded with it; without one it is the
    /// player's <see cref="PlayerPrefsSaveStore"/> as always; taking it clears
    /// it.
    /// </summary>
    /// <remarks>
    /// No test reads or writes <c>PlayerPrefs</c>: a store is only checked by
    /// its type, and only the seeded store is ever loaded from or saved to.
    /// The override lives in the editor's <c>SessionState</c>, which outlasts
    /// a test run, so every test starts and ends with it cleared.
    /// </remarks>
    public class DevSaveOverrideTests
    {
        private const string MetaConfigPath = "Assets/Config/MetaConfig.asset";

        [SetUp]
        public void ClearBefore()
        {
            DevSaveOverride.Clear();
        }

        [TearDown]
        public void ClearAfter()
        {
            DevSaveOverride.Clear();
        }

        [Test]
        public void TakeStore_NothingSet_IsThePlayerPrefsStore()
        {
            var store = DevSaveOverride.TakeStore();

            Assert.IsInstanceOf<PlayerPrefsSaveStore>(store);
        }

        [Test]
        public void TakeStore_AfterSet_IsASeededStoreNotThePlayerPrefsStore()
        {
            DevSaveOverride.Set("{}");

            var store = DevSaveOverride.TakeStore();

            Assert.IsInstanceOf<SeededSaveStore>(store);
            Assert.IsNotInstanceOf<PlayerPrefsSaveStore>(store);
        }

        [Test]
        public void TakeStore_AfterSet_HoldsTheTextUnderTheSaveKey()
        {
            DevSaveOverride.Set("seed text");

            var store = DevSaveOverride.TakeStore();
            var isFound = store.TryLoad(SaveRepository.SaveKey, out var text);

            Assert.IsTrue(isFound);
            Assert.AreEqual("seed text", text);
        }

        [Test]
        public void TakeStore_Twice_TakingClearsTheOverride()
        {
            DevSaveOverride.Set("{}");

            var first = DevSaveOverride.TakeStore();
            var isPendingAfterTake = DevSaveOverride.IsPending;
            var second = DevSaveOverride.TakeStore();

            Assert.IsInstanceOf<SeededSaveStore>(first);
            Assert.IsFalse(isPendingAfterTake);
            Assert.IsInstanceOf<PlayerPrefsSaveStore>(second);
        }

        [Test]
        public void IsPending_AfterSetAndAfterClear_FollowsTheRequest()
        {
            DevSaveOverride.Set("{}");
            var isPendingAfterSet = DevSaveOverride.IsPending;
            DevSaveOverride.Clear();
            var isPendingAfterClear = DevSaveOverride.IsPending;

            Assert.IsTrue(isPendingAfterSet);
            Assert.IsFalse(isPendingAfterClear);
        }

        [Test]
        public void Set_Empty_Throws()
        {
            Assert.Throws<ArgumentException>(() => DevSaveOverride.Set(string.Empty));
        }

        // A whole seeded load and save, as the bootstrap makes them: every
        // read and write goes to the seeded store, under the save key, and
        // the saved text changes there and nowhere else.
        [Test]
        public void SeededLoadAndSave_ChangesTheTextInMemoryOnly()
        {
            var rules = AssetDatabase.LoadAssetAtPath<MetaConfig>(MetaConfigPath).ToRules();
            var codec = new JsonSaveCodec();
            var seed = SaveData.CreateDefault(rules);
            var seedText = codec.Encode(seed);
            DevSaveOverride.Set(seedText);
            var recording = new RecordingSaveStore(DevSaveOverride.TakeStore());
            var repository = new SaveRepository(recording, codec, rules);

            var load = repository.Load();
            load.Data.Sound.IsOn = !seed.Sound.IsOn;
            repository.Save(load.Data);
            recording.Inner.TryLoad(SaveRepository.SaveKey, out var savedText);
            var freshStore = new SeededSaveStore(seedText);
            freshStore.TryLoad(SaveRepository.SaveKey, out var freshText);
            var isReread = codec.TryDecode(savedText, rules, out var reread, out _, out _);

            Assert.IsInstanceOf<SeededSaveStore>(recording.Inner);
            Assert.AreEqual(SaveLoadOutcome.Loaded, load.Outcome);
            CollectionAssert.AreEqual(new[] { "load " + SaveRepository.SaveKey, "save " + SaveRepository.SaveKey }, recording.Calls);
            Assert.AreNotEqual(seedText, savedText, "the save changed the seeded store's text");
            Assert.IsTrue(isReread);
            Assert.AreEqual(!seed.Sound.IsOn, reread.Sound.IsOn);
            Assert.AreEqual(seedText, freshText, "a new store from the same seed starts from the seed again");
        }

        /// <summary>Records every call it passes on to the store it wraps.</summary>
        private sealed class RecordingSaveStore : ISaveStore
        {
            private readonly List<string> calls = new List<string>();

            public RecordingSaveStore(ISaveStore inner)
            {
                Inner = inner;
            }

            public ISaveStore Inner { get; }

            public IReadOnlyList<string> Calls => calls;

            public bool TryLoad(string key, out string value)
            {
                calls.Add("load " + key);
                return Inner.TryLoad(key, out value);
            }

            public void Save(string key, string value)
            {
                calls.Add("save " + key);
                Inner.Save(key, value);
            }
        }
    }
}
