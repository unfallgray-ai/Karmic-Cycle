#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core;
using KarmicCycle.Persistence;
using KarmicCycle.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KarmicCycle.Tests
{
    public sealed class LocalSaveTests
    {
        private const string ScenePath = "Assets/KarmicCycle/Scenes/MovementLab.unity";
        private const string Slot = "manual-1";
        private MovementLab lab;
        private LocalSaves store;
        private string folder;
        private string FileName => store.FileFor(Slot);

        [UnitySetUp]
        public IEnumerator Setup()
        {
            folder = Path.Combine(Application.temporaryCachePath, "KC-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            store = new LocalSaves(folder, "MovementLab");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            lab = SceneManager.GetSceneByPath(ScenePath).GetRootGameObjects()[0].GetComponent<MovementLab>();
            lab.ReadKeyboard = false;
            lab.UseSaveDirectory(folder);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(ScenePath));
            foreach (var item in Directory.GetFiles(folder)) File.Delete(item);
            Directory.Delete(folder);
        }

        [UnityTest]
        public IEnumerator OpenInventoryFollowsTransfersAndCloses()
        {
            lab.ToggleInventory();
            yield return null;
            Assert.That(lab.InventoryOpen, Is.True);
            var item = lab.Game.World.Inventory.Items.Single(i => i.Spec == ItemSpec.Sword);
            Assert.That(lab.Transfer(item, Place.Basket, 1), Is.True);
            Assert.That(lab.Transfer(item, Place.Hand, 1), Is.True);
            yield return null;
            Assert.That(lab.Motor.transform.Find("Wooden sword").gameObject.activeInHierarchy, Is.True);
            Assert.That(lab.Transfer(item, Place.Ground, 1), Is.True);
            yield return null;
            Assert.That(lab.Motor.transform.Find("Wooden sword").gameObject.activeInHierarchy, Is.False);
            Assert.That(lab.transform.Find("Ground items/Wooden sword"), Is.Not.Null);
            lab.ToggleInventory();
            Assert.That(lab.InventoryOpen, Is.False);
        }

        [Test]
        public void InventorySurvivesDiskRestoreWithoutReseeding()
        {
            var pack = lab.Game.World.Inventory;
            var sword = pack.Items.Single(i => i.Spec == ItemSpec.Sword);
            var food = pack.Items.Single(i => i.Spec == ItemSpec.Food);
            var herb = pack.Items.Single(i => i.Spec == ItemSpec.Herb);
            Assert.That(lab.Transfer(sword, Place.Basket, 1), Is.True);
            Assert.That(lab.Transfer(sword, Place.Hand, 1), Is.True);
            Assert.That(lab.Transfer(food, Place.Bag, 3), Is.True);
            for (int i = 0; i < 3; i++) Assert.That(lab.Transfer(food, Place.Used, 1), Is.True);
            Assert.That(lab.Transfer(herb, Place.Basket, 4), Is.True);
            var batch = pack.Items.Single(i => i.Location == Place.Basket);
            Assert.That(lab.Transfer(batch, Place.Ground, 2), Is.True);
            lab.SaveTo(store, Slot);
            lab.LoadFrom(store, Slot);
            var loaded = lab.Game.World.Inventory;
            Assert.That(loaded.Items.Single(i => i.Location == Place.Hand).Id, Is.EqualTo(sword.Id));
            Assert.That(loaded.Items.Single(i => i.Location == Place.Basket).Id, Is.EqualTo(batch.Id));
            Assert.That(loaded.Items.Count(i => i.Spec == ItemSpec.Food), Is.Zero);
            Assert.That(loaded.MealsUsed, Is.EqualTo(3));
            Assert.That(loaded.Items.Where(i => i.Spec == ItemSpec.Herb).Sum(i => i.Count), Is.EqualTo(6));
            Assert.That(loaded.Items.Single(i => i.Id == batch.Id).Quality, Is.EqualTo(Grade.Fine));
            Assert.That(lab.Transfer(sword, Place.Basket, 1), Is.False);
        }

        [Test]
        public void PreInventoryWorldGetsOneSetOfPracticeSupplies()
        {
            var old = store.Capture(Slot, lab.Game, Vector3.zero, Vector2.right, 1);
            old.World.Version = 2;
            old.World.Inventory = null;
            store.Write(old);
            lab.LoadFrom(store, Slot);
            Assert.That(lab.Game.World.Inventory.Items.Count(), Is.EqualTo(4));
            lab.SaveTo(store, Slot);
            lab.LoadFrom(store, Slot);
            Assert.That(lab.Game.World.Inventory.Items.Count(), Is.EqualTo(4));
        }

        [Test]
        public void SaveRestoresPoseTimeLifeAndPendingDeadline()
        {
            var before = lab.Game;
            var player = lab.Motor.Key;
            before.TrackLife(player, 20, 5, 1000);
            lab.Tick(Vector2.right, true, 2, .2f);
            var foot = lab.Motor.transform.position;
            var time = before.World.Clock.Seconds;
            before.Schedule("pending", time + 5, true);
            before.Pause();
            lab.SaveTo(store, Slot);
            before.Resume();
            lab.Tick(Vector2.down, false, -3, .3f);
            lab.SaveTo(store, LocalSaves.Manual(2));
            Assert.That(lab.LoadFrom(store, Slot), Is.False);
            Assert.That(before.State, Is.EqualTo(SessionState.Stopped));
            Assert.That(lab.Game.State, Is.EqualTo(SessionState.Running));
            Assert.That(lab.Motor.Key, Is.EqualTo(player));
            Assert.That(Vector3.Distance(lab.Motor.transform.position, foot), Is.LessThan(.001f));
            Assert.That(lab.Motor.Facing, Is.EqualTo(Vector2.right));
            Assert.That(lab.Rig.Zoom, Is.EqualTo(1.2f).Within(.001f));
            Assert.That(lab.Game.World.Clock.Seconds, Is.EqualTo(time));
            Assert.That(lab.Game.World.Clock.Life(player).AgeSeconds, Is.EqualTo(32));
            Assert.That(lab.Game.AdvanceTime(100).Elapsed, Is.EqualTo(5));
            lab.LoadFrom(store, LocalSaves.Manual(2));
            Assert.That(lab.Game.World.Clock.HasSettled("pending"), Is.True);
        }

        [Test]
        public void TimedAndCheckpointSavesRotatePerWorld()
        {
            lab.CheckAutoSave(59, false);
            Assert.That(store.AutoSlots(), Is.Empty);
            lab.Game.Pause();
            lab.CheckAutoSave(30, true);
            Assert.That(store.AutoSlots(), Is.Empty);
            lab.Game.Resume();
            lab.CheckAutoSave(1, false);
            string id = LocalSaves.Auto(lab.Game.World.Id);
            CollectionAssert.AreEqual(new[] { id }, store.AutoSlots());
            lab.Game.AdvanceTime(100);
            lab.CheckAutoSave(0, true);
            Assert.That(File.Exists(store.FileFor(id) + ".bak"), Is.True);
            using var other = new GameSession();
            other.StartNew("test.hero");
            store.Write(store.Capture(LocalSaves.Auto(other.World.Id), other, Vector3.zero, Vector2.right, 1));
            Assert.That(store.AutoSlots().Length, Is.EqualTo(2));
        }

        [TestCase("missing")]
        [TestCase("truncated")]
        [TestCase("checksum")]
        public void BackupRecoversLastValidGeneration(string damage)
        {
            lab.SaveTo(store, Slot);
            lab.Game.AdvanceTime(20);
            lab.SaveTo(store, Slot);
            decimal expected = lab.Game.World.Clock.Seconds;
            lab.Game.AdvanceTime(30);
            lab.SaveTo(store, Slot);
            if (damage == "missing") File.Delete(FileName);
            else if (damage == "truncated") File.WriteAllText(FileName, "partial");
            else
            {
                var bytes = File.ReadAllBytes(FileName);
                bytes[bytes.Length - 2] ^= 1;
                File.WriteAllBytes(FileName, bytes);
            }
            Assert.That(lab.LoadFrom(store, Slot), Is.True);
            Assert.That(lab.Game.World.Clock.Seconds, Is.EqualTo(expected));
            lab.SaveTo(store, Slot);
            Assert.That(lab.LoadFrom(store, Slot), Is.False);
            Assert.That(File.Exists(FileName + ".bak"), Is.True);
        }

        [Test]
        public void InvalidCandidateAndOrphanTemporaryFileNeverReplaceGoodSave()
        {
            lab.SaveTo(store, Slot);
            var bytes = File.ReadAllBytes(FileName);
            File.WriteAllText(FileName + ".interrupted.tmp", "partial");
            var bad = store.Capture(Slot, lab.Game, Vector3.zero, Vector2.down, 1);
            bad.World.Clock.Rate = 0;
            Assert.Throws<InvalidDataException>(() => store.Write(bad));
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(FileName));
            Assert.That(lab.LoadFrom(store, Slot), Is.False);
        }

        [Test]
        public void UnknownVersionIsNeverReplacedOrSilentlyRolledBack()
        {
            lab.SaveTo(store, Slot);
            lab.SaveTo(store, Slot);
            File.WriteAllText(FileName, "KarmicCycle/999\nnew");
            var old = lab.Game;
            Assert.Throws<NotSupportedException>(() => lab.LoadFrom(store, Slot));
            Assert.Throws<NotSupportedException>(() => lab.SaveTo(store, Slot));
            Assert.That(File.ReadAllText(FileName), Is.EqualTo("KarmicCycle/999\nnew"));
            Assert.That(lab.Game, Is.SameAs(old));
        }

        [Test]
        public void BadOwnershipAndSlotTraversalAreRejected()
        {
            Assert.Throws<ArgumentException>(() => store.FileFor("../outside"));
            var record = store.Capture(Slot, lab.Game, Vector3.zero, Vector2.down, 1);
            record.Mode = "Hardcore";
            Assert.Throws<NotSupportedException>(() => store.Write(record));
            record.Mode = "Normal";
            record.PlayerId = Guid.NewGuid().ToString("N");
            Assert.Throws<NotSupportedException>(() => store.Write(record));
            lab.SaveTo(store, Slot);
            File.Copy(FileName, store.FileFor("manual-3"));
            Assert.Throws<NotSupportedException>(() => lab.LoadFrom(store, "manual-3"));
        }

        [TestCase(5)]
        [TestCase(50)]
        public void InvalidFootDoesNotTouchLiveWorld(float x)
        {
            var old = lab.Game;
            store.Write(store.Capture(Slot, old, Vector3.right * x, Vector2.left, 1));
            Assert.Throws<InvalidDataException>(() => lab.LoadFrom(store, Slot));
            Assert.That(lab.Game, Is.SameAs(old));
            Assert.That(old.State, Is.EqualTo(SessionState.Running));
        }

        [Test]
        public void BothCopiesDamagedLeaveSessionAndFilesIntact()
        {
            lab.SaveTo(store, Slot);
            lab.SaveTo(store, Slot);
            File.WriteAllText(FileName, "bad");
            File.WriteAllText(FileName + ".bak", "bad2");
            var old = lab.Game;
            Assert.Throws<InvalidDataException>(() => lab.LoadFrom(store, Slot));
            Assert.Throws<InvalidDataException>(() => lab.SaveTo(store, Slot));
            Assert.That(lab.Game, Is.SameAs(old));
            Assert.That(File.ReadAllText(FileName + ".bak"), Is.EqualTo("bad2"));
        }

        [Test]
        public void WrongVersionWithRealClockCannotBeMigratedAsEmpty()
        {
            var record = store.Capture(Slot, lab.Game, Vector3.zero, Vector2.right, 1);
            record.World.Version = 1;
            record.World.Inventory = null;
            Assert.Throws<InvalidDataException>(() => store.Write(record));
            Assert.That(File.Exists(FileName), Is.False);
        }

        [Test]
        public void UnwritableDestinationPreservesExistingSaveAndSession()
        {
            lab.SaveTo(store, Slot);
            var original = File.ReadAllBytes(FileName);
            var blocked = new LocalSaves(FileName, "MovementLab");
            var game = lab.Game;
            Assert.Catch<IOException>(() => lab.SaveTo(blocked, Slot));
            CollectionAssert.AreEqual(original, File.ReadAllBytes(FileName));
            Assert.That(lab.Game, Is.SameAs(game));
        }

        [Test]
        public void LegacySnapshotMigratesOnlyOnExplicitWrite()
        {
            var legacy = store.Capture(Slot, lab.Game, Vector3.zero, Vector2.right, 1);
            legacy.World.Version = 1;
            legacy.World.Inventory = null;
            legacy.World.Clock = null;
            store.Write(legacy);
            var original = File.ReadAllBytes(FileName);
            lab.LoadFrom(store, Slot);
            Assert.That(lab.Game.World.Clock.Seconds, Is.Zero);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(FileName));
            lab.SaveTo(store, Slot);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(FileName + ".bak"));
        }
    }
}
#endif
