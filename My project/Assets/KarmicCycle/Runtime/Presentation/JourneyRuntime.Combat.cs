using System.Linq;
using KarmicCycle.Core.Combat;
using KarmicCycle.Core.Inventory;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    public partial class JourneyRuntime
    {
        public bool EnableCombat;
        private Transform beast, warning, slash;
        private GUIStyle battleStyle;
        private Impact lastImpact;
        private float feedback;
        private bool Meditating => Game.World.Battle?.Stage == Training.Meditating;

        private void CreateBattle()
        {
            Shape("Camp", new Vector3(Battle.Camp,.012f,Battle.Camp), new Vector3(3,.008f,3),
                "5D9284",false,null,PrimitiveType.Cylinder);
            beast = Child("Wild boar").transform;
            if (!AttachModel(profile ? profile.Enemy : null, beast)) CreateBoarModel();
            CreateCombatEffects();
        }

        private void CreateBoarModel()
        {
            Shape("Body",new Vector3(0,.57f,0),new Vector3(.81f,.81f,1.27f),"75402D",false,beast,PrimitiveType.Sphere);
            Shape("Head",new Vector3(0,.6f,.5f),new Vector3(.65f,.66f,.69f),"583828",false,beast,PrimitiveType.Sphere);
            Shape("Snout",new Vector3(0,.48f,.82f),new Vector3(.35f,.22f,.18f),"B77860",false,beast);
            foreach (int side in new[]{-1,1})
            {
                Shape("Ear",new Vector3(.23f*side,.9f,.41f), new Vector3(.16f,.27f,.15f),"583828",false,beast);
                Shape("Tusk",new Vector3(.24f*side,.51f,.75f),new Vector3(.09f,.32f,.1f),"F1DDB6",false,beast);
                foreach(int end in new[]{-1,1})
                    Shape("Leg",new Vector3(.21f*side,.21f,.32f*end),new Vector3(.15f,.42f,.17f),"392A23",false,beast);
            }
        }

        private void CreateCombatEffects()
        {
            warning = Shape("Bite range",Vector3.zero,new Vector3(Battle.Bite*2,.01f,Battle.Bite*2),
                "D7573C",false,null,PrimitiveType.Cylinder);
            slash = Shape("Strike",new Vector3(0,1,1),new Vector3(.09f,.08f,1.55f),
                "FDE597",false,Motor.transform);
            ResetBattleView();
        }

        private void ResetBattleView()
        {
            feedback = 0;
            lastImpact = Impact.None;
            SyncBattle();
        }

        private void SyncBattle()
        {
            var data = Game.World.Battle.Capture();
            var rules = Game.World.Battle.Rules;
            warning.localScale = new Vector3(2 * rules.BiteRadius,.01f,2 * rules.BiteRadius);
            beast.gameObject.SetActive(data.EnemyHealth > 0);
            beast.position = new Vector3(data.X,0,data.Z);
            var toward = Motor.transform.position - beast.position;
            if (toward.sqrMagnitude > .001f) beast.forward = toward;
            warning.position = beast.position + Vector3.up*.025f;
            warning.gameObject.SetActive(data.Windup > 0);
            slash.gameObject.SetActive(data.AttackDelay > rules.AttackCooldown * .53f);
            slash.localRotation = Quaternion.Euler(0,(data.AttackDelay / rules.AttackCooldown - .75f)*207,0);
            if (!left) return;
            var coat = Motor.transform.Find("Coat");
            coat.localScale = Meditating ? new Vector3(.72f,.34f,.6f) : new Vector3(.61f,.48f,.48f);
            Motor.transform.Find("Head").localPosition = Vector3.up*(Meditating ? 1.23f : 1.55f);
            Motor.transform.Find("Scarf").localPosition = new Vector3(0,Meditating ? 1.08f : 1.32f,.2f);
        }

        private void StepBattle(float dt, Vector2 input)
        {
            if (dt <= 0 || Game.State != Core.SessionState.Running) { SyncBattle(); return; }
            var command = CombatInput.None;
            if (ReadKeyboard && !bagOpen && !Meditating)
            {
                if (Input.GetKeyDown(KeyCode.H)) Game.RestAtCamp(FootPoint);
                if (Input.GetKeyDown(KeyCode.Space)) command = CombatInput.Dodge;
                else if (Input.GetKeyDown(KeyCode.L)) command = CombatInput.SpiritStrike;
                else if (Input.GetKey(KeyCode.K)) command = CombatInput.Attack;
            }
            CombatStep(command, Mathf.Min(dt,1), input);
        }

        public Impact CombatStep(CombatInput command, float dt, Vector2 direction = default)
        {
            var root = Motor.transform;
            var actor = root.position + Vector3.up*.55f;
            var clear = !Physics.Linecast(actor,beast.position + Vector3.up*.55f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            var forward = root.forward;
            var impact = Game.Fight(dt,FootPoint,forward.x,forward.z,clear,command);
            var state = Game.World.Battle.Capture();
            if (command == CombatInput.Dodge && state.Invulnerable == Game.World.Battle.Rules.Invulnerability && !Meditating)
            {
                var step = direction.sqrMagnitude > .01f ? CharacterMotor.GroundDirection(View,direction) : -forward;
                Motor.GetComponent<CharacterController>().Move(step * 1.35f);
            }
            if (impact == Impact.Defeat)
            {
                var camp = CampFoot;
                Motor.RestorePose(View,camp,Vector2.up);
                Rig.Initialize(camp,Rig.TargetZoom);
                bagOpen = false;
            }
            feedback = Mathf.Max(0,feedback-dt);
            if (impact != Impact.None)
            {
                feedback = impact == Impact.Defeat || impact == Impact.Victory ? 3 : .6f;
                lastImpact = impact;
            }
            SyncBattle();
            if (ReadKeyboard && (impact == Impact.Defeat || impact == Impact.Victory))
                CheckAutoSave(0,true);
            if (impact != Impact.None) EmitImpact(impact);
            return impact;
        }

        private string TrainingHint()
        {
            var herb = Pack.Items.FirstOrDefault(i => i.Spec == ItemSpec.SpiritHerb);
            if (herb == null) return TextFor("向上进入险地，击败山猪取得灵草", "Head up and defeat the boar");
            if (herb.Location == Place.Ground) return TextFor("靠近青色灵草，按 E 拾取", "E near the jade herb");
            return Battle.AtCamp(FootPoint) ? TextFor("关闭背包，按 R 消耗一株灵草打坐", "Close pack and press R to meditate") :
                TextFor("向下回到青色落脚点修炼", "Return south to the teal camp");
        }

        private void DrawBattle()
        {
            var battle = Game.World.Battle;
            var data = battle.Capture();
            battleStyle ??= new GUIStyle(GUI.skin.label) { font = clockFont ? clockFont : GUI.skin.font,
                fontSize = 14, alignment = TextAnchor.MiddleLeft };
            string stage = battle.Stage == Training.Initiated ? (profile ? TextFor("淬体初期","Tempered") : TextFor("引气初成","Initiated")) :
                Meditating ? TextFor("打坐中","Meditating") : TextFor("凡人","Mortal");
            string energy = profile ? TextFor("劲","VIG") : "MP";
            string vitals = $"{stage}    HP {data.Health}/{battle.MaxHealth}    {energy} {data.Energy}/{battle.MaxEnergy}";
            string attributes = TextFor($"修为 {battle.Cultivation}    攻 {battle.Power}    防 {battle.Defense}",
                $"XP {battle.Cultivation}    ATK {battle.Power}    DEF {battle.Defense}");
            string hint = profile ? TextFor("K 普攻    L 重击    空格 闪避    H 营地恢复", "K Attack    L Heavy    Space Dodge    H Rest") :
                TextFor("K 普攻    L 灵击    空格 闪避    H 营地恢复", "K Attack    L Spirit    Space Dodge    H Rest");
            string enemy = TextFor("山猪","Boar") + $"   {data.EnemyHealth}/{battle.Rules.EnemyHealth}    " +
                TextFor("闪避冷却 ","Dodge ") + $"{data.DodgeDelay:0.0}s     ";
            if (data.Windup > 0) enemy += TextFor("即将扑击！","Incoming!");
            else if (feedback > 0) enemy += TextFor(lastImpact switch
            {
                Impact.Defeat => "战败，已返回落脚点",
                Impact.Victory => "击败山猪",
                Impact.Miss => "未命中",
                Impact.Evaded => "避开扑击",
                Impact.Dodge => "闪避",
                Impact.NoEnergy => profile ? "劲力不足" : "灵力不足",
                Impact.Hurt => "受伤",
                _ => "命中"
            },lastImpact.ToString());
            if (FirstJourney)
            {
                DrawVitals(vitals, attributes, enemy, hint);
                return;
            }
            GUI.Box(new Rect(12,197,430,84),"");
            GUI.Label(new Rect(24,201,408,24),vitals + "    " + attributes,battleStyle);
            GUI.Label(new Rect(24,226,408,24),enemy,battleStyle);
            GUI.Label(new Rect(24,251,408,24),hint,battleStyle);
        }
    }
}
