using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KarmicCycle.Core;
using KarmicCycle.Core.Inventory;
using KarmicCycle.Core.Social;
using KarmicCycle.Core.Causality;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    public partial class JourneyRuntime
    {
        public bool EnableNpcs;
        public Npc Target { get; private set; }
        public bool Talking { get; private set; }
        private readonly Dictionary<Role, Transform> models = new Dictionary<Role, Transform>();
        private GameObject fallenLog;
        private string reply;
        private GUIStyle speech, answer;

        private void CreateNpcs()
        {
            foreach (var role in new[] { Role.Traveller, Role.Herbalist })
            {
                var root = Child(role.ToString()).transform;
                models.Add(role, root);
                bool traveller = role == Role.Traveller;
                if (profile && AttachModel(traveller ? profile.Traveller : profile.Herbalist, root)) continue;
                Shape("Robe", new Vector3(0,.72f,0), new Vector3(.61f,.64f,.51f),
                    traveller ? "386184" : "427B50", false, root, PrimitiveType.Capsule);
                Shape("Head", new Vector3(0,1.51f,0), Vector3.one*.48f, "413333", false, root, PrimitiveType.Sphere);
                Shape("Collar", new Vector3(0,1.23f,.21f), new Vector3(.39f,.12f,.16f), "F6D690", false, root);
                if (!traveller)
                    Shape("Basket", new Vector3(0,.8f,-.32f), new Vector3(.52f,.55f,.32f), "AF8048", false, root);
            }
            fallenLog = Shape("Fallen log", new Vector3(0,.21f,1.25f),
                new Vector3(.37f,.87f,.37f), "67482A", false, null, PrimitiveType.Cylinder).gameObject;
            fallenLog.transform.rotation = Quaternion.Euler(0,0,90);
            ResetDialogue();
            UpdateNpcs();
        }

        private static void ValidateRoster(GameSession game)
        {
            var all = game.World.Npcs.All;
            if (all.Count(n => n.Role == Role.Traveller) != 1 || all.Count(n => n.Role == Role.Herbalist) != 1)
                throw new InvalidDataException("交互场景人物缺失或重复。");
        }

        private void ResetDialogue()
        {
            historyOpen = false;
            Target = null;
            Talking = false;
            reply = "";
        }

        private bool CanTalk(Npc npc)
        {
            if (npc == null || Game.World.Npcs.Find(npc.Key) != npc) return false;
            var point = npc.Pose(Game.World.Clock.Date).Point;
            return FootPoint.InReach(point) && !Physics.Linecast(Motor.transform.position + Vector3.up*.7f,
                Position(point) + Vector3.up*.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void UpdateNpcs()
        {
            var date = Game.World.Clock.Date;
            foreach (var npc in Game.World.Npcs.All)
            {
                var pose = npc.Pose(date);
                var model = models[npc.Role];
                model.position = Position(pose.Point);
                model.localScale = (!profile || !profile.Traveller) && pose.Activity == Routine.Trapped ? new Vector3(1,.57f,1) : Vector3.one;
                if (npc.Role == Role.Traveller) fallenLog.SetActive(!npc.Freed);
                var direction = pose.Activity == Routine.Outbound ? Vector3.back : Vector3.forward;
                if (Talking && Target == npc) direction = Motor.transform.position - model.position;
                else if (npc.Role == Role.Traveller) direction = Vector3.back;
                if (direction.sqrMagnitude > .0001f) model.forward = direction;
            }
            bool inRange = FirstJourney && CanTalk(Traveller);
            if (!Talking && inRange && !travellerInRange)
            {
                travellerInRange = true;
                Target = Traveller;
                return;
            }
            travellerInRange = inRange;
            if (CanTalk(Target)) return;
            if (Talking) ResetDialogue();
            Target = Game.World.Npcs.All.Where(CanTalk).OrderBy(n => n.Role).FirstOrDefault();
        }

        public void CycleTarget()
        {
            if (Talking) return;
            var options = Game.World.Npcs.All.Where(CanTalk).OrderBy(n => n.Role).ToArray();
            Target = options.Length == 0 ? null : options[(Array.IndexOf(options, Target) + 1) % options.Length];
        }

        public void CloseDialogue()
        {
            Talking = false;
            reply = "";
            UpdateNpcs();
        }

        public bool OpenDialogue()
        {
            if (Game.State != SessionState.Running || !CanTalk(Target) || Talking) return false;
            bool known = Target.Met;
            bool firstReturn = Game.World.Journal.Has(Target.Key, FactKind.PracticeFinished) &&
                !Game.World.Journal.Has(Target.Key, FactKind.Revisited);
            Game.Interact(Target.Key, FootPoint, Interaction.Greet);
            historyOpen = false;
            bagOpen = false;
            Talking = true;
            if (profile) PlayEffect(profile.Talk);
            dirty = true;
            reply = Game.World.Journal.Has(Target.Key, FactKind.ShortcutLearned)
                ? TextFor("前方山林里有一条猎人留下的小道，走那里能少绕些路。", "There is an old hunter's trail through the woods. It saves a long detour.") :
                Game.World.Journal.Has(Target.Key, FactKind.Recognized) ? TextFor("原来……是你啊。", "Oh... it is you.") :
                Target.Decision == Decision.Left ? TextFor("……我再等等吧。", "I will wait a while longer.") :
                Target.Freed ? TextFor("多谢你上次搭救，腿已经能动了。", "Thank you for freeing me.") :
                Target.Role == Role.Traveller ? TextFor("朋友……劳烦你搭把手。", "Please help me lift this log.") :
                known ? TextFor("又见面了。今日可有收获？", "We meet again. Any luck today?") :
                TextFor("我每日来此采药，傍晚才回去。", "I gather herbs here until evening.");
            if (Target.Gift != null) reply += TextFor("  那份干粮，我还记得。", "  I remember your gift.");
            if (firstReturn && ReadKeyboard) CheckAutoSave(0, true);
            Motor.Step(View, Vector2.zero, false, 0);
            UpdateNpcs();
            return true;
        }

        public bool Choose(Interaction action)
        {
            if (!Talking || !CanTalk(Target) || Game.State != SessionState.Running) return false;
            var food = Pack.Items.Where(i => i.Spec == ItemSpec.Food &&
                (i.Location == Place.Bag || i.Location == Place.Basket)).OrderBy(i => i.Id).FirstOrDefault();
            if (action == Interaction.GiveFood && food == null)
            {
                reply = TextFor("行囊里没有干粮。", "No ration in your pack.");
                return false;
            }
            if (!Game.Interact(Target.Key, FootPoint, action, food?.Id ?? Guid.Empty)) return false;
            reply = action == Interaction.Help ? TextFor("总算能站起来了！多谢你。", "I can stand again. Thank you!") :
                action == Interaction.Leave ? TextFor("……我再等等吧。", "I will wait a while longer.") :
                TextFor("这份干粮，我收下了。多谢！", "Thank you for the ration.");
            UpdateNpcs();
            if (ReadKeyboard) CheckAutoSave(0, true);
            return true;
        }

        private bool CanDecide => Target.Role == Role.Traveller && Target.Decision == Decision.Undecided;

        private bool HandleDialogue()
        {
            if (!Talking)
            {
                if (Input.GetKeyDown(KeyCode.J)) { bagOpen = false; historyOpen = !historyOpen; }
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B)) historyOpen = false;
                if (Input.GetKeyDown(KeyCode.R) && Game.State == SessionState.Running && StartTrial())
                    CheckAutoSave(0, true);
                if (Input.GetKeyDown(KeyCode.Tab)) CycleTarget();
                return Input.GetKeyDown(KeyCode.F) && OpenDialogue();
            }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.F)) CloseDialogue();
            else if (CanDecide && Input.GetKeyDown(KeyCode.Alpha1)) Choose(Interaction.Help);
            else if (CanDecide && Input.GetKeyDown(KeyCode.Alpha2)) Choose(Interaction.Leave);
            else if (Target.Gift == null && Input.GetKeyDown(KeyCode.Alpha3)) Choose(Interaction.GiveFood);
            return true;
        }

        private void DrawDialogue()
        {
            if (Target == null || bagOpen) return;
            speech ??= new GUIStyle(GUI.skin.label) { font = clockFont ? clockFont : GUI.skin.font,
                fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            answer ??= new GUIStyle(GUI.skin.button) { font = speech.font, fontSize = 15 };
            string name = Target.Role == Role.Traveller ? TextFor("山道行人", "Traveller") : TextFor("采药人", "Herbalist");
            string relation = Target.Grateful ? TextFor("感激", "Grateful") :
                Target.Met ? TextFor("相识", "Met") : TextFor("初遇", "Stranger");
            float w = Mathf.Min(Screen.width - 20, 620), h = Talking ? 142 : 48;
            float bottom = FirstJourney && !Talking && Screen.width < 1560 ? 146 : 14;
            var rect = new Rect((Screen.width - w)/2, Screen.height - h - bottom, w, h);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                new Color(.07f,.13f,.15f,.96f), 0, 6);
            GUILayout.BeginArea(new Rect(rect.x+10, rect.y+6, w-20, h-12));
            GUILayout.Label(name + "   ·   " + relation + (Talking ? "" :
                TextFor("      F 交谈    Tab 切换人物", "      F Talk    Tab Select")), speech, GUILayout.Height(32));
            if (Talking)
            {
                GUILayout.Label(reply, speech, GUILayout.Height(48));
                GUILayout.BeginHorizontal();
                if (CanDecide)
                {
                    Option(Interaction.Help, TextFor("1 搬开倒木", "1 Help"));
                    Option(Interaction.Leave, TextFor("2 转身离开", "2 Leave"));
                }
                if (Target.Gift == null) Option(Interaction.GiveFood, TextFor("3 赠一份干粮", "3 Give ration"));
                if (GUILayout.Button(TextFor("Esc 结束交谈", "Esc Close"), answer, GUILayout.Height(34)))
                {
                    CloseDialogue();
                    GUIUtility.ExitGUI();
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
        }

        private void Option(Interaction action, string label)
        {
            if (!GUILayout.Button(label, answer, GUILayout.Height(34))) return;
            Choose(action);
            GUIUtility.ExitGUI();
        }
    }
}
