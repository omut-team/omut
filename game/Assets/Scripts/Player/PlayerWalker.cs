using Omut.Core;
using Omut.NPC;
using Omut.UI;
using Omut.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Omut.Player
{
    // Сымон пешком на причале: ходит по земле и мосткам (WASD), говорит с NPC (E).
    // Пока Сымон в лодке, этот объект спрятан.
    public class PlayerWalker : MonoBehaviour
    {
        public static PlayerWalker Instance { get; private set; }

        // true = Сымон на берегу, лодка стоит у мостков.
        public static bool OnFoot { get; set; }

        [SerializeField] private float speed = 3.5f;
        [SerializeField] private SpriteRenderer sprite;

        // Кадры ходьбы (покой, шаг 1, шаг 2), как у жителей. Боковые смотрят вправо.
        [SerializeField] private Sprite[] down = new Sprite[3];
        [SerializeField] private Sprite[] up = new Sprite[3];
        [SerializeField] private Sprite[] side = new Sprite[3];

        private Sprite[] facing;

        // Куда смотрит Сымон: вниз, вверх, вправо или влево (по нему предмет в руке).
        public Vector2 Facing { get; private set; } = Vector2.down;
        private float walkTime;

        private const float FeetRadius = 0.25f;

        private static readonly Vector2[] FeetOffsets =
        {
            new Vector2(0.22f, 0f), new Vector2(-0.22f, 0f), new Vector2(0f, 0.12f), new Vector2(0f, -0.12f)
        };
        private static readonly System.Collections.Generic.List<Collider2D> standHits = new System.Collections.Generic.List<Collider2D>(8);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnFoot = false;
            standHits.Clear();
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Show(Vector2 position)
        {
            transform.position = position;
            Facing = Vector2.down;
            facing = down;
            sprite.flipX = false;
            if (down != null && down.Length > 0 && down[0] != null)
                sprite.sprite = down[0];
            sprite.enabled = true;
        }

        public void Hide() => sprite.enabled = false;

        // Повернуть Сымона стоя (для катсцен и скриншотов).
        public void Face(Vector2 direction) => Animate(direction, false);

        public void SetFrames(Sprite[] downFrames, Sprite[] upFrames, Sprite[] sideFrames)
        {
            down = downFrames;
            up = upFrames;
            side = sideFrames;
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (!OnFoot || (game != null && game.CurrentState != GameState.Sailing))
                return;

            Vector2 input = ReadInput();
            Vector2 before = transform.position;
            Move(input * speed * Time.deltaTime);
            Animate(input, (Vector2)transform.position != before);

            Interactable target = Interactable.FindNearest(transform.position);
            if (target != null)
            {
                Hud.SetPrompt("E: " + target.Prompt, 10);
                if (Controls.Pressed(Controls.Interact))
                    target.Interact();
            }
        }

        private static Vector2 ReadInput()
        {
            Keyboard k = Keyboard.current;
            if (k == null)
                return Vector2.zero;

            var input = new Vector2(
                (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f),
                (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f));
            return Vector2.ClampMagnitude(input, 1f);
        }

        // Двигаемся по осям отдельно, чтобы скользить вдоль края, а не застревать.
        private void Move(Vector2 delta)
        {
            Vector2 position = transform.position;

            // Если уже стоим внутри чего-то (вышли из лодки рядом с NPC, сундуком), даём выйти,
            // иначе Сымон застрял бы навсегда: проверяем только землю под ногами.
            bool stuck = !CanStand(position);

            Vector2 tryX = position + new Vector2(delta.x, 0f);
            if (stuck ? WalkableGround.IsWalkable(tryX, 0f) : CanStand(tryX)) position = tryX;

            Vector2 tryY = position + new Vector2(0f, delta.y);
            if (stuck ? WalkableGround.IsWalkable(tryY, 0f) : CanStand(tryY)) position = tryY;

            transform.position = position;
        }

        // Поворот по нажатым клавишам и шаги, пока Сымон реально идёт (в стену не "шагает").
        private void Animate(Vector2 input, bool moving)
        {
            if (input.sqrMagnitude > 0.0001f)
            {
                if (Mathf.Abs(input.x) > Mathf.Abs(input.y))
                {
                    facing = side;
                    sprite.flipX = input.x < 0f;
                    Facing = input.x < 0f ? Vector2.left : Vector2.right;
                }
                else
                {
                    facing = input.y > 0f ? up : down;
                    sprite.flipX = false;
                    Facing = input.y > 0f ? Vector2.up : Vector2.down;
                }
            }

            walkTime = moving ? walkTime + Time.deltaTime : 0f;
            Sprite[] frames = facing ?? down;
            int index = WalkFrameIndex(walkTime, frames != null ? frames.Length : 0, moving, facing == side);
            if (frames != null && frames.Length > index && frames[index] != null)
                sprite.sprite = frames[index];
        }

        // Подбор кадра ходьбы: для бокового 4-кадрового цикла [0=покой, 1..4=шаги] крутит все 4 кадра,
        // а если на старой сцене осталось 3 кадра сбоку — вставляет покой как проходной кадр между шагами.
        public static int WalkFrameIndex(float walkTime, int frameCount, bool moving, bool isSide)
        {
            if (!moving || frameCount <= 1)
                return 0;

            int walkCount = frameCount - 1;
            if (walkCount >= 4)
                return 1 + Mathf.FloorToInt(walkTime * 8.5f) % walkCount;

            if (isSide && walkCount == 2)
            {
                int beat = Mathf.FloorToInt(walkTime * 8f) % 4;
                return beat == 0 ? 1 : (beat == 2 ? 2 : 0);
            }

            return 1 + Mathf.FloorToInt(walkTime * 7f) % walkCount;
        }

        // Можно ли стоять: под ногами земля или мостки, и не упираемся в дом, маяк или NPC.
        public static bool CanStand(Vector2 point)
        {
            // Ноги (центр и 4 точки вокруг) должны стоять на земле или мостках.
            // Каждую точку проверяем отдельно: так можно перейти с мостков на землю через стык.
            if (!WalkableGround.IsWalkable(point, 0f))
                return false;
            foreach (Vector2 offset in FeetOffsets)
            {
                if (!WalkableGround.IsWalkable(point + offset, 0f))
                    return false;
            }

            int count = Physics2D.OverlapCircle(point, FeetRadius, ContactFilter2D.noFilter, standHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = standHits[i];
                if (hit == null || hit.isTrigger || hit.GetComponent<WalkableGround>() != null || hit.GetComponentInParent<BoatController>() != null)
                    continue;
                standHits.Clear();
                return false;
            }

            standHits.Clear();
            return true;
        }
    }
}
