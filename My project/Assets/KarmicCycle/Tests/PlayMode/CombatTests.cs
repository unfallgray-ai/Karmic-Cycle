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
    public sealed class CombatTests
    {
        private const string ScenePath = "Assets/KarmicCycle/Scenes/CombatLab.unity";
        private MovementLab lab;
        private LocalSaves store;
        private string directory;
        private BattleData State => lab.Game.World.Battle.Capture();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            directory = Path.Combine(Application.temporaryCachePath,"Fight-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            store = new LocalSaves(directory,"CombatLab");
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

        [TestCase(Interaction.Help)]
        [TestCase(Interaction.Leave)]
        public void FromChoiceThroughReloadAndRematch(Interaction choice)
        {
            var traveller = lab.Target.Key;
            Assert.That(lab.OpenDialogue(),Is.True);
            lab.Choose(choice);
            lab.CloseDialogue();
            lab.Tick(Vector2.up,true,0,.7f);
            Assert.That(State.Windup,Is.GreaterThan(0));
            lab.CombatStep(CombatInput.Attack,.01f);
            lab.SaveTo(store,"manual-1");
            lab.LoadFrom(store,"manual-1");
            Assert.That(State.EnemyHealth,Is.EqualTo(20));
            Assert.That(State.AttackDelay,Is.GreaterThan(0));
            lab.CombatStep(CombatInput.Attack,.46f);
            Assert.That(lab.CombatStep(CombatInput.Attack,.46f),Is.EqualTo(Impact.Victory));
            var herb = lab.Game.World.Inventory.Items.Single(i=>i.Spec==ItemSpec.SpiritHerb);
            Assert.That(lab.Transfer(herb,Place.Basket,1),Is.True);
            lab.Tick(Vector2.down,true,0,1);
            lab.Tick(Vector2.down,true,0,.47f);
            Assert.That(lab.StartTrial(),Is.True);
            var foot = lab.Motor.transform.position;
            lab.Tick(Vector2.up,true,0,.5f);
            Assert.That(lab.Motor.transform.position,Is.EqualTo(foot));
            lab.SaveTo(store,"manual-2");
            lab.LoadFrom(store,"manual-2");
            Assert.That(State.Stage,Is.EqualTo(Training.Meditating));
            lab.Game.AdvanceTime(3570);
            Assert.That(State.Stage,Is.EqualTo(Training.Initiated));
            Assert.That(lab.Game.World.Journal.Has(traveller,FactKind.ShortcutLearned),Is.False);
            lab.Tick(Vector2.up,true,0,.77f);
            if (lab.Target.Role != Role.Traveller) lab.CycleTarget();
            Assert.That(lab.OpenDialogue(),Is.True);
            Assert.That(lab.Game.World.Journal.Has(traveller,FactKind.ShortcutLearned),Is.EqualTo(choice==Interaction.Help));
            lab.CloseDialogue();
            lab.Tick(Vector2.up,true,0,.7f);
            lab.CombatStep(CombatInput.Attack,.01f);
            Assert.That(lab.CombatStep(CombatInput.Attack,.5f),Is.EqualTo(Impact.Victory));
            lab.SaveTo(store,"manual-3");
            lab.LoadFrom(store,"manual-3");
            Assert.That(State.Victories,Is.EqualTo(2));
            Assert.That(lab.Game.World.Inventory.Items.Any(i=>i.Spec==ItemSpec.SpiritHerb),Is.False);
        }

        [Test]
        public void ApproachAndHoldAttackAtSixtyFramesPerSecond()
        {
            lab.OpenDialogue();
            lab.Choose(Interaction.Help);
            lab.CloseDialogue();
            const float dt = 1f/60;
            for (int frame = 0; frame < 240 && State.Victories == 0; frame++)
            {
                lab.Tick(frame < 30 ? Vector2.up : Vector2.zero, true, 0, dt);
                if (frame >= 30) lab.CombatStep(CombatInput.Attack,0);
            }
            Assert.That(State.Victories,Is.EqualTo(1));
            Assert.That(State.Defeats,Is.Zero);
        }

        [Test]
        public void DefeatPreservesChoiceAndItems()
        {
            var person = lab.Target.Key;
            var food = lab.Game.World.Inventory.Items.Single(i=>i.Spec==ItemSpec.Food);
            lab.Transfer(food,Place.Bag,3);
            lab.OpenDialogue();
            lab.Choose(Interaction.Leave);
            lab.CloseDialogue();
            lab.Tick(Vector2.up,true,0,.7f);
            for (int i=0;i<20 && State.Defeats==0;i++) lab.CombatStep(CombatInput.None,.6f);
            Assert.That(State.Defeats,Is.EqualTo(1));
            Assert.That(State.Health,Is.EqualTo(60));
            Assert.That(lab.Motor.transform.position,Is.EqualTo(new Vector3(-3,0,-3)));
            Assert.That(lab.Game.World.Npcs.Find(person).Decision,Is.EqualTo(Decision.Left));
            Assert.That(food.Location,Is.EqualTo(Place.Bag));
            Assert.That(food.Count,Is.EqualTo(3));
        }
    }
}
#endif
