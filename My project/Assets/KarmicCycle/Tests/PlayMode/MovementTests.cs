#if UNITY_EDITOR
using System.Collections;
using KarmicCycle.Core;
using KarmicCycle.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KarmicCycle.Tests
{
    public sealed class MovementTests
    {
        private MovementLab lab;
        private Vector3 Foot => lab.Motor.transform.position;
        private const string Path = "Assets/KarmicCycle/Scenes/MovementLab.unity";

        [UnitySetUp]
        public IEnumerator Setup()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Path,
                new LoadSceneParameters(LoadSceneMode.Additive));
            lab = SceneManager.GetSceneByPath(Path).GetRootGameObjects()[0].GetComponent<MovementLab>();
            lab.ReadKeyboard = false;
            Assert.That(lab.Motor.Key, Is.EqualTo(lab.Game.World.Player.Key));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            var game = lab.Game;
            yield return SceneManager.UnloadSceneAsync(SceneManager.GetSceneByPath(Path));
            Assert.That(game.State, Is.EqualTo(SessionState.Stopped));
        }

        [Test]
        public void UnityJsonPreservesClockAcrossEraAndPendingDeadline()
        {
            var game = lab.Game;
            var player = game.World.Player.Key;
            game.TrackLife(player, 10, 3, null);
            var span = Core.Chronology.WorldCalendar.Years(Core.Chronology.WorldCalendar.Era);
            game.Schedule("past", game.World.Clock.Seconds + 1);
            game.Schedule("pending", game.World.Clock.Seconds + span + 1, true);
            game.AdvanceTime(span);
            var json = JsonUtility.ToJson(game.World.Capture());
            using var restored = new GameSession();
            restored.Restore(JsonUtility.FromJson<Core.Data.WorldSnapshot>(json));
            var clock = restored.World.Clock;
            Assert.That(clock.Date.EraIndex, Is.EqualTo(1));
            Assert.That(clock.HasSettled("past"), Is.True);
            Assert.That(clock.Life(player).AgeSeconds, Is.EqualTo(span + 10));
            Assert.That(restored.AdvanceTime(10).Elapsed, Is.EqualTo(1));
            Assert.That(clock.HasSettled("pending"), Is.True);
        }

        [Test]
        public void LabClockDrivesSunAndFreezesDuringPause()
        {
            var clock = lab.Game.World.Clock;
            var sun = lab.transform.Find("Sun").GetComponent<Light>();
            var initial = clock.Seconds;
            float morning = sun.intensity;
            lab.Game.SetTimeRate(3600);
            lab.Tick(Vector2.zero, false, 0, 12);
            Assert.That(clock.Seconds - initial, Is.EqualTo(43200));
            Assert.That(sun.intensity, Is.LessThan(morning));
            lab.Game.Pause();
            lab.Tick(Vector2.up, true, 0, 10);
            Assert.That(clock.Seconds - initial, Is.EqualTo(43200));
            lab.Game.Resume();
            lab.Tick(Vector2.zero, false, 0, 1);
            Assert.That(clock.Seconds - initial, Is.EqualTo(46800));
        }

        [Test]
        public void EightDirectionsPreserveGroundSpeedAndScreenHeading()
        {
            for (int i = 0; i < 8; i++)
            {
                var angle = i * Mathf.PI / 4;
                var input = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.42f;
                var start = Foot;
                lab.Tick(input, false, 0, .1f);
                var delta = Foot - start;
                Assert.That(delta.magnitude, Is.EqualTo(.3f).Within(.001f));
                var screen = lab.View.transform.InverseTransformDirection(delta);
                Assert.That(Vector2.Angle(screen, input), Is.LessThan(.1f));
                Assert.That(Vector2.Angle(lab.Motor.Facing, input), Is.LessThan(.1f));
                Assert.That(lab.Motor.State, Is.EqualTo(KarmicCycle.Presentation.Motion.Walk));
            }
        }

        [Test]
        public void SprintIdlePauseAndResume()
        {
            lab.Tick(Vector2.right, true, 0, .2f);
            Assert.That(Foot.magnitude, Is.EqualTo(1.1f).Within(.001f));
            Assert.That(lab.Motor.State, Is.EqualTo(KarmicCycle.Presentation.Motion.Run));
            var start = Foot;
            lab.Tick(Vector2.zero, false, 0, .1f);
            Assert.That(lab.Motor.State, Is.EqualTo(KarmicCycle.Presentation.Motion.Idle));
            Assert.That(Vector2.Angle(lab.Motor.Facing, Vector2.right), Is.LessThan(.1f));
            lab.Game.Pause();
            lab.Tick(Vector2.left, true, 0, .1f);
            Assert.That(Foot, Is.EqualTo(start));
            lab.Game.Resume();
            lab.Tick(Vector2.left, false, 0, .1f);
            Assert.That(Foot, Is.Not.EqualTo(start));
        }

        [Test]
        public void ScreenBlocksRunAndAllowsSliding()
        {
            for (int i = 0; i < 100; i++) lab.Tick(new Vector2(1,.5f), true, 0, .02f);
            Assert.That(Foot.x, Is.InRange(4.1f,4.25f));
            for (int i = 0; i < 20; i++) lab.Tick(Vector2.up, true, 0, .02f);
            Assert.That(Foot.x, Is.LessThan(4.25f));
            Assert.That(Foot.z, Is.GreaterThan(1));
        }

        [TestCase(16f / 9)]
        [TestCase(32f / 9)]
        public void PerimeterStopsPlayerAndCameraKeepsPlayerVisible(float aspect)
        {
            lab.View.aspect = aspect;
            for (int i = 0; i < 300; i++) lab.Tick(Vector2.up, true, -1, .02f);
            Assert.That(Foot.x, Is.InRange(15.3f,15.55f));
            Assert.That(Foot.z, Is.InRange(15.3f,15.55f));
            var viewport = lab.View.WorldToViewportPoint(Foot);
            Assert.That(viewport.x, Is.InRange(.05f,.95f));
            Assert.That(viewport.y, Is.InRange(.05f,.95f));
        }

        [TestCase(30)]
        [TestCase(120)]
        public void WalkIsFrameIndependentAndStopsAtStone(int fps)
        {
            var axis = new Vector2(-1,.5f);
            for (int i = 0; i < fps; i++) lab.Tick(axis, false, 0, 1f/fps);
            Assert.That(Foot.z, Is.EqualTo(3).Within(.002f));
            for (int i = 0; i < 2*fps; i++) lab.Tick(axis, true, 0, 1f/fps);
            Assert.That(Foot.z, Is.InRange(6f,6.15f));
        }

        [Test]
        public void RejectsAnUnrelatedWorldWithoutChangingBinding()
        {
            using var other = new GameSession();
            other.StartNew("test.hero");
            Assert.Throws<System.ArgumentException>(() => lab.Motor.Bind(lab.Game, other.World.Player.Key));
            Assert.That(lab.Motor.Key, Is.EqualTo(lab.Game.World.Player.Key));
        }

        [Test]
        public void ZoomClampsWithoutChangingMovement()
        {
            foreach (var wheel in new[] { -20, 20 })
            {
                var start = Foot;
                lab.Tick(Vector2.right, false, wheel, .1f);
                lab.Tick(Vector2.zero, false, 0, 1);
                Assert.That(lab.Rig.Zoom, Is.EqualTo(wheel < 0 ? .65f : 1.5f).Within(.001f));
                Assert.That((Foot - start).magnitude, Is.EqualTo(.3f).Within(.001f));
                var point = lab.View.WorldToViewportPoint(Foot);
                Assert.That(point.x, Is.EqualTo(.5f).Within(.001f));
            }
        }

        [UnityTest]
        public IEnumerator OccludingWallReturnsAfterWalkingAway()
        {
            var wall = lab.transform.Find("Screen").GetComponent<Renderer>();
            lab.Tick(Vector2.zero, false, 0, .01f);
            Assert.That(wall.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.On));
            for (int i = 0; i < 35; i++) lab.Tick(new Vector2(-1,-.5f), true, 0, .02f);
            yield return null;
            Assert.That(wall.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly));
            for (int i = 0; i < 35; i++) lab.Tick(new Vector2(1,.5f), true, 0, .02f);
            Assert.That(wall.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.On));
        }
    }
}
#endif
