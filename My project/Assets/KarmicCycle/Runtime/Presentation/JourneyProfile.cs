using System;
using KarmicCycle.Core.Combat;
using UnityEngine;
using KarmicCycle.Core.Progression;

namespace KarmicCycle.Presentation
{
    [CreateAssetMenu(menuName = "Karmic Cycle/Journey Profile")]
    public sealed class JourneyProfile : ScriptableObject
    {
        [Header("Identity")]
        public string MapId = "first-road";
        public string HeroId = "hero.wanderer";
        public JourneyMap Map;

        [Header("Visual prefabs")]
        public GameObject Player, Traveller, Herbalist, Enemy;
        public JourneyHud Hud;
        public AudioClip Attack, Hurt, Dodge, Victory, Defeat, Talk, Breakthrough;

        [Header("New game")]
        public BattleRules Rules = BattleRules.Standard;
        public GrowthRules Growth = GrowthRules.Standard;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(HeroId) || HeroId != HeroId.Trim() || string.IsNullOrEmpty(MapId) || MapId.Length > 48)
                throw new ArgumentException("地图或角色编号无效。");
            foreach (char c in MapId)
                if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-' || c == '_'))
                    throw new ArgumentException("地图编号仅允许小写字母、数字、连字符和下划线。");
            Rules.Validate();
            Growth.Validate();
            if (Map) Map.Validate();
            if (Hud && (!Hud.enabled || !Hud.gameObject.activeSelf))
                throw new ArgumentException("HUD 预制体与显示组件必须启用。");
            foreach (var prefab in new[] { Player, Traveller, Herbalist, Enemy })
            {
                if (!prefab) continue;
                if (!prefab.activeSelf || prefab.GetComponentInChildren<Collider>(true) ||
                    prefab.GetComponentInChildren<Rigidbody>(true) || prefab.GetComponentInChildren<Camera>(true) ||
                    prefab.GetComponentInChildren<AudioListener>(true) || prefab.GetComponentInChildren<JourneyRuntime>(true))
                    throw new ArgumentException(prefab.name + " 必须是启用的纯表现预制体，不能自带物理、相机或游戏控制器。");
            }
        }
    }
}
