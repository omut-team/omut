using Omut.Core;
using Omut.UI;
using UnityEngine;

namespace Omut.Fishing
{
    // Состояния рыбалки (паттерн State). Каждое состояние знает, что делать в своём кадре
    // и куда переходить дальше. FishingController только хранит текущее и вызывает Tick.
    //
    // Idle -> Charging (зажал Space) -> Flying (отпустил) -> Waiting (поплавок на воде)
    //      -> Bite (клюёт!) -> Reeling (подсёк Space) -> Caught (карточка трофея) -> Idle
    public abstract class FishingState
    {
        protected readonly FishingController c;

        protected FishingState(FishingController controller)
        {
            c = controller;
        }

        public abstract string Name { get; }
        public virtual void Enter() { }
        public virtual void Tick(float dt) { }
        public virtual void Exit() { }
    }

    // Ничего не делаем. Зажал Space: начинаем заброс.
    public class IdleState : FishingState
    {
        private int enteredFrame;

        public IdleState(FishingController c) : base(c) { }
        public override string Name => "нет";

        public override void Enter()
        {
            c.HideTackle();
            (c.Waiting as WaitingState)?.ClearSavedWait();
            enteredFrame = Time.frameCount; // тот же Space, которым закончили, не должен начать новый заброс
        }

        public override void Tick(float dt)
        {
            if (Time.frameCount != enteredFrame && Controls.Pressed(Controls.Cast) && c.CanStartFishing())
            {
                if (FishingController.CurrentRod() == null)
                {
                    Notifications.Show("В быстрых слотах нет удочки! Положи удочку в слот 1–3 в сумке (B).");
                    return;
                }
                c.SetState(c.Charging);
            }
        }
    }

    // Space зажат: сила заброса ходит туда-сюда 0..1..0. Отпустил: бросаем.
    public class ChargingState : FishingState
    {
        private float t;

        public ChargingState(FishingController c) : base(c) { }
        public override string Name => "заброс";

        public override void Enter()
        {
            t = 0f;
            c.CastPower = 0f;
            GameManager.Instance?.ChangeState(GameState.Fishing);
        }

        public override void Tick(float dt)
        {
            t += dt * c.ChargeSpeed;
            c.CastPower = Mathf.PingPong(t, 1f);
            c.AimTarget = c.ComputeTarget(c.CastPower);

            if (!Controls.Held(Controls.Cast))
                c.SetState(c.Flying);
        }
    }

    // Поплавок летит по дуге к цели.
    public class FlyingState : FishingState
    {
        private const float Duration = 0.42f;
        private Vector2 from;
        private Vector2 to;
        private Vector2 to2;
        private bool twin;
        private float t;

        public FlyingState(FishingController c) : base(c) { }
        public override string Name => "полёт";

        public override void Enter()
        {
            from = c.RodTip;
            to = c.ComputeTarget(c.CastPower);
            twin = c.HasTwinBobbers;
            to2 = twin ? c.TwinSecondaryTarget(from, to) : to;
            t = 0f;
            c.ShowBobber(from);
            if (twin)
                c.ShowTwinBobber(from);
            c.Sfx("cast");
        }

        public override void Tick(float dt)
        {
            t += dt / Duration;
            float clamped = Mathf.Clamp01(t);
            Vector2 p = Vector2.Lerp(from, to, clamped);
            p.y += Mathf.Sin(clamped * Mathf.PI) * 1.2f; // дуга
            c.MoveBobber(p);

            if (twin)
            {
                Vector2 p2 = Vector2.Lerp(from, to2, clamped);
                p2.y += Mathf.Sin(clamped * Mathf.PI) * 1.35f;
                c.MoveTwinBobber(p2);
            }

            if (t < 1f)
                return;

            c.MoveBobber(to);
            if (twin)
                c.MoveTwinBobber(to2);
            if (!c.IsWater(to))
            {
                Notifications.Show("Поплавок упал на берег. Забрось ещё раз.");
                c.StopFishing();
                return;
            }

            c.Sfx("splash");
            c.SetSecondaryLandPoint(to2);
            c.Landed(to);
            c.SetState(c.Waiting);
        }
    }

    // Ждём поклёвку. Space раньше времени: вытащить снасть.
    public class WaitingState : FishingState
    {
        private float timer;
        private float noBiteTimer;
        private float resumeTimer;

        public WaitingState(FishingController c) : base(c) { }
        public override string Name => "ждём";

        public override void Enter()
        {
            // Если вернулись после ложной поклёвки от паники, не сбрасываем оставшееся ожидание настоящей рыбы.
            if (resumeTimer > 0f)
            {
                timer = resumeTimer;
                resumeTimer = 0f;
            }
            else
            {
                timer = c.NextBiteDelay();
            }
            noBiteTimer = 0f;
        }

        public void SaveRemainingWait() => resumeTimer = Mathf.Max(0.25f, timer);

        public void ClearSavedWait() => resumeTimer = 0f;

        public override void Tick(float dt)
        {
            c.BobBobber(0.04f);

            if (Controls.Pressed(Controls.Cast))
            {
                ClearSavedWait();
                c.StopFishing();
                return;
            }

            if (c.HookedFish == null)
            {
                noBiteTimer += dt;
                if (noBiteTimer > 3f)
                {
                    noBiteTimer = -999f;
                    Notifications.Show(c.NoBiteHint());
                }
                return;
            }

            timer -= dt;
            if (timer <= 0f)
            {
                ClearSavedWait();
                c.SetState(c.Bite);
            }
            else if (c.FakeBiteNow(dt))
            {
                SaveRemainingWait();
                c.SetState(c.Bite);
            }
        }
    }

    // Клюёт! Поплавок дёргается, есть меньше секунды, чтобы подсечь.
    public class BiteState : FishingState
    {
        private float timer;
        private bool fake;

        public BiteState(FishingController c) : base(c) { }
        public override string Name => "клюёт";

        public override void Enter()
        {
            timer = c.BiteWindow;
            c.BiteTimerRemaining = timer;
            fake = c.HookedFish == null || c.FakeBitePending;
            c.FakeBitePending = false;
            c.IsBiting = true;
            c.Sfx("bite");
        }

        public override void Exit()
        {
            c.IsBiting = false;
            c.BiteTimerRemaining = 0f;
        }

        public override void Tick(float dt)
        {
            c.BobBobber(0.28f);
            timer -= dt;
            c.BiteTimerRemaining = Mathf.Max(0f, timer);

            if (Controls.Pressed(Controls.Cast))
            {
                if (fake)
                {
                    Notifications.Show("Показалось... Это была не рыба.", new Color(0.7f, 0.8f, 1f));
                    c.SetState(c.Waiting);
                    return;
                }

                c.SetState(c.Reeling);
                return;
            }

            if (timer <= 0f)
            {
                if (!fake)
                {
                    Notifications.Show("Не успел подсечь. Рыба ушла, ждём дальше.");
                    (c.Waiting as WaitingState)?.ClearSavedWait();
                    c.RepickFish();
                }
                c.SetState(c.Waiting);
            }
        }
    }

    // Вываживание: управление поплавком через ЛКМ/ПКМ и стрелки клавиатуры.
    public class ReelingState : FishingState
    {
        // Стрелки двигают поплавок ещё плавнее, чем ЛКМ/ПКМ.
        private const float ArrowControlScale = 0.80f;

        public ReelingState(FishingController c) : base(c) { }
        public override string Name => "вываживание";

        public override void Enter()
        {
            RodData rod = FishingController.CurrentRod();
            if (rod != null && !rod.FitsZone(c.CastZone))
            {
                c.OnRodUnsuitable(rod);
                return;
            }

            FishData fish = c.HookedFish;
            float extra = fish.isBoss ? 0.6f : 1f;
            float pull = rod != null ? rod.pull : 1f;
            c.Reel = new TensionModel(FishBehaviours.Create(fish.behaviour), fish.strength * pull, extra);
            c.IsReelingInputActive = false;
            c.Sfx("hook");
            c.Sfx("fish_splash"); // рыба забилась на крючке
            GameEvents.RaiseFishHooked(fish);
        }

        public override void Exit()
        {
            c.Reel = null;
            c.IsReelingInputActive = false;
            AudioManager.Instance?.StopLoop();
        }

        public override void Tick(float dt)
        {
            bool pullHeld = Controls.FishingPullHeld;
            bool slackHeld = Controls.FishingSlackHeld;
            float pullScale = Controls.LeftMouseHeld ? 1f : (Controls.ArrowRightHeld || Controls.ArrowUpHeld ? ArrowControlScale : 1f);
            float slackScale = Controls.RightMouseHeld ? 1f : (Controls.ArrowLeftHeld || Controls.ArrowDownHeld ? ArrowControlScale : 1f);
            ReelResult result = c.Reel.Tick(dt, pullHeld, slackHeld, pullScale, slackScale);
            bool reelingSound = c.Reel.ControlsInverted ? slackHeld : pullHeld;
            c.IsReelingInputActive = reelingSound;
            ReelSound(reelingSound, c.Reel.Tension);
            c.BobBobber(0.14f + c.Reel.Tension * 0.24f + (c.Reel.IsSurging ? 0.16f : 0f));
            c.PullBobberTowardsBoat(c.Reel.Progress);

            switch (result)
            {
                case ReelResult.Caught:
                    c.OnCaught();
                    break;
                case ReelResult.LineBroke:
                    c.OnLost(true);
                    break;
                case ReelResult.Escaped:
                    c.OnLost(false);
                    break;
            }
        }

        // Катушка трещит, пока игрок тянет (ЛКМ). Чем сильнее натянута леска, тем быстрее и громче.
        private static void ReelSound(bool pulling, float tension)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null)
                return;
            if (pulling)
                audio.PlayLoop("reel", 0.7f + 0.3f * tension, 0.9f + 0.3f * tension);
            else
                audio.StopLoop();
        }
    }

    // Рыба поймана, открыта карточка трофея. Ждём, пока игрок решит: в трюм или отпустить.
    public class CaughtState : FishingState
    {
        public CaughtState(FishingController c) : base(c) { }
        public override string Name => "трофей";

        public override void Enter() => c.HideTackle();
    }
}
