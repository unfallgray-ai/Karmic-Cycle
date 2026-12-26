using KarmicCycle.Core;
using KarmicCycle.Core.Data;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    public enum Motion { Idle, Walk, Run }

    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMotor : MonoBehaviour
    {
        [SerializeField, Min(0)] private float walkSpeed = 3f;
        [SerializeField, Min(0)] private float runSpeed = 5.5f;
        private CharacterController body;
        private GameSession session;
        public CharacterKey Key { get; private set; }
        public Motion State { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector2 Facing { get; private set; } = Vector2.down;

        public void Bind(GameSession game, CharacterKey key)
        {
            if (game?.World == null || !game.World.TryGet(key, out _))
                throw new System.ArgumentException("角色尚未在当前世界登记。");
            body = GetComponent<CharacterController>();
            session = game;
            Key = key;
        }

        internal void RestorePose(Camera view, Vector3 foot, Vector2 facing)
        {
            body.enabled = false;
            transform.position = foot;
            Facing = facing.normalized;
            transform.forward = GroundDirection(view, Facing);
            Velocity = Vector3.zero;
            State = Motion.Idle;
            body.enabled = true;
        }

        // 正交镜头只在地面前向产生压缩，逆投影后按地面长度归一化。
        public static Vector3 GroundDirection(Camera view, Vector2 input)
        {
            var forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
            float compression = Mathf.Abs(view.transform.forward.y);
            var direction = view.transform.right * input.x + forward * (input.y / compression);
            return direction.normalized * Mathf.Clamp01(input.magnitude);
        }

        public void Step(Camera view, Vector2 input, bool run, float seconds)
        {
            Velocity = Vector3.zero;
            State = Motion.Idle;
            if (session?.State != SessionState.Running || seconds <= 0 || input.sqrMagnitude < 0.0001f)
                return;

            var start = transform.position;
            var direction = GroundDirection(view, input);
            body.Move(direction * ((run ? runSpeed : walkSpeed) * seconds));
            Velocity = (transform.position - start) / seconds;
            if (Velocity.sqrMagnitude < 0.0001f) return;
            State = run ? Motion.Run : Motion.Walk;
            var local = view.transform.InverseTransformDirection(Velocity);
            var actual = new Vector2(local.x, local.y);
            if (Vector2.Angle(Facing, actual) > 25f)
            {
                float angle = Mathf.Round(Mathf.Atan2(actual.y, actual.x) / (Mathf.PI / 4)) * Mathf.PI / 4;
                Facing = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            transform.forward = GroundDirection(view, Facing);
        }
    }
}
