using System;
using System.Collections.Generic;
using KarmicCycle.Core.Combat;
using KarmicCycle.Core.Social;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    public partial class JourneyRuntime
    {
        [SerializeField] private JourneyProfile profile;
        public JourneyProfile Profile => profile;
        public string SaveFeedback => SaveStatus;
        public string ItemFeedback => BagNotice;
        public string Objective => !EnableNpcs ? "" : JourneyComplete ? TextFor("往返完成","Journey complete") : TrialHint();
        public bool HistoryOpen => historyOpen;
        public Vector3 StartFoot { get; private set; }
        protected virtual string PlayerDefinition => profile.HeroId;
        private BattleRules? NewRules => profile ? profile.Rules : (BattleRules?)null;
        private JourneyHud hud;
        private AudioSource effects;
        private Training lastTraining;
        private readonly List<JourneyAnimator> actors = new List<JourneyAnimator>();

        private void LoadMap()
        {
            StartFoot = CampFoot;
            if (!profile || !profile.Map)
            {
                CreateCourt();
                return;
            }

            var map = Instantiate(profile.Map, transform, false);
            StartFoot = map.Place(CampFoot);
            CreateBoundary();
            foreach (var wall in map.GetComponentsInChildren<Renderer>())
                if (wall.bounds.size.y >= 1 && wall.GetComponent<Collider>()) covers.Add(wall);
        }

        private bool AttachModel(GameObject prefab, Transform root)
        {
            if (!prefab) return false;
            var instance = Instantiate(prefab, root, false);
            foreach (var animator in instance.GetComponentsInChildren<Animator>(true))
                animator.applyRootMotion = false;
            var actor = instance.GetComponent<JourneyAnimator>();
            if (actor)
            {
                actor.Initialize(root);
                actors.Add(actor);
            }
            return true;
        }

        private void InitializePresentation()
        {
            if (!profile) return;
            ValidateFoot(CampFoot);
            ValidateFoot(StartFoot);
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            if (profile.Hud) hud = Instantiate(profile.Hud, transform, false);
            BindOutputs();
        }

        private void BindOutputs()
        {
            if (!profile) return;
            lastTraining = Game.World.Battle.Stage;
            if (effects) effects.Stop();
            foreach (var actor in actors) if (actor) actor.ResetPose();
            if (hud) TryHud(() => hud.Bind(this));
        }

        private void TryHud(Action action)
        {
            try { action(); }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (hud) hud.gameObject.SetActive(false);
                hud = null;
            }
        }

        protected void LateUpdate()
        {
            if (!profile || Game?.World?.Battle == null) return;
            var stage = Game.World.Battle.Stage;
            if (lastTraining == Training.Meditating && stage == Training.Initiated)
                PlayEffect(profile.Breakthrough);
            lastTraining = stage;
            foreach (var actor in actors)
                if (actor) actor.Sync(Motor, Meditating, models[Role.Traveller], !Traveller.Freed, beast, warning.gameObject.activeSelf);
            if (hud)
            {
                hud.gameObject.SetActive(!JourneyMenu);
                if (!JourneyMenu) TryHud(hud.Refresh);
            }
        }

        private void PlayEffect(AudioClip clip)
        {
            if (effects && clip) effects.PlayOneShot(clip);
        }

        private void EmitImpact(Impact impact)
        {
            if (!profile) return;
            foreach (var actor in actors) if (actor) actor.React(Motor.transform, beast, impact);
            PlayEffect(impact switch
            {
                Impact.Hit or Impact.Miss => profile.Attack,
                Impact.Hurt => profile.Hurt,
                Impact.Dodge => profile.Dodge,
                Impact.Victory => profile.Victory,
                Impact.Defeat => profile.Defeat,
                _ => null
            });
            if (hud) TryHud(() => hud.OnImpact(impact));
        }
    }
}
