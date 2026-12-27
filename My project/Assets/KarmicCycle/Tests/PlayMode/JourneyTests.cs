#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using KarmicCycle.Core.Causality;
using KarmicCycle.Core.Combat;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;
using KarmicCycle.Persistence;
using KarmicCycle.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KarmicCycle.Tests
{
    public sealed class JourneyTests
    {
        private const string ScenePath = "Assets/KarmicCycle/Scenes/FirstJourney.unity";
        private MovementLab lab;
        private LocalSaves store;
        private string directory;
        private BattleData State => lab.Game.World.Battle.Capture();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            directory = Path.Combine(Application.temporaryCachePath,"Fight-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            store = new LocalSaves(directory,"FirstJourney");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Additive));
            lab = SceneManager.GetSceneByPath(ScenePath).GetRootGameObjects()[0].GetComponent<MovementLab>();
            lab.ReadKeyboard = false;
            lab.UseSaveDirectory(directory);
        }

        [UnityTearDown]
        public IEnumerator End()
        {
            yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(ScenePath));
            foreach (var file in Directory.GetFiles(directory)) File.Delete(file);
            Directory.Delete(directory);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void EmptySlotKeepsTitleThenLoadEntersSelectedWorld(bool automatic)
        {
            var world = lab.Game.World.Id;
            lab.LoadSelected(automatic);
            Assert.That(lab.JourneyMenu,Is.True);
            Assert.That(lab.Game.World.Id,Is.EqualTo(world));
            Assert.That(Directory.GetFiles(directory),Is.Empty);

            lab.BeginJourney();
            Walk(Vector2.up,46);
            lab.SaveTo(store,automatic ? LocalSaves.Auto(world) : LocalSaves.Manual(1));
            lab.BeginJourney();
            Assert.That(lab.Game.World.Id,Is.Not.EqualTo(world));
            lab.LoadSelected(automatic);
            Assert.That(lab.Game.World.Id,Is.EqualTo(world));
            Assert.That(lab.Target.Role,Is.EqualTo(Role.Traveller));
            Assert.That(lab.JourneyMenu,Is.False);
        }

        [Test]
        public void MenuCanLoadManualBackupWhenPrimaryIsMissing()
        {
            var world = lab.Game.World.Id;
            var slot = LocalSaves.Manual(1);
            lab.BeginJourney();
            lab.SaveTo(store,slot);
            File.Move(store.FileFor(slot),store.FileFor(slot)+".bak");
            lab.BeginJourney();
            lab.LoadSelected(false);
            Assert.That(lab.Game.World.Id,Is.EqualTo(world));
        }

        private void Walk(Vector2 direction, int frames)
        {
            for (int i=0; i<frames; i++) lab.Tick(direction,true,0,1f/60);
        }

        private void Fight(int expected)
        {
            Walk(Vector2.up,30);
            int wins = State.Victories;
            int hits = 0;
            for (int i=0; i<180 && State.Victories==wins; i++)
            {
                int before = State.EnemyHealth;
                lab.CombatStep(CombatInput.Attack,1f/60);
                if (State.EnemyHealth < before) hits++;
            }
            Assert.That(State.Victories,Is.EqualTo(wins+1));
            Assert.That(hits,Is.EqualTo(expected));
        }

        [TestCase(Interaction.Help)]
        [TestCase(Interaction.Leave)]
        public void RoundTripAtSixtyHz(Interaction choice)
        {
            Assert.That(lab.JourneyMenu,Is.True);
            lab.BeginJourney();
            var first = lab.Game.World.Id;
            Assert.That(lab.Motor.transform.position,Is.EqualTo(new Vector3(-3,0,-3)));
            Assert.That(lab.StartTrial(),Is.False);
            Walk(Vector2.up,46);
            Assert.That(lab.Target.Role,Is.EqualTo(Role.Traveller));
            Assert.That(lab.OpenDialogue() && lab.Choose(choice),Is.True);
            var key = lab.Target.Key;
            lab.CloseDialogue();
            lab.SaveTo(store,"manual-2");
            lab.LoadFrom(store,"manual-2");
            Assert.That(lab.Game.World.Npcs.Find(key).Freed,Is.EqualTo(choice==Interaction.Help));
            Assert.That(lab.Game.World.Journal.Has(key,FactKind.ShortcutLearned),Is.False);
            Fight(3);
            var herb = lab.Game.World.Inventory.Items.Single(i=>i.Spec==ItemSpec.SpiritHerb);
            Assert.That(lab.Transfer(herb,Place.Basket,1),Is.True);
            lab.SaveTo(store,"manual-3");
            lab.LoadFrom(store,"manual-3");
            Assert.That(lab.Game.World.Battle.Power,Is.EqualTo(10));
            Assert.That(lab.Game.World.Inventory.Items.Single(i=>i.Spec==ItemSpec.SpiritHerb).Location,Is.EqualTo(Place.Basket));
            Walk(Vector2.down,76);
            Assert.That(lab.StartTrial(),Is.True);
            lab.Game.AdvanceTime(3600);
            Walk(Vector2.up,46);
            Assert.That(lab.OpenDialogue(),Is.True);
            Assert.That(lab.Game.World.Journal.Has(key,FactKind.ShortcutLearned),Is.EqualTo(choice==Interaction.Help));
            lab.CloseDialogue();
            Assert.That(lab.JourneyComplete,Is.False);
            Fight(2);
            Assert.That(lab.JourneyComplete,Is.True);
            lab.SaveTo(store,"manual-1");
            lab.ToggleInventory();
            lab.BeginJourney();
            Assert.That(lab.InventoryOpen || lab.JourneyComplete || lab.Talking || lab.JourneyMenu,Is.False);
            Assert.That(lab.Game.World.Id,Is.Not.EqualTo(first));
            Assert.That(lab.Game.World.Journal.History,Is.Empty);
            Assert.That(State.Stage,Is.EqualTo(Training.Mortal));
            Assert.That(State.Victories,Is.Zero);
            Assert.That(lab.Game.World.Inventory.Items.Any(i=>i.Spec==ItemSpec.SpiritHerb),Is.False);
            lab.LoadFrom(store,"manual-1");
            lab.LoadFrom(store,"manual-1");
            Assert.That(lab.Game.World.Battle.Power,Is.EqualTo(15));
            Assert.That(lab.Game.World.Inventory.Items.Any(i=>i.Spec==ItemSpec.SpiritHerb),Is.False);
            Assert.That(lab.Game.World.Journal.History.Count(f=>f.Kind==FactKind.ShortcutLearned),Is.EqualTo(choice==Interaction.Help ? 1 : 0));
            Assert.That(lab.JourneyComplete,Is.True);
            Assert.That(lab.Game.World.Id,Is.EqualTo(first));
            Assert.That(lab.Game.World.Journal.Has(key,FactKind.ShortcutLearned),Is.EqualTo(choice==Interaction.Help));
        }

        [Test]
        public void GeneratedSurfacesUseBundledShader()
        {
            lab.BeginJourney();
            var surfaces = lab.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(surfaces,Is.Not.Empty);
            foreach (var surface in surfaces)
                Assert.That(surface.sharedMaterial.shader.name,Is.EqualTo("KarmicCycle/Prototype"),surface.name);
        }

        [Test]
        public void NewWorldResetsCameraPauseAndTarget()
        {
            lab.BeginJourney();
            lab.Tick(Vector2.up,true,3,.77f);
            Assert.That(lab.OpenDialogue(),Is.True);
            lab.CloseDialogue();
            lab.Game.Pause();
            lab.BeginJourney();
            Assert.That(lab.Rig.Zoom,Is.EqualTo(1));
            Assert.That(lab.Target,Is.Null);
            Assert.That(lab.Game.State,Is.EqualTo(Core.SessionState.Running));
            Assert.That(store.AutoSlots(),Has.Length.EqualTo(1));
        }
    }
}
#endif
