using System;
using System.Collections.Generic;
using Omut.Fishing;
using Omut.Inventory;
using Omut.Player;
using Omut.UI;
using Omut.World;
using UnityEngine;

namespace Omut.Core
{
    // Сохранение и загрузка прогресса: собрать всё в SaveData и разложить обратно.
    public partial class GameSession
    {
        // Другие системы (квесты, лодки, паника, дневник) дописывают сюда своё.
        public static event Action<SaveData> Capturing;
        public static event Action<SaveData> Applying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSaveEvents()
        {
            Capturing = null;
            Applying = null;
            BoatChanged = null;
            CatchSackChanged = null;
        }

        private void HookSaving()
        {
            MainMenu.HasSave = SaveSystem.Exists;
            PauseMenu.SaveGame = () => SaveGame() ? "Игра сохранена." : "Не получилось сохранить.";
        }

        public bool SaveGame()
        {
            bool ok = SaveSystem.Save(Capture());
            if (ok)
                Debug.Log("[GameSession] Сохранено: " + SaveSystem.FilePath);
            return ok;
        }

        // Сохранить сразу после важного события (взял или сдал задание, открыл сундук).
        // Раньше игра сохранялась только утром и у причала: сдал задание, вышел, и оно пропадало.
        public void AutoSave(string reason)
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState == GameState.Menu)
                return;

            if (SaveGame())
                Notifications.Show("Автосохранение (" + reason + ")", new Color(0.7f, 0.8f, 0.7f));
        }

        // Закрыл игру посреди дня: сохраняем, чтобы ничего не потерять. В автотестах (batch) не пишем.
        private void OnApplicationQuit()
        {
            GameManager game = GameManager.Instance;
            if (Application.isBatchMode || game == null || game.CurrentState == GameState.Menu)
                return;
            SaveGame();
        }

        private void OnNewDayAutoSave(int day)
        {
            int caughtYesterday = Mathf.Max(0, TotalCaught - dayStartCaught);
            int earnedYesterday = Mathf.Max(0, Wallet.TotalEarned - dayStartEarned);
            dayStartCaught = TotalCaught;
            dayStartEarned = Wallet.TotalEarned;

            AutoSave("утро");
            if (day > 1)
            {
                string summary = caughtYesterday > 0 || earnedYesterday > 0
                    ? $"Утро {day}-го дня: вчера поймано {caughtYesterday} шт., заработано {earnedYesterday} мон."
                    : $"Утро {day}-го дня. Спокойной воды!";
                Notifications.Show(summary, UiFactory.Theme.Gold);
            }
        }

        private void OnDockAutoSave(bool onShore)
        {
            if (onShore)
                AutoSave("причал");
        }

        private void OnContinue()
        {
            SaveData data = SaveSystem.Load();
            if (data == null)
            {
                Notifications.Show("Сохранение не найдено или испорчено. Начинаем новую игру.");
                GameEvents.RaiseNewGameStarted();
                return;
            }

            Apply(data);
            Notifications.Show($"Загружено: день {data.day}, {data.savedAt}");
        }

        public SaveData Capture()
        {
            var data = new SaveData();

            GameClock clock = DayNightCycle.Instance != null ? DayNightCycle.Instance.Clock : null;
            if (clock != null)
            {
                data.day = clock.Day;
                data.minutes = clock.Minutes;
            }

            data.money = Wallet.Money;
            data.totalEarned = Wallet.TotalEarned;
            data.kerosene = Kerosene;
            data.thermos = Thermos;
            data.spoons = Tackle.Count(BaitType.Spoon);
            data.phosphor = Tackle.Count(BaitType.Phosphor);
            data.currentBait = Tackle.Current.ToString();
            data.maggots = Tackle.Count(BaitType.Maggot);
            data.dough = Tackle.Count(BaitType.Dough);
            data.leeches = Tackle.Count(BaitType.Leech);
            CaptureRods(data);
            data.mapVersion = MapVersion;
            data.boatId = CurrentBoat != null ? CurrentBoat.name : "Barkas";
            data.journal = Journal.ToList();
            data.totalCaught = TotalCaught;
            data.dayStartCaught = dayStartCaught;
            data.dayStartEarned = dayStartEarned;

            foreach (GridItem item in Hold.Items)
            {
                CatchInfo c = item.catchInfo;
                data.hold.Add(new SavedItem
                {
                    fishId = c.fishId, weight = c.weight, night = c.caughtAtNight, price = c.price, zone = c.zone, day = c.day,
                    x = item.position.x, y = item.position.y, rotated = item.rotated
                });
            }

            data.onFoot = PlayerWalker.OnFoot;
            DockingZone dock = DockingZone.Instance;
            if (dock != null)
            {
                Vector2 boat = dock.Boat.transform.position;
                Vector2 walker = dock.Walker.transform.position;
                data.boatX = boat.x;
                data.boatY = boat.y;
                data.walkerX = walker.x;
                data.walkerY = walker.y;
            }

            CaptureQuests(data);
            CaptureBoats(data);
            data.panic = Panic.Value;
            data.diaryPages = DiaryPages;
            data.carryingCatchSack = CarryingCatchSack;
            Capturing?.Invoke(data);
            return data;
        }

        public void Apply(SaveData data)
        {
            ResetProgress();

            GameClock clock = DayNightCycle.Instance != null ? DayNightCycle.Instance.Clock : null;
            if (clock != null)
            {
                clock.SetDay(data.day);
                int total = Mathf.RoundToInt(data.minutes);
                clock.SetTime(total / 60, total % 60);
            }

            BoatData boat = database.FindBoat(data.boatId);
            if (boat != null)
                SetBoat(boat);

            Wallet.Set(data.money, data.totalEarned);
            Kerosene = Mathf.Clamp(data.kerosene, 0f, 100f);
            Thermos = Mathf.Clamp(data.thermos, 0, MaxThermos);
            Tackle.Set(BaitType.Spoon, data.spoons);
            Tackle.Set(BaitType.Phosphor, data.phosphor);
            Tackle.Set(BaitType.Maggot, data.maggots);
            Tackle.Set(BaitType.Dough, data.dough);
            Tackle.Set(BaitType.Leech, data.leeches);
            ApplyRods(data);
            if (Enum.TryParse(data.currentBait, out BaitType bait))
                Tackle.Select(bait);

            Journal.Load(data.journal);
            TotalCaught = data.totalCaught;
            if (data.day > 1 && data.dayStartCaught == 0 && data.dayStartEarned == 0 && (data.totalCaught > 0 || data.totalEarned > 0))
            {
                dayStartCaught = data.totalCaught;
                dayStartEarned = data.totalEarned;
            }
            else
            {
                dayStartCaught = data.dayStartCaught;
                dayStartEarned = data.dayStartEarned;
            }

            foreach (SavedItem saved in data.hold ?? new List<SavedItem>())
            {
                FishData fish = database.FindFish(saved.fishId);
                if (fish == null)
                    continue;

                var info = new CatchInfo(fish, saved.weight, saved.night, saved.zone, saved.day) { price = saved.price };
                var item = new GridItem { catchInfo = info, baseSize = fish.holdSize, position = new Vector2Int(saved.x, saved.y), rotated = saved.rotated };
                if (!Hold.Restore(item))
                    Hold.TryAdd(info);
            }

            // Сохранение со старой картой: координаты не подходят, ставим к причалу.
            if (data.mapVersion >= MapVersion)
                DockingZone.Instance?.Restore(data.onFoot, new Vector2(data.boatX, data.boatY), new Vector2(data.walkerX, data.walkerY));
            else
                DockingZone.Instance?.Restore(true, DockingZone.Instance.MooringPosition, DockingZone.Instance.StartPosition);

            SetCarryingCatchSack(PlayerWalker.OnFoot && data.carryingCatchSack);
            ApplyQuests(data);
            ApplyBoats(data);
            SetDiaryPages(data.diaryPages);
            Panic.Set(Mathf.Min(data.panic, PanicMeter.SteeringLevel - 1f)); // после загрузки сразу в обморок не падаем
            Applying?.Invoke(data);
        }
    }
}
