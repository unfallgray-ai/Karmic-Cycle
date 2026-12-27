using System;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    // 平面关卡。将地图中的落脚点对齐世界坐标，角色和存档仍使用同一米制坐标系。
    public sealed class JourneyMap : MonoBehaviour
    {
        public Transform CampAnchor;
        public Transform Entry;

        public void Validate()
        {
            if (!gameObject.activeSelf || !CampAnchor || !CampAnchor.IsChildOf(transform) ||
                (Entry && !Entry.IsChildOf(transform)) || GetComponentInChildren<JourneyRuntime>(true) ||
                GetComponentInChildren<Camera>(true) || GetComponentInChildren<AudioListener>(true))
                throw new ArgumentException("地图必须包含落脚点，不能包含另一套相机或游戏控制器。");
            CheckEntry(new Vector3(Core.Combat.Battle.Camp,0,Core.Combat.Battle.Camp));
        }

        public Vector3 Place(Vector3 camp)
        {
            Validate();
            var spawn = CheckEntry(camp);
            transform.position += camp - CampAnchor.position;
            return spawn;
        }

        private Vector3 CheckEntry(Vector3 camp)
        {
            var spawn = Entry ? camp + (Entry.position - CampAnchor.position) : camp;
            if (!(Mathf.Abs(spawn.y) <= .001f && Mathf.Abs(spawn.x) <= 15.5f && Mathf.Abs(spawn.z) <= 15.5f))
                throw new ArgumentException("出生点不在当前平面关卡的可玩范围内。");
            return new Vector3(spawn.x, 0, spawn.z);
        }
    }
}
