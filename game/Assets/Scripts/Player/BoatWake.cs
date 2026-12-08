using UnityEngine;

namespace Omut.Player
{
    // Водный след (кильватерная пена и расходящиеся круги) позади лодки при движении.
    // Использует фиксированный пул объектов, чтобы не создавать мусор (GC) во время плавания.
    public class BoatWake : MonoBehaviour
    {
        private const int PoolSize = 12;
        private const float PuffDuration = 0.75f;

        private struct Puff
        {
            public GameObject go;
            public SpriteRenderer sr;
            public float age;
            public bool active;
        }

        [Tooltip("Спрайт кругов на воде (Art/Placeholders/fx_ripple или fx_soft_circle)")]
        [SerializeField] private Sprite wakeSprite;

        [SerializeField] private float spawnDistance = 0.65f;
        [SerializeField] private float minSpeed = 0.35f;

        private Rigidbody2D body;
        private Vector2 lastSpawnPos;
        private Puff[] pool;
        private int nextIndex;

        public void Setup(Sprite sprite)
        {
            wakeSprite = sprite;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        private void Start()
        {
            if (wakeSprite == null)
                wakeSprite = Resources.Load<Sprite>("fx_ripple");
            lastSpawnPos = transform.position;
            InitPool();
        }

        private void OnDestroy()
        {
            if (pool == null)
                return;

            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i].go != null)
                    Destroy(pool[i].go);
            }
        }

        private void InitPool()
        {
            if (wakeSprite == null)
                return;

            pool = new Puff[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("BoatWakePuff");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = wakeSprite;
                sr.sortingOrder = -4; // под корпусом лодки (0), поверх воды (-10)
                go.SetActive(false);
                pool[i] = new Puff { go = go, sr = sr };
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (pool != null)
                UpdatePool(dt);

            if (wakeSprite == null || PlayerWalker.OnFoot || pool == null)
                return;

            Vector2 velocity = body != null ? body.linearVelocity : Vector2.zero;
            if (velocity.sqrMagnitude < minSpeed * minSpeed)
                return;

            Vector2 currentPos = transform.position;
            if ((currentPos - lastSpawnPos).sqrMagnitude >= spawnDistance * spawnDistance)
            {
                lastSpawnPos = currentPos;
                SpawnWake(currentPos, velocity.normalized);
            }
        }

        private void SpawnWake(Vector2 boatPos, Vector2 moveDir)
        {
            ref Puff puff = ref pool[nextIndex];
            nextIndex = (nextIndex + 1) % PoolSize;

            puff.active = true;
            puff.age = 0f;
            puff.go.transform.position = boatPos - moveDir * 0.55f;
            puff.go.transform.localScale = new Vector3(0.25f, 0.15f, 1f);
            puff.sr.color = new Color(0.85f, 0.95f, 1f, 0.35f);
            puff.go.SetActive(true);
        }

        private void UpdatePool(float dt)
        {
            for (int i = 0; i < pool.Length; i++)
            {
                ref Puff puff = ref pool[i];
                if (!puff.active)
                    continue;

                puff.age += dt;
                if (puff.age >= PuffDuration)
                {
                    puff.active = false;
                    puff.go.SetActive(false);
                    continue;
                }

                float progress = puff.age / PuffDuration;
                float alpha = Mathf.Lerp(0.35f, 0f, progress);
                float scale = Mathf.Lerp(0.25f, 0.75f, progress);
                puff.sr.color = new Color(0.85f, 0.95f, 1f, alpha);
                puff.go.transform.localScale = new Vector3(scale, scale * 0.6f, 1f); // эллипс для вида 45°
            }
        }
    }
}
