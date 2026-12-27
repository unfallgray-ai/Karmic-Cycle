using System.Collections.Generic;
using KarmicCycle.Core.Combat;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    // 挂在视觉预制体根节点，Animator 可位于子节点。只写入控制器中存在且类型匹配的参数。
    public sealed class JourneyAnimator : MonoBehaviour
    {
        [SerializeField] private Animator target;
        private Transform owner;
        private readonly Dictionary<string, AnimatorControllerParameterType> parameters = new();

        internal void Initialize(Transform root)
        {
            owner = root;
            if (!target) target = GetComponentInChildren<Animator>(true);
            if (!target || !target.runtimeAnimatorController) return;
            foreach (var parameter in target.parameters) parameters[parameter.name] = parameter.type;
        }

        private bool Has(string key, AnimatorControllerParameterType type) =>
            target && target.isActiveAndEnabled && parameters.TryGetValue(key, out var found) && found == type;

        private void Flag(string key, bool value)
        {
            if (Has(key, AnimatorControllerParameterType.Bool)) target.SetBool(key, value);
        }

        internal void ResetPose()
        {
            if (target && target.isActiveAndEnabled && target.runtimeAnimatorController) target.Rebind();
        }

        internal void Sync(CharacterMotor motor, bool sitting, Transform traveller, bool trapped, Transform boar, bool warning)
        {
            if (owner == motor.transform)
            {
                if (Has("Speed", AnimatorControllerParameterType.Float)) target.SetFloat("Speed", motor.Velocity.magnitude);
                Flag("Meditating", sitting);
            }
            if (owner == traveller) Flag("Trapped", trapped);
            if (owner == boar) Flag("Windup", warning);
        }

        internal void React(Transform player, Transform boar, Impact impact)
        {
            string trigger = owner == player ? impact switch
            {
                Impact.Hit or Impact.Miss or Impact.Victory => "Attack",
                Impact.Hurt or Impact.Defeat => "Hurt",
                Impact.Dodge => "Dodge",
                _ => null
            } : owner == boar && impact == Impact.Hit ? "Hurt" : null;
            if (trigger != null && Has(trigger, AnimatorControllerParameterType.Trigger)) target.SetTrigger(trigger);
        }
    }
}
