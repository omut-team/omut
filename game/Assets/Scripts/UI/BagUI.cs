using System.Collections.Generic;
using Omut.Core;
using Omut.Fishing;
using Omut.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Omut.UI
{
    // Сумка (B): все купленные удочки, наживки, предметы и 3 динамических быстрых слота.
    // Выбери удочку и кликни по нужному быстрому слоту (или нажми 1–3), чтобы поставить её на панель.
    public class BagUI : GameWindow
    {
        private struct Entry
        {
            public string title;
            public string count;
            public string description;
            public Sprite icon;
            public int actionSlot;      // LanternSlot / ThermosSlot
            public int mapMarker;       // 1 = открыть карту
            public RodData rod;         // удочка в сумке
            public BaitType? bait;      // наживка
        }

        [SerializeField] private Sprite rodSprite;
        [SerializeField] private Sprite lanternSprite;
        [SerializeField] private Sprite thermosSprite;
        [SerializeField] private Sprite mapSprite;
        [SerializeField] private Sprite scrapSprite;
        [SerializeField] private Sprite pageSprite;
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite[] baitSprites = new Sprite[TackleBox.Order.Length];

        private RectTransform quickBar;
        private RectTransform cells;
        private RectTransform rodActions;
        private Button[] quickSlotButtons;
        private Button clearSlotButton;
        private Text info;
        private readonly List<Entry> entries = new List<Entry>();
        private RodData selectedRod;
        private Entry? selectedEntry;

        protected override Key ToggleKey => Controls.Bag;

        public void SetSprites(Sprite rod, Sprite lantern, Sprite thermos, Sprite map, Sprite scrap, Sprite page, Sprite coin, Sprite[] baits)
        {
            rodSprite = rod;
            lanternSprite = lantern;
            thermosSprite = thermos;
            mapSprite = map;
            scrapSprite = scrap;
            pageSprite = page;
            coinSprite = coin;
            baitSprites = baits;
        }

        protected override RectTransform Build(Transform canvas)
        {
            RectTransform paper = UiFactory.Window(canvas, "Bag", new Vector2(1500f, 820f), "Сумка", out _);

            Text quickLabel = UiFactory.Label(paper, "Быстрые слоты удочек (1–3):", 24, TextAnchor.MiddleLeft, UiFactory.Theme.Ink);
            quickLabel.fontStyle = FontStyle.Bold;
            UiFactory.Place(quickLabel.rectTransform, new Vector2(0f, 1f), new Vector2(600f, 34f), new Vector2(60f, -96f));

            quickBar = UiFactory.Rect(paper, "QuickSlots");
            UiFactory.Place(quickBar, new Vector2(0f, 1f), new Vector2(460f, 114f), new Vector2(60f, -134f));
            UiFactory.Row(quickBar, 14f, TextAnchor.MiddleLeft);

            Text bagLabel = UiFactory.Label(paper, "Снаряжение и удочки в сумке:", 24, TextAnchor.MiddleLeft, UiFactory.Theme.Ink);
            bagLabel.fontStyle = FontStyle.Bold;
            UiFactory.Place(bagLabel.rectTransform, new Vector2(0f, 1f), new Vector2(600f, 34f), new Vector2(60f, -258f));

            cells = UiFactory.Rect(paper, "Cells");
            UiFactory.Place(cells, new Vector2(0f, 1f), new Vector2(880f, 430f), new Vector2(60f, -298f));
            var grid = cells.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(128f, 128f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;

            info = UiFactory.Label(paper, "", 27, TextAnchor.UpperLeft, UiFactory.Theme.Ink);
            info.supportRichText = true;
            UiFactory.Place(info.rectTransform, new Vector2(1f, 1f), new Vector2(470f, 430f), new Vector2(-60f, -110f));

            rodActions = UiFactory.Rect(paper, "RodQuickActions");
            UiFactory.Place(rodActions, new Vector2(1f, 0f), new Vector2(470f, 130f), new Vector2(-60f, 120f));
            quickSlotButtons = new Button[GameSession.QuickSlotCount];
            for (int i = 0; i < GameSession.QuickSlotCount; i++)
            {
                int slot = i;
                quickSlotButtons[i] = UiFactory.Button(rodActions, $"В слот {slot + 1}", () => AssignSelectedToSlot(slot), new Vector2(148f, 52f), 22);
                UiFactory.Place(quickSlotButtons[i].GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(148f, 52f), new Vector2(i * 158f, 0f));
            }

            clearSlotButton = UiFactory.Button(rodActions, "Убрать из быстрого слота", RemoveSelectedFromQuickSlot, new Vector2(310f, 48f), 22);
            UiFactory.Place(clearSlotButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(310f, 48f), new Vector2(0f, 10f));
            rodActions.gameObject.SetActive(false);

            Text help = UiFactory.Label(paper,
                "Нажми на удочку в сумке, затем на слот 1–3 (или клавишу 1–3), чтобы переложить на панель.\nФонарь (F) и термос (C) в отдельных слотах, рыба — в трюме лодки (Tab).",
                21, TextAnchor.LowerLeft, UiFactory.Theme.InkLight);
            UiFactory.Place(help.rectTransform, new Vector2(0f, 0f), new Vector2(1280f, 64f), new Vector2(60f, 28f));

            return (RectTransform)paper.parent;
        }

        protected override void Refresh()
        {
            GameSession session = GameSession.Instance;
            if (session == null)
                return;

            Collect(session);
            BuildQuickSlots(session);

            UiFactory.ClearChildren(cells);
            foreach (Entry entry in entries)
                AddCell(entry);

            if (selectedRod != null && !session.OwnsRod(selectedRod.id))
                selectedRod = null;
            if (selectedRod == null)
                selectedRod = session.CurrentRod;

            if (selectedEntry.HasValue && selectedEntry.Value.rod == null && entries.Count > 0)
                info.text = Describe(selectedEntry.Value);
            else if (selectedRod != null)
                ShowRodInfo(session, selectedRod);
            else
                info.text = entries.Count > 0 ? Describe(entries[0]) : "";

            UpdateRodActionButtons(session);
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen || selectedRod == null)
                return;

            if (Controls.Pressed(Key.Digit1)) AssignSelectedToSlot(0);
            else if (Controls.Pressed(Key.Digit2)) AssignSelectedToSlot(1);
            else if (Controls.Pressed(Key.Digit3)) AssignSelectedToSlot(2);
        }

        private void BuildQuickSlots(GameSession session)
        {
            UiFactory.ClearChildren(quickBar);
            UiSkin skin = UiSkin.Current;

            for (int i = 0; i < GameSession.QuickSlotCount; i++)
            {
                int slot = i;
                RodData rod = session.RodInQuickSlot(slot);
                Image frame = UiFactory.SlotPanel(quickBar, "QuickSlot" + (slot + 1));
                frame.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 110f);
                var layout = frame.gameObject.AddComponent<LayoutElement>();
                layout.preferredWidth = 110f;
                layout.preferredHeight = 110f;
                frame.raycastTarget = true;

                bool equipped = rod != null && session.CurrentRod == rod;
                if (skin != null && skin.slot != null)
                    frame.sprite = equipped && skin.slotSelected != null ? skin.slotSelected : skin.slot;

                Image icon = UiFactory.Icon(frame.transform, rod != null ? (rod.sprite != null ? rod.sprite : rodSprite) : null, new Vector2(72f, 72f));
                UiFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(72f, 72f), Vector2.zero);
                icon.raycastTarget = false;
                if (icon.sprite == null)
                    icon.color = new Color(1f, 1f, 1f, 0f);

                Text num = UiFactory.HudLabel(frame.transform, (slot + 1).ToString(), 22, TextAnchor.UpperLeft);
                UiFactory.Place(num.rectTransform, new Vector2(0f, 1f), new Vector2(30f, 26f), new Vector2(10f, -6f));
                num.raycastTarget = false;

                if (rod != null)
                {
                    Text badge = UiFactory.HudLabel(frame.transform, equipped ? "в руке" : "", 16, TextAnchor.LowerCenter);
                    UiFactory.Place(badge.rectTransform, new Vector2(0.5f, 0f), new Vector2(100f, 22f), new Vector2(0f, 6f));
                    badge.color = UiFactory.Theme.Gold;
                    badge.raycastTarget = false;
                }

                frame.gameObject.AddComponent<Button>().onClick.AddListener(() => OnQuickSlotClicked(slot, rod));
            }
        }

        private void OnQuickSlotClicked(int slot, RodData existing)
        {
            GameSession session = GameSession.Instance;
            if (session == null)
                return;

            if (selectedRod != null && selectedRod != existing)
            {
                AssignSelectedToSlot(slot);
                return;
            }

            if (existing != null)
            {
                selectedRod = existing;
                selectedEntry = null;
                session.EquipQuickSlot(slot);
                Refresh();
                info.text = DescribeRod(session, existing) + $"\n\n<color=#8a3d24>Выбрана в руке (слот {slot + 1}).</color>";
            }
            else
            {
                Notifications.Show($"Выбери удочку в сумке ниже, чтобы поставить в слот {slot + 1}.");
            }
        }

        private void AssignSelectedToSlot(int slot)
        {
            GameSession session = GameSession.Instance;
            if (session == null || selectedRod == null)
                return;

            if (session.AssignQuickSlot(slot, selectedRod))
            {
                session.EquipQuickSlot(slot);
                Refresh();
                info.text = DescribeRod(session, selectedRod) + $"\n\n<color=#8a3d24>Переложена в быстрый слот {slot + 1}.</color>";
            }
        }

        private void RemoveSelectedFromQuickSlot()
        {
            GameSession session = GameSession.Instance;
            if (session == null || selectedRod == null)
                return;

            int slot = session.QuickSlotOf(selectedRod.id);
            if (slot >= 0 && session.ClearQuickSlot(slot))
            {
                Notifications.Show($"«{selectedRod.displayName}» убрана обратно в сумку.");
                Refresh();
            }
        }

        private void UpdateRodActionButtons(GameSession session)
        {
            bool show = selectedRod != null;
            rodActions.gameObject.SetActive(show);
            if (!show)
                return;

            int activeSlot = session.QuickSlotOf(selectedRod.id);
            for (int i = 0; i < GameSession.QuickSlotCount; i++)
                UiFactory.SetButtonText(quickSlotButtons[i], activeSlot == i ? $"[Слот {i + 1}]" : $"В слот {i + 1}");
            clearSlotButton.gameObject.SetActive(activeSlot >= 0);
        }

        private void ShowRodInfo(GameSession session, RodData rod)
        {
            info.text = DescribeRod(session, rod);
        }

        private static string DescribeRod(GameSession session, RodData rod)
        {
            int slot = session.QuickSlotOf(rod.id);
            string where = slot >= 0
                ? $"Быстрый слот {slot + 1}" + (session.CurrentRod == rod ? " (в руке)" : "")
                : "Лежит в сумке";
            return $"<b>{rod.displayName}</b>\n<color=#8a3d24>{where}</color>\n\n{rod.description}\n{GameSession.RodStats(rod)}";
        }

        private void Collect(GameSession session)
        {
            entries.Clear();
            TackleBox tackle = session.Tackle;
            int scrap = 0;
            foreach (GridItem item in session.Hold.Items)
                if (item.catchInfo.fishId == "scrap")
                    scrap++;

            foreach (RodData rod in session.OwnedRods())
            {
                int slot = session.QuickSlotOf(rod.id);
                string tag = slot >= 0 ? $"слот {slot + 1}" : "сумка";
                Add(rod.displayName, tag, rod.description + "\n" + GameSession.RodStats(rod), rod.sprite, -1, 0, rod, null);
            }

            for (int i = 0; i < TackleBox.Order.Length; i++)
            {
                BaitType type = TackleBox.Order[i];
                BaitData data = session.Database.FindBait(type);
                if (data == null || (!TackleBox.IsInfinite(type) && tackle.Count(type) == 0 && type != BaitType.Spoon && type != BaitType.Phosphor))
                    continue;
                Add(data.displayName, TackleBox.IsInfinite(type) ? "∞" : tackle.Count(type).ToString(), data.description, data.sprite, -1, 0, null, type);
            }

            Add("Фонарь", Mathf.RoundToInt(session.Kerosene) + "%", "Отдельный слот (F). Керосин докупай у Тараса.", lanternSprite, Hotbar.LanternSlot);
            Add("Термос", session.Thermos + "/" + GameSession.MaxThermos, "Отдельный слот (C). Снимает страх на воде.", thermosSprite, Hotbar.ThermosSlot);
            Add("Карта", "", "M: карта озера.", mapSprite, -1, 1);
            Add("Металлолом", scrap.ToString(), "Лежит в трюме лодки. Михалыч берёт его за ремонт и улучшения.", scrapSprite, -1);
            Add("Страницы дневника", session.DiaryPages + "/" + GameSession.DiaryPagesTotal, "Записи деда. Читать в журнале (J).", pageSprite, -1);
            Add("Монеты", session.Wallet.Money.ToString(), "Зарабатываются продажей улова Тарасу.", coinSprite, -1);
        }

        private void Add(string title, string count, string description, Sprite icon, int actionSlot, int mapMarker = 0, RodData rod = null, BaitType? bait = null)
        {
            entries.Add(new Entry
            {
                title = title, count = count, description = description, icon = icon,
                actionSlot = actionSlot, mapMarker = mapMarker, rod = rod, bait = bait
            });
        }

        private static string Describe(Entry e) =>
            $"<b>{e.title}</b>{(e.count.Length > 0 ? "  " + e.count : "")}\n\n{e.description}";

        private void AddCell(Entry entry)
        {
            GameSession session = GameSession.Instance;
            Image frame = UiFactory.SlotPanel(cells, entry.title);
            frame.raycastTarget = true;

            UiSkin skin = UiSkin.Current;
            if (entry.rod != null && entry.rod == selectedRod && skin != null && skin.slotSelected != null)
                frame.sprite = skin.slotSelected;

            Image icon = UiFactory.Icon(frame.transform, entry.icon, new Vector2(76f, 76f));
            UiFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(76f, 76f), new Vector2(0f, 8f));
            icon.raycastTarget = false;

            Text count = UiFactory.HudLabel(frame.transform, entry.count, 21, TextAnchor.LowerRight);
            UiFactory.Place(count.rectTransform, new Vector2(1f, 0f), new Vector2(124f, 30f), new Vector2(-10f, 6f));
            count.raycastTarget = false;

            Entry captured = entry;
            var button = frame.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() =>
            {
                if (captured.rod != null && session != null)
                {
                    selectedRod = captured.rod;
                    selectedEntry = null;
                    Refresh();
                    return;
                }

                selectedRod = null;
                selectedEntry = captured;
                UpdateRodActionButtons(session);
                info.text = Describe(captured);

                if (captured.bait.HasValue && session != null)
                {
                    if (session.Tackle.Select(captured.bait.Value))
                    {
                        Notifications.Show("На крючке: " + session.BaitTitle(captured.bait.Value));
                        info.text = Describe(captured) + "\n\n<color=#8a3d24>Поставлена на крючок.</color>";
                    }
                    else
                    {
                        Notifications.Show("Нет такой наживки. Купи у Тараса.");
                    }
                }
                else if (captured.actionSlot >= 0 && Hotbar.Instance != null)
                {
                    Hotbar.Instance.Use(captured.actionSlot);
                    Refresh();
                }
                else if (captured.mapMarker > 0)
                {
                    Close();
                    FindAnyObjectByType<MapUI>()?.Open();
                }
            });

            var hover = frame.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var enter = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                if (captured.rod != null && session != null)
                    info.text = DescribeRod(session, captured.rod);
                else
                    info.text = Describe(captured);
            });
            hover.triggers.Add(enter);
        }
    }
}
