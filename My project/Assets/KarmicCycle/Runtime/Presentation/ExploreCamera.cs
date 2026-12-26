using UnityEngine;

namespace KarmicCycle.Presentation
{
    [RequireComponent(typeof(Camera))]
    public sealed class ExploreCamera : MonoBehaviour
    {
        // 场地外延包含围墙外的缓冲地面。镜头固定俯角 30 度，偏航 45 度。
        public const float GroundHalfSize = 64;
        public const float PersonHeight = 1.8f;
        public float TargetZoom { get; private set; } = 1;
        public float Zoom { get; private set; } = 1;
        private Vector3 anchor;
        private Camera view;

        public void Initialize(Vector3 foot, float zoom = 1)
        {
            Zoom = TargetZoom = Mathf.Clamp(zoom, .65f, 1.5f);
            view = GetComponent<Camera>();
            view.orthographic = true;
            transform.rotation = Quaternion.Euler(30, 45, 0);
            anchor = foot;
            Follow(foot, Vector3.zero, 0, 0);
        }

        public void Follow(Vector3 foot, Vector3 velocity, float wheel, float dt)
        {
            TargetZoom = Mathf.Clamp(TargetZoom + wheel * .1f, .65f, 1.5f);
            float blend = 1 - Mathf.Exp(-10 * dt);
            Zoom = Mathf.Lerp(Zoom, TargetZoom, blend);
            view.orthographicSize = 4.5f * PersonHeight * Mathf.Cos(30 * Mathf.Deg2Rad) / Zoom;
            // 极宽窗口以相机背景遮边，避免镜头中心被锁在地图外。
            float extent = view.orthographicSize * (view.aspect + 2) / Mathf.Sqrt(2);
            float limit = Mathf.Max(0, GroundHalfSize - extent);
            var focus = foot + velocity * .22f;
            anchor = Vector3.Lerp(anchor, focus, blend);
            if ((anchor - focus).sqrMagnitude < 0.000001f) anchor = focus;
            anchor.x = Mathf.Clamp(anchor.x, -limit, limit);
            anchor.z = Mathf.Clamp(anchor.z, -limit, limit);
            transform.position = anchor - transform.forward * 60;
        }
    }
}
