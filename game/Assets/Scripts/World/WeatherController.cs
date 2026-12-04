using System;
using Omut.Core;
using Omut.Fishing;
using Omut.UI;
using UnityEngine;

namespace Omut.World
{
    public enum WeatherKind
    {
        Clear,
        LightRain,
        EveningStorm
    }

    // Погода на озере: ясный день, мелкий дождь или вечерняя гроза.
    // Дождь ускоряет клёв на мирную наживку и чуть прибавляет вес улова.
    public class WeatherController : MonoBehaviour
    {
        public static WeatherController Instance { get; private set; }

        [SerializeField] private Material unlitMaterial;
        [SerializeField] private int poolSize = 42;

        private struct RainDrop
        {
            public SpriteRenderer renderer;
            public Vector2 offset;
            public float speed;
        }

        private WeatherKind currentWeather = WeatherKind.Clear;
        private RainDrop[] drops;
        private SpriteRenderer lightningOverlay;
        private Texture2D streakTexture;
        private Sprite streakSprite;
        private Texture2D whiteTexture;
        private Sprite whiteSprite;
        private Camera cam;
        private float lightningAlpha;
        private float nextLightningTime;
        private bool poolReady;

        public static WeatherKind Current => Instance != null ? Instance.currentWeather : WeatherKind.Clear;
        public static bool IsRaining => Current != WeatherKind.Clear;

        public static string StatusName
        {
            get
            {
                switch (Current)
                {
                    case WeatherKind.LightRain: return "Дождь";
                    case WeatherKind.EveningStorm: return "Гроза";
                    default: return "Ясно";
                }
            }
        }

        public static float BiteDelayMultiplier(BaitType bait)
        {
            switch (Current)
            {
                case WeatherKind.EveningStorm:
                    return 0.78f;
                case WeatherKind.LightRain:
                    BaitType kind = FishData.Kind(bait);
                    return kind == BaitType.Worm ? 0.82f : 0.92f;
                default:
                    return 1f;
            }
        }

        public static float WeightBonusMultiplier => IsRaining ? 1.08f : 1f;

        private void Awake()
        {
            Instance = this;
            cam = Camera.main;
            if (unlitMaterial == null && GameSession.Instance != null && GameSession.Instance.Database != null)
                unlitMaterial = GameSession.Instance.Database.unlitMaterial;
        }

        private void OnEnable()
        {
            GameEvents.NewGameStarted += OnNewGame;
            GameEvents.NewDayStarted += OnNewDay;
            GameEvents.DayPhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            GameEvents.NewGameStarted -= OnNewGame;
            GameEvents.NewDayStarted -= OnNewDay;
            GameEvents.DayPhaseChanged -= OnPhaseChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (streakSprite != null) Destroy(streakSprite);
            if (streakTexture != null) Destroy(streakTexture);
            if (whiteSprite != null) Destroy(whiteSprite);
            if (whiteTexture != null) Destroy(whiteTexture);
        }

        public void SetWeather(WeatherKind kind, bool notify = true)
        {
            if (currentWeather == kind)
                return;

            currentWeather = kind;
            if (kind == WeatherKind.EveningStorm)
                nextLightningTime = Time.time + UnityEngine.Random.Range(3.5f, 8f);
            else
                lightningAlpha = 0f;

            if (!notify || GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Menu)
                return;

            switch (kind)
            {
                case WeatherKind.LightRain:
                    Notifications.Show("Над озером пошёл дождь — рыба клюёт бодрее.", new Color(0.7f, 0.85f, 1f));
                    break;
                case WeatherKind.EveningStorm:
                    Notifications.Show("Собирается гроза. Наживка в дождь работает лучше.", new Color(0.75f, 0.82f, 1f));
                    break;
                case WeatherKind.Clear:
                    Notifications.Show("Тучи разошлись, погода прояснилась.", new Color(0.95f, 0.92f, 0.72f));
                    break;
            }
        }

        private void OnNewGame()
        {
            SetWeather(WeatherKind.Clear, false);
        }

        private void OnNewDay(int day)
        {
            if (day <= 1)
            {
                SetWeather(WeatherKind.Clear, false);
                return;
            }

            SetWeather(UnityEngine.Random.value < 0.38f ? WeatherKind.LightRain : WeatherKind.Clear);
        }

        private void OnPhaseChanged(DayPhase from, DayPhase to)
        {
            int day = DayNightCycle.Instance != null ? DayNightCycle.Instance.Clock.Day : 1;
            if (day <= 1)
                return;

            if (to == DayPhase.Evening)
            {
                float chance = currentWeather == WeatherKind.LightRain ? 0.6f : 0.25f;
                if (UnityEngine.Random.value < chance)
                    SetWeather(WeatherKind.EveningStorm);
            }
        }

        private void LateUpdate()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Menu)
            {
                HideVisuals();
                return;
            }

            if (!IsRaining)
            {
                HideVisuals();
                return;
            }

            if (cam == null)
                cam = Camera.main;
            if (cam == null)
                return;

            EnsureVisuals();
            UpdateRain();
            UpdateLightning();
        }

        private void EnsureVisuals()
        {
            if (poolReady)
                return;
            poolReady = true;

            if (unlitMaterial == null && GameSession.Instance != null && GameSession.Instance.Database != null)
                unlitMaterial = GameSession.Instance.Database.unlitMaterial;

            streakTexture = new Texture2D(2, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 16; y++)
            {
                float alpha = Mathf.Sin((y + 0.5f) / 16f * Mathf.PI);
                for (int x = 0; x < 2; x++)
                    streakTexture.SetPixel(x, y, new Color(0.8f, 0.9f, 1f, alpha * 0.7f));
            }
            streakTexture.Apply(false, false);
            streakSprite = Sprite.Create(streakTexture, new Rect(0, 0, 2, 16), new Vector2(0.5f, 0.5f), 16f);

            whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            whiteTexture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            whiteTexture.Apply(false, false);
            whiteSprite = Sprite.Create(whiteTexture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);

            drops = new RainDrop[poolSize];
            Quaternion slant = Quaternion.Euler(0f, 0f, -13f);
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("RainDrop");
                go.transform.SetParent(transform, false);
                go.transform.rotation = slant;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = streakSprite;
                sr.sortingOrder = 215;
                if (unlitMaterial != null)
                    sr.sharedMaterial = unlitMaterial;
                go.transform.localScale = new Vector3(0.18f, UnityEngine.Random.Range(0.75f, 1.35f), 1f);
                drops[i] = new RainDrop
                {
                    renderer = sr,
                    offset = new Vector2(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(-8f, 8f)),
                    speed = UnityEngine.Random.Range(12f, 18f)
                };
            }

            var flashGo = new GameObject("LightningFlash");
            flashGo.transform.SetParent(transform, false);
            lightningOverlay = flashGo.AddComponent<SpriteRenderer>();
            lightningOverlay.sprite = whiteSprite;
            lightningOverlay.sortingOrder = 216;
            if (unlitMaterial != null)
                lightningOverlay.sharedMaterial = unlitMaterial;
            lightningOverlay.color = Color.clear;
        }

        private void UpdateRain()
        {
            float halfH = cam.orthographicSize + 1.5f;
            float halfW = halfH * cam.aspect + 2f;
            Vector3 center = cam.transform.position;
            bool storm = currentWeather == WeatherKind.EveningStorm;
            int activeCount = storm ? drops.Length : Math.Min(drops.Length, 22);
            float dt = Time.deltaTime;
            Color tint = storm ? new Color(0.72f, 0.84f, 1f, 0.36f) : new Color(0.78f, 0.88f, 1f, 0.24f);
            float speedMul = storm ? 1.3f : 1f;

            for (int i = 0; i < drops.Length; i++)
            {
                RainDrop d = drops[i];
                if (i >= activeCount)
                {
                    if (d.renderer.enabled)
                        d.renderer.enabled = false;
                    continue;
                }

                if (!d.renderer.enabled)
                    d.renderer.enabled = true;

                d.offset.x -= d.speed * speedMul * 0.22f * dt;
                d.offset.y -= d.speed * speedMul * dt;
                if (d.offset.y < -halfH)
                {
                    d.offset.y = halfH;
                    d.offset.x = UnityEngine.Random.Range(-halfW, halfW);
                }
                else if (d.offset.x < -halfW)
                {
                    d.offset.x = halfW;
                }

                drops[i] = d;
                d.renderer.transform.position = new Vector3(center.x + d.offset.x, center.y + d.offset.y, 0f);
                d.renderer.color = tint;
            }
        }

        private void UpdateLightning()
        {
            if (lightningOverlay == null)
                return;

            if (currentWeather == WeatherKind.EveningStorm && Time.time >= nextLightningTime)
            {
                lightningAlpha = 0.24f;
                nextLightningTime = Time.time + UnityEngine.Random.Range(5f, 11f);
            }

            if (lightningAlpha <= 0.001f)
            {
                if (lightningOverlay.enabled)
                    lightningOverlay.enabled = false;
                return;
            }

            lightningAlpha = Mathf.MoveTowards(lightningAlpha, 0f, Time.deltaTime * 0.7f);
            if (!lightningOverlay.enabled)
                lightningOverlay.enabled = true;

            float height = cam.orthographicSize * 2.2f;
            float width = height * cam.aspect;
            lightningOverlay.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            lightningOverlay.transform.localScale = new Vector3(width, height, 1f);
            lightningOverlay.color = new Color(0.84f, 0.92f, 1f, lightningAlpha);
        }

        private void HideVisuals()
        {
            if (!poolReady)
                return;

            for (int i = 0; i < drops.Length; i++)
                if (drops[i].renderer != null && drops[i].renderer.enabled)
                    drops[i].renderer.enabled = false;

            if (lightningOverlay != null && lightningOverlay.enabled)
                lightningOverlay.enabled = false;
        }
    }
}
