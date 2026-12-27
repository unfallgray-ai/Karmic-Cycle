using System;
using KarmicCycle.Core;
using KarmicCycle.Core.Causality;
using KarmicCycle.Core.Combat;
using KarmicCycle.Core.Data;
using KarmicCycle.Core.Social;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    public partial class JourneyRuntime
    {
        public bool FirstJourney;
        public bool JourneyMenu { get; private set; }
        private bool started, confirmNew, travellerInRange;
        private GUIStyle line, heading, menuButton;
        private static readonly Vector3 CampFoot = new Vector3(Battle.Camp, 0, Battle.Camp);

        public bool JourneyComplete => FirstJourney && Game.World.Battle.Capture().Victories == 2 &&
            Game.World.Journal.Has(Traveller.Key, FactKind.Revisited);

        private void MoveToEntry()
        {
            Motor.RestorePose(View, StartFoot, Vector2.up);
            Rig.Initialize(StartFoot);
            Tick(Vector2.zero, false, 0, 0);
        }

        private GameSession CreateSession()
        {
            var next = NewSession();
            try
            {
                next.StartNew(PlayerDefinition);
                next.AdvanceTime(8 * 3600);
                SeedSupplies(next);
                if (EnableNpcs)
                {
                    next.RegisterNpc(new CharacterKey(next.World.Id, Guid.NewGuid()), Role.Traveller);
                    next.RegisterNpc(new CharacterKey(next.World.Id, Guid.NewGuid()), Role.Herbalist);
                }
                if (EnableCombat) next.EnableBattle(NewRules, profile ? profile.Growth : (Core.Progression.GrowthRules?)null);
                return next;
            }
            catch
            {
                next.Dispose();
                throw;
            }
        }

        public void BeginJourney()
        {
            if (!FirstJourney) throw new InvalidOperationException();
            if (started)
            {
                // 写入失败时保留旧世界，供玩家重新保存。
                if (dirty) AutoSave();
                AttachWorld(CreateSession(), StartFoot, Vector2.up, 1);
            }
            started = true;
            JourneyMenu = confirmNew = false;
            manual = 1;
            selectedAuto = null;
            status = "";
        }

        private void RequestNew()
        {
            if (started && !confirmNew) confirmNew = true;
            else Attempt(BeginJourney);
        }

        private bool HandleJourneyMenu()
        {
            if (!JourneyMenu)
            {
                if (Talking || bagOpen || historyOpen || !Input.GetKeyDown(KeyCode.Escape)) return false;
                JourneyMenu = true;
                confirmNew = false;
                status = "";
                confirmUntil = -1;
                return true;
            }
            if (Input.GetKeyDown(KeyCode.Escape) && started) JourneyMenu = false;
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) RequestNew();
            else if (!Input.GetKeyDown(KeyCode.F5) && HandleSaveKeys()) confirmNew = false;
            return true;
        }

        private static void Panel(Rect box)
        {
            GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                new Color(.042f,.113f,.116f,.94f), 0, 7);
            GUI.DrawTexture(new Rect(box.x+1,box.y+8,3,box.height-16), Texture2D.whiteTexture,
                ScaleMode.StretchToFill, true, 0, new Color(.93f,.73f,.41f), 0, 1);
        }

        // 在标题页一次请求首屏常用字形，避免进入新局时逐行扩充动态字体图集。
        private void PrepareJourneyFont()
        {
            if (!clockFont) return;
            const string common = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz .:/×";
            clockFont.RequestCharactersInTexture(common + "山道初遇入仙途已暂停淬体初期岁属性按住·往返完成", 19);
            clockFont.RequestCharactersInTexture(common +
                "凡人修为攻防山猪闪避冷却普灵击空格营地恢复移动跑滚轮缩放暂停菜单行囊经历拾取矿石" +
                "手动档保存换槽读取自动沿上靠近蓝衣按交谈，。切换物已成功淬体初期打坐中力量体魄耐力身法反应感知精神意志修炼效率耗时秒劲重", 15);
        }

        private void DrawJourney()
        {
            if (line == null)
            {
                PrepareJourneyFont();
                line = new GUIStyle(GUI.skin.label) { font = clockFont ? clockFont : GUI.skin.font,
                    alignment = TextAnchor.MiddleLeft, fontSize = 15 };
                heading = new GUIStyle(line) { fontSize = 19 };
                heading.normal.textColor = new Color(1,.84f,.55f);
                menuButton = new GUIStyle(GUI.skin.button) { font = line.font, fontSize = 16 };
            }
            if (JourneyMenu)
            {
                DrawJourneyMenu();
                return;
            }
            bool custom = hud && hud.isActiveAndEnabled && hud.ReplacesOverlay;
            if (!custom) DrawBattle();
            if (bagOpen) DrawInventory();
            else if (historyOpen) DrawHistory();
            else if (!Talking && !custom) DrawObjective();
            if (!historyOpen) DrawDialogue();
        }

        private void DrawJourneyMenu()
        {
            float x = (Screen.width-456)/2f, y = (Screen.height-308)/2f;
            Panel(new Rect(x,y,456,308));
            x += 24;
            GUI.Label(new Rect(x,y+16,410,32),TextFor("初入仙途    /    V0.1","First Journey    /    V0.1"),heading);
            GUI.Label(new Rect(x,y+53,410,30),TextFor("沿山道上行，决定行人的命运，再带灵草归来。",
                "Meet the traveller and bring a spirit herb home."),line);
            if (GUI.Button(new Rect(x,y+96,408,40),confirmNew ?
                TextFor("保存本局并确认重新开始","Save and start over") :
                TextFor("开启新局    Enter","New journey    Enter"),menuButton))
            {
                RequestNew();
                GUIUtility.ExitGUI();
            }
            if (GUI.Button(new Rect(x,y+142,248,30),TextFor("读取自动档    F8","Load auto save    F8"),menuButton))
            {
                LoadSelected(true);
                GUIUtility.ExitGUI();
            }
            if (GUI.Button(new Rect(x+256,y+142,152,30),TextFor("切换自动档  F7","Next auto  F7"),menuButton))
            {
                confirmNew = false;
                Attempt(NextAuto);
            }
            if (GUI.Button(new Rect(x,y+176,248,30),TextFor($"读取手动档 {manual}    F9",$"Load slot {manual}    F9"),menuButton))
            {
                LoadSelected(false);
                GUIUtility.ExitGUI();
            }
            if (GUI.Button(new Rect(x+256,y+176,152,30),TextFor("切换手动档  F6","Next slot  F6"),menuButton))
            {
                confirmNew = false;
                NextManual();
            }
            GUI.Label(new Rect(x,y+204,410,28),SaveStatus,line);
            if (started && GUI.Button(new Rect(x,y+246,196,38),TextFor("返回游戏    Esc","Resume    Esc"),menuButton))
            {
                JourneyMenu = false;
                GUIUtility.ExitGUI();
            }
            if (GUI.Button(new Rect(x+212,y+246,196,38),TextFor("退出游戏","Quit"),menuButton))
                Application.Quit();
        }

        private void DrawVitals(string vitals, string attributes, string enemy, string commands)
        {
            var date = Game.World.Clock.Date;
            string time = Game.State == SessionState.Paused ? TextFor("已暂停","Paused") :
                $"{date.Month:00}/{date.Day:00}   {date.Hour:00}:{date.Minute:00}";
            Panel(new Rect(16,16,404,152));
            var actor = Game.World.Battle;
            if (profile && Input.GetKey(KeyCode.C))
            {
                var age = (long)(Game.World.Clock.Life(Game.World.Player.Key).AgeSeconds / Core.Chronology.WorldCalendar.Year);
                var a = actor.Current.Stats;
                string realm = actor.Current.Stage == Core.Progression.Realm.Mortal ?
                    TextFor("凡人","Mortal") : TextFor("淬体初期","Early tempering");
                GUI.Label(new Rect(32,24,376,30),TextFor($"{realm}    {age} 岁", $"{realm}    Age {age}"),heading);
                GUI.Label(new Rect(32,55,376,24),TextFor(
                    $"力量 {a.Strength}    体魄 {a.Physique}    耐力 {a.Endurance}    身法 {a.Agility}",
                    $"STR {a.Strength}    PHY {a.Physique}    END {a.Endurance}    AGI {a.Agility}"),line);
                GUI.Label(new Rect(32,81,376,24),TextFor(
                    $"反应 {a.Reaction}    感知 {a.Perception}    精神 {a.Mind}    意志 {a.Will}",
                    $"REF {a.Reaction}    PER {a.Perception}    MND {a.Mind}    WIL {a.Will}"),line);
                int rate = actor.Growth.EfficiencyPercent, duration = Game.World.Journal.Duration;
                GUI.Label(new Rect(32,107,376,24),TextFor($"修炼效率 {rate}%    打坐耗时 {duration} 秒",
                    $"Efficiency {rate}%    Meditation {duration}s"),line);
                GUI.Label(new Rect(32,133,376,24),attributes,line);
                return;
            }
            GUI.Label(new Rect(32,24,376,30),time + TextFor("    山道    /    初入仙途","    Mountain path")
                + (profile ? TextFor("    按住 C 属性","    Hold C Stats") : ""),heading);
            GUI.Label(new Rect(32,55,376,24),vitals,line);
            GUI.Label(new Rect(32,81,376,24),attributes,line);
            GUI.Label(new Rect(32,107,376,24),enemy,line);
            GUI.Label(new Rect(32,133,376,24),commands,line);
            if (Talking || bagOpen || historyOpen)
            {
                if (!string.IsNullOrEmpty(SaveStatus))
                {
                    Panel(new Rect(16,174,404,34));
                    GUI.Label(new Rect(32,178,380,26),SaveStatus,line);
                }
                return;
            }
            float y = Screen.height-134;
            Panel(new Rect(16,y,440,114));
            GUI.Label(new Rect(32,y+6,416,24),TextFor("WASD 移动   Shift 跑   滚轮缩放   P 暂停   Esc 菜单",
                "WASD Move   Shift Run   Wheel Zoom   P Pause   Esc Menu"),line);
            var near = Nearest();
            GUI.Label(new Rect(32,y+31,416,24),TextFor("B 行囊   J 经历   E 拾取   ","B Pack   J History   E Take   ") +
                (near == null ? "" : ItemName(near)) + "   " + BagNotice,line);
            GUI.Label(new Rect(32,y+56,416,24),TextFor($"手动档 {manual}    F5 保存    F6 换槽    F9 读取    F8 自动档",
                $"Slot {manual}   F5 Save   F6 Select   F9 Load   F8 Auto"),line);
            GUI.Label(new Rect(32,y+81,416,24),SaveStatus,line);
        }

        private void DrawObjective()
        {
            var battle = Game.World.Battle.Capture();
            var combat = Game.World.Battle;
            string power = $"{combat.InitialPower} → {combat.TrainedPower}";
            var npc = Traveller;
            bool visited = Game.World.Journal.Has(npc.Key, FactKind.Revisited);
            string title = TextFor("山道初遇","The traveller");
            string tip = TrialHint();
            if (npc.Decision == Decision.Undecided)
                tip = TextFor("沿 W 上行，靠近蓝衣行人按 F 交谈","Walk up (W) to the blue traveller and press F");
            else if (JourneyComplete)
            {
                title = TextFor("初入仙途  ·  往返完成","Journey complete");
                tip = npc.Freed ? TextFor("行人脱困，得知猎人小道","Rescued · Hunter trail learned") :
                    TextFor("行人仍受困，主路依旧畅通","Still trapped · Main path open");
            }
            else if (visited) title = TextFor($"再战山猪  ·  普攻 {power}", $"Rematch  ·  ATK {power}");
            else if (battle.Stage == Training.Initiated)
            {
                title = TextFor($"淬体初期  ·  普攻 {power}", $"Tempered  ·  ATK {power}");
                tip = TextFor("回到蓝衣行人身边按 F，听听他的回应","Return to the blue traveller and press F");
            }
            else title = battle.Victories == 0 ? TextFor("山野初战","First hunt") : TextFor("灵草入定","Meditation");
            float x = Screen.width - 400;
            Panel(new Rect(x,16,384,JourneyComplete ? 108 : 80));
            GUI.Label(new Rect(x+16,24,358,30),title,heading);
            GUI.Label(new Rect(x+16,54,358,28),tip,line);
            if (JourneyComplete) GUI.Label(new Rect(x+16,82,358,28),
                TextFor($"普攻 {power}    F5 存档    Esc 可重开另一线", $"ATK {power}    F5 Save    Esc Replay"),line);
        }
    }
}
