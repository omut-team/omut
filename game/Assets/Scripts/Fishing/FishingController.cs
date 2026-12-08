using System;
using Omut.Core;
using Omut.UI;
using Omut.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Omut.Fishing
{
    // Рыбалка с лодки. Висит на лодке. Хранит текущее состояние (паттерн State, см. FishingStates.cs)
    // и всё, что нужно состояниям: поплавок, силу заброса, рыбу на крючке, модель натяжения.
    // Интерфейс (CastPowerBar, BitePrompt, TensionBar, CatchCard) только читает отсюда данные.
    public class FishingController : MonoBehaviour
    {
        public static FishingController Instance { get; private set; }

        [SerializeField] private GameDatabase database;

        [Header("Картинки")]
        [SerializeField] private Sprite bobberSprite;
        [SerializeField] private Sprite biteSprite;
        [SerializeField] private Sprite lineSprite;

        [Header("Заброс")]
        [Tooltip("Дальность при минимальной силе, клеток")]
        [SerializeField] private float minCastDistance = 1.5f;

        [Tooltip("Дальность при полной силе, клеток")]
        [SerializeField] private float maxCastDistance = 7f;

        [Tooltip("Как быстро бегает шкала силы (раз в секунду от 0 до 1)")]
        [SerializeField] private float chargeSpeed = 1.7f;

        [Header("Поклёвка")]
        [Tooltip("Сколько секунд есть на подсечку")]
        [SerializeField] private float biteWindow = 0.68f;

        [SerializeField] private Vector2 biteDelayInSpot = new Vector2(1.4f, 3.4f);
        [SerializeField] private Vector2 biteDelayOutside = new Vector2(3.8f, 7.8f);

        // Связи с другими системами (подставляет GameSession / мир).
        public static Func<BaitType> CurrentBait = () => BaitType.Worm;        // TackleBox
        public static Func<RodData> CurrentRod = () => null;                    // удочки Лизы
        public static Func<BaitData> CurrentBaitData = () => null;
        public static Func<bool> ChestAllowed = () => true;                     // дневник
        public static Func<bool> CanFishHere = () => true;                      // на причале нельзя
        public static Func<float> FakeBitesPerSecond = () => 0f;                // паника
        public static Func<FishData> ForcedFish = () => null;                   // финал

        // ---- данные для состояний и интерфейса ----
        public float CastPower { get; set; }
        public Vector2 AimTarget { get; set; }
        public bool IsBiting { get; set; }
        public float BiteTimerRemaining { get; set; }
        public bool FakeBitePending { get; set; }
        public bool IsReelingInputActive { get; set; }
        public TensionModel Reel { get; set; }
        public FishData HookedFish { get; private set; }
        public CatchInfo LastCatch { get; private set; }
        public bool InSpot { get; private set; }
        public float CastDistance { get; private set; }
        public ZoneId CastZone { get; private set; }
        public float ChargeSpeed => chargeSpeed;
        public float BiteWindow => biteWindow;
        public float MaxCastDistance => maxCastDistance + (CurrentRod()?.castBonus ?? 0f);
        public bool HasTwinBobbers => CurrentRod()?.twinBobbers ?? false;
        public Vector2 BobberPosition => bobber != null ? (Vector2)bobber.position : Vector2.zero;
        public FishingState State => state;
        public GameDatabase Database => database;

        // ---- состояния ----
        public FishingState Idle { get; private set; }
        public FishingState Charging { get; private set; }
        public FishingState Flying { get; private set; }
        public FishingState Waiting { get; private set; }
        public FishingState Bite { get; private set; }
        public FishingState Reeling { get; private set; }
        public FishingState Caught { get; private set; }

        private FishingState state;
        private FishSelector selector;
        private Transform bobber;
        private SpriteRenderer bobberRenderer;
        private SpriteRenderer biteIcon;
        private SpriteRenderer line;
        private Transform bobber2;
        private SpriteRenderer bobberRenderer2;
        private SpriteRenderer biteIcon2;
        private SpriteRenderer line2;
        private Vector2 bobberRest;
        private Vector2 bobberRest2;
        private Vector2 landPoint;
        private Vector2 landPoint2;
        private float facing = 1f;
        private readonly System.Collections.Generic.List<Collider2D> overlapHits = new System.Collections.Generic.List<Collider2D>(8);

        private struct RippleRing
        {
            public SpriteRenderer renderer;
            public float age;
            public float life;
            public float maxScale;
            public float baseAlpha;
        }

        private RippleRing[] ripples;
        private Transform ripplesRoot;
        private int rippleCursor;
        private float nextRippleTime;
        private SpriteRenderer bobberGlow;
        private SpriteRenderer bobberGlow2;
        private Texture2D rippleTexture;
        private Sprite rippleSprite;
        private Texture2D glowTexture;
        private Sprite glowSprite;

        private void Awake()
        {
            Instance = this;
            selector = new FishSelector(database != null ? database.fish : new System.Collections.Generic.List<FishData>());

            // Апгрейд старых значений из Main.unity при первом запуске после ребаланса скорости/сложности.
            if (chargeSpeed < 1.3f) chargeSpeed = 1.7f;
            if (biteWindow > 0.8f) biteWindow = 0.68f;
            if (Mathf.Approximately(biteDelayInSpot.y, 5f)) biteDelayInSpot = new Vector2(1.4f, 3.4f);
            if (Mathf.Approximately(biteDelayOutside.y, 13f)) biteDelayOutside = new Vector2(3.8f, 7.8f);

            Idle = new IdleState(this);
            Charging = new ChargingState(this);
            Flying = new FlyingState(this);
            Waiting = new WaitingState(this);
            Bite = new BiteState(this);
            Reeling = new ReelingState(this);
            Caught = new CaughtState(this);

            CreateTackle();
            SetState(Idle);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            if (rippleSprite != null) Destroy(rippleSprite);
            if (rippleTexture != null) Destroy(rippleTexture);
            if (glowSprite != null) Destroy(glowSprite);
            if (glowTexture != null) Destroy(glowTexture);
            if (ripplesRoot != null) Destroy(ripplesRoot.gameObject);
        }

        private void OnEnable() => GameEvents.GameStateChanged += OnGameStateChanged;

        private void OnDisable() => GameEvents.GameStateChanged -= OnGameStateChanged;

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game != null && (game.CurrentState == GameState.Paused || game.CurrentState == GameState.Menu))
                return;

            UpdateFacing();
            state.Tick(Time.deltaTime);
            UpdateLine();
            UpdateRipples(Time.deltaTime);
            UpdateLureGlow();
        }

        public void SetState(FishingState next)
        {
            state?.Exit();
            state = next;
            state.Enter();
        }

        // Если игру вывели из рыбалки снаружи (обморок, меню), сматываем снасть.
        private void OnGameStateChanged(GameState from, GameState to)
        {
            if (from == GameState.Fishing && to != GameState.Paused && state != Idle && state != Caught)
                SetState(Idle);
        }

        public bool CanStartFishing()
        {
            GameManager game = GameManager.Instance;
            return (game == null || game.CurrentState == GameState.Sailing) && GameWindow.Active == null && CanFishHere();
        }

        // ---------- заброс ----------

        // Опора лодки внизу (ватерлиния), удочка на уровне палубы.
        public Vector2 RodTip => Omut.Player.BoatRider.Instance != null
            ? Omut.Player.BoatRider.Instance.RodTip
            : (Vector2)transform.position + new Vector2(facing * 0.9f, 0.8f);

        public Vector2 ComputeTarget(float power)
        {
            Vector2 origin = transform.position;
            Vector2 direction = new Vector2(facing, 0f);

            Vector2 arrowDir = Controls.ArrowDirection;
            if (arrowDir.sqrMagnitude > 0.01f)
            {
                direction = arrowDir.normalized;
            }
            else
            {
                Camera cam = Camera.main;
                if (cam != null && UnityEngine.InputSystem.Mouse.current != null)
                {
                    Vector2 mouse = cam.ScreenToWorldPoint(Controls.MouseScreenPosition);
                    Vector2 toMouse = mouse - origin;
                    if (toMouse.sqrMagnitude > 0.25f)
                        direction = toMouse.normalized;
                }
            }

            return origin + direction * Mathf.Lerp(minCastDistance, MaxCastDistance, power);
        }

        // Вода ли тут: внутри какой-то зоны и не камень, не берег, не причал.
        public bool IsWater(Vector2 point)
        {
            if (Zone.Find(point) == null)
                return false;

            int count = Physics2D.OverlapPoint(point, ContactFilter2D.noFilter, overlapHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = overlapHits[i];
                if (hit != null && !hit.isTrigger)
                {
                    overlapHits.Clear();
                    return false;
                }
            }

            overlapHits.Clear();
            return true;
        }

        public void Landed(Vector2 point)
        {
            landPoint = point;
            bobberRest = point;
            Zone zone = Zone.Find(point);
            CastZone = zone != null ? zone.Id : ZoneId.Dock;
            CastDistance = Vector2.Distance(transform.position, point);
            InSpot = FishingSpot.FindAt(point) != null;
            if (InSpot)
                Notifications.Show("Прямо в круги! Клюнет быстрее.", new Color(0.7f, 1f, 0.8f));
            SpawnRipple(point, 1.35f, 0.55f, 0.45f);
            if (HasTwinBobbers && landPoint2 != point)
                SpawnRipple(landPoint2, 1.25f, 0.55f, 0.4f);
            nextRippleTime = Time.time + 0.6f;
            RepickFish();
        }

        public Vector2 TwinSecondaryTarget(Vector2 from, Vector2 primary)
        {
            Vector2 dir = (primary - from);
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : new Vector2(facing, 0f);
            Vector2 perp = new Vector2(-dir.y, dir.x);
            Vector2 optionA = primary + perp * 0.85f;
            if (IsWater(optionA))
                return optionA;
            Vector2 optionB = primary - perp * 0.85f;
            if (IsWater(optionB))
                return optionB;
            Vector2 optionC = primary + (from - primary).normalized * 0.45f;
            return IsWater(optionC) ? optionC : primary;
        }

        public void SetSecondaryLandPoint(Vector2 point)
        {
            landPoint2 = point;
            bobberRest2 = point;
        }

        // Выбрать, кто клюнет (заново после пропущенной поклёвки).
        public void RepickFish()
        {
            FishData forced = ForcedFish();
            if (forced != null)
            {
                HookedFish = forced;
                return;
            }

            var conditions = new CastConditions(CastZone, CurrentPhase(), CurrentBait(), CastDistance, InSpot, ChestAllowed());
            HookedFish = HasTwinBobbers ? selector.PickTwinSlot(conditions) : selector.Pick(conditions);

            // Любимая добыча наживки или удочки (тесто: карп, пиявка: сом, магнитная: железо), если она тут водится.
            if (HookedFish != null && !(HasTwinBobbers && HookedFish.isJunk))
            {
                FishData favorite = Favorite(CurrentBaitData()?.favoriteFish, CurrentBaitData()?.favoriteChance ?? 0f, conditions)
                                    ?? Favorite(CurrentRod()?.favoriteFish, CurrentRod()?.favoriteChance ?? 0f, conditions);
                if (favorite != null)
                    HookedFish = favorite;
            }
        }

        private FishData Favorite(string id, float chance, CastConditions conditions)
        {
            if (string.IsNullOrEmpty(id) || database == null || Random.value >= chance)
                return null;
            FishData fish = database.FindFish(id);
            return fish != null && selector.Fits(fish, conditions) ? fish : null;
        }

        public float NextBiteDelay()
        {
            Vector2 range = InSpot ? biteDelayInSpot : biteDelayOutside;
            float speed = (CurrentRod()?.biteSpeed ?? 1f) * (CurrentBaitData()?.biteSpeed ?? 1f)
                          * WeatherController.BiteDelayMultiplier(CurrentBait());
            return Random.Range(range.x, range.y) * speed;
        }

        public string NoBiteHint()
        {
            DayPhase phase = CurrentPhase();
            switch (FishData.Kind(CurrentBait()))
            {
                case BaitType.Phosphor when phase != DayPhase.Night:
                    return "Фосфорная приманка днём бесполезна. Смени наживку (Q).";
                case BaitType.Phosphor when CastZone == ZoneId.Dock || CastZone == ZoneId.Bay:
                    return "Ночные мутанты держатся глубже — плыви в Омут или на Риф.";
                case BaitType.Worm when CastZone == ZoneId.Reef && phase != DayPhase.Night:
                    return "На рифе днём на мирную наживку не клюёт. Нужна блесна (Q).";
                case BaitType.Worm when CastZone == ZoneId.Dock && phase == DayPhase.Night:
                    return "Ночью у причала клёва нет — отплыви в Залив, Омут или на Риф.";
                default:
                    return "Не клюёт. Попробуй другое место, наживку или время.";
            }
        }

        public bool FakeBiteNow(float dt)
        {
            float chance = FakeBitesPerSecond();
            if (chance <= 0f || Random.value >= chance * dt)
                return false;

            FakeBitePending = true;
            return true;
        }

        // ---------- итог ----------

        private CatchInfo CreateCatchInfo(FishData fish, ZoneId? zoneOverride = null)
        {
            float weight = Mathf.Clamp(selector.RollWeight(fish) * WeatherController.WeightBonusMultiplier, fish.minWeight, fish.maxWeight);
            bool night = CurrentPhase() == DayPhase.Night;
            int day = DayNightCycle.Instance != null ? DayNightCycle.Instance.Clock.Day : 1;
            return new CatchInfo(fish, weight, night, zoneOverride ?? CastZone, day);
        }

        public void OnCaught()
        {
            FishData fish = HookedFish;
            CatchInfo first = CreateCatchInfo(fish);
            LastCatch = first;
            // Улов вылетает из воды в лодку (рыба, мусор, сундучок). Хозяина Омута показывает финал.
            if (!fish.isBoss && fish.sprite != null)
                StartCoroutine(FlyToBoat(fish.sprite, BobberPosition, RodTip));

            CatchInfo second = null;
            if (!fish.isBoss && HasTwinBobbers && ForcedFish() == null)
            {
                Vector2 pos2 = landPoint2;
                Zone zoneObj2 = Zone.Find(pos2);
                ZoneId zone2 = zoneObj2 != null ? zoneObj2.Id : CastZone;
                float dist2 = Vector2.Distance(transform.position, pos2);
                bool spot2 = FishingSpot.FindAt(pos2) != null;
                bool chestAllowed2 = ChestAllowed() && !fish.isChest;

                var conditions2 = new CastConditions(zone2, CurrentPhase(), CurrentBait(), dist2, spot2, chestAllowed2);
                FishData fish2 = selector.PickTwinSlot(conditions2);
                if (fish2 != null)
                {
                    if (!fish2.isJunk)
                    {
                        FishData fav2 = Favorite(CurrentBaitData()?.favoriteFish, CurrentBaitData()?.favoriteChance ?? 0f, conditions2)
                                        ?? Favorite(CurrentRod()?.favoriteFish, CurrentRod()?.favoriteChance ?? 0f, conditions2);
                        if (fav2 != null)
                            fish2 = fav2;
                    }

                    second = CreateCatchInfo(fish2, zone2);
                    Vector2 from2 = bobber2 != null && bobber2.gameObject.activeSelf ? (Vector2)bobber2.position : BobberPosition;
                    if (!fish2.isBoss && fish2.sprite != null)
                        StartCoroutine(FlyToBoat(fish2.sprite, from2, RodTip));
                }
            }

            GameEvents.RaiseBaitUsed(CurrentBait());
            SetState(Caught);
            Sfx("fish_splash"); // улов вылетает из воды
            Sfx("caught");
            GameEvents.RaiseFishCaught(first);
            if (second != null)
                GameEvents.RaiseFishCaught(second);
        }

        public void OnRodUnsuitable(RodData rod)
        {
            string zoneName = Zone.ZoneTitle(CastZone);
            string rodName = rod != null ? rod.displayName : "эта удочка";
            Notifications.Show($"Рыба сорвалась! Удочка «{rodName}» не подходит для района «{zoneName}».", UiFactory.Theme.Bad);
            Sfx("line_break");
            GameEvents.RaiseCatchLost(HookedFish, false);
            StopFishing();
        }

        // Вытаскивание: картинка улова по дуге от поплавка к лодке, кувыркается и пропадает у борта.
        private System.Collections.IEnumerator FlyToBoat(Sprite sprite, Vector2 from, Vector2 to)
        {
            var go = new GameObject("CaughtFly");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 50;
            float size = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            float scale = size > 0f ? 1.3f / size : 1f; // щука и шина не больше лодки
            const float duration = 0.7f;

            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                Vector2 p = Vector2.Lerp(from, to, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 1.6f; // дуга
                go.transform.position = p;
                go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 18f) * 25f * (1f - t)); // бьётся
                go.transform.localScale = Vector3.one * scale * Mathf.Lerp(1f, 0.6f, t * t);
                sr.color = new Color(1f, 1f, 1f, t < 0.85f ? 1f : (1f - t) / 0.15f);
                yield return null;
            }

            Destroy(go);
        }

        public void OnLost(bool lineBroke)
        {
            if (lineBroke)
            {
                Notifications.Show("Леска оборвалась! Рыба ушла вместе с наживкой.", UiFactory.Theme.Bad);
                GameEvents.RaiseBaitUsed(CurrentBait());
                Sfx("line_break");
            }
            else
            {
                Notifications.Show("Натяжение упало до нуля. Рыба сошла.", new Color(1f, 0.8f, 0.5f));
            }

            GameEvents.RaiseCatchLost(HookedFish, lineBroke);
            StopFishing();
        }

        // Карточка трофея закрыта: возвращаемся к лодке.
        public void FinishCatch()
        {
            LastCatch = null;
            StopFishing();
        }

        public void StopFishing()
        {
            SetState(Idle);
            HookedFish = null;
            GameManager game = GameManager.Instance;
            if (game != null && game.CurrentState == GameState.Fishing)
                game.ChangeState(GameState.Sailing);
        }

        public static DayPhase CurrentPhase()
        {
            return DayNightCycle.Instance != null ? DayNightCycle.Instance.Clock.Phase : DayPhase.Day;
        }

        public void Sfx(string id) => GameEvents.RaisePlaySound(id);

        // ---------- поплавок и леска ----------

        private void CreateTackle()
        {
            CreateEffectSprites();
            CreateBobberRig("Bobber", out bobber, out bobberRenderer, out biteIcon, out bobberGlow, out line);
            CreateBobberRig("Bobber2", out bobber2, out bobberRenderer2, out biteIcon2, out bobberGlow2, out line2);
            CreateRipplePool();
            HideTackle();
        }

        private void CreateBobberRig(string namePrefix, out Transform rigBobber, out SpriteRenderer rigRenderer, out SpriteRenderer rigBite, out SpriteRenderer rigGlow, out SpriteRenderer rigLine)
        {
            rigBobber = new GameObject(namePrefix).transform;
            rigRenderer = rigBobber.gameObject.AddComponent<SpriteRenderer>();
            rigRenderer.sprite = bobberSprite;
            rigRenderer.sortingOrder = -4; // на воде: под лодкой и камнями, над кругами

            var glowObj = new GameObject(namePrefix + "Glow");
            glowObj.transform.SetParent(rigBobber, false);
            glowObj.transform.localScale = Vector3.one * 0.9f;
            rigGlow = glowObj.AddComponent<SpriteRenderer>();
            rigGlow.sprite = glowSprite;
            rigGlow.sortingOrder = -5;
            if (database != null && database.unlitMaterial != null)
                rigGlow.sharedMaterial = database.unlitMaterial;
            rigGlow.enabled = false;

            var icon = new GameObject(namePrefix + "BiteIcon");
            icon.transform.SetParent(rigBobber, false);
            icon.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            rigBite = icon.AddComponent<SpriteRenderer>();
            rigBite.sprite = biteSprite;
            rigBite.sortingOrder = 230;
            if (database != null && database.unlitMaterial != null)
                rigBite.sharedMaterial = database.unlitMaterial; // "!" видно и ночью в тумане

            var lineObject = new GameObject(namePrefix + "Line");
            rigLine = lineObject.AddComponent<SpriteRenderer>();
            rigLine.sprite = lineSprite;
            rigLine.color = new Color(0.95f, 0.95f, 0.9f, 0.8f);
            rigLine.sortingOrder = 6;
        }

        private void CreateEffectSprites()
        {
            rippleTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            glowTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = (x + 0.5f) / 16f - 1f;
                    float dy = (y + 0.5f) / 16f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.78f) * 8f, 2f));
                    rippleTexture.SetPixel(x, y, new Color(0.9f, 0.96f, 1f, ring));

                    float glow = Mathf.Clamp01(1f - r);
                    glowTexture.SetPixel(x, y, new Color(1f, 1f, 1f, glow * glow));
                }
            }
            rippleTexture.Apply(false, false);
            glowTexture.Apply(false, false);
            rippleSprite = Sprite.Create(rippleTexture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
            glowSprite = Sprite.Create(glowTexture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        private void CreateRipplePool()
        {
            ripples = new RippleRing[6];
            ripplesRoot = new GameObject("BobberRipples").transform;
            for (int i = 0; i < ripples.Length; i++)
            {
                var go = new GameObject("Ripple" + i);
                go.transform.SetParent(ripplesRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = rippleSprite;
                sr.sortingOrder = -6;
                go.SetActive(false);
                ripples[i] = new RippleRing { renderer = sr };
            }
        }

        private void SpawnRipple(Vector2 position, float maxScale, float life, float alpha)
        {
            if (ripples == null || ripples.Length == 0)
                return;

            rippleCursor = (rippleCursor + 1) % ripples.Length;
            ref RippleRing r = ref ripples[rippleCursor];
            r.age = 0f;
            r.life = life;
            r.maxScale = maxScale;
            r.baseAlpha = alpha;
            r.renderer.transform.position = position;
            r.renderer.transform.localScale = Vector3.one * 0.25f;
            r.renderer.color = new Color(0.88f, 0.96f, 1f, alpha);
            r.renderer.gameObject.SetActive(true);
        }

        private void UpdateRipples(float dt)
        {
            if (ripples == null)
                return;

            for (int i = 0; i < ripples.Length; i++)
            {
                if (!ripples[i].renderer.gameObject.activeSelf)
                    continue;

                ripples[i].age += dt;
                float t = ripples[i].age / Mathf.Max(0.05f, ripples[i].life);
                if (t >= 1f)
                {
                    ripples[i].renderer.gameObject.SetActive(false);
                    continue;
                }

                float scale = Mathf.Lerp(0.25f, ripples[i].maxScale, t);
                ripples[i].renderer.transform.localScale = Vector3.one * scale;
                ripples[i].renderer.color = new Color(0.88f, 0.96f, 1f, ripples[i].baseAlpha * (1f - t));
            }
        }

        private void UpdateLureGlow()
        {
            if (bobberGlow == null)
                return;

            BaitType bait = CurrentBait();
            bool luminousBait = bait == BaitType.Phosphor || bait == BaitType.Leech;
            bool darkWater = CurrentPhase() != DayPhase.Day || FogController.InEternalFog;
            bool showGlow = luminousBait && darkWater;

            if (!showGlow)
            {
                if (bobberGlow.enabled) bobberGlow.enabled = false;
                if (bobberGlow2 != null && bobberGlow2.enabled) bobberGlow2.enabled = false;
                return;
            }

            float pulse = 0.45f + 0.28f * Mathf.Sin(Time.time * (IsBiting ? 14f : 3.2f));
            Color tint = bait == BaitType.Leech
                ? new Color(0.75f, 0.45f, 1f, pulse)
                : new Color(0.35f, 1f, 0.82f, pulse);

            bobberGlow.enabled = bobber != null && bobber.gameObject.activeSelf;
            bobberGlow.color = tint;
            if (bobberGlow2 != null)
            {
                bobberGlow2.enabled = bobber2 != null && bobber2.gameObject.activeSelf;
                bobberGlow2.color = tint;
            }
        }

        public void HideTackle()
        {
            if (bobber == null)
                return;
            bobber.gameObject.SetActive(false);
            line.gameObject.SetActive(false);
            if (bobber2 != null) bobber2.gameObject.SetActive(false);
            if (line2 != null) line2.gameObject.SetActive(false);
        }

        public void ShowBobber(Vector2 position)
        {
            bobber.gameObject.SetActive(true);
            line.gameObject.SetActive(true);
            MoveBobber(position);
            if (bobber2 != null) bobber2.gameObject.SetActive(false);
            if (line2 != null) line2.gameObject.SetActive(false);
        }

        public void ShowTwinBobber(Vector2 position)
        {
            if (bobber2 == null)
                return;
            bobber2.gameObject.SetActive(true);
            line2.gameObject.SetActive(true);
            MoveTwinBobber(position);
        }

        public void MoveBobber(Vector2 position)
        {
            bobber.position = position;
            bobberRest = position;
        }

        public void MoveTwinBobber(Vector2 position)
        {
            if (bobber2 == null)
                return;
            bobber2.position = position;
            bobberRest2 = position;
        }

        // Поплавок покачивается на воде (сильнее при поклёвке).
        public void BobBobber(float amount)
        {
            float wobble = Mathf.Sin(Time.time * (IsBiting ? 22f : 3f)) * amount;
            bobber.position = bobberRest + new Vector2(0f, wobble * 0.5f);
            biteIcon.enabled = IsBiting;

            bool hasTwin = bobber2 != null && bobber2.gameObject.activeSelf;
            if (hasTwin)
            {
                float wobble2 = Mathf.Sin(Time.time * (IsBiting ? 22f : 3f) + 1.15f) * amount;
                bobber2.position = bobberRest2 + new Vector2(0f, wobble2 * 0.5f);
                biteIcon2.enabled = IsBiting;
            }

            if (Time.time >= nextRippleTime)
            {
                SpawnRipple(bobberRest, IsBiting ? 1.35f : 0.85f, IsBiting ? 0.42f : 0.9f, IsBiting ? 0.48f : 0.25f);
                if (hasTwin)
                    SpawnRipple(bobberRest2, IsBiting ? 1.35f : 0.85f, IsBiting ? 0.42f : 0.9f, IsBiting ? 0.45f : 0.22f);
                nextRippleTime = Time.time + (IsBiting ? 0.25f : 0.95f);
            }
        }

        // Во время вываживания поплавок подтягивается к лодке по мере прогресса.
        public void PullBobberTowardsBoat(float progress)
        {
            bobberRest = Vector2.Lerp(landPoint, RodTip, progress * 0.85f);
            if (bobber2 != null && bobber2.gameObject.activeSelf)
                bobberRest2 = Vector2.Lerp(landPoint2, RodTip, progress * 0.85f);
        }

        private void UpdateLine()
        {
            UpdateRigLine(line, bobber);
            UpdateRigLine(line2, bobber2);
        }

        private void UpdateRigLine(SpriteRenderer rigLine, Transform rigBobber)
        {
            if (rigLine == null || rigBobber == null || !rigLine.gameObject.activeSelf)
                return;

            Vector2 a = RodTip;
            Vector2 b = rigBobber.position;
            Vector2 d = b - a;
            rigLine.transform.position = (a + b) * 0.5f;
            rigLine.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            // fx_white 4x4 px = 0.125 клетки, растягиваем до длины лески и толщины ~1 px.
            rigLine.transform.localScale = new Vector3(d.magnitude / 0.125f, 0.25f, 1f);
        }

        private void UpdateFacing()
        {
            var body = GetComponent<Rigidbody2D>();
            if (body == null)
                return;
            if (body.linearVelocity.x > 0.1f) facing = 1f;
            else if (body.linearVelocity.x < -0.1f) facing = -1f;
        }
    }
}
