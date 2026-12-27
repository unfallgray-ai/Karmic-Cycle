#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using KarmicCycle.Core.Data;
using KarmicCycle.Persistence;
using KarmicCycle.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KarmicCycle.Tests
{
    public sealed class RuntimeContentTests
    {
        [UnityTest]
        public IEnumerator GameWorldHasIndependentEntryAndRestoresConfiguredRules()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(GameBootstrap.World,
                new LoadSceneParameters(LoadSceneMode.Additive));
            var scene = SceneManager.GetSceneByPath(GameBootstrap.World);
            var runtime = scene.GetRootGameObjects()[0].GetComponent<JourneyRuntime>();
            runtime.ReadKeyboard = false;
            var folder = Path.Combine(Application.temporaryCachePath, "Journey-" + Guid.NewGuid().ToString("N"));
            var store = new LocalSaves(folder, "Journey-" + runtime.Profile.MapId);
            runtime.UseSaveDirectory(folder);
            try
            {
                Assert.That(runtime, Is.Not.InstanceOf<MovementLab>());
                Assert.That(runtime.JourneyMenu, Is.True);
                runtime.BeginJourney();
                var first = runtime.Game.World;
                Assert.That(first.Player.DefinitionId, Is.EqualTo(runtime.Profile.HeroId));
                Assert.That(first.Inventory.Items, Is.Empty);
                Assert.That(runtime.Motor.transform.position, Is.EqualTo(runtime.StartFoot));
                Assert.That(first.Capture().Version, Is.EqualTo(WorldSnapshot.ConfiguredVersion));
                runtime.SaveTo(store, LocalSaves.Manual(1));
                runtime.BeginJourney();
                Assert.That(runtime.Game.World.Id, Is.Not.EqualTo(first.Id));
                runtime.LoadSelected(false);
                Assert.That(runtime.Game.World.Id, Is.EqualTo(first.Id));
                Assert.That(runtime.Game.World.Battle.Rules, Is.EqualTo(runtime.Profile.Rules));
                Assert.Throws<NotSupportedException>(() =>
                    new LocalSaves(folder, "FirstJourney").Load(LocalSaves.Manual(1), out _));
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                    Directory.Delete(folder);
                }
                SceneManager.UnloadSceneAsync(scene);
            }
            yield return null;
        }

        [Test]
        public void MapAnchorsTranslateTogether()
        {
            var root = new GameObject("Map");
            try
            {
                var map = root.AddComponent<JourneyMap>();
                Assert.Throws<ArgumentException>(map.Validate);
                map.CampAnchor = new GameObject("Camp").transform;
                map.CampAnchor.SetParent(root.transform);
                map.CampAnchor.localPosition = new Vector3(8,0,8);
                map.Entry = new GameObject("Entry").transform;
                map.Entry.SetParent(root.transform);
                map.Entry.localPosition = new Vector3(9,0,6);
                var camp = new Vector3(-3,0,-3);
                Assert.That(map.Place(camp), Is.EqualTo(new Vector3(-2,0,-5)));
                Assert.That(map.CampAnchor.position, Is.EqualTo(camp));
                map.Entry.position = new Vector3(100,0,0);
                Assert.Throws<ArgumentException>(() => map.Place(camp));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
#endif
