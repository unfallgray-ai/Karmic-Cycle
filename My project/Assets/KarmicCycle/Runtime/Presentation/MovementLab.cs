using System.Collections.Generic;
using KarmicCycle.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace KarmicCycle.Presentation
{
    // 仅挂在独立试走场景。临时几何和输入不进入核心程序集。
    public sealed class MovementLab : MonoBehaviour
    {
        public GameSession Game { get; private set; }
        public CharacterMotor Motor { get; private set; }
        public ExploreCamera Rig { get; private set; }
        public Camera View { get; private set; }
        public bool ReadKeyboard = true;
        private Transform left, right;
        private float phase;
        private readonly List<Renderer> covers = new List<Renderer>();
        private MaterialPropertyBlock tint;

        private void Awake()
        {
            tint = new MaterialPropertyBlock();
            Game = new GameSession((name, error) =>
            {
                if (error != null) Debug.LogException(error);
                else Debug.Log("[MovementLab] " + name);
            });
            Game.StartNew("test.hero");
            View = Child("Orthographic view").AddComponent<Camera>();
            View.gameObject.AddComponent<AudioListener>();
            View.clearFlags = CameraClearFlags.SolidColor;
            View.backgroundColor = new Color32(53, 78, 73, 255);
            View.farClipPlane = 150;
            Rig = View.gameObject.AddComponent<ExploreCamera>();
            Rig.Initialize(Vector3.zero);
            var sun = Child("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(52, -25, 0);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            CreateCourt();
            CreatePlayer();
            Physics.SyncTransforms();
        }

        private GameObject Child(string label)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(transform, false);
            return obj;
        }

        private Transform Shape(string label, Vector3 point, Vector3 size, string color,
            bool solid = false, Transform parent = null, PrimitiveType type = PrimitiveType.Cube)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = label;
            obj.transform.SetParent(parent != null ? parent : transform, false);
            obj.transform.localPosition = point;
            obj.transform.localScale = size;
            obj.GetComponent<Collider>().enabled = solid;
            ColorUtility.TryParseHtmlString("#" + color, out var value);
            tint.SetColor("_Color", value);
            var surface = obj.GetComponent<Renderer>();
            surface.SetPropertyBlock(tint);
            if (solid && size.y >= 1) covers.Add(surface);
            return obj.transform;
        }

        private void CreateCourt()
        {
            float width = ExploreCamera.GroundHalfSize * 2;
            Shape("Ground", new Vector3(0,-.12f,0), new Vector3(width,.2f,width), "607F72");
            Shape("Court", new Vector3(0,-.06f,0), new Vector3(32,.12f,32), "B5B7A3");
            for (int i = -14; i <= 14; i += 2)
            {
                Shape("Joint", new Vector3(i,.002f,0), new Vector3(.025f,.002f,32), "929F92");
                Shape("Joint", new Vector3(0,.002f,i), new Vector3(32,.002f,.025f), "929F92");
            }
            foreach (int sign in new[] { -1, 1 })
            {
                Shape("Boundary", new Vector3(sign*16,.4f,0), new Vector3(.5f,.8f,32.5f), "415956", true);
                Shape("Boundary", new Vector3(0,.4f,sign*16), new Vector3(32,.8f,.5f), "415956", true);
                Shape("Screen", new Vector3(sign*5,1.6f,0), new Vector3(1,3.2f,6), "446761", true);
                for (int i = -2; i <= 2; i++)
                    Shape("Stone", new Vector3(i*2.5f,.55f,sign*7), new Vector3(1.2f,1.1f,1.2f), "92664C", true);
            }
        }

        private void CreatePlayer()
        {
            var player = Child("Player");
            var body = player.AddComponent<CharacterController>();
            body.height = ExploreCamera.PersonHeight;
            body.center = Vector3.up * (body.height / 2);
            body.radius = .32f;
            body.skinWidth = .015f;
            body.stepOffset = 0;
            body.minMoveDistance = 0;
            Motor = player.AddComponent<CharacterMotor>();
            Motor.Bind(Game, Game.World.Player.Key);
            var root = player.transform;
            root.forward = CharacterMotor.GroundDirection(View, Motor.Facing);
            Shape("Footprint", new Vector3(0,.009f,0), new Vector3(.83f,.007f,.83f), "57665C", false, root, PrimitiveType.Cylinder);
            Shape("Coat", new Vector3(0,.91f,0), new Vector3(.61f,.48f,.48f), "A63428", false, root, PrimitiveType.Capsule);
            Shape("Head", new Vector3(0,1.55f,0), Vector3.one*.5f, "293638", false, root, PrimitiveType.Sphere);
            Shape("Scarf", new Vector3(0,1.32f,.2f), new Vector3(.46f,.14f,.22f), "F5C361", false, root);
            Shape("Heading", new Vector3(0,.02f,.56f), new Vector3(.15f,.02f,.38f), "F8CE72", false, root);
            left = Shape("Left boot", new Vector3(-.15f,.28f,0), new Vector3(.21f,.56f,.24f), "293638", false, root);
            right = Shape("Right boot", new Vector3(.15f,.28f,0), new Vector3(.21f,.56f,.24f), "293638", false, root);
        }

        private static int Axis(KeyCode positive, KeyCode alternate, KeyCode negative, KeyCode other) =>
            (Input.GetKey(positive) || Input.GetKey(alternate) ? 1 : 0) -
            (Input.GetKey(negative) || Input.GetKey(other) ? 1 : 0);

        private void Update()
        {
            if (!ReadKeyboard) return;
            if (Input.GetKeyDown(KeyCode.P))
            {
                if (Game.State == SessionState.Running) Game.Pause();
                else Game.Resume();
            }
            var input = new Vector2(Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow),
                Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow));
            Tick(input, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                Input.mouseScrollDelta.y, Time.deltaTime);
        }

        public void Tick(Vector2 input, bool run, float wheel, float dt)
        {
            Motor.Step(View, input, run, dt);
            var foot = Motor.transform.position;
            Rig.Follow(foot, Motor.Velocity, wheel, dt);
            if (Motor.State == Motion.Idle) phase = 0;
            else phase += Motor.Velocity.magnitude * dt * 4;
            float stride = Mathf.Sin(phase) * .18f;
            left.localPosition = new Vector3(-.15f,.28f + Mathf.Max(0,stride)*.5f,stride);
            right.localPosition = new Vector3(.15f,.28f + Mathf.Max(0,-stride)*.5f,-stride);
            foreach (var surface in covers)
            {
                var ray = new Ray(foot + Vector3.up * .4f, -View.transform.forward);
                var bounds = surface.bounds;
                bounds.Expand(.5f);
                bool hidden = bounds.IntersectRay(ray);
                surface.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }

        private void OnDestroy() => Game?.Dispose();
    }
}
