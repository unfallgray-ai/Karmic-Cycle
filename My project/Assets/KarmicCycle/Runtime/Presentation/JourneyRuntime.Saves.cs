using System;
using System.IO;
using KarmicCycle.Core;
using KarmicCycle.Persistence;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    public partial class JourneyRuntime
    {
        private LocalSaves storage;
        private string Area => profile ? "Journey-" + profile.MapId : FirstJourney ? "FirstJourney" : EnableCombat ? "CombatLab" : EnableNpcs ? "InteractionLab" : "MovementLab";
        private LocalSaves Storage => storage ??= new LocalSaves(
            Path.Combine(Application.persistentDataPath, "KarmicCycle", Area), Area);
        private int manual = 1;
        private string selectedAuto;
        private string status = "";
        private float confirmUntil = -1;
        private bool AwaitingOverwrite => Time.unscaledTime <= confirmUntil;
        private string SaveStatus => AwaitingOverwrite
            ? TextFor("4 秒内再按 F5 确认覆盖", "Press F5 again within 4s to replace")
            : status;
        private float activeSeconds;
        private bool dirty;
        private bool exited;
        private GUIStyle saveStyle;

        public void UseSaveDirectory(string directory)
        {
            storage = new LocalSaves(directory, Area);
            selectedAuto = null;
            confirmUntil = -1;
        }

        private static GameSession NewSession() => new GameSession((name, error) =>
        {
            if (error != null) Debug.LogException(error);
            else Debug.Log("[Journey] " + name);
        });

        public void SaveTo(LocalSaves store, string slot)
        {
            var record = store.Capture(slot, Game, Motor.transform.position, Motor.Facing, Rig.TargetZoom);
            store.Write(record);
        }

        private void ValidateFoot(Vector3 foot)
        {
            if (Mathf.Abs(foot.x) > 15.5f || Mathf.Abs(foot.z) > 15.5f)
                throw new InvalidDataException("落脚点越界。");
            var body = Motor.GetComponent<CharacterController>();
            foreach (var hit in Physics.OverlapCapsule(foot + Vector3.up * body.radius,
                foot + Vector3.up * (body.height - body.radius), body.radius - 2 * body.skinWidth))
                if (!hit.isTrigger && hit != body && hit.transform.IsChildOf(transform))
                    throw new InvalidDataException("落脚点被阻挡。");
        }

        public bool LoadFrom(LocalSaves store, string slot)
        {
            var record = store.Load(slot, out bool backup);
            var foot = record.Foot;
            ValidateFoot(foot);

            var next = NewSession();
            try
            {
                next.Restore(record.World);
                if ((profile != null) != (record.World.Version >= Core.Data.WorldSnapshot.LegacyConfiguredVersion))
                    throw new InvalidDataException("存档规则与场景入口不匹配。");
                if ((next.World.Battle != null) != EnableCombat ||
                    (next.World.Battle?.Stage == Core.Combat.Training.Meditating &&
                     !Core.Combat.Battle.AtCamp(new Core.Inventory.GroundPoint(Mathf.RoundToInt(foot.x*1000),Mathf.RoundToInt(foot.z*1000)))))
                    throw new InvalidDataException("战斗模式或打坐位置不匹配。");
                if (EnableNpcs) ValidateRoster(next);
                if (record.World.Version < 3) SeedSupplies(next);
            }
            catch { next.Dispose(); throw; }

            AttachWorld(next, foot, record.Facing, record.Zoom);
            return backup;
        }

        private void AttachWorld(GameSession next, Vector3 foot, Vector2 facing, float zoom)
        {
            var previous = Game;
            Motor.Bind(next, next.World.Player.Key);
            Game = next;
            if (EnableCombat) ResetBattleView();
            if (EnableNpcs) ResetDialogue();
            Motor.RestorePose(View, foot, facing);
            bagOpen = false;
            historyScroll = Vector2.zero;
            selectedAuto = null;
            JourneyMenu = false;
            started = true;
            confirmNew = false;
            BindInventory();
            Rig.Initialize(foot, zoom);
            frameRemainder = phase = activeSeconds = 0;
            dirty = false;
            confirmUntil = -1;
            Tick(Vector2.zero, false, 0, 0);
            previous.Dispose();
            BindOutputs();
        }

        private void Attempt(Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                status = clockFont ? "操作失败，保留当前进度。详见控制台" : "Failed. See Console.";
                Debug.LogWarning("[Journey] " + e);
            }
        }

        private void NextManual()
        {
            manual = manual % 3 + 1;
            status = "";
            confirmUntil = -1;
        }

        private void NextAuto()
        {
            confirmUntil = -1;
            var slots = Storage.AutoSlots();
            if (slots.Length == 0)
            {
                selectedAuto = null;
                status = TextFor("暂无自动存档，请先开启新局。", "No auto save yet.");
                return;
            }
            selectedAuto = slots[(Array.IndexOf(slots, selectedAuto) + 1) % slots.Length];
            status = TextFor("已选自动档 ", "Auto ") + selectedAuto.Substring(5,8);
        }

        public void LoadSelected(bool automatic)
        {
            confirmNew = false;
            confirmUntil = -1;
            Attempt(() =>
            {
                string slot = LocalSaves.Manual(manual);
                if (automatic)
                {
                    var slots = Storage.AutoSlots();
                    if (slots.Length == 0)
                    {
                        selectedAuto = null;
                        status = TextFor("暂无自动存档，请先开启新局。", "No auto save yet.");
                        return;
                    }
                    slot = selectedAuto ?? slots[0];
                }
                string file = Storage.FileFor(slot);
                if (!File.Exists(file) && !File.Exists(file + ".bak"))
                {
                    status = automatic ? TextFor("该自动档已不存在，请重新选择。", "Select another auto save.") :
                        TextFor($"手动档 {manual} 为空，请换槽或开启新局。", $"Slot {manual} is empty. Choose another slot.");
                    return;
                }
                bool recovered = LoadFrom(Storage, slot);
                status = recovered ? TextFor("已从备份恢复", "Backup loaded") :
                    automatic ? TextFor("已读自动档 ", "Loaded auto ") + slot.Substring(5,8) :
                    TextFor("已读取手动档 ", "Loaded slot ") + manual;
            });
        }

        private bool HandleSaveKeys()
        {
            if (Input.GetKeyDown(KeyCode.F6)) NextManual();
            else if (Input.GetKeyDown(KeyCode.F5))
            {
                string slot = LocalSaves.Manual(manual);
                Attempt(() =>
                {
                    var file = Storage.FileFor(slot);
                    if ((File.Exists(file) || File.Exists(file + ".bak")) && !AwaitingOverwrite)
                    {
                        confirmUntil = Time.unscaledTime + 4;
                        status = "";
                        return;
                    }
                    confirmUntil = -1;
                    SaveTo(Storage, slot);
                    status = clockFont ? "已保存 " + manual : "Saved " + manual;
                });
            }
            else if (Input.GetKeyDown(KeyCode.F7)) Attempt(NextAuto);
            else if (Input.GetKeyDown(KeyCode.F9)) LoadSelected(false);
            else if (Input.GetKeyDown(KeyCode.F8)) LoadSelected(true);
            else return false;
            return true;
        }

        public void CheckAutoSave(float seconds, bool checkpoint)
        {
            if (Game.State != SessionState.Running) return;
            activeSeconds += seconds;
            dirty = true;
            if (activeSeconds < 60 && !checkpoint) return;
            activeSeconds = 0;
            Attempt(AutoSave);
        }

        private void AutoSave()
        {
            SaveTo(Storage, LocalSaves.Auto(Game.World.Id));
            dirty = false;
            status = clockFont ? "自动保存成功" : "Autosaved";
        }

        private void SaveBeforeExit()
        {
            if (exited || !ReadKeyboard || !dirty || Game?.World == null) return;
            exited = true;
            Attempt(AutoSave);
        }

        protected void OnApplicationQuit() => SaveBeforeExit();

        private void DrawSaveStatus()
        {
            var text = clockFont
                ? $"普通模式   手动槽 {manual}    F6 换槽    F5 存    F9 读\nF7 选自动档    F8 读自动档    {SaveStatus}"
                : $"Normal   Slot {manual}   F6 Next    F5 Save    F9 Load\nF7 Select auto    F8 Load auto    {SaveStatus}";
            saveStyle ??= clockFont ? new GUIStyle(GUI.skin.box)
                { font = clockFont, fontSize = 14, alignment = TextAnchor.MiddleCenter } : GUI.skin.box;
            GUI.Box(new Rect(12,79,470,54), text, saveStyle);
        }
    }
}
