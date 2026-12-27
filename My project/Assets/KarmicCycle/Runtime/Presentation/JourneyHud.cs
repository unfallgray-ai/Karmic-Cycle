using KarmicCycle.Core.Combat;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    // UI 预制体可以只补充信息，也可接管常驻状态栏和目标。菜单、行囊、交谈仍由内置 UI 处理。
    public abstract class JourneyHud : MonoBehaviour
    {
        public virtual bool ReplacesOverlay => false;
        public abstract void Bind(JourneyRuntime runtime);
        public virtual void OnImpact(Impact impact) { }
        public virtual void Refresh() { }
    }
}
