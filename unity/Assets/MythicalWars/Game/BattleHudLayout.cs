using System;
using System.Collections.Generic;
using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using UnityEngine;

namespace MythicalWars.Game
{
    public sealed class BattleHudLayout : ScriptableObject
    {
        public const string ResourceName = "BattleHudLayout";
        [Serializable]
        public struct Entry
        {
            public string Key;
            public Vector2 Offset;
            public Vector2 Scale;
            public bool Hidden;
        }
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        public bool TryGet(string key, out Entry entry)
        {
            foreach (var item in entries)
                if (item.Key == key) { entry = item; return true; }
            entry = default;
            return false;
        }
        public void SetEntries(IEnumerable<Entry> edited) => entries = edited.ToArray();

        public static bool CanHide(string key) => !string.IsNullOrEmpty(key) &&
            (key == "board-divider" || key.StartsWith("board-divider-", StringComparison.Ordinal)
                || key == "battle-log" || key.StartsWith("battle-log-", StringComparison.Ordinal)
                || key is "clock-ring" or "clock-hour-marks");

        internal void Apply(IEnumerable<BattleHudPreview.Handle> handles)
        {
            foreach (var handle in handles)
                if (TryGet(handle.Key, out var item))
                {
                    if (Finite(item.Offset.x) && Finite(item.Offset.y))
                        handle.Rect.anchoredPosition += item.Offset;
                    if (Finite(item.Scale.x) && Finite(item.Scale.y) && item.Scale.x > 0 && item.Scale.y > 0)
                        handle.Rect.localScale = Vector3.Scale(handle.Rect.localScale, new Vector3(item.Scale.x, item.Scale.y, 1));
                    if (item.Hidden && CanHide(item.Key))
                        handle.Rect.gameObject.SetActive(false);
                }
        }
        private static bool Finite(float value) => !float.IsInfinity(value) && !float.IsNaN(value);
    }

    public static class BattleHudPreview
    {
        public struct Handle
        {
            public string Key, Label;
            public RectTransform Rect;
        }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<RectTransform,List<Handle>> Bound
            = new System.Runtime.CompilerServices.ConditionalWeakTable<RectTransform,List<Handle>>();
        public static IReadOnlyList<Handle> Handles(RectTransform canvasStage) =>
            Bound.TryGetValue(canvasStage, out var handles) ? (IReadOnlyList<Handle>)handles : Array.Empty<Handle>();
        public static void ConfigureFonts(Font title, Font text, Font fallback) => Ui.UseFonts(title, text, fallback);

        internal static List<Handle> Bind(RectTransform stage, BattleTable table)
        {
            var handles = new List<Handle>();
            void Add(string key, string label, RectTransform rect) => handles.Add(new Handle { Key = key, Label = label, Rect = rect });
            RectTransform Group(Transform parent, string name, float x, float y, float width, float height, Func<Transform,bool> match)
            {
                var members = parent.Cast<Transform>().Where(match).Cast<RectTransform>().ToArray();
                var rect = Ui.Rect(name, parent, x, y, width, height);
                if (members.Length > 0)
                    rect.SetSiblingIndex(members[0].GetSiblingIndex());
                foreach (var member in members)
                {
                    var offset = member.anchoredPosition - new Vector2(x, -y);
                    member.SetParent(rect, false);
                    member.anchoredPosition = offset;
                }
                return rect;
            }
            Add("clock", "Часы", Group(stage, "Clock block", 8, 347, 288, 381, t => t.name == "Clock" || t.name == "ClockText"));
            Add("end-turn", "Завершение хода", Group(stage, "End turn block", 1600, 371, 288, 288,
                t => t.name == "EndTurn" || t.name == "EndTurnGlow"));
            var manaMembers = stage.Cast<Transform>().Where(t => t.name == "ManaPanel" || t.name == "Mana" ||
                t.name == "ManaLight" || t.name == "ManaText").ToArray();
            for (var owner = 0; owner < 2; owner++)
            {
                var side = owner == 0 ? "Игрок" : "Соперник";
                var hero = table.Hero(owner);
                Add("hero-" + owner, side + " · Весь блок героя", hero.Rect);
                Add("power-" + owner, side + " · Способность", Group(hero.Rect, "Hero power block", 382, 4, 127, 173,
                    t => t.name is "Power mask" or "PowerGlow" or "PowerFrame" or "PowerCost" or "PowerCostValue"));
                Add("weapon-" + owner, side + " · Оружие", (RectTransform)hero.Body.Find("Weapon"));
                Add("health-" + owner, side + " · Здоровье", (RectTransform)hero.Body.Find("Health badge"));
                Add("armor-" + owner, side + " · Броня", (RectTransform)hero.Body.Find("Armor"));
                Add("attack-" + owner, side + " · Бонус атаки", (RectTransform)hero.Body.Find("Hero attack"));
                Add("deck-" + owner, side + " · Колода", (RectTransform)stage.Find("Deck pile " + owner));
                Add("graveyard-" + owner, side + " · Кладбище", (RectTransform)stage.Find("Graveyard " + owner));
                Add("corpses-" + owner, side + " · Трупы", (RectTransform)stage.Find("Corpses " + owner));
                var members = manaMembers.Skip(owner * (BattleEngine.MaxMana * 2 + 2)).Take(BattleEngine.MaxMana * 2 + 2).ToArray();
                Add("mana-" + owner, side + " · Мана", Group(stage, "Mana block " + owner, 1236, owner == 0 ? 824 : 126, 424, 64, members.Contains));
            }
            void Detail(string key, string label, string parentKey, string path)
            {
                var parent = handles.Find(handle => handle.Key == parentKey).Rect;
                Add(key, label, (RectTransform)parent.Find(path));
            }
            RectTransform HandleRect(string key) => handles.Find(handle => handle.Key == key).Rect;
            var clock = HandleRect("clock").Find("Clock");
            Add("clock-dial", "Часы · Циферблат целиком",
                Group(clock, "Clock dial", 0, 0, 336, 336, child => child.name != "ClockText"));
            Detail("clock-landscape", "Часы · Пейзаж и небесные тела", "clock-dial", "Clock window");
            Add("clock-ring", "Часы · Ободок", Group(HandleRect("clock-dial"), "Clock ring",
                0, 0, 336, 336, child => child.name is "Rim" or "Previous rim"));
            Add("clock-hour-marks", "Часы · Деления", Group(HandleRect("clock-dial"), "Clock marks",
                0, 0, 336, 336, child => child.name.StartsWith("Hour ", StringComparison.Ordinal)));
            // The pointer rotates as the hour advances; the authoring guide must not rotate with it.
            Add("clock-hand", "Часы · Стрелка", Group(HandleRect("clock-dial"), "Clock hand position",
                147, 45, 42, 145, child => child.name == "Pointer"));
            Add("background-art", "Фон боя · День и ночь",
                Group(stage, "Battleground background", 0, 0, Ui.Width, Ui.Height, child => child.name is "FieldDay" or "FieldNight"));
            Add("board-divider", "Разделитель поля", Group(stage, "Board divider", 350, 492, 1220, 42,
                child => child.name.StartsWith("Divider ", StringComparison.Ordinal)));
            Detail("board-divider-left", "Разделитель · Левая планка", "board-divider", "Divider left");
            Detail("board-divider-right", "Разделитель · Правая планка", "board-divider", "Divider right");
            Detail("board-divider-medallion", "Разделитель · Медальон", "board-divider", "Divider medallion");
            Add("battle-menu", "Кнопка меню", (RectTransform)stage.Find("Menu"));
            Detail("battle-menu-label", "Меню · Подпись", "battle-menu", "Label");
            Detail("battle-menu-frame", "Меню · Рамка", "battle-menu", "Frame");
            Add("battle-log", "Журнал боя", Group(stage, "Battle journal", 0, 706, 560, 254,
                child => child.name is "LogPanel" or "Log"));
            Detail("battle-log-panel", "Журнал боя · Подложка", "battle-log", "LogPanel");
            Detail("battle-log-text", "Журнал боя · Текст", "battle-log", "Log");
            Detail("end-turn-label", "Завершение хода · Подпись", "end-turn", "EndTurn/Label");
            Detail("clock-label", "Часы · Подпись времени", "clock", "Clock/ClockText");
            for (var owner = 0; owner < 2; owner++)
            {
                var side = owner == 0 ? "Игрок" : "Соперник";
                void AddDetail(string key, string label, string parentKey, string path) =>
                    Detail(key + "-" + owner, side + " · " + label, parentKey + "-" + owner, path);
                AddDetail("health-value", "Число здоровья", "health", "Health");
                AddDetail("armor-value", "Число брони", "armor", "ArmorValue");
                AddDetail("attack-value", "Число бонуса атаки", "attack", "Attack value");
                AddDetail("weapon-attack-icon", "Значок атаки оружия", "weapon", "Attack");
                AddDetail("weapon-attack-value", "Число атаки оружия", "weapon", "AttackValue");
                AddDetail("weapon-durability-icon", "Значок прочности оружия", "weapon", "Durability");
                AddDetail("weapon-durability-value", "Число прочности оружия", "weapon", "DurabilityValue");
                AddDetail("power-cost-value", "Число стоимости способности", "power", "PowerCostValue");
                AddDetail("mana-value", "Счётчик маны", "mana", "ManaText");
                AddDetail("deck-value", "Число карт в колоде", "deck", "Deck count plaque/Cards remaining");
                AddDetail("graveyard-value", "Число на кладбище", "graveyard", "Count");
                AddDetail("corpses-value", "Число трупов", "corpses", "Count");
                AddDetail("portrait-art", "Портрет героя", "hero", "Body/Portrait mask");
                AddDetail("portrait-frame", "Рамка портрета", "hero", "Body/Frame");
                AddDetail("hero-protection", "Значок защиты героя", "hero", "Body/Protected from attacks");
                AddDetail("power-art", "Иконка способности", "power", "Power mask");
                AddDetail("power-frame", "Рамка способности", "power", "PowerFrame");
                AddDetail("power-cost-icon", "Значок стоимости способности", "power", "PowerCost");
                AddDetail("weapon-art", "Изображение оружия", "weapon", "Weapon mask");
                AddDetail("weapon-frame", "Рамка оружия", "weapon", "Frame");
                AddDetail("health-icon", "Значок здоровья", "health", "Heart");
                AddDetail("armor-icon", "Значок брони", "armor", "Shield");
                AddDetail("attack-icon", "Значок бонуса атаки", "attack", "Icon");
                AddDetail("mana-panel", "Мана · Подложка", "mana", "ManaPanel");
                AddDetail("deck-base", "Подставка колоды", "deck", "Deck stand");
                AddDetail("deck-count-frame", "Рамка счётчика колоды", "deck", "Deck count plaque");
                AddDetail("graveyard-icon", "Значок кладбища", "graveyard", "Icon");
                AddDetail("graveyard-background", "Подложка кладбища", "graveyard", "Resource plaque");
                AddDetail("corpses-icon", "Значок трупов", "corpses", "Icon");
                AddDetail("corpses-background", "Подложка трупов", "corpses", "Resource plaque");
                var deck = HandleRect("deck-" + owner);
                Add("deck-cards-" + owner, side + " · Стопка рубашек",
                    Group(deck, "Deck card stack", 25, 0, 134, 182,
                        child => child.name == "Front card" || child.name.StartsWith("Deck edge ", StringComparison.Ordinal)));
                var mana = HandleRect("mana-" + owner);
                var strip = Group(mana, "Mana crystals", 0, 0, 332, 62,
                    child => child.name is "Mana" or "ManaLight");
                Add("mana-crystals-" + owner, side + " · Полоса кристаллов", strip);
                var crystals = strip.Cast<Transform>().Where(child => child.name == "Mana").ToArray();
                var lights = strip.Cast<Transform>().Where(child => child.name == "ManaLight").ToArray();
                for (var index = 0; index < crystals.Length; index++)
                {
                    var crystal = crystals[index];
                    var light = lights[index];
                    Add("mana-crystal-" + owner + "-" + index, side + " · Кристалл маны " + (index + 1),
                        Group(strip, "Mana crystal " + (index + 1), index * 30, 0, 62, 62,
                            child => child == crystal || child == light));
                }
            }
            foreach (var dynamicHandle in table.LayoutHandles) handles.Add(dynamicHandle);
            Bound.Remove(stage);
            Bound.Add(stage, handles);
            return handles;
        }

        public static void Build(RectTransform canvasStage, BattleArt art, bool night)
        {
            Ui.FrameSprite = art["Board/frame"];
            var field = new BattleField(canvasStage, art, () => {}, () => {}, () => {}, preview: true);
            field.SetNight(night);
            var board = Ui.Rect("Board", canvasStage, 0, 0, Ui.Width, Ui.Height);
            var hand = Ui.Rect("Hand", canvasStage, 0, 0, Ui.Width, Ui.Height);
            field.CreateToast(canvasStage);
            var table = new BattleTable(board, hand, art)
            {
                CardCreated = _ => {},
                MinionCreated = _ => {}
            };
            var sides = new SideSnapshot[2];
            T Set<T>(T instance, string name, object value)
            {
                typeof(T).GetProperty(name).SetValue(instance, value);
                return instance;
            }
            for (int owner = 0; owner < 2; owner++)
            {
                var side = sides[owner] = new SideSnapshot();
                Set(side, nameof(side.Class), CardClass.Warrior);
                Set(side, nameof(side.HeroName), owner == 0 ? CardLocalization.YaromirName : "");
                Set(side, nameof(side.Health), owner == 0 ? 30 : 26);
                Set(side, nameof(side.Armor), owner == 0 ? 12 : 5);
                Set(side, nameof(side.HeroProtectedFromAttacks), true);
                Set(side, nameof(side.TemporaryHeroAttack), 3);
                Set(side, nameof(side.WeaponCardId), "KNZ-018");
                Set(side, nameof(side.WeaponAttack), 3);
                Set(side, nameof(side.WeaponDurability), 2);
                Set(side, nameof(side.PowerCost), 2);
                Set(side, nameof(side.PowerId), owner == 0
                    ? night ? HeroPowerId.YaromirShield : HeroPowerId.YaromirSword
                    : night ? HeroPowerId.WarriorTorch : HeroPowerId.WarriorRecruit);
                Set(side, nameof(side.Mana), 3);
                Set(side, nameof(side.MaxMana), 6);
                Set(side, nameof(side.Deck), 24);
                Set(side, nameof(side.Graveyard), 3);
                Set(side, nameof(side.Corpses), 2);
                Set(side, nameof(side.Hand), Array.Empty<CardSnapshot>());
                var minion = new MinionSnapshot();
                Set(minion, nameof(minion.CardId), owner == 0 ? "KNZ-002" : "KNZ-003");
                Set(minion, nameof(minion.Uid), "preview-" + owner);
                Set(minion, nameof(minion.Health), 2);
                Set(minion, nameof(minion.MaxHealth), 2);
                Set(minion, nameof(minion.BaseHealth), 2);
                Set(minion, nameof(minion.Attack), 2);
                Set(minion, nameof(minion.BaseAttack), 2);
                Set(side, nameof(side.Board), new[] { minion });
            }
            var snapshot = new BattleSnapshot();
            Set(snapshot, nameof(snapshot.Time), night ? 4 : 12);
            Set(snapshot, nameof(snapshot.Sides), sides);
            Set(snapshot, nameof(snapshot.Journal), new[] {
                CardLocalization.Text("Начало боя", "Пачатак бою", "Początek walki", "Battle begins"),
                CardLocalization.Text("Игрок добрал карту", "Гулец дабраў карту", "Gracz dobrał kartę", "Player drew a card")
            });
            Set(snapshot, nameof(snapshot.Phase), BattlePhase.Battle);
            field.Show(snapshot, true, true);
            table.Show(snapshot, BattleHighlights.None);
            // Static sample cards occupy the same space as the real hand, without starting tweens in Edit Mode.
            var example = new[] { "KNZ-002", "KNZ-003", "KNZ-015", "KNZ-018", "KNZ-021" };
            for (var i = 0; i < example.Length; i++)
            {
                var view = CardView.Create(hand, art, example[i], null);
                view.Rect.anchoredPosition = new Vector2(660 + i * 150, -1084 - (i - 2) * (i - 2) * 2.1f);
                view.Rect.localEulerAngles = new Vector3(0, 0, (2 - i) * 3.5f);
            }
            for (var i = 0; i < 3; i++)
            {
                var image = Ui.Image("Enemy card (sample)", board, art["Board/card_back"], 0, 0, 120, 180);
                image.rectTransform.anchoredPosition = new Vector2(860 + i * 100, i == 1 ? 20 : 21.2f);
                image.rectTransform.localEulerAngles = new Vector3(0, 0, (i - 1) * 3);
                image.transform.SetAsFirstSibling();
            }
            table.AttachLayoutSamples();
            Bind(canvasStage, table);
        }
    }
}