using System;
using System.Linq;
using KarmicCycle.Core;
using KarmicCycle.Core.Inventory;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    public sealed partial class MovementLab
    {
        private GameObject lootRoot, heldSword;
        private bool bagOpen;
        public bool InventoryOpen => bagOpen;
        public void ToggleInventory() => bagOpen = !bagOpen;
        private Vector2 bagScroll;
        private float noticeUntil;
        private string notice = "";
        private string BagNotice
        {
            get => FirstJourney && Time.unscaledTime >= noticeUntil ? "" : notice;
            set
            {
                notice = value;
                noticeUntil = Time.unscaledTime + 3f;
            }
        }
        private GUIStyle bagLabel, bagButton;
        private PlayerInventory Pack => Game.World.Inventory;
        private GroundPoint FootPoint => new GroundPoint(Mathf.RoundToInt(Motor.transform.position.x * 1000),
            Mathf.RoundToInt(Motor.transform.position.z * 1000));

        private static void SeedSupplies(GameSession session)
        {
            session.PlaceItem(Guid.NewGuid(), "lab.herb", ItemSpec.Herb, Grade.Fine, 6, new GroundPoint(-850, 350));
            session.PlaceItem(Guid.NewGuid(), "lab.food", ItemSpec.Food, Grade.Common, 3, new GroundPoint(350, -1100));
            session.PlaceItem(Guid.NewGuid(), "lab.sword", ItemSpec.Sword, Grade.Common, 1, new GroundPoint(1150, 950));
            session.PlaceItem(Guid.NewGuid(), "lab.ore", ItemSpec.Ore, Grade.Common, 2, new GroundPoint(-2500, -2100));
        }

        private void BindInventory()
        {
            BagNotice = "";
            bagScroll = Vector2.zero;
            Game.Events.Subscribe<InventoryChanged>(_ =>
            {
                if (FirstJourney) BagNotice = "";
                RefreshItems();
            });
            RefreshItems();
        }

        private static Vector3 Position(GroundPoint p) => new Vector3(p.X / 1000f, 0, p.Z / 1000f);

        private void RefreshItems()
        {
            if (lootRoot != null)
            {
                lootRoot.SetActive(false);
                Destroy(lootRoot);
            }
            lootRoot = Child("Ground items");
            foreach (var item in Pack.Items.Where(i => i.Location == Place.Ground))
            {
                var pos = Position(item.Point);
                var root = lootRoot.transform;
                if (item.Spec == ItemSpec.SpiritHerb)
                    Shape("Spirit herb", pos + Vector3.up*.4f, new Vector3(.4f,.8f,.4f), "36F4CE", false, root, PrimitiveType.Sphere);
                else if (item.Spec == ItemSpec.Herb)
                {
                    for (int i = -1; i <= 1; i++)
                        Shape("Leaf", pos + new Vector3(.1f*i,.19f,0), new Vector3(.11f,.41f,.12f),
                            "397342", false, root, PrimitiveType.Sphere).localRotation = Quaternion.Euler(0,0,-25*i);
                }
                else if (item.Spec == ItemSpec.Sword)
                    Sword(root, pos + Vector3.up*.08f).localRotation = Quaternion.Euler(0,12,90);
                else if (item.Spec == ItemSpec.Food)
                    Shape("Ration", pos + Vector3.up*.15f, new Vector3(.4f,.28f,.33f), "D59A43", false, root);
                else Shape("Ore", pos + Vector3.up*.26f, new Vector3(.6f,.52f,.6f), "566174", false, root, PrimitiveType.Sphere);
            }
            if (heldSword == null)
                heldSword = Sword(Motor.transform, new Vector3(.39f,.92f,.32f)).gameObject;
            heldSword.SetActive(Pack.Items.Any(i => i.Location == Place.Hand));
        }

        private Transform Sword(Transform parent, Vector3 point)
        {
            var blade = Shape("Wooden sword", point, new Vector3(.105f,1.08f,.09f), "9D572F", false, parent);
            Shape("Guard", new Vector3(0,-.28f,0), new Vector3(3,.055f,1.35f), "60341E", false, blade);
            return blade;
        }

        private bool Reachable(ItemStack item)
        {
            if (item.Location != Place.Ground) return true;
            return FootPoint.InReach(item.Point) && !Physics.Linecast(Motor.transform.position + Vector3.up*.35f,
                Position(item.Point) + Vector3.up*.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private ItemStack Nearest() => Pack.Items.Where(i => i.Location == Place.Ground && Reachable(i))
            .OrderByDescending(i => i.Spec == ItemSpec.SpiritHerb)
            .ThenBy(i => FootPoint.DistanceSquared(i.Point)).ThenBy(i => i.Id).FirstOrDefault();

        public bool Transfer(ItemStack item, Place target, int count)
        {
            if (Game.State != SessionState.Running || item == null || !Reachable(item) || !Pack.Items.Contains(item))
                return false;
            return Game.MoveItem(Guid.NewGuid(), Motor.Key, item.Id, item.Location, target, count, FootPoint);
        }

        private string TextFor(string chinese, string english) => clockFont != null ? chinese : english;
        private string ItemName(ItemStack item) => TextFor(item.Spec.Name, item.Spec.Id);

        private void Act(ItemStack item, Place target, int count)
        {
            try
            {
                BagNotice = Transfer(item, target, count)
                    ? ItemName(item) + " × " + count + "  " + TextFor("已完成", "OK")
                    : TextFor("请靠近物品并恢复游戏", "Move closer and resume");
            }
            catch (ArgumentException error) { BagNotice = TextFor(error.Message, "Check capacity or equipment"); }
        }

        private void HandleInventoryKeys()
        {
            if (Input.GetKeyDown(KeyCode.B)) ToggleInventory();
            if (Input.GetKeyDown(KeyCode.Escape)) bagOpen = false;
            if (Input.GetKeyDown(KeyCode.E))
            {
                var item = Nearest();
                if (item == null) BagNotice = TextFor("附近没有可拾取物品", "No item in reach");
                else Act(item, Place.Basket, Input.GetKey(KeyCode.LeftShift) ? 1 : item.Count);
            }
        }

        private string Capacity(Place place)
        {
            var name = place == Place.Basket ? TextFor("背篓", "Basket") : TextFor("布包", "Bag");
            var grams = Pack.Grams(place);
            var warning = grams > PlayerInventory.SuggestedGrams(place) ? " !" : "";
            return $"{name}  {Pack.Volume(place)/100f:0.##}/{PlayerInventory.MaxVolume(place)/100}{TextFor("格","u")}   " +
                $"{grams/1000f:0.##}/{PlayerInventory.MaxGrams(place)/1000} kg{warning}";
        }

        private void DrawInventory()
        {
            if (bagLabel == null)
            {
                bagLabel = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleLeft };
                bagButton = new GUIStyle(GUI.skin.button) { fontSize = 14 };
                if (clockFont != null) bagLabel.font = bagButton.font = clockFont;
            }
            var near = Nearest();
            var hint = TextFor("B 行囊    E 拾取    Shift+E 拾一件", "B Pack    E Pick up    Shift+E Take one");
            if (near != null) hint += "    " + ItemName(near) + " × " + near.Count;
            if (!bagOpen)
            {
                if (FirstJourney) return;
                GUI.Box(new Rect(12,138,470,54), "");
                GUI.Label(new Rect(24,140,446,24), hint, bagLabel);
                GUI.Label(new Rect(24,163,446,24), BagNotice, bagLabel);
                return;
            }

            float width = Mathf.Min(470, Screen.width - 24);
            float height = Mathf.Min(480, Screen.height - 24);
            var area = new Rect(Screen.width - width - 12, 12, width, height);
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                new Color(.08f,.16f,.16f,.97f), 0, 6);
            GUILayout.BeginArea(new Rect(area.x+12,area.y+8,width-24,height-16));
            GUILayout.BeginHorizontal();
            GUILayout.Label(TextFor("随身行囊", "Inventory") + $"    {Pack.CarriedGrams/1000f:0.##} kg    " +
                TextFor("已食用 ", "Eaten ") + Pack.MealsUsed, bagLabel);
            if (GUILayout.Button("B  ×", bagButton, GUILayout.Width(60))) bagOpen = false;
            GUILayout.EndHorizontal();
            GUILayout.Label(Capacity(Place.Basket) + "     " + Capacity(Place.Bag), bagLabel);
            GUILayout.Label(hint, bagLabel);
            GUILayout.Label(BagNotice, bagLabel);
            bagScroll = GUILayout.BeginScrollView(bagScroll);
            foreach (var item in Pack.Items.Where(Reachable).OrderByDescending(i => i.Location).ThenBy(i => i.Id).ToArray())
            {
                var location = item.Location == Place.Ground ? "地面" : item.Location == Place.Hand ? "手持" :
                    item.Location == Place.Basket ? "背篓" : "布包";
                string grade = item.Quality == Grade.Fine ? "上品" : "普通";
                GUILayout.Label(TextFor(location, item.Location.ToString()) + "   " + ItemName(item) +
                    $" × {item.Count}   " + TextFor(grade, item.Quality.ToString()) + "   " + item.Source, bagLabel);
                GUILayout.BeginHorizontal();
                if (item.Location == Place.Hand) Button(item, Place.Basket, "卸下入篓", "Unequip");
                else if (item.Location != Place.Basket) Button(item, Place.Basket, "入篓", "Basket");
                if (item.Location != Place.Bag && !item.Spec.Equippable) Button(item, Place.Bag, "入包", "Bag");
                if (item.Location != Place.Ground)
                {
                    if (item.Spec.Equippable && item.Location != Place.Hand) Button(item, Place.Hand, "装备", "Equip");
                    if (item.Spec.Edible) Button(item, Place.Used, "食用", "Eat");
                    Button(item, Place.Ground, "放下", "Drop");
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(6);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void Button(ItemStack item, Place target, string chinese, string english)
        {
            if (GUILayout.Button(TextFor(chinese, english), bagButton))
            {
                Act(item, target, 1);
                GUIUtility.ExitGUI();
            }
        }
    }
}
