using System.Collections.Generic;
using KarmicCycle.Core;
using KarmicCycle.Core.Chronology;
using UnityEngine;
using UnityEngine.Rendering;

namespace KarmicCycle.Presentation
{
    // 游戏场景控制器。规则与存档由会话持有，场景只管理输入、载入和表现。
    public partial class JourneyRuntime : MonoBehaviour
    {
        public GameSession Game { get; private set; }
        public CharacterMotor Motor { get; private set; }
        public ExploreCamera Rig { get; private set; }
        public Camera View { get; private set; }
        public bool ReadKeyboard = true;
        private Transform left, right;
        private float phase;
        private Light sun;
        private Font clockFont;
        private GUIStyle clockStyle;
        private double frameRemainder;
        private static readonly string[] Branches = { "Zi", "Chou", "Yin", "Mao", "Chen", "Si",
            "Wu", "Wei", "Shen", "You", "Xu", "Hai" };
        private readonly List<Renderer> covers = new List<Renderer>();
        private MaterialPropertyBlock tint;
        [SerializeField] private Shader prototypeShader;
        private Material prototypeMaterial;

        protected virtual bool IsLab => false;
        protected virtual void HandleLabTime() { }
        protected virtual void SeedSupplies(GameSession session) { }

        protected void Awake()
        {
            tint = new MaterialPropertyBlock();
            // 运行时才创建几何。显式场景引用可让独立构建保留着色器。
            if (prototypeShader != null) prototypeMaterial = new Material(prototypeShader);
            if (System.Array.IndexOf(Font.GetOSInstalledFontNames(), "Microsoft YaHei") >= 0)
                clockFont = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 15);
            if (IsLab) profile = null;
            else
            {
                if (profile == null) throw new System.InvalidOperationException("游戏场景缺少 JourneyProfile。");
                profile.Validate();
                FirstJourney = true;
            }
            if (FirstJourney) EnableNpcs = EnableCombat = true;
            Game = CreateSession();
            View = Child("Orthographic view").AddComponent<Camera>();
            View.gameObject.AddComponent<AudioListener>();
            View.clearFlags = CameraClearFlags.SolidColor;
            View.backgroundColor = new Color32(53, 78, 73, 255);
            View.farClipPlane = 150;
            Rig = View.gameObject.AddComponent<ExploreCamera>();
            Rig.Initialize(Vector3.zero);
            sun = Child("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(52, -25, 0);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            UpdateSun();
            LoadMap();
            CreatePlayer();
            BindInventory();
            if (EnableNpcs) CreateNpcs();
            if (EnableCombat) CreateBattle();
            Physics.SyncTransforms();
            if (FirstJourney)
            {
                MoveToEntry();
                JourneyMenu = true;
            }
            InitializePresentation();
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
            if (prototypeMaterial != null) surface.sharedMaterial = prototypeMaterial;
            surface.SetPropertyBlock(tint);
            if (solid && size.y >= 1) covers.Add(surface);
            return obj.transform;
        }

        private void CreateBoundary()
        {
            foreach (int sign in new[] { -1, 1 })
            {
                Shape("Boundary", new Vector3(sign*16,.4f,0), new Vector3(.5f,.8f,32.5f), "415956", true);
                Shape("Boundary", new Vector3(0,.4f,sign*16), new Vector3(32,.8f,.5f), "415956", true);
            }
        }

        private void CreateCourt()
        {
            CreateBoundary();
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
            if (AttachModel(profile ? profile.Player : null, root)) return;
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

        protected void Update()
        {
            if (!ReadKeyboard) return;
            if (FirstJourney && HandleJourneyMenu()) return;
            if (HandleSaveKeys()) return;
            if (EnableNpcs && HandleDialogue()) return;
            if (!Meditating) HandleInventoryKeys();
            if (Input.GetKeyDown(KeyCode.P))
            {
                if (Game.State == SessionState.Running) Game.Pause();
                else Game.Resume();
            }
            if (Game.State == SessionState.Running)
            {
                if (!FirstJourney) HandleLabTime();
                if (Input.GetKeyDown(KeyCode.T))
                {
                    if (Meditating) Game.AdvanceTime(Game.World.Journal.Duration);
                    else if (!FirstJourney) Game.AdvanceTime(3600);
                }
            }
            var input = new Vector2(Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow),
                Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow));
            Tick(input, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                bagOpen ? 0 : Input.mouseScrollDelta.y, Time.deltaTime);
            if (Game.State == SessionState.Running)
                CheckAutoSave(Time.unscaledDeltaTime, !FirstJourney && Input.GetKeyDown(KeyCode.Y));
        }

        public void Tick(Vector2 input, bool run, float wheel, float dt)
        {
            bool training = Meditating;
            if (Game.State == SessionState.Running)
            {
                double ticks = (double)dt * System.TimeSpan.TicksPerSecond + frameRemainder;
                frameRemainder = ticks - (long)ticks;
                Game.Tick(System.TimeSpan.FromTicks((long)ticks));
                UpdateSun();
            }
            Motor.Step(View, training ? Vector2.zero : input, run, dt);
            if (EnableCombat) StepBattle(dt, input);
            if (EnableNpcs) UpdateNpcs();
            var foot = Motor.transform.position;
            Rig.Follow(foot, Motor.Velocity, wheel, dt);
            if (Motor.State == Motion.Idle) phase = 0;
            else phase += Motor.Velocity.magnitude * dt * 4;
            float stride = Mathf.Sin(phase) * .18f;
            if (left) left.localPosition = new Vector3(-.15f,.28f + Mathf.Max(0,stride)*.5f,stride);
            if (right) right.localPosition = new Vector3(.15f,.28f + Mathf.Max(0,-stride)*.5f,-stride);
            foreach (var surface in covers)
            {
                if (!surface) continue;
                var ray = new Ray(foot + Vector3.up * .4f, -View.transform.forward);
                var bounds = surface.bounds;
                bounds.Expand(.5f);
                bool hidden = bounds.IntersectRay(ray);
                surface.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }

        private void UpdateSun()
        {
            var date = Game.World.Clock.Date;
            float angle = 2 * Mathf.PI * (date.SecondOfDay / (float)WorldCalendar.Day - .25f);
            float daylight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.18f,.45f,Mathf.Sin(angle)));
            sun.intensity = Mathf.Lerp(.32f, 1.2f, daylight);
            sun.transform.rotation = Quaternion.Euler(18 + 45 * Mathf.Abs(Mathf.Sin(angle)),
                -90 * Mathf.Cos(angle), 0);
            sun.color = Color.Lerp(new Color(.45f,.63f,1), Color.Lerp(
                new Color(1,.65f,.4f), Color.white, daylight), Mathf.Clamp01(daylight * 3));
        }

        protected void OnGUI()
        {
            if (Game?.World == null) return;
            if (FirstJourney)
            {
                DrawJourney();
                return;
            }
            DrawSaveStatus();
            DrawInventory();
            if (EnableNpcs) DrawDialogue();
            if (EnableNpcs) DrawHistory();
            if (EnableCombat) DrawBattle();
            var clock = Game.World.Clock;
            var date = clock.Date;
            if (clockFont != null)
            {
                clockStyle ??= new GUIStyle(GUI.skin.box)
                {
                    font = clockFont, fontSize = 15, alignment = TextAnchor.MiddleCenter
                };
                var speed = Game.State == SessionState.Paused ? "已暂停" : clock.Rate + " 倍";
                GUI.Box(new Rect(12,12,390,62),
                    $"第{date.YearsElapsed + 1m}年  {date.Month}月{date.Day}日  {"春夏秋冬"[(int)date.Season]}  " +
                    $"{date.Branch}时第{date.Quarter}刻  {date.Hour:00}:{date.Minute:00}  {speed}\n" +
                    "1/2/3 调速    T 加一小时    Y 加一季    P 暂停", clockStyle);
                return;
            }
            var rate = Game.State == SessionState.Paused ? "Paused" : clock.Rate + "x";
            GUI.Box(new Rect(12,12,335,48),
                $"Y{date.YearsElapsed + 1m}   {date.Month:00}/{date.Day:00}   {date.Season}   " +
                $"{date.Hour:00}:{date.Minute:00}   {Branches[(date.Hour + 1) / 2 % 12]}   {rate}\n" +
                "1/2/3  Speed      T  +1h      Y  +Season      P  Pause");
        }

        protected void OnDestroy()
        {
            SaveBeforeExit();
            Game?.Dispose();
            if (prototypeMaterial != null) Destroy(prototypeMaterial);
            if (clockFont != null) Destroy(clockFont);
        }
    }
}
