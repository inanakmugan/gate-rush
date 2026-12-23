using System;
using System.Collections.Generic;
using GateRush.Meta;
using GateRush.Runtime;
using GateRush.Serialization;
using NUnit.Framework;

namespace GateRush.Tests
{
    /// <summary>
    /// Covers Module 52's <see cref="LocalStorageSaveStore"/> over a browser
    /// storage of the test's own: what it holds comes first, a refused write
    /// goes to the fallback, and the newer copy is the one read back, for each
    /// key on its own.
    /// </summary>
    public class LocalStorageSaveStoreTests
    {
        private const string Key = "save";
        private const string OtherKey = "backup";
        private const string Old = "old text";
        private const string New = "new text";

        private FakeBrowser browser;
        private MemorySaveStore fallback;
        private List<string> warnings;
        private LocalStorageSaveStore store;

        [SetUp]
        public void SetUp()
        {
            browser = new FakeBrowser();
            fallback = new MemorySaveStore();
            warnings = new List<string>();
            store = new LocalStorageSaveStore(browser, fallback, warnings.Add);
        }

        [Test]
        public void Save_BrowserAccepts_IsReadBackFromItAndTheFallbackIsNotWritten()
        {
            store.Save(Key, New);

            Assert.AreEqual(New, Load(Key));
            Assert.AreEqual(New, browser.Values[Key]);
            CollectionAssert.IsEmpty(fallback.SavedKeys);
            CollectionAssert.IsEmpty(warnings);
        }

        [Test]
        public void TryLoad_NeitherHoldsTheKey_IsFalse()
        {
            var isFound = store.TryLoad(Key, out var value);

            Assert.IsFalse(isFound);
            Assert.IsNull(value);
        }

        [Test]
        public void TryLoad_OnlyTheFallbackHoldsTheKey_ReadsTheOlderSave()
        {
            // A save from before the module lies in PlayerPrefs alone.
            fallback.Seed(Key, Old);

            Assert.AreEqual(Old, Load(Key));
        }

        [Test]
        public void TryLoad_ReadThrows_CountsAsNotHeld()
        {
            browser.Values[Key] = New;
            browser.ThrowsOnRead = true;
            fallback.Seed(Key, Old);

            Assert.AreEqual(Old, Load(Key));
        }

        [Test]
        public void SaveAndTryLoad_BrowserHasNoStorage_WorkOnTheFallback()
        {
            browser.RefusesWrites = true;
            browser.RefusesRemovals = true;
            browser.ThrowsOnRead = true;

            store.Save(Key, New);

            Assert.AreEqual(New, Load(Key));
        }

        [Test]
        public void Save_Refused_RemovesTheOlderCopyAndReadsTheNewerOne()
        {
            store.Save(Key, Old);
            browser.RefusesWrites = true;

            store.Save(Key, New);

            Assert.AreEqual(New, Load(Key));
            Assert.IsFalse(browser.Values.ContainsKey(Key));
        }

        [Test]
        public void Save_WriteThrows_CountsAsRefused()
        {
            store.Save(Key, Old);
            browser.ThrowsOnWrite = true;

            store.Save(Key, New);

            Assert.AreEqual(New, Load(Key));
        }

        [Test]
        public void Save_RefusedAndTheOlderCopyCannotBeRemoved_StillReadsTheNewerOne()
        {
            store.Save(Key, Old);
            browser.RefusesWrites = true;
            browser.RefusesRemovals = true;

            store.Save(Key, New);

            Assert.AreEqual(Old, browser.Values[Key], "the older copy is still there");
            Assert.AreEqual(New, Load(Key));
            Assert.AreEqual(New, LoadInANewSession(Key), "the marker outlives the store");
        }

        [Test]
        public void Save_AcceptedAfterARefusedOne_ReadsTheBrowsersCopyAgain()
        {
            store.Save(Key, Old);
            browser.RefusesWrites = true;
            browser.RefusesRemovals = true;
            store.Save(Key, New);
            browser.RefusesWrites = false;
            const string newest = "newest text";

            store.Save(Key, newest);

            Assert.AreEqual(newest, Load(Key));
            Assert.AreEqual(newest, LoadInANewSession(Key));
        }

        [Test]
        public void Save_TwoKeysOnlyOneRefused_EachReadsItsOwnNewestCopy()
        {
            // The fallback holds an older text of both, so a marker kept once
            // for all keys would bring the wrong one back.
            fallback.Seed(OtherKey, "older text of the other key");
            store.Save(Key, Old);
            store.Save(OtherKey, Old);
            browser.RefusesRemovals = true;
            browser.RefusedKey = Key;

            store.Save(Key, New);
            store.Save(OtherKey, New);

            Assert.AreEqual(New, LoadInANewSession(Key), "the refused key reads the fallback");
            Assert.AreEqual(New, browser.Values[OtherKey]);
            Assert.AreEqual(New, LoadInANewSession(OtherKey), "the accepted key reads the browser");
        }

        [Test]
        public void Save_FallbackThrowsToo_ThrowsAndTheOlderCopyIsStillRead()
        {
            store.Save(Key, Old);
            browser.RefusesWrites = true;
            fallback.FailsSaves = true;

            Assert.Throws<InvalidOperationException>(() => store.Save(Key, New));

            Assert.AreEqual(Old, Load(Key));
        }

        [Test]
        public void Save_RefusedTwice_WarnsOnce()
        {
            browser.RefusesWrites = true;

            store.Save(Key, Old);
            store.Save(Key, New);

            Assert.AreEqual(1, warnings.Count);
        }

        [Test]
        public void Repository_UnreadableSave_IsBackedUpInTheBrowserToo()
        {
            const string unreadable = "{\"formatVersion\":";
            browser.Values[SaveRepository.SaveKey] = unreadable;
            var repository = new SaveRepository(store, new JsonSaveCodec(), SaveFixture.Rules);
            var loaded = repository.Load().Data;

            repository.Save(loaded);

            Assert.AreEqual(unreadable, browser.Values[SaveRepository.BackupKeyPrefix]);
            Assert.AreNotEqual(unreadable, browser.Values[SaveRepository.SaveKey]);
        }

        private string Load(string key) => store.TryLoad(key, out var value) ? value : null;

        private string LoadInANewSession(string key) =>
            new LocalStorageSaveStore(browser, fallback, warnings.Add).TryLoad(key, out var value) ? value : null;

        /// <summary>A browser's storage that refuses, or throws, on request.</summary>
        private sealed class FakeBrowser : IBrowserStorage
        {
            public Dictionary<string, string> Values { get; } = new Dictionary<string, string>();

            public bool RefusesWrites { get; set; }

            public string RefusedKey { get; set; }

            public bool RefusesRemovals { get; set; }

            public bool ThrowsOnRead { get; set; }

            public bool ThrowsOnWrite { get; set; }

            public bool TryRead(string key, out string value)
            {
                if (ThrowsOnRead)
                {
                    throw new InvalidOperationException("The test's storage cannot be read.");
                }

                return Values.TryGetValue(key, out value);
            }

            public bool TryWrite(string key, string value)
            {
                if (ThrowsOnWrite)
                {
                    throw new InvalidOperationException("The test's storage cannot be written.");
                }

                if (RefusesWrites || key == RefusedKey)
                {
                    return false;
                }

                Values[key] = value;
                return true;
            }

            public bool TryRemove(string key)
            {
                if (RefusesRemovals)
                {
                    return false;
                }

                Values.Remove(key);
                return true;
            }
        }
    }
}
