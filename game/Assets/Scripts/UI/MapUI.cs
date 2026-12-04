using System.Collections.Generic;
using Omut.Core;
using Omut.Player;
using Omut.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Omut.UI
{
    // Карта озера (M): пиратская карта на потрёпанном пергаменте по центру экрана. Можно плыть/идти, не закрывая карту.
    public class MapUI : GameWindow
    {
        private const float MapWidth = 1360f;

        [Tooltip("Картинка карты (Art/Map/world_map). Совпадает с миром игры")]
        [SerializeField] private Sprite mapSprite;

        private RectTransform map;
        private RectTransform boatMarker;
        private RectTransform heroMarker;
        private RectTransform bossMarker;
        private RectTransform objectiveMarker;
        private float nextObjectiveRefresh;
        private readonly List<RectTransform> animatedMarkers = new List<RectTransform>();
        [Tooltip("Какую часть мира показывает картинка")]
        [SerializeField] private Rect world = new Rect(-50f, -28.14f, 100f, 56.28f);

        public void Setup(Sprite sprite, Rect worldRect)
        {
            mapSprite = sprite;
            world = worldRect;
        }
        private bool zonesBuilt;

        protected override Key ToggleKey => Controls.Map;
        protected override GameState WindowState => GameState.Sailing;

        protected override RectTransform Build(Transform canvas)
        {
            Image shade = UiFactory.Panel(canvas, "Map", new Color(0f, 0f, 0f, 0.30f));
            shade.raycastTarget = false;
            UiFactory.Stretch(shade.rectTransform);

            float mapHeight = MapWidth * world.height / world.width;

            UiSkin skin = UiSkin.Current;
            Sprite displayMap = skin != null && skin.agedMap != null ? skin.agedMap : mapSprite;
            Image frame = UiFactory.Panel(shade.transform, "Map", displayMap != null ? Color.white : new Color(0.35f, 0.45f, 0.3f));
            frame.sprite = displayMap;
            frame.preserveAspect = true;
            map = frame.rectTransform;
            map.anchorMin = map.anchorMax = new Vector2(0.5f, 0.5f);
            map.pivot = new Vector2(0.5f, 0.5f);
            map.anchoredPosition = new Vector2(0f, 12f);
            map.sizeDelta = new Vector2(MapWidth, mapHeight);

            Text hint = UiFactory.HudLabel(shade.transform, "WASD — движение   •   M / Esc — убрать карту", 22, TextAnchor.MiddleCenter);
            hint.color = new Color(0.95f, 0.90f, 0.78f, 0.92f);
            UiFactory.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(800f, 34f), new Vector2(0f, -(mapHeight * 0.5f + 18f)));

            return shade.rectTransform;
        }

        protected override bool CanOpenByKey() => true;

        // Перевести клетки мира в точку на карте.
        private Vector2 ToMap(Vector2 worldPoint)
        {
            float x = (worldPoint.x - world.xMin) / world.width * map.sizeDelta.x;
            float y = (worldPoint.y - world.yMin) / world.height * map.sizeDelta.y;
            return new Vector2(x, y - map.sizeDelta.y);
        }

        private RectTransform Box(string name, Rect area, Color color)
        {
            Image image = UiFactory.Panel(map, name, color);
            RectTransform r = image.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 0f);
            r.anchoredPosition = ToMap(area.min);
            r.sizeDelta = new Vector2(area.width / world.width * map.sizeDelta.x, area.height / world.height * map.sizeDelta.y);
            image.raycastTarget = false;
            return r;
        }

        private RectTransform Marker(string name, Vector2 worldPoint, Color color, float size, Sprite icon = null, string label = null, bool labelLeft = false)
        {
            Image dot = UiFactory.Panel(map, name, icon != null ? Color.white : color);
            if (icon != null)
            {
                dot.sprite = icon;
                dot.preserveAspect = true;
            }
            else
            {
                dot.gameObject.AddComponent<Outline>().effectColor = Color.black;
            }

            RectTransform r = dot.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(size, size);
            r.anchoredPosition = ToMap(worldPoint);
            if (label != null)
            {
                Text text = UiFactory.HudLabel(r, label, 20, labelLeft ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                if (labelLeft)
                    UiFactory.Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(240f, 30f), new Vector2(-248f, 0f));
                else
                    UiFactory.Place(text.rectTransform, new Vector2(1f, 0.5f), new Vector2(240f, 30f), new Vector2(248f, 0f));
            }

            return r;
        }

        private void BuildZones()
        {
            UiSkin skin = UiSkin.Current;

            // Названия зон поверх рисунка (сами зоны на нём видны: залив, омут, риф, причал).
            foreach (Zone zone in Zone.All)
            {
                Vector2 center = zone.Id == ZoneId.Dock ? new Vector2(zone.Area.center.x, zone.Area.yMax - 2.5f)
                    : zone.Id == ZoneId.Reef ? new Vector2(-18f, zone.Area.center.y + 2f)
                    : zone.Area.center;
                Text name = UiFactory.HudLabel(map, zone.DisplayName, 26, TextAnchor.MiddleCenter);
                RectTransform r = name.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                r.sizeDelta = new Vector2(320f, 40f);
                r.anchoredPosition = ToMap(center);
                name.color = UiFactory.Theme.Gold;
                name.raycastTarget = false;
            }

            PlaceLandmarks(skin);

            boatMarker = Marker("Boat", Vector2.zero, UiFactory.Theme.Bad, 42f, skin != null ? skin.mapBoat : null);
            heroMarker = Marker("Hero", Vector2.zero, new Color(0.3f, 0.8f, 0.3f), 42f, skin != null ? skin.mapHero : null);
            bossMarker = Marker("Whirlpool", Vector2.zero, new Color(0.45f, 1f, 0.75f), 26f, null, "Водоворот", labelLeft: true);
            bossMarker.gameObject.SetActive(false);
            objectiveMarker = Marker("Objective", Vector2.zero, UiFactory.Theme.Gold, 20f, null, "Цель");
            objectiveMarker.gameObject.SetActive(false);
            animatedMarkers.Add(boatMarker);
            animatedMarkers.Add(heroMarker);
            animatedMarkers.Add(bossMarker);
            animatedMarkers.Add(objectiveMarker);
            zonesBuilt = true;
        }

        private void PlaceLandmarks(UiSkin skin)
        {
            Vector2 lighthousePos = WorldPointOr("Lighthouse", new Vector2(24.2f, -15.0f));
            Marker("Landmark_Lighthouse", lighthousePos, new Color(0.95f, 0.82f, 0.45f), 38f,
                skin != null ? skin.mapLighthouse : null, "Маяк", labelLeft: true);

            Vector2 stationPos = WorldPointOr("Biostation", new Vector2(6.7f, 20.5f));
            Marker("Landmark_Station", stationPos, new Color(0.75f, 0.88f, 0.95f), 38f,
                skin != null ? skin.mapStation : null, "Биостанция");

            if (skin != null && skin.compassRose != null)
            {
                Image compass = UiFactory.Icon(map, skin.compassRose, new Vector2(96f, 96f));
                compass.name = "CompassRose";
                compass.color = new Color(1f, 1f, 1f, 0.86f);
                RectTransform r = compass.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(1f, 0f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = new Vector2(-72f, 72f);
            }
        }

        private static Vector2 WorldPointOr(string objectName, Vector2 fallback)
        {
            GameObject go = GameObject.Find(objectName);
            return go != null ? (Vector2)go.transform.position : fallback;
        }

        protected override void Refresh()
        {
            if (!zonesBuilt)
                BuildZones();

            UpdateMarkers();
            RefreshObjectiveMarker();
            nextObjectiveRefresh = Time.unscaledTime + 0.4f;
        }

        private void UpdateMarkers()
        {
            DockingZone dock = DockingZone.Instance;
            if (dock == null)
                return;

            bool onFoot = PlayerWalker.OnFoot;
            boatMarker.gameObject.SetActive(!onFoot);
            boatMarker.anchoredPosition = ToMap(dock.Boat.transform.position);
            heroMarker.gameObject.SetActive(onFoot);
            heroMarker.anchoredPosition = ToMap(dock.Walker.transform.position);

            if (bossMarker != null)
            {
                GameSession session = GameSession.Instance;
                BossEncounter boss = BossEncounter.Instance;
                bool showBoss = boss != null && session != null
                                && session.HasFlag(DockChest.BossFlag) && !session.HasFlag(BossEncounter.FinaleFlag);
                bossMarker.gameObject.SetActive(showBoss);
                if (showBoss)
                    bossMarker.anchoredPosition = ToMap(boss.transform.position);
            }
        }

        private void RefreshObjectiveMarker()
        {
            if (objectiveMarker == null)
                return;

            Vector2? target = null;
            List<Objective> list = Objectives.Current();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].target.HasValue)
                {
                    target = list[i].target.Value;
                    break;
                }
            }

            if (target.HasValue && bossMarker != null && bossMarker.gameObject.activeSelf)
            {
                BossEncounter boss = BossEncounter.Instance;
                if (boss != null && Vector2.Distance(target.Value, boss.transform.position) < 0.5f)
                    target = null;
            }

            objectiveMarker.gameObject.SetActive(target.HasValue);
            if (target.HasValue)
                objectiveMarker.anchoredPosition = ToMap(target.Value);
        }

        protected override void Update()
        {
            base.Update();
            if (IsOpen)
            {
                UpdateMarkers();
                if (Time.unscaledTime >= nextObjectiveRefresh)
                {
                    RefreshObjectiveMarker();
                    nextObjectiveRefresh = Time.unscaledTime + 0.4f;
                }

                // Плавная анимация сжатия-растяжки для маркера игрока на карте.
                Vector3 scale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 2.5f));
                for (int i = 0; i < animatedMarkers.Count; i++)
                {
                    if (animatedMarkers[i] != null)
                        animatedMarkers[i].localScale = scale;
                }
            }
        }
    }
}
