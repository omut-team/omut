using Omut.Core;
using Omut.UI;
using Omut.World;
using UnityEngine;

namespace Omut.Player
{
    // Мысли Сымона вслух (атмосфера и подсказки):
    // реагирует на новые опасные районы, звон колокола, низкий уровень керосина и кончившийся чай.
    public class PlayerThoughts : MonoBehaviour
    {
        private float checkTimer = 3f;

        private void OnEnable()
        {
            GameEvents.ZoneEntered += OnZoneEntered;
            GameEvents.BellRang += OnBellRang;
        }

        private void OnDisable()
        {
            GameEvents.ZoneEntered -= OnZoneEntered;
            GameEvents.BellRang -= OnBellRang;
        }

        private void Update()
        {
            checkTimer -= Time.deltaTime;
            if (checkTimer > 0f)
                return;
            checkTimer = 3f;

            GameSession session = GameSession.Instance;
            if (session == null || PlayerWalker.OnFoot)
                return;

            DayNightCycle cycle = DayNightCycle.Instance;
            bool isNight = cycle != null && cycle.Clock.Phase == DayPhase.Night;

            // Мысль при низком керосине ночью на воде
            if (isNight && session.Kerosene <= 15f && !session.HasFlag("thought_kerosene_low"))
            {
                session.SetFlag("thought_kerosene_low");
                Think("Керосин на донышке... надо к свету, пока не погас.");
            }

            // Мысль, если чай в термосе кончился при растущей панике
            if (session.Thermos == 0 && session.Panic.Value >= 45f && !session.HasFlag("thought_no_tea"))
            {
                session.SetFlag("thought_no_tea");
                Think("Термос пустой... согреться больше нечем.");
            }
        }

        private void OnZoneEntered(Zone zone)
        {
            GameSession session = GameSession.Instance;
            if (session == null || zone == null)
                return;

            if (zone.Id == ZoneId.Pool && !session.HasFlag("thought_pool"))
            {
                session.SetFlag("thought_pool");
                Think("Глубина тут нехорошая... дед говорил, дна никто не щупал.");
            }
            else if (zone.Id == ZoneId.Reef && !session.HasFlag("thought_reef"))
            {
                session.SetFlag("thought_reef");
                Think("Туман как молоко. Без маяка тут в два счёта сгинешь.");
            }
        }

        private void OnBellRang()
        {
            GameSession session = GameSession.Instance;
            if (session != null && !PlayerWalker.OnFoot && !session.HasFlag("thought_bell"))
            {
                session.SetFlag("thought_bell");
                Think("Колокол маяка... Ночные твари просыпаются на глубине.");
            }
        }

        private void Think(string text)
        {
            Notifications.Show($"Сымон: «{text}»", new Color(0.92f, 0.88f, 0.72f));
        }
    }
}
