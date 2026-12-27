using System.Linq;
using KarmicCycle.Core.Causality;
using KarmicCycle.Core.Chronology;
using KarmicCycle.Core.Social;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    public partial class JourneyRuntime
    {
        private bool historyOpen;
        private GUIStyle historyStyle;
        private Vector2 historyScroll;
        private Npc Traveller => Game.World.Npcs.All.First(n => n.Role == Role.Traveller);
        public bool StartTrial() => EnableNpcs && !Talking && !bagOpen &&
            (EnableCombat ? Game.Cultivate(FootPoint) : Game.BeginPracticeTrial(Traveller.Key, FootPoint));

        private decimal PracticeRemaining =>
            Game.World.Journal.Get(Traveller.Key, FactKind.PracticeStarted).At
            + Game.World.Journal.Duration - Game.World.Clock.Seconds;

        private string TrialHint()
        {
            var npc = Traveller;
            var journal = Game.World.Journal;
            if (!npc.Met || npc.Decision == Decision.Undecided)
                return TextFor("先与山道行人交谈，决定是否相助", "Speak to the traveller and make a choice");
            if (EnableCombat && !journal.Has(npc.Key, FactKind.PracticeStarted)) return TrainingHint();
            if (EnableCombat && journal.Has(npc.Key, FactKind.Revisited) && Game.World.Battle.Capture().Victories == 1)
                return TextFor("再次向上挑战山猪，对比普通攻击", "Head up to compare your new attack");
            if (journal.Has(npc.Key, FactKind.Revisited))
                return TextFor("已回访行人，按 J 查看经历", "Revisit complete. Press J for history");
            if (journal.Has(npc.Key, FactKind.PracticeFinished))
                return TextFor(EnableCombat ? "修炼完成，回访行人并再次挑战山猪" : "练习结束，回到行人身边按 F 交谈", "Practice complete. Return and press F");
            var start = journal.Get(npc.Key, FactKind.PracticeStarted);
            if (start != null)
            {
                decimal remaining = PracticeRemaining;
                return TextFor($"{(EnableCombat ? "打坐" : "练习")}剩余 {remaining} 秒，T 可推进时间", $"Practice: {remaining}s left. T advances time");
            }
            return FootPoint.InReach(npc.Pose(Game.World.Clock.Date).Point)
                ? TextFor("离开行人身边，再按 R 启动练习计时", "Move away from the traveller, then press R")
                : TextFor("按 R 启动一小时练习计时", "R starts a one-hour practice timer");
        }

        private string Description(Fact fact)
        {
            string name = Game.World.Npcs.Find(fact.Person).Role == Role.Traveller
                ? TextFor("行人", "Traveller") : TextFor("采药人", "Herbalist");
            if (clockFont == null) return name + "   " + fact.Kind;
            return fact.Kind switch
            {
                FactKind.Met => "结识了" + name,
                FactKind.Help => "选择搬开倒木",
                FactKind.Left => "选择转身离开",
                FactKind.Freed => "行人脱困",
                FactKind.StillTrapped => "行人仍被困在树下",
                FactKind.GaveFood => "送给" + name + "一份干粮",
                FactKind.PracticeStarted => EnableCombat ? "消耗一株灵草，开始打坐" : "开始练习计时",
                FactKind.PracticeFinished => profile ? "首次突破至淬体初期" : EnableCombat ? "完成第一次修炼" : "练习计时结束",
                FactKind.Revisited => "练习后回访行人",
                FactKind.ShortcutLearned => "从行人口中得知猎人小道",
                FactKind.Recognized => "行人认出了我，没有指路",
                _ => ""
            };
        }

        private void DrawHistory()
        {
            if (Talking || bagOpen || (FirstJourney && !historyOpen)) return;
            historyStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 15,
                font = clockFont != null ? clockFont : GUI.skin.font, alignment = TextAnchor.MiddleLeft };
            float width = Mathf.Min(410, Screen.width - 24);
            float height = historyOpen ? Mathf.Min(426, Screen.height - 100) : 48;
            var rect = new Rect(Screen.width-width-12,12,width,height);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                new Color(.08f,.15f,.14f,.96f),0,6);
            GUILayout.BeginArea(new Rect(rect.x+12,rect.y+6,width-24,height-12));
            GUILayout.Label("J    " + TrialHint(), historyStyle, GUILayout.Height(34));
            if (historyOpen)
            {
                var log = Game.World.Journal.History;
                if (log.Count == 0) GUILayout.Label(TextFor("尚无经历", "No entries"), historyStyle);
                historyScroll = GUILayout.BeginScrollView(historyScroll);
                for (int i = log.Count - 1; i >= 0; --i)
                {
                    var fact = log[i];
                    var time = new WorldDate(fact.At);
                    string when = fact.Imported ? TextFor("旧档", "Legacy") :
                        $"{time.YearsElapsed+1m}/{time.Month}/{time.Day} {time.Hour:00}:{time.Minute:00}";
                    GUILayout.Label(when + "    " + Description(fact), historyStyle);
                }
                GUILayout.EndScrollView();
            }
            GUILayout.EndArea();
        }
    }
}
