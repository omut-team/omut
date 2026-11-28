using System.Collections;
using NUnit.Framework;
using Omut.Core;
using Omut.Fishing;
using Omut.UI;
using Omut.Player;
using Omut.NPC;
using Omut.Inventory;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Omut.Tests
{
    // Дымовые тесты: сцена Main запускается и работает несколько секунд без ошибок в консоли.
    // Если в консоли появится ошибка или исключение, тест упадёт сам.
    // Запуск: Window > General > Test Runner > PlayMode > Run All.
    public class MainSceneSmokeTests
    {
        [UnitySetUp]
        public IEnumerator LoadMain()
        {
            // Автосохранения в тестах не должны попадать в настоящую папку игрока.
            SaveSystem.FolderOverride = System.IO.Path.Combine(Application.temporaryCachePath, "omut_tests");
            GameManager.Instance?.ResetToMenu();
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
        }

        [TearDown]
        public void CleanSaves()
        {
            SaveSystem.Delete();
            SaveSystem.FolderOverride = null;
        }

        [UnityTest]
        public IEnumerator StartsInMenu_WithoutErrors()
        {
            yield return new WaitForSeconds(0.5f);

            Assert.IsNotNull(GameManager.Instance);
            Assert.AreEqual(GameState.Menu, GameManager.Instance.CurrentState);
        }

        [UnityTest]
        public IEnumerator NewGame_Pause_Resume()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(GameState.Sailing, GameManager.Instance.CurrentState);

            GameManager.Instance.TogglePause();
            yield return null;
            Assert.AreEqual(GameState.Paused, GameManager.Instance.CurrentState);
            Assert.AreEqual(0f, Time.timeScale);

            GameManager.Instance.TogglePause();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(GameState.Sailing, GameManager.Instance.CurrentState);
        }
    
        [UnityTest]
        public IEnumerator Fishing_FullCycle_WithoutErrors()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return new WaitForSeconds(0.5f);

            FishingController fishing = FishingController.Instance;
            Assert.IsNotNull(fishing, "На лодке нет FishingController");
            DockingZone.Instance.Board();
            yield return null;

            CatchInfo caught = null;
            System.Action<CatchInfo> onCaught = info => caught = info;
            GameEvents.FishCaught += onCaught;

            fishing.SetState(fishing.Charging);
            Assert.AreEqual(GameState.Fishing, GameManager.Instance.CurrentState);
            yield return null;

            Vector2 water = (Vector2)fishing.transform.position + new Vector2(-4f, 0f);
            Assert.IsTrue(fishing.IsWater(water), "Под лодкой должна быть вода");
            fishing.ShowBobber(water);
            fishing.Landed(water);
            fishing.SetState(fishing.Waiting);
            yield return new WaitForSeconds(0.3f);

            FishingController.ForcedFish = () => fishing.Database.FindFish("crucian");
            fishing.RepickFish();
            FishingController.ForcedFish = () => null;
            Assert.IsNotNull(fishing.HookedFish);

            fishing.SetState(fishing.Bite);
            yield return null;
            {
                fishing.SetState(fishing.Reeling);
                Assert.IsNotNull(fishing.Reel);
                yield return new WaitForSeconds(0.5f);
                fishing.OnCaught();
                yield return null;
                Assert.IsNotNull(caught);
                Assert.Greater(caught.weight, 0f);
                fishing.FinishCatch();
            }

            GameEvents.FishCaught -= onCaught;
            yield return null;
            Assert.AreEqual(GameState.Sailing, GameManager.Instance.CurrentState);
        }

        [UnityTest]
        public IEnumerator AllWindows_OpenAndClose_WithoutErrors()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return new WaitForSeconds(0.3f);

            GameWindow[] windows = Object.FindObjectsByType<GameWindow>(FindObjectsSortMode.None);
            Assert.Greater(windows.Length, 0);

            var hold = Object.FindAnyObjectByType<Omut.Inventory.InventoryUI>();
            Assert.IsFalse(hold.Open(), "На берегу трюм не должен открываться");

            Omut.Player.DockingZone.Instance.Board();
            yield return null;

            foreach (GameWindow window in windows)
            {
                Assert.IsTrue(window.Open(), "Не открылось окно " + window.GetType().Name);
                yield return null;
                yield return null;
                window.Close();
                yield return null;
                Assert.AreEqual(GameState.Sailing, GameManager.Instance.CurrentState, window.GetType().Name);
            }
        }

        [UnityTest]
        public IEnumerator Dock_WalkTalkSell_WithoutErrors()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return new WaitForSeconds(0.3f);

            Assert.IsTrue(PlayerWalker.OnFoot, "Новая игра начинается на причале");
            Assert.IsTrue(PlayerWalker.CanStand(PlayerWalker.Instance.transform.position), "Сымон должен стоять на земле");

            // Положить рыбу в трюм и продать Тарасу.
            GameSession session = GameSession.Instance;
            var fish = session.Database.FindFish("crucian");
            session.Hold.TryAdd(new CatchInfo(fish, 1f, false, Omut.World.ZoneId.Bay, 1));
            int before = session.Wallet.Money;

            Merchant taras = Object.FindAnyObjectByType<Merchant>();
            Assert.IsNotNull(taras);
            taras.Interact();
            yield return null;
            Assert.AreEqual(GameState.Shop, GameManager.Instance.CurrentState);
            Assert.IsTrue(DialogueUI.Instance.IsOpen);
            DialogueUI.Instance.ShowMenu("тест");
            yield return null;
            DialogueUI.Instance.Close();
            yield return null;
            ShopUI.Instance.OpenFor(taras);
            yield return null;
            ShopUI.Instance.Close();
            yield return null;

            foreach (var item in new System.Collections.Generic.List<Omut.Inventory.GridItem>(session.Hold.Items))
            {
                session.Hold.Remove(item);
                session.Wallet.Earn(item.catchInfo.price);
            }
            Assert.Greater(session.Wallet.Money, before);

            // Сесть в лодку и сойти обратно.
            DockingZone.Instance.Board();
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(PlayerWalker.OnFoot);
            Assert.IsTrue(DockingZone.Instance.BoatNearDock);
            DockingZone.Instance.Disembark();
            yield return null;
            Assert.IsTrue(PlayerWalker.OnFoot);
        }

        [UnityTest]
        public IEnumerator SaveAndLoad_RestoresProgress()
        {
            try
            {
                GameEvents.RaiseNewGameStarted();
                GameManager.Instance.StartGame();
                yield return new WaitForSeconds(0.3f);

                GameSession session = GameSession.Instance;
                session.Wallet.Earn(500);
                session.Hold.TryAdd(new CatchInfo(session.Database.FindFish("pike"), 6f, true, Omut.World.ZoneId.Pool, 1));
                session.Journal.Register(new CatchInfo(session.Database.FindFish("pike"), 6f, true, Omut.World.ZoneId.Pool, 1));
                session.Tackle.Add(BaitType.Phosphor, 2);
                int money = session.Wallet.Money;
                Assert.IsTrue(session.SaveGame());

                GameEvents.RaiseNewGameStarted();
                yield return null;
                Assert.AreEqual(0, session.Hold.Count);

                GameEvents.RaiseContinueRequested();
                yield return null;
                Assert.AreEqual(money, session.Wallet.Money);
                Assert.AreEqual(1, session.Hold.Count);
                Assert.IsTrue(session.Journal.IsCaught("pike"));
                Assert.AreEqual(2, session.Tackle.Count(BaitType.Phosphor));
            }
            finally
            {
                SaveSystem.Delete();
            }
        }

        [UnityTest]
        public IEnumerator Panic100_Faint_LosesNightCatchOnly()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return new WaitForSeconds(0.3f);

            DockingZone.Instance.Board();
            Omut.World.DayNightCycle.Instance.Clock.SetTime(23, 0);
            GameSession session = GameSession.Instance;
            var fish = session.Database.FindFish("crucian");
            session.Hold.TryAdd(new CatchInfo(fish, 1f, false, Omut.World.ZoneId.Bay, 1));
            session.Hold.TryAdd(new CatchInfo(fish, 1f, true, Omut.World.ZoneId.Bay, 1));
            int day = Omut.World.DayNightCycle.Instance.Clock.Day;

            session.Panic.Set(100f);
            yield return new WaitForSeconds(4.5f);

            Assert.IsTrue(PlayerWalker.OnFoot, "Очнулся на причале");
            Assert.AreEqual(1, session.Hold.Count, "Ночной улов пропал, дневной цел");
            Assert.AreEqual(day + 1, Omut.World.DayNightCycle.Instance.Clock.Day);
            Assert.AreEqual(Omut.World.DayPhase.Morning, Omut.World.DayNightCycle.Instance.Clock.Phase);
            Assert.Less(session.Panic.Value, 1f);
            Assert.AreEqual(1, session.Boat.Durability, "Лодка побита");
        }

        [UnityTest]
        public IEnumerator FiveChests_OpenDockChest_UnlocksBoss()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return new WaitForSeconds(0.3f);

            GameSession session = GameSession.Instance;
            var chest = session.Database.FindFish("grandpa_chest");
            Assert.IsTrue(FishingController.ChestAllowed());
            for (int i = 0; i < 5; i++)
            {
                var info = new CatchInfo(chest, 15f, true, Omut.World.ZoneId.Reef, 1);
                GameEvents.RaiseFishCaught(info);
                Assert.IsNull(CatchCard.TryStore(info), "Сундучок не кладётся в трюм, но и не ошибка");
                yield return null;
                Object.FindAnyObjectByType<CatchCard>().Dismiss();
            }

            Assert.AreEqual(5, session.DiaryPages);
            Assert.AreEqual(0, session.Hold.Count);
            Assert.IsFalse(FishingController.ChestAllowed(), "Больше сундучков нет");
            yield return null;

            var dockChest = Object.FindAnyObjectByType<Omut.World.DockChest>();
            Assert.IsNotNull(dockChest);
            dockChest.Interact();
            yield return null;
            Assert.IsTrue(session.HasFlag(Omut.World.DockChest.BossFlag));
            DialogueUI.Instance.Close();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Boss_OnlyAfterLetter_AtNight_OnPhosphor()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return new WaitForSeconds(0.3f);

            GameSession session = GameSession.Instance;
            DockingZone.Instance.Board();
            var boss = Omut.World.BossEncounter.Instance;
            Assert.IsNotNull(boss);
            Omut.World.DayNightCycle.Instance.Clock.SetTime(23, 0);
            yield return null;
            Assert.IsFalse(boss.IsActive, "Без письма деда водоворота нет");

            session.SetFlag(Omut.World.DockChest.BossFlag);
            session.Tackle.Add(BaitType.Phosphor, 3);
            session.Tackle.Select(BaitType.Phosphor);
            yield return null;
            Assert.IsTrue(boss.IsActive);

            FishingController fishing = FishingController.Instance;
            fishing.SetState(fishing.Charging);
            fishing.ShowBobber(boss.transform.position);
            fishing.Landed(boss.transform.position);
            Assert.IsNotNull(fishing.HookedFish);
            Assert.IsTrue(fishing.HookedFish.isBoss, "В водовороте на фосфорную блесну клюёт Хозяин");

            fishing.SetState(fishing.Reeling);
            yield return null;
            fishing.OnCaught();
            yield return new WaitForSeconds(0.3f);

            Assert.IsTrue(session.HasFlag(Omut.World.BossEncounter.FinaleFlag));
            Assert.IsTrue(session.Journal.IsCaught("lake_master"));
            Assert.AreEqual(0, session.Hold.Count, "Хозяин в трюм не кладётся");
            Assert.IsTrue(DialogueUI.Instance.IsOpen, "Идёт финальная сцена");
            DialogueUI.Instance.Close();
            yield return null;
            CreditsUI.Instance.Show();
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(CreditsUI.Instance.IsOpen);
        }

        [UnityTest]
        public IEnumerator Walker_CanWalkFromHutToPierTip()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return null;

            // Пешком от хаты можно дойти до мостков у лодки, до Тараса у маяка и до Михалыча (поиск в ширину по сетке).
            Vector2 start = DockingZone.Instance.StartPosition;
            Vector2 pierTip = DockingZone.Instance.transform.Find("WalkPoint").position;
            Assert.IsTrue(PlayerWalker.CanStand(start), "Старт у хаты");
            Assert.IsTrue(PlayerWalker.CanStand(pierTip), "Конец мостков");

            const float step = 0.25f;
            var seen = new System.Collections.Generic.HashSet<Vector2Int>();
            var queue = new System.Collections.Generic.Queue<Vector2Int>();
            Vector2 origin = start;
            queue.Enqueue(Vector2Int.zero);
            seen.Add(Vector2Int.zero);
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0 && seen.Count < 40000)
            {
                Vector2Int cell = queue.Dequeue();
                foreach (Vector2Int d in dirs)
                {
                    Vector2Int next = cell + d;
                    if (seen.Contains(next) || !PlayerWalker.CanStand(origin + (Vector2)next * step))
                        continue;
                    seen.Add(next);
                    queue.Enqueue(next);
                }
            }

            bool Reached(Vector2 point, float radius)
            {
                foreach (Vector2Int c in seen)
                    if (Vector2.Distance(origin + (Vector2)c * step, point) <= radius)
                        return true;
                return false;
            }

            Assert.IsTrue(Reached(pierTip, 0.3f), "Дошёл до мостков у лодки");
            Assert.IsTrue(Reached(GameObject.Find("World/Dock/Taras").transform.position, 1.5f), "Дошёл до Тараса");
            Assert.IsTrue(Reached(GameObject.Find("World/Dock/Mikhalych").transform.position, 1.5f), "Дошёл до Михалыча");

            // Заборы и перила держат: за длинным забором луг, за перилами у маяка скалы, верхние перила над водой.
            Assert.IsFalse(Reached(new Vector2(-20f, -26f), 0.5f), "Прошёл сквозь длинный забор");
            Assert.IsFalse(Reached(new Vector2(21f, -19f), 0.5f), "Перелез через перила у маяка");
            Assert.IsFalse(Reached(new Vector2(5f, -13.1f), 0.3f), "Залез на верхние перила");
            Assert.IsFalse(Reached(DockingZone.Instance.MooringPosition, 1f), "Ходит по воде в кармане с лодкой");

            // В лодку можно сесть и с нижних мостков, и с верхних напротив лодки.
            Vector2 topPier = new Vector2(DockingZone.Instance.MooringPosition.x, -14.6f);
            Assert.IsTrue(Reached(topPier, 0.3f), "Дошёл до верхних мостков у лодки");
            Assert.IsTrue(DockingZone.Instance.CanBoard(pierTip), "Сесть с нижних мостков");
            Assert.IsTrue(DockingZone.Instance.CanBoard(topPier), "Сесть с верхних мостков");
        }

        // Подсказки и панель предметов: после новой игры видно, к кому идти, а удочка в руке.
        [UnityTest]
        public IEnumerator NewGame_ShowsObjective_Hotbar_AndRider()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return new WaitForSeconds(1f);

            StringAssert.Contains("Тарас", Guide.LastText);
            Assert.IsNotNull(Hotbar.Instance);
            Assert.AreEqual(0, Hotbar.Instance.Selected);
            Assert.IsFalse(Hotbar.HoldsLantern);
            Assert.IsNotNull(BoatRider.Instance);
            Assert.AreEqual(1, GameSession.Instance.OwnedRods().Count, "На старте только одна удочка");

            // Слоты 2 и 3 пустые на старте: переключение на пустой слот не меняет выбранную удочку.
            Hotbar.Instance.Use(1);
            Assert.AreEqual(0, Hotbar.Instance.Selected, "Второй быстрый слот пуст");

            // Покупаем/выдаём вторую удочку и перекладываем во 2-й быстрый слот.
            RodData telescopic = GameSession.Instance.Database.FindRod("telescopic");
            GameSession.Instance.GiveRod(telescopic, equip: false);
            Assert.IsTrue(GameSession.Instance.AssignQuickSlot(1, telescopic));
            Hotbar.Instance.Use(1);
            Assert.AreEqual(1, Hotbar.Instance.Selected);
            Assert.AreEqual(telescopic, GameSession.Instance.CurrentRod);

            Hotbar.Instance.Use(Hotbar.LanternSlot);
            Assert.IsTrue(Hotbar.HoldsLantern);
            yield return null;
        }

        // Окно не должно "зависать": если игра уже снова в плавании, трюм и лавка открываются.
        [UnityTest]
        public IEnumerator StaleWindow_IsReleased()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return null;

            DockingZone.Instance.Board();
            yield return null;

            var hold = Object.FindAnyObjectByType<InventoryUI>();
            Assert.IsTrue(hold.Open());
            GameManager.Instance.ChangeState(GameState.Sailing);
            yield return null;

            Assert.IsNull(GameWindow.Active);
            Assert.IsTrue(Object.FindAnyObjectByType<BagUI>().Open(), "Другое окно открывается");
            Object.FindAnyObjectByType<BagUI>().Close();
            Assert.AreEqual(GameState.Sailing, GameManager.Instance.CurrentState);
        }

        // Фонарь зажигается и на берегу (F), сам оказывается в руке и плавно разгорается.
        [UnityTest]
        public IEnumerator Lantern_WorksOnFoot_AndGoesToHand()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return null;
            Assert.IsTrue(PlayerWalker.OnFoot, "Игра начинается на берегу");

            if (Lantern.Instance.IsOn)
                Lantern.Instance.Toggle();
            Lantern.Instance.Toggle();
            Assert.IsTrue(Lantern.Instance.IsOn);
            Assert.IsTrue(Hotbar.HoldsLantern);
            yield return new WaitForSeconds(0.5f);

            Lantern.Instance.Toggle();
            Assert.IsFalse(Lantern.Instance.IsOn);
            Assert.IsFalse(Hotbar.HoldsLantern, "Погасил: снова удочка");
        }

        // Сдать "Железо со дна": железо уходит из трюма только если задание сдано. Не хватает: ничего не пропадает.
        [UnityTest]
        public IEnumerator DeliverQuest_TakesScrapOnlyWhenDone()
        {
            GameEvents.RaiseNewGameStarted();
            GameManager.Instance.StartGame();
            yield return null;

            GameSession session = GameSession.Instance;
            QuestData quest = session.Quests.Find("q3_scrap");
            Assert.IsTrue(session.Quests.Accept(quest));
            FishData scrap = session.Database.FindFish("scrap");
            for (int i = 0; i < 2; i++)
                session.Hold.TryAdd(new CatchInfo(scrap, 2f, false, Omut.World.ZoneId.Pool, 1));

            session.CompleteQuest(quest, null);
            Assert.AreEqual(QuestState.Active, session.Quests.StateOf(quest), "Двух кусков мало");
            Assert.AreEqual(2, session.Hold.CountOf("scrap"), "Железо не пропало");

            session.Hold.TryAdd(new CatchInfo(scrap, 2f, false, Omut.World.ZoneId.Pool, 1));
            int money = session.Wallet.Money;
            session.CompleteQuest(quest, null);
            Assert.AreEqual(QuestState.Done, session.Quests.StateOf(quest));
            Assert.AreEqual(0, session.Hold.CountOf("scrap"));
            Assert.Greater(session.Wallet.Money, money);
            int paid = session.Wallet.Money;

            // Сдал задание: игра сама сохранилась. Перезапуск ("Продолжить") помнит, что оно сдано, и деньги за него.
            SaveData saved = SaveSystem.Load();
            Assert.IsNotNull(saved, "После сдачи задания нет сохранения");
            CollectionAssert.Contains(saved.doneQuests, "q3_scrap");

            GameEvents.RaiseNewGameStarted();
            Assert.AreEqual(QuestState.Available, session.Quests.StateOf(session.Quests.Find("q3_scrap")), "Новая игра сбросила задания");
            GameEvents.RaiseContinueRequested();
            yield return null;
            Assert.AreEqual(QuestState.Done, session.Quests.StateOf(session.Quests.Find("q3_scrap")), "После загрузки задание сдано");
            Assert.AreEqual(paid, session.Wallet.Money);
        }

        // Удочка в руке: со спины за Сымоном, лицом к нам в правой руке (слева на экране), боком смотрит по ходу.
        [Test]
        public void HeldRod_FollowsFacing()
        {
            HeldItemView.Place(Vector2.up, false, out Vector2 back, out _, out bool behindBack);
            Assert.IsTrue(behindBack, "Спиной: удочка за спиной");
            Assert.Greater(back.x, 0f);

            HeldItemView.Place(Vector2.down, false, out Vector2 front, out bool flipFront, out bool behindFront);
            Assert.IsFalse(behindFront);
            Assert.IsTrue(flipFront);
            Assert.Less(front.x, 0f);

            HeldItemView.Place(Vector2.right, false, out Vector2 right, out bool flipRight, out _);
            HeldItemView.Place(Vector2.left, false, out Vector2 left, out bool flipLeft, out _);
            Assert.IsFalse(flipRight);
            Assert.IsTrue(flipLeft);
            Assert.AreEqual(right.x, -left.x, 0.001f, "Влево и вправо зеркально");
        }
    }
}
