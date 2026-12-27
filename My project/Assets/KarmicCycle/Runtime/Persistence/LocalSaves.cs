using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using KarmicCycle.Core;
using KarmicCycle.Core.Data;
using UnityEngine;

namespace KarmicCycle.Persistence
{
    [Serializable]
    public sealed class SaveRecord
    {
        public string Slot, Mode, Area, WorldId, PlayerId;
        public WorldSnapshot World;
        public Vector3 Foot;
        public Vector2 Facing;
        public float Zoom;
    }

    public sealed class LocalSaves
    {
        private const string Header = "KarmicCycle/1";
        private const int MaxBytes = 32 * 1024 * 1024;
        private readonly string directory;
        private readonly string area;

        public LocalSaves(string directory, string area)
        {
            this.directory = Path.GetFullPath(directory);
            this.area = area;
        }

        public static string Manual(int index) => index >= 1 && index <= 3
            ? "manual-" + index : throw new ArgumentOutOfRangeException(nameof(index));

        public static string Auto(Guid id) => "auto-" + id.ToString("N");

        private static bool IsAuto(string slot) => slot != null && slot.StartsWith("auto-", StringComparison.Ordinal)
            && Guid.TryParseExact(slot.Substring(5), "N", out var id) && slot == Auto(id);

        public string FileFor(string slot)
        {
            if (!IsAuto(slot) && slot != Manual(1) && slot != Manual(2) && slot != Manual(3))
                throw new ArgumentException("存档槽无效。");
            return Path.Combine(directory, slot + ".sav");
        }

        // 仅以修改时间排列本机浏览列表，不用时间决定跨世界覆盖。
        public string[] AutoSlots()
        {
            if (!Directory.Exists(directory)) return Array.Empty<string>();
            return new DirectoryInfo(directory).GetFiles("auto-*.sav*")
                .Where(f => f.Name.EndsWith(".sav") || f.Name.EndsWith(".sav.bak"))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Select(f => f.Name.Split('.')[0]).Where(IsAuto).Distinct().ToArray();
        }

        public SaveRecord Capture(string slot, GameSession game, Vector3 foot, Vector2 facing, float zoom)
        {
            var world = game.World.Capture();
            return new SaveRecord { Slot = slot, Mode = "Normal", Area = area, WorldId = world.WorldId,
                PlayerId = world.PlayerId, World = world, Foot = foot, Facing = facing, Zoom = zoom };
        }

        private static string Digest(byte[] payload)
        {
            using var hash = SHA256.Create();
            return Convert.ToBase64String(hash.ComputeHash(payload));
        }

        private static bool Finite(float v) => !float.IsInfinity(v) && !float.IsNaN(v);

        private SaveRecord Read(string path, string slot)
        {
            if (new FileInfo(path).Length > MaxBytes) throw new NotSupportedException("存档大于当前支持范围。");
            var bytes = File.ReadAllBytes(path);
            int first = Array.IndexOf(bytes, (byte)'\n');
            if (first < 0) throw new InvalidDataException("文件头缺失。");
            var header = Encoding.ASCII.GetString(bytes, 0, first);
            if (!header.StartsWith("KarmicCycle/", StringComparison.Ordinal))
                throw new InvalidDataException("文件头损坏。");
            if (header != Header)
                throw new NotSupportedException("未知存档格式，保留原件。");
            int second = Array.IndexOf(bytes, (byte)'\n', first + 1);
            if (second < 0) throw new InvalidDataException("校验信息缺失。");
            var payload = new byte[bytes.Length - second - 1];
            Buffer.BlockCopy(bytes, second + 1, payload, 0, payload.Length);
            if (Encoding.ASCII.GetString(bytes, first + 1, second - first - 1) != Digest(payload))
                throw new InvalidDataException("存档完整性检查失败。");

            SaveRecord record;
            try { record = JsonUtility.FromJson<SaveRecord>(Encoding.UTF8.GetString(payload)); }
            catch (ArgumentException ex) { throw new InvalidDataException("存档无法解析。", ex); }
            if (record?.World == null) throw new InvalidDataException("缺少世界数据。");
            var world = record.World;
            if (record.Mode != "Normal" || record.Slot != slot || record.Area != area ||
                record.WorldId != world.WorldId || record.PlayerId != world.PlayerId ||
                (IsAuto(slot) && slot != "auto-" + world.WorldId))
                throw new NotSupportedException("槽位、模式或世界归属不匹配。");
            if (world.Version > WorldSnapshot.ConfiguredVersion || world.Inventory?.Version > 1 ||
                (world.Clock != null && world.Clock.CalendarVersion > Core.Chronology.WorldCalendar.Version))
                throw new NotSupportedException("存档版本较新，保留原件。");
            // JsonUtility 可能把旧快照缺失的引用展开为全零对象。不得丢弃实际时钟数据。
            var clock = world.Clock;
            if (world.Version == 1 && clock != null && clock.CalendarVersion == 0 && clock.Rate == 0 &&
                clock.FractionTicks == 0 && (clock.Reminders?.Length ?? 0) == 0 && (clock.Lives?.Length ?? 0) == 0 &&
                (clock.Now == null || (clock.Now.EraIndex == 0 && clock.Now.YearIndex == 0 && clock.Now.SecondOfYear == 0)))
                world.Clock = null;
            if (!Finite(record.Foot.x) || !Finite(record.Foot.z) || record.Foot.y != 0 ||
                !Finite(record.Facing.sqrMagnitude) || Mathf.Abs(record.Facing.sqrMagnitude - 1) > .001f ||
                !Finite(record.Zoom) || record.Zoom < .65f || record.Zoom > 1.5f)
                throw new InvalidDataException("位置、朝向或镜距无效。");
            try
            {
                using var probe = new GameSession();
                probe.Restore(world);
            }
            catch (ArgumentException ex) { throw new InvalidDataException("世界数据校验失败。", ex); }
            return record;
        }

        public SaveRecord Load(string slot, out bool fromBackup)
        {
            var path = FileFor(slot);
            fromBackup = false;
            try { return Read(path, slot); }
            catch (Exception e) when ((e is InvalidDataException || e is FileNotFoundException) &&
                File.Exists(path + ".bak"))
            {
                var backup = Read(path + ".bak", slot);
                fromBackup = true;
                return backup;
            }
        }

        public void Write(SaveRecord record)
        {
            string path = FileFor(record.Slot);
            Directory.CreateDirectory(directory);
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(record));
                var prefix = Encoding.ASCII.GetBytes(Header + "\n" + Digest(payload) + "\n");
                using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    file.Write(prefix, 0, prefix.Length);
                    file.Write(payload, 0, payload.Length);
                    file.Flush(true);
                }
                Read(temp, record.Slot);
                string backup = path + ".bak";
                if (File.Exists(backup))
                {
                    try { Read(backup, record.Slot); }
                    catch (InvalidDataException) { /* 有效主档可接替损坏的备份。 */ }
                }
                if (!File.Exists(path)) File.Move(temp, path);
                else
                {
                    // 仅在已有可用备份时隔离坏主档，未知版本和权限错误直接停止。
                    Load(record.Slot, out bool recovered);
                    var previous = recovered ? path + "." + Guid.NewGuid().ToString("N") + ".bad" : backup;
                    File.Replace(temp, path, previous);
                }
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
