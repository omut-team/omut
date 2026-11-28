using UnityEngine;

namespace Omut.Fishing
{
    // Поведение рыбы при вываживании (паттерн Strategy).
    // Каждый класс по-своему отвечает на вопрос "с какой силой рыба тянет сейчас".
    // TensionModel не знает, какая рыба на крючке, он просто спрашивает стратегию.
    public interface IFishBehaviour
    {
        string Name { get; }

        // Сила, с которой рыба тянет леску (натяжение растёт), примерно 0..2.
        float Force(float time, float strength);

        // true = управление наоборот: ЛКМ отпускает, ПКМ тянет (обратная шкала).
        bool InvertsControls(float time);

        // Множитель скорости прогресса (тяжёлая рыба выводится дольше).
        float ProgressMultiplier { get; }
    }

    // Ровно: мягкое натяжение с лёгкими колебаниями, постоянно тянет леску влево.
    public class SteadyPull : IFishBehaviour
    {
        public string Name => "ровно";
        public float ProgressMultiplier => 1f;
        public float Force(float time, float strength) =>
            0.28f + strength * 0.22f + 0.08f * Mathf.Sin(time * 2.1f);
        public bool InvertsControls(float time) => false;
    }

    // Рывки: периодические всплески сопротивления без резкого срыва поплавка.
    public class JerkPull : IFishBehaviour
    {
        private readonly float period;
        private readonly float jerkLength;

        public JerkPull(float period = 2.0f, float jerkLength = 0.35f)
        {
            this.period = period;
            this.jerkLength = jerkLength;
        }

        public string Name => "рывки";
        public float ProgressMultiplier => 0.9f;

        public bool IsJerking(float time) => time > 0.8f && (time % period) < jerkLength;

        public float Force(float time, float strength)
        {
            float calm = 0.22f + strength * 0.18f + 0.07f * Mathf.Sin(time * 2.6f);
            return IsJerking(time) ? calm + 0.24f + strength * 0.08f : calm;
        }

        public bool InvertsControls(float time) => false;
    }

    // Тяжело: плотная нагрузка, но леска всё равно плавно уходит влево без срывов.
    public class HeavyPull : IFishBehaviour
    {
        public string Name => "тяжело";
        public float ProgressMultiplier => 0.72f;
        public float Force(float time, float strength) =>
            0.36f + strength * 0.20f + 0.08f * Mathf.Sin(time * 1.8f);
        public bool InvertsControls(float time) => false;
    }

    // Обратная шкала: плавное натяжение, кнопки и стрелки работают наоборот.
    public class ReversePull : IFishBehaviour
    {
        public string Name => "обратная шкала";
        public float ProgressMultiplier => 0.9f;
        public float Force(float time, float strength) =>
            0.30f + strength * 0.20f + 0.09f * Mathf.Sin(time * 2.3f);
        public bool InvertsControls(float time) => true;
    }

    // Хозяин Омута: все поведения по очереди без резких срывов.
    public class AllPull : IFishBehaviour
    {
        private readonly IFishBehaviour[] phases = { new SteadyPull(), new JerkPull(1.75f, 0.35f), new HeavyPull(), new ReversePull() };
        private readonly float phaseLength;

        public AllPull(float phaseLength = 5.5f)
        {
            this.phaseLength = phaseLength;
        }

        public IFishBehaviour Current(float time) => phases[(int)(time / phaseLength) % phases.Length];

        public string Name => "все виды по очереди";
        public float ProgressMultiplier => 0.48f;
        public float Force(float time, float strength) => Current(time).Force(time, strength);
        public bool InvertsControls(float time) => Current(time).InvertsControls(time);
    }

    public static class FishBehaviours
    {
        // Фабрика: по значению из FishData получить стратегию.
        public static IFishBehaviour Create(FishBehaviour behaviour)
        {
            switch (behaviour)
            {
                case FishBehaviour.Jerk: return new JerkPull();
                case FishBehaviour.Heavy: return new HeavyPull();
                case FishBehaviour.Reverse: return new ReversePull();
                case FishBehaviour.All: return new AllPull();
                default: return new SteadyPull();
            }
        }

        // Спокойное плавное смещение зелёного коридора без резких метаний.
        public static float ZoneOffset(IFishBehaviour behaviour, float time, float strength)
        {
            if (time <= 0f || behaviour == null)
                return 0f;
            if (behaviour is AllPull all)
                return ZoneOffset(all.Current(time), time, strength);
            if (behaviour is JerkPull)
                return 0.12f * Mathf.Sin(time * 1.55f) + 0.03f * Mathf.Sin(time * 3.1f);
            if (behaviour is HeavyPull)
                return -0.02f + 0.10f * Mathf.Sin(time * 1.0f) + 0.03f * Mathf.Sin(time * 2.1f);
            if (behaviour is ReversePull)
                return 0.11f * Mathf.Sin(time * 1.35f) + 0.03f * Mathf.Cos(time * 2.6f);
            if (behaviour is SteadyPull)
                return 0.10f * Mathf.Sin(time * 1.15f) + 0.02f * Mathf.Cos(time * 2.1f);
            return 0f;
        }

        public static bool IsSurging(IFishBehaviour behaviour, float time)
        {
            if (behaviour is AllPull all)
                return IsSurging(all.Current(time), time);
            return behaviour is JerkPull jerk && jerk.IsJerking(time);
        }
    }
}
