using System.Collections;
using UnityEngine;

namespace Omut.Player
{
    // Водный след (кильватерная пена и расходящиеся круги) позади лодки при движении.
    public class BoatWake : MonoBehaviour
    {
        [Tooltip("Спрайт кругов на воде (Art/Placeholders/fx_ripple или fx_soft_circle)")]
        [SerializeField] private Sprite wakeSprite;

        [SerializeField] private float spawnDistance = 0.65f;
        [SerializeField] private float minSpeed = 0.35f;

        private Rigidbody2D body;
        private Vector2 lastSpawnPos;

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
        }

        private void Update()
        {
            if (wakeSprite == null)
                return;

            if (PlayerWalker.OnFoot)
                return;

            Vector2 velocity = body != null ? body.linearVelocity : Vector2.zero;
            float speed = velocity.magnitude;
            if (speed < minSpeed)
                return;

            Vector2 currentPos = transform.position;
            if (Vector2.Distance(currentPos, lastSpawnPos) >= spawnDistance)
            {
                lastSpawnPos = currentPos;
                SpawnWake(currentPos, velocity.normalized);
            }
        }

        private void SpawnWake(Vector2 boatPos, Vector2 moveDir)
        {
            Vector2 spawnPos = boatPos - moveDir * 0.55f;
            var go = new GameObject("BoatWakePuff");
            go.transform.position = spawnPos;
            go.transform.localScale = Vector3.one * 0.25f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = wakeSprite;
            sr.sortingOrder = -4; // под корпусом лодки (0), поверх воды (-10)
            sr.color = new Color(0.85f, 0.95f, 1f, 0.35f);

            StartCoroutine(AnimateWake(go, sr));
        }

        private IEnumerator AnimateWake(GameObject go, SpriteRenderer sr)
        {
            const float duration = 0.75f;
            for (float t = 0f; t < duration && sr != null; t += Time.deltaTime)
            {
                float progress = t / duration;
                float alpha = Mathf.Lerp(0.35f, 0f, progress);
                sr.color = new Color(0.85f, 0.95f, 1f, alpha);
                float scale = Mathf.Lerp(0.25f, 0.75f, progress);
                go.transform.localScale = new Vector3(scale, scale * 0.6f, 1f); // эллипс для изометрического вида 45°
                yield return null;
            }

            if (go != null)
                Destroy(go);
        }
    }
}
