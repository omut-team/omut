using UnityEngine;

namespace Omut.Fishing
{
    public enum ReelResult
    {
        InProgress,
        Caught,     // прогресс дошёл до 100%
        LineBroke,  // больше 3 секунд подряд в красной зоне: леска рвётся, пропадают рыба и наживка
        Escaped     // натяжение упало до нуля: рыба сошла
    }

    // Расчёт вываживания. Обычный C#-класс, проверяется тестами (TensionModelTests).
    //
    // Натяжение и положение поплавка 0..1.
    // Поплавок сдвигается: ЛКМ или стрелки (→ / ↑) — тянуть, ПКМ или стрелки (← / ↓) — стравить.
    // Зелёный коридор движется вместе с рыбой; удержание точно в центре ускоряет поимку,
    // ниже коридора прогресс быстро падает, в красной зоне тикает таймер обрыва лески.
    public class TensionModel
    {
        public const float GreenMin = 0.39f;
        public const float GreenMax = 0.61f;
        public const float RedStart = 0.84f;
        public const float BreakSeconds = 3f;

        public const float PullRate = 1.05f;    // ЛКМ / → / ↑, в секунду (спокойный контроль)
        public const float SlackRate = 1.00f;   // ПКМ / ← / ↓, в секунду
        public const float SagRate = 0.72f;     // постоянный плавный откат натяжения влево
        public const float BaseProgress = 0.20f;
        public const float GraceSeconds = 1.2f; // первые секунды рыба не может сойти

        private readonly IFishBehaviour behaviour;
        private readonly float strength;
        private readonly float progressMultiplier;

        public float Tension { get; private set; } = 0.5f;
        public float Progress { get; private set; }
        public float RedTimer { get; private set; }
        public float Time { get; private set; }
        public float ZoneCenter { get; private set; } = 0.5f;
        public float ZoneHalfWidth { get; private set; }
        public float BobberVelocity { get; private set; }
        public bool LastPulling { get; private set; }
        public bool LastSlacking { get; private set; }
        public ReelResult Result { get; private set; } = ReelResult.InProgress;

        public float CurrentGreenMin => ZoneCenter - ZoneHalfWidth;
        public float CurrentGreenMax => ZoneCenter + ZoneHalfWidth;
        public bool InGreen => Tension >= CurrentGreenMin && Tension <= CurrentGreenMax;
        public float SweetSpotDelta => Mathf.Abs(Tension - ZoneCenter) / Mathf.Max(0.01f, ZoneHalfWidth);
        public bool InBullseye => InGreen && SweetSpotDelta <= 0.35f;
        public bool InRed => Tension >= RedStart;
        public bool IsSurging => FishBehaviours.IsSurging(behaviour, Time);
        public bool ControlsInverted => behaviour.InvertsControls(Time);
        public IFishBehaviour Behaviour => behaviour;

        // extraProgressMultiplier: например, 0.6 для босса (дольше тянуть).
        public TensionModel(IFishBehaviour behaviour, float strength, float extraProgressMultiplier = 1f)
        {
            this.behaviour = behaviour;
            this.strength = Mathf.Clamp01(strength);
            ZoneHalfWidth = 0.135f - 0.030f * this.strength;
            progressMultiplier = behaviour.ProgressMultiplier * extraProgressMultiplier * (1f - 0.45f * this.strength);
        }

        // pull: ЛКМ / → / ↑, slack: ПКМ / ← / ↓.
        // pullScale / slackScale позволяют чуть снизить скорость при управлении стрелками клавиатуры.
        public ReelResult Tick(float deltaTime, bool pull, bool slack, float pullScale = 1f, float slackScale = 1f)
        {
            if (Result != ReelResult.InProgress || deltaTime <= 0f)
                return Result;

            if (ControlsInverted)
            {
                bool t = pull;
                pull = slack;
                slack = t;
                float ts = pullScale;
                pullScale = slackScale;
                slackScale = ts;
            }

            LastPulling = pull;
            LastSlacking = slack;

            float change = behaviour.Force(Time, strength) - SagRate;
            if (pull) change += PullRate * pullScale;
            if (slack) change -= SlackRate * slackScale;

            BobberVelocity = change;
            Time += deltaTime;
            Tension = Mathf.Clamp01(Tension + change * deltaTime);

            ZoneCenter = Mathf.Clamp(
                0.5f + FishBehaviours.ZoneOffset(behaviour, Time, strength),
                ZoneHalfWidth + 0.05f,
                RedStart - ZoneHalfWidth - 0.02f);

            float rate = BaseProgress * progressMultiplier;
            if (InRed) Progress += 0f;
            else if (InGreen) Progress += rate * (InBullseye ? 1.3f : 1f) * deltaTime;
            else if (Tension < CurrentGreenMin) Progress -= 0.08f * deltaTime;
            Progress = Mathf.Clamp01(Progress);

            RedTimer = InRed ? RedTimer + deltaTime : 0f;

            if (Progress >= 1f) Result = ReelResult.Caught;
            else if (RedTimer > BreakSeconds) Result = ReelResult.LineBroke;
            else if (Tension <= 0f && Time > GraceSeconds) Result = ReelResult.Escaped;

            return Result;
        }
    }
}
