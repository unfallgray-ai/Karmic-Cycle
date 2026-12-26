#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Causality;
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
    public sealed class InteractionTests
    {
        private const string PathName = "Assets/KarmicCycle/Scenes/InteractionLab.unity";
        private MovementLab lab;
        private LocalSaves store;
        private string folder;

        [UnitySetUp]
        public IEnumerator Start()
        {
            folder = Path.Combine(Application.temporaryCachePath, "Interaction-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            store = new LocalSaves(folder,"InteractionLab");
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PathName, new LoadSceneParameters(LoadSceneMode.Additive));
            lab = SceneManager.GetSceneByPath(PathName).GetRootGameObjects()[0].GetComponent<MovementLab>();
            lab.ReadKeyboard = false;
            lab.UseSaveDirectory(folder);
        }

        [UnityTearDown]
        public IEnumerator End()
        {
            yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(PathName));
            foreach (var file in Directory.GetFiles(folder)) File.Delete(file);
            Directory.Delete(folder);
        }

        [UnityTest]
        public IEnumerator SwitchingAndCancellingDoesNotSelectLeave()
        {
            var traveller = lab.Target;
            Assert.That(traveller.Role, Is.EqualTo(Role.Traveller));
            Assert.That(lab.OpenDialogue(), Is.True);
            yield return null;
            lab.CloseDialogue();
            Assert.That(traveller.Decision, Is.EqualTo(Decision.Undecided));
            lab.CycleTarget();
            Assert.That(lab.Target.Role, Is.EqualTo(Role.Herbalist));
            Assert.That(lab.OpenDialogue(), Is.True);
            Assert.That(lab.Choose(Interaction.GiveFood), Is.False);
            lab.CloseDialogue();
            var actor = lab.transform.Find("Herbalist");
            lab.Game.AdvanceTime(1950);
            lab.Tick(Vector2.zero,false,0,0);
            Assert.That(actor.position.z, Is.EqualTo(-2.6f).Within(.001f));
            Assert.That(actor.forward.z, Is.LessThan(0));
            Assert.That(lab.Target, Is.SameAs(traveller));
            lab.Game.AdvanceTime(10*3600);
            lab.Tick(Vector2.zero,false,0,0);
            Assert.That(actor.forward.z, Is.GreaterThan(0));
        }

        [TestCase(Interaction.Help)]
        [TestCase(Interaction.Leave)]
        public void BranchAndGiftSurviveDiskReload(Interaction choice)
        {
            var actor = lab.Target.Key;
            var ration = lab.Game.World.Inventory.Items.Single(i => i.Spec == ItemSpec.Food);
            Assert.That(lab.Transfer(ration, Place.Basket, 3), Is.True);
            Assert.That(lab.OpenDialogue(), Is.True);
            Assert.That(lab.Choose(choice), Is.True);
            Assert.That(lab.Choose(Interaction.GiveFood), Is.True);
            var gift = lab.Target.Gift.Id;
            lab.SaveTo(store, "manual-1");
            lab.LoadFrom(store, "manual-1");
            Assert.That(lab.Talking, Is.False);
            Assert.That(lab.Target.Key, Is.EqualTo(actor));
            Assert.That(lab.Target.Gift.Id, Is.EqualTo(gift));
            Assert.That(lab.Target.Freed, Is.EqualTo(choice == Interaction.Help));
            Assert.That(lab.transform.Find("Fallen log").gameObject.activeSelf, Is.EqualTo(choice == Interaction.Leave));
            lab.OpenDialogue();
            Assert.That(lab.Choose(Interaction.GiveFood), Is.False);
            Assert.That(lab.Game.World.Inventory.Items.Single(i => i.Spec == ItemSpec.Food).Count, Is.EqualTo(2));
            Assert.That(lab.Game.World.CharacterCount, Is.EqualTo(3));
            Assert.Throws<NotSupportedException>(() => lab.LoadFrom(new LocalSaves(folder,"MovementLab"), "manual-1"));
        }

        [TestCase(Interaction.Help)]
        [TestCase(Interaction.Leave)]
        public void PracticeAndReturnSurviveDiskReload(Interaction choice)
        {
            var person = lab.Target.Key;
            lab.OpenDialogue();
            lab.Choose(choice);
            lab.CloseDialogue();
            Assert.That(lab.StartTrial(), Is.False);
            lab.Tick(Vector2.down, true, 0, .5f);
            Assert.That(lab.StartTrial(), Is.True);
            lab.Game.AdvanceTime(1800);
            lab.SaveTo(store, "manual-1");
            lab.LoadFrom(store, "manual-1");
            lab.Game.AdvanceTime(1800);
            Assert.That(lab.Game.World.Journal.Has(person,FactKind.PracticeFinished), Is.True);
            Assert.That(lab.Game.World.Journal.Has(person,FactKind.ShortcutLearned), Is.False);
            lab.Tick(Vector2.up, true, 0, .5f);
            if (!lab.Target.Key.Equals(person)) lab.CycleTarget();
            Assert.That(lab.OpenDialogue(), Is.True);
            var outcome = choice == Interaction.Help ? FactKind.ShortcutLearned : FactKind.Recognized;
            var id = lab.Game.World.Journal.Get(person,outcome).Id;
            lab.SaveTo(store,"manual-1");
            lab.LoadFrom(store,"manual-1");
            lab.OpenDialogue();
            Assert.That(lab.Game.World.Journal.Get(person,outcome).Id, Is.EqualTo(id));
            Assert.That(lab.Game.World.Journal.Has(person,FactKind.ShortcutLearned), Is.EqualTo(choice == Interaction.Help));
        }

        [Test]
        public void MovingOutOfRangeDismissesConversation()
        {
            lab.OpenDialogue();
            lab.Tick(Vector2.right,true,0,.65f);
            Assert.That(lab.Talking, Is.False);
            Assert.That(lab.Choose(Interaction.Help), Is.False);
        }
    }
}
#endif
