using Omut.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Omut.Player
{
    // Управление лодкой: читает WASD (или стрелки, или стик геймпада),
    // считает скорость через BoatMotor и двигает Rigidbody2D.
    // Rigidbody2D нужен, чтобы лодка упиралась в камни и берег (коллайдеры).
    [RequireComponent(typeof(Rigidbody2D))]
    public class BoatController : MonoBehaviour
    {
        [Tooltip("Характеристики лодки (Data/Boats/Barkas)")]
        [SerializeField] private BoatData data;

        [Tooltip("Картинка лодки. Повернём её влево или вправо по ходу движения")]
        [SerializeField] private SpriteRenderer sprite;

        // Задержка руля в секундах (паника 80+). 0 = руль слушается сразу.
        public static float InputDelay { get; set; }

        private readonly System.Collections.Generic.Queue<(float time, Vector2 input)> delayed =
            new System.Collections.Generic.Queue<(float, Vector2)>();
        private Vector2 delayedInput;

        private Rigidbody2D body;
        private BoatMotor motor;
        private InputAction moveAction;

        public BoatData Data => data;
        public Vector2 Velocity => motor != null ? motor.Velocity : Vector2.zero;
        public bool FacingUp { get; private set; }
        public Vector2 LanternLocalPosition { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;      // вид сверху, падать некуда
            body.freezeRotation = true;  // от ударов о камни лодка не крутится

            if (data == null)
            {
                Debug.LogError("[BoatController] Не указан BoatData. Перетащи Data/Boats/Barkas в поле Data.", this);
                enabled = false;
                return;
            }

            motor = new BoatMotor(data);
            moveAction = CreateMoveAction();
            LanternLocalPosition = MirrorIfFlipped(data.lanternPosRight, sprite != null && sprite.flipX);
        }

        private void OnEnable()
        {
            moveAction?.Enable();
            Omut.Core.GameSession.BoatChanged += SetData;
        }

        private void OnDisable()
        {
            moveAction?.Disable();
            Omut.Core.GameSession.BoatChanged -= SetData;
        }

        // Пересели на другую лодку: другие скорость, разгон и картинка.
        public void SetData(BoatData newData)
        {
            if (newData == null)
                return;

            data = newData;
            motor = new BoatMotor(data);
            if (sprite != null && data.sprite != null)
                sprite.sprite = data.sprite;
            FacingUp = false;
            LanternLocalPosition = MirrorIfFlipped(data.lanternPosRight, sprite != null && sprite.flipX);
        }

        private void OnDestroy()
        {
            moveAction?.Dispose();
        }

        private void FixedUpdate()
        {
            // Если лодка упёрлась в камень, физика уже уменьшила скорость. Сообщаем мотору.
            motor.SetVelocity(body.linearVelocity);

            Vector2 velocity = motor.Tick(DelayedInput(ReadInput()), Time.fixedDeltaTime);
            body.linearVelocity = velocity;

            TurnSprite(velocity);
        }

        // Плывём только в состоянии Sailing. В меню, в магазине и во время рыбалки
        // клавиши не действуют, и лодка по инерции плавно останавливается.
        // На паузе время стоит (Time.timeScale = 0), FixedUpdate не вызывается.
        private Vector2 ReadInput()
        {
            GameManager game = GameManager.Instance;
            if (game != null && game.CurrentState != GameState.Sailing)
                return Vector2.zero;

            // Сымон сошёл на берег: лодка стоит у мостков.
            if (PlayerWalker.OnFoot)
                return Vector2.zero;

            return moveAction.ReadValue<Vector2>();
        }

        // При панике руль отзывается с опозданием: нажатие применяется через InputDelay секунд.
        private Vector2 DelayedInput(Vector2 input)
        {
            if (InputDelay <= 0f)
            {
                delayed.Clear();
                return input;
            }

            delayed.Enqueue((Time.time, input));
            while (delayed.Count > 0 && Time.time - delayed.Peek().time >= InputDelay)
                delayedInput = delayed.Dequeue().input;
            return delayedInput;
        }

        // Выбор спрайта и отражения по 8 направлениям движения (вверх, вниз, диагонали, бок).
        private void TurnSprite(Vector2 velocity)
        {
            if (sprite == null || data == null || velocity.sqrMagnitude < 0.01f)
                return;

            Vector2 dir = velocity.normalized;
            const float diag = 0.38268f; // sin(22.5°)

            bool up = dir.y > diag;
            bool down = dir.y < -diag;
            bool horizontal = Mathf.Abs(dir.x) > diag;

            FacingUp = up;

            Sprite chosen = data.sprite;
            bool flip = sprite.flipX;
            Vector2 lanternPos;

            if (up && !horizontal)
            {
                if (data.spriteUp != null) chosen = data.spriteUp;
                flip = false;
                lanternPos = data.lanternPosUp;
            }
            else if (down && !horizontal)
            {
                if (data.spriteDown != null) chosen = data.spriteDown;
                flip = false;
                lanternPos = data.lanternPosDown;
            }
            else if (up && horizontal)
            {
                if (data.spriteUpRight != null) chosen = data.spriteUpRight;
                flip = dir.x < 0f;
                lanternPos = MirrorIfFlipped(data.lanternPosUpRight, flip);
            }
            else if (down && horizontal)
            {
                if (data.spriteDownRight != null) chosen = data.spriteDownRight;
                flip = dir.x < 0f;
                lanternPos = MirrorIfFlipped(data.lanternPosDownRight, flip);
            }
            else
            {
                chosen = data.sprite;
                if (dir.x < -0.05f) flip = true;
                else if (dir.x > 0.05f) flip = false;
                lanternPos = MirrorIfFlipped(data.lanternPosRight, flip);
            }

            if (chosen != null)
                sprite.sprite = chosen;
            sprite.flipX = flip;
            LanternLocalPosition = lanternPos;
        }

        private static Vector2 MirrorIfFlipped(Vector2 pos, bool flip) => flip ? new Vector2(-pos.x, pos.y) : pos;

        // Клавиши задаём прямо в коде, отдельный файл .inputactions не нужен.
        private static InputAction CreateMoveAction()
        {
            var action = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");

            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            action.AddBinding("<Gamepad>/leftStick");

            return action;
        }
    }
}
