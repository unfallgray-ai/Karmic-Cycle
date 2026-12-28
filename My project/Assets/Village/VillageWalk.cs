using UnityEngine;

// Reference coordinates are doorsteps on the 1672 x 941 concept map.
public class VillageWalk : MonoBehaviour
{
    [System.Serializable] public class Site {
        public string id, name, owner, use;
        public float x, y;
        public bool inside;
        public Vector2 Door => Project(new Vector2(x,y));
    }
    [System.Serializable] public class Road { public Vector2[] points; public float width; }
    [System.Serializable] public class Plan { public Site[] sites; public Road[] paths; }

    public TextAsset layout;
    public const float W = 15360, H = 6480;
    static Vector2 Project(Vector2 p) => new Vector2(p.x * W / 1672, p.y * H / 941);
    Plan plan;
    Vector2 player, cameraCenter;
    bool overview;
    float zoom = 1;
    GUIStyle label;
    static readonly Color land = new Color(.16f,.25f,.22f);
    static readonly Color road = new Color(.72f,.64f,.46f);
    static readonly Color ink = new Color(.10f,.15f,.16f);

    public void Initialize()
    {
        plan = JsonUtility.FromJson<Plan>(layout.text);
        foreach (var path in plan.paths)
            for (int i=0;i<path.points.Length;i++) path.points[i]=Project(path.points[i]);
        player = cameraCenter = plan.sites[0].Door;
    }
    void Awake() => Initialize();

    public bool Walkable(Vector2 p)
    {
        if (p.x<0 || p.y<0 || p.x>W || p.y>H) return false;
        foreach (var s in plan.sites) {
            var d = p-s.Door;
            if (s.id[0]!='P' && Mathf.Abs(d.x)<156 && d.y < -24 && d.y > -164) return false;
        }
        foreach (var s in plan.sites)
            if ((p-s.Door).sqrMagnitude < 115*115) return true;
        foreach (var path in plan.paths) {
            float radius = path.width * 4;
            for (int i=1;i<path.points.Length;i++) {
                var a = path.points[i-1];
                var v = path.points[i]-a;
                var nearest = a + v*Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude);
                if ((p-nearest).sqrMagnitude <= radius*radius) return true;
            }
        }
        return false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M)) overview = !overview;
        if (Input.GetKeyDown(KeyCode.R)) player = cameraCenter = plan.sites[0].Door;
        zoom = Mathf.Clamp(zoom+Input.mouseScrollDelta.y*.08f,.8f,1.25f);
        var move = new Vector2(Input.GetAxisRaw("Horizontal"),-Input.GetAxisRaw("Vertical")).normalized;
        move *= (Input.GetKey(KeyCode.LeftShift)?640:360)*Mathf.Min(Time.deltaTime,.1f);
        int steps = Mathf.Max(1,Mathf.CeilToInt(move.magnitude/5));
        move /= steps;
        for (int i=0;i<steps;i++) {
            if (Walkable(player+move)) player+=move;
            else if (Walkable(player+Vector2.right*move.x)) player.x+=move.x;
            else if (Walkable(player+Vector2.up*move.y)) player.y+=move.y;
        }
        cameraCenter = Vector2.Lerp(cameraCenter,player,1-Mathf.Exp(-12*Time.deltaTime));
    }

    static void Box(Rect r,Color color)
    {
        GUI.color=color;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    static void Stroke(Vector2 a,Vector2 b,float width,Color color)
    {
        var saved=GUI.matrix;
        var v=b-a;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg,a);
        Box(new Rect(a.x-width/2,a.y-width/2,v.magnitude+width,width),color);
        GUI.matrix=saved;
    }
    void OnGUI()
    {
        if (Event.current.type!=EventType.Repaint || plan==null) return;
        label ??= new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, fontSize=15 };
        label.normal.textColor=Color.white;
        var screen = new Vector2(Screen.width,Screen.height);
        float scale = overview ? Mathf.Min(screen.x/W,screen.y/H)
            : Mathf.Max(screen.y/1080*zoom,screen.x/W,screen.y/H);
        var half = screen/(2*scale);
        var center = overview ? new Vector2(W/2,H/2) : new Vector2(
            Mathf.Clamp(cameraCenter.x,half.x,W-half.x), Mathf.Clamp(cameraCenter.y,half.y,H-half.y));
        Vector2 View(Vector2 p) => (p-center)*scale+screen/2;
        Box(new Rect(0,0,screen.x,screen.y),ink);
        Box(new Rect(View(Vector2.zero),new Vector2(W,H)*scale),land);
        foreach (var path in plan.paths)
            for(int i=1;i<path.points.Length;i++)
                Stroke(View(path.points[i-1]),View(path.points[i]),path.width*8*scale,road);
        foreach (var s in plan.sites) {
            var p=View(s.Door);
            var c=s.inside ? new Color(.72f,.43f,.26f) : new Color(.38f,.47f,.48f);
            if (s.id[0]!='P') {
                if (player.y<s.Door.y && player.y>s.Door.y-300 && Mathf.Abs(player.x-s.Door.x)<190) c.a=.4f;
                Box(new Rect(p.x-156*scale,p.y-255*scale,312*scale,231*scale),c);
                Box(new Rect(p.x-30*scale,p.y-102*scale,60*scale,78*scale),ink);
            }
            float y=p.y-(overview?12:175*scale);
            Box(new Rect(p.x-21,y-11,42,22),ink);
            GUI.Label(new Rect(p.x-21,y-11,42,22),s.id,label);
        }
        var foot=View(player);
        float h=Mathf.Max(16,120*scale);
        Box(new Rect(foot.x-h*.2f,foot.y-h,h*.4f,h),Color.yellow);
        Box(new Rect(8,8,398,32),ink);
        GUI.Label(new Rect(8,8,398,32),"WASD   /   Shift run   /   M map   /   R home   /   Scroll zoom",label);
    }
}
