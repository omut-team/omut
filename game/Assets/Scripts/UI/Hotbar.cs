using System.Collections.Generic;
using Omut.Core;
using Omut.Fishing;
using Omut.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Omut.UI
{
    // Нижняя панель быстрого доступа:
    // 1-3 — 3 динамических быстрых слота для удочек (перекладываются из сумки B);
    // отдельно выделены 2 слота: керосиновая лампа (F) и термос с чаем (C).
    public class Hotbar : MonoBehaviour
    {
        public static Hotbar Instance { get; private set; }

        public const int RodSlots = GameSession.QuickSlotCount; // 3
        public const int LanternSlot = 3;
        public const int ThermosSlot = 4;
        public const int SlotCount = 5;

        private static readonly Key[] RodKeys = { Key.Digit1, Key.Digit2, Key.Digit3 };
        private static readonly string[] SlotHints = { "1", "2", "3", "F", "C" };

        [SerializeField] private Sprite rodSprite;
        [SerializeField] private Sprite lanternSprite;
        [SerializeField] private Sprite thermosSprite;
        [SerializeField] private Sprite mapSprite;
        [SerializeField] private Sprite[] baitSprites = new Sprite[TackleBox.Order.Length];

        private RectTransform bar;
        private readonly Image[] frames = new Image[SlotCount];
        private readonly Image[] icons = new Image[SlotCount];
        private readonly Image[] baitBadges = new Image[RodSlots];
        private readonly Text[] counts = new Text[SlotCount];
        private Text caption;
        private float captionTimer;
        private int lastKeroseneInt = -1;
        private int lastThermosInt = -1;
        private int lastSelectedView = -1;
        private bool lastLanternOnView;
        private Omut.World.Zone lastZoneView;
        private BaitType lastBaitView = (BaitType)(-1);
        private readonly string[] lastRodIds = new string[RodSlots];
        private bool captionFading;

        // 0..2 — быстрый слот удочки, 3 — фонарь.
        public int Selected { get; private set; }

        public static bool HoldsLantern => Instance != null && Instance.Selected == LanternSlot;

        // Предмет в руке Сымона (фонарь или выбранная удочка).
        public static Sprite HeldSprite
        {
            get
            {
                if (Instance == null)
                    return null;
                if (HoldsLantern)
                    return Instance.lanternSprite;
                return GameSession.Instance != null && GameSession.Instance.CurrentRod != null ? RodSprite : null;
            }
        }

        public static Sprite RodSprite
        {
            get
            {
                GameSession session = GameSession.Instance;
                if (session != null && session.CurrentRod != null && session.CurrentRod.sprite != null)
                    return session.CurrentRod.sprite;
                return Instance != null ? Instance.rodSprite : null;
            }
        }

        public void SetSprites(Sprite rod, Sprite lantern, Sprite thermos, Sprite map, Sprite[] baits)
        {
            rodSprite = rod;
            lanternSprite = lantern;
            thermosSprite = thermos;
            mapSprite = map;
            baitSprites = baits;
        }

        private void Awake()
        {
            Instance = this;
            Build();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Build()
        {
            Canvas canvas = UiFactory.CreateCanvas("HotbarCanvas", 21, transform);
            const float size = 92f, gap = 8f, utilityGap = 28f;
            float rodsWidth = RodSlots * size + (RodSlots - 1) * gap;
            float width = rodsWidth + utilityGap + 2 * size + gap;

            bar = UiFactory.Rect(canvas.transform, "Hotbar");
            UiFactory.Place(bar, new Vector2(0.5f, 0f), new Vector2(width, size + 16f), new Vector2(0f, 14f));

            // Отдельный фон для 2 выделенных слотов снаряжения (лампа и термос).
            Image utilityTray = UiFactory.HudPanel(bar, "UtilityDock");
            utilityTray.color = new Color(0.18f, 0.14f, 0.11f, 0.78f);
            float utilityX = rodsWidth + utilityGap - 8f;
            UiFactory.Place(utilityTray.rectTransform, new Vector2(0f, 0.5f), new Vector2(2 * size + gap + 16f, size + 14f), new Vector2(utilityX, 0f));

            // Тонкий деревянный разделитель между 3 быстрыми слотами и 2 отдельными слотами.
            Image divider = UiFactory.Panel(bar, "Divider", new Color(0.55f, 0.45f, 0.30f, 0.65f));
            divider.raycastTarget = false;
            UiFactory.Place(divider.rectTransform, new Vector2(0f, 0.5f), new Vector2(3f, size - 16f), new Vector2(rodsWidth + utilityGap * 0.5f - 1.5f, 0f));

            for (int i = 0; i < SlotCount; i++)
            {
                Image frame = UiFactory.SlotPanel(bar, "Slot" + (i + 1));
                float x = i < RodSlots
                    ? i * (size + gap)
                    : rodsWidth + utilityGap + (i - RodSlots) * (size + gap);
                UiFactory.Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(size, size), new Vector2(x, 0f));
                frames[i] = frame;

                int index = i;
                frame.raycastTarget = true;
                frame.gameObject.AddComponent<Button>().onClick.AddListener(() => Use(index));

                Sprite initial = i == LanternSlot ? lanternSprite : (i == ThermosSlot ? thermosSprite : (i == 0 ? rodSprite : null));
                Image icon = UiFactory.Icon(frame.transform, initial, new Vector2(60f, 60f));
                UiFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(60f, 60f), Vector2.zero);
                icon.raycastTarget = false;
                if (initial == null)
                    icon.color = new Color(1f, 1f, 1f, 0f);
                icons[i] = icon;

                if (i < RodSlots)
                {
                    Image badge = UiFactory.Icon(frame.transform, null, new Vector2(28f, 28f));
                    UiFactory.Place(badge.rectTransform, new Vector2(1f, 1f), new Vector2(28f, 28f), new Vector2(-6f, -6f));
                    badge.raycastTarget = false;
                    badge.enabled = false;
                    baitBadges[i] = badge;
                }

                Text hint = UiFactory.HudLabel(frame.transform, SlotHints[i], 20, TextAnchor.UpperLeft);
                UiFactory.Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(32f, 26f), new Vector2(9f, -5f));
                hint.raycastTarget = false;

                counts[i] = UiFactory.HudLabel(frame.transform, "", 20, TextAnchor.LowerRight);
                UiFactory.Place(counts[i].rectTransform, new Vector2(1f, 0f), new Vector2(82f, 26f), new Vector2(-8f, 5f));
                counts[i].raycastTarget = false;
            }

            caption = UiFactory.HudLabel(canvas.transform, "", 26, TextAnchor.MiddleCenter);
            UiFactory.Place(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(720f, 36f), new Vector2(0f, 20f + size + 10f));
            caption.color = UiFactory.Theme.Gold;
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            GameSession session = GameSession.Instance;
            GameState state = game != null ? game.CurrentState : GameState.Sailing;

            if (session != null && state == GameState.Fishing && HoldsLantern)
                SyncSelectionFromSession(session);

            bool visible = session != null && state == GameState.Sailing;
            if (bar.gameObject.activeSelf != visible)
            {
                bar.gameObject.SetActive(visible);
                caption.gameObject.SetActive(visible);
            }
            if (!visible)
                return;

            if (!HoldsLantern)
                SyncSelectionFromSession(session);

            if (state == GameState.Sailing && GameWindow.Active == null)
            {
                for (int i = 0; i < RodSlots; i++)
                    if (Controls.Pressed(RodKeys[i]))
                        Use(i);

                float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
                if (wheel > 0.01f) Scroll(-1);
                else if (wheel < -0.01f) Scroll(1);
            }

            UpdateView(session);
        }

        private void SyncSelectionFromSession(GameSession session)
        {
            if (session.CurrentRod == null)
                return;
            int activeSlot = session.QuickSlotOf(session.CurrentRod.id);
            if (activeSlot >= 0 && Selected != activeSlot)
                Selected = activeSlot;
        }

        private void Scroll(int step)
        {
            GameSession session = GameSession.Instance;
            if (session == null)
                return;

            var valid = new List<int>(RodSlots + 1);
            for (int i = 0; i < RodSlots; i++)
                if (session.RodInQuickSlot(i) != null)
                    valid.Add(i);
            valid.Add(LanternSlot);

            int idx = valid.IndexOf(Selected);
            int nextIdx = idx < 0 ? 0 : (idx + step + valid.Count) % valid.Count;
            Use(valid[nextIdx]);
        }

        public void Use(int slot)
        {
            GameSession session = GameSession.Instance;
            if (session == null)
                return;

            if (slot >= 0 && slot < RodSlots)
            {
                RodData rod = session.RodInQuickSlot(slot);
                if (rod == null)
                {
                    Notifications.Show($"Быстрый слот {slot + 1} пуст. Поставь удочку в сумке (B).");
                    return;
                }

                int prev = Selected;
                Selected = slot;
                session.EquipQuickSlot(slot);
                if (prev != slot)
                    GameEvents.RaisePlaySound("slot");
                ShowCaption(rod.displayName);
            }
            else if (slot == LanternSlot)
            {
                bool wasHolding = HoldsLantern;
                Selected = LanternSlot;
                ShowCaption("Фонарь");
                if (!wasHolding)
                    GameEvents.RaisePlaySound("slot");
                if (Lantern.Instance != null && (wasHolding || !Lantern.Instance.IsOn))
                    Lantern.Instance.Toggle();
            }
            else if (slot == ThermosSlot)
            {
                PanicEffects.DrinkTea(session);
            }
        }

        public void TakeInHand(bool lantern)
        {
            GameSession session = GameSession.Instance;
            if (lantern)
            {
                Selected = LanternSlot;
                ShowCaption("Фонарь горит");
                return;
            }

            if (HoldsLantern && session != null)
            {
                int slot = session.CurrentRod != null ? session.QuickSlotOf(session.CurrentRod.id) : 0;
                Selected = slot >= 0 ? slot : 0;
                RodData rod = session.RodInQuickSlot(Selected) ?? session.CurrentRod;
                ShowCaption(rod != null ? rod.displayName : "Удочка");
            }
        }

        private void ShowCaption(string text)
        {
            caption.text = text;
            captionTimer = 2f;
            captionFading = true;
            caption.color = new Color(caption.color.r, caption.color.g, caption.color.b, 1f);
        }

        private Sprite FindBaitSprite(GameSession session, BaitType bait)
        {
            int idx = System.Array.IndexOf(TackleBox.Order, bait);
            if (baitSprites != null && idx >= 0 && idx < baitSprites.Length && baitSprites[idx] != null)
                return baitSprites[idx];
            BaitData data = session.Database != null ? session.Database.FindBait(bait) : null;
            return data != null ? data.sprite : null;
        }

        private void UpdateView(GameSession session)
        {
            UiSkin skin = UiSkin.Current;
            bool lanternOn = Lantern.Instance != null && Lantern.Instance.IsOn;
            Omut.World.Zone currentZone = Omut.World.ZoneTracker.Current;
            BaitType currentBait = session.Tackle.Current;

            bool slotsChanged = Selected != lastSelectedView
                                || lanternOn != lastLanternOnView
                                || currentZone != lastZoneView
                                || currentBait != lastBaitView;

            if (!slotsChanged)
            {
                for (int i = 0; i < RodSlots; i++)
                {
                    RodData rod = session.RodInQuickSlot(i);
                    string id = rod != null ? rod.id : null;
                    if (id != lastRodIds[i])
                    {
                        slotsChanged = true;
                        break;
                    }
                }
            }

            if (slotsChanged)
            {
                lastSelectedView = Selected;
                lastLanternOnView = lanternOn;
                lastZoneView = currentZone;
                lastBaitView = currentBait;

                for (int i = 0; i < SlotCount; i++)
                {
                    bool activeSlot = i == Selected || (i == LanternSlot && lanternOn);
                    if (skin != null && skin.slot != null)
                        frames[i].sprite = activeSlot && skin.slotSelected != null ? skin.slotSelected : skin.slot;
                    frames[i].color = activeSlot ? Color.white : (i >= RodSlots ? new Color(1f, 0.96f, 0.88f, 0.92f) : new Color(1f, 1f, 1f, 0.85f));
                    frames[i].rectTransform.localScale = Vector3.one * (i == Selected ? 1.08f : 1f);
                }

                Sprite currentBaitIcon = FindBaitSprite(session, currentBait);
                for (int i = 0; i < RodSlots; i++)
                {
                    RodData rod = session.RodInQuickSlot(i);
                    lastRodIds[i] = rod != null ? rod.id : null;
                    bool fitsZone = rod == null || currentZone == null || rod.FitsZone(currentZone.Id);

                    icons[i].sprite = rod != null ? (rod.sprite != null ? rod.sprite : rodSprite) : null;
                    if (icons[i].sprite != null)
                        icons[i].color = fitsZone ? Color.white : new Color(0.75f, 0.45f, 0.45f, 0.65f);
                    else
                        icons[i].color = new Color(1f, 1f, 1f, 0f);

                    bool isEquipped = !HoldsLantern && i == Selected && rod != null;
                    baitBadges[i].enabled = isEquipped && currentBaitIcon != null;
                    baitBadges[i].sprite = currentBaitIcon;

                    if (rod == null)
                    {
                        counts[i].text = "";
                    }
                    else if (!fitsZone)
                    {
                        counts[i].text = "не тут";
                        counts[i].color = UiFactory.Theme.Bad;
                    }
                    else if (rod.twinBobbers)
                    {
                        counts[i].text = "x2";
                        counts[i].color = UiFactory.Theme.Gold;
                    }
                    else
                    {
                        counts[i].text = "";
                    }
                }

                icons[LanternSlot].sprite = lanternSprite;
                icons[ThermosSlot].sprite = thermosSprite;
            }

            int keroseneInt = Mathf.RoundToInt(session.Kerosene);
            if (keroseneInt != lastKeroseneInt)
            {
                lastKeroseneInt = keroseneInt;
                counts[LanternSlot].text = keroseneInt + "%";
                if (session.Kerosene > 15f)
                    counts[LanternSlot].color = Color.white;
            }

            if (session.Kerosene <= 15f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
                counts[LanternSlot].color = Color.Lerp(UiFactory.Theme.Bad, new Color(1f, 0.75f, 0.75f, 0.4f), pulse);
            }

            if (session.Thermos != lastThermosInt)
            {
                lastThermosInt = session.Thermos;
                counts[ThermosSlot].text = session.Thermos.ToString();
                counts[ThermosSlot].color = session.Thermos > 0 ? Color.white : UiFactory.Theme.Bad;
            }

            if (captionFading)
            {
                captionTimer -= Time.deltaTime;
                if (captionTimer <= 0f)
                {
                    captionTimer = 0f;
                    captionFading = false;
                }
                caption.color = new Color(caption.color.r, caption.color.g, caption.color.b, Mathf.Clamp01(captionTimer));
            }
        }
    }
}
