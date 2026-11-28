using System.Collections.Generic;
using NUnit.Framework;
using Omut.Core;
using Omut.Player;
using Omut.World;
using UnityEngine;

namespace Omut.Tests
{
    public class RodLoadoutAndSackTests
    {
        [Test]
        public void StarterLoadout_HasOnlyStarterRod_InFirstQuickSlot()
        {
            var loadout = new RodLoadout();

            Assert.AreEqual(RodLoadout.StarterRodId, loadout.CurrentRodId);
            Assert.IsTrue(loadout.Owns("bamboo"));
            Assert.IsFalse(loadout.Owns("spinning"));
            Assert.AreEqual(1, loadout.OwnedIds.Count);
            Assert.AreEqual("bamboo", loadout.QuickSlotAt(0));
            Assert.IsNull(loadout.QuickSlotAt(1));
            Assert.IsNull(loadout.QuickSlotAt(2));
        }

        [Test]
        public void GiveRodWithoutEquip_KeepsRodInBag_UntilAssignedToQuickSlot()
        {
            var loadout = new RodLoadout();

            Assert.IsTrue(loadout.Give("spinning", equip: false));
            Assert.IsTrue(loadout.Owns("spinning"));
            Assert.AreEqual(-1, loadout.QuickSlotOf("spinning"));
            Assert.AreEqual("bamboo", loadout.CurrentRodId);

            Assert.IsTrue(loadout.AssignQuickSlot(1, "spinning"));
            Assert.AreEqual(1, loadout.QuickSlotOf("spinning"));
            Assert.IsTrue(loadout.EquipQuickSlot(1));
            Assert.AreEqual("spinning", loadout.CurrentRodId);
        }

        [Test]
        public void AssignAndSwapQuickSlots_WorksAcrossAllThreeSlots()
        {
            var loadout = new RodLoadout();
            loadout.Give("telescopic");
            loadout.Give("spinning");
            loadout.Give("mystic");

            Assert.IsTrue(loadout.AssignQuickSlot(1, "spinning"));
            Assert.IsTrue(loadout.AssignQuickSlot(2, "mystic"));

            // Перестановка удочки из слота 2 в слот 0 меняет содержимое слотов местами.
            Assert.IsTrue(loadout.AssignQuickSlot(0, "mystic"));
            Assert.AreEqual("mystic", loadout.QuickSlotAt(0));
            Assert.AreEqual("spinning", loadout.QuickSlotAt(1));
            Assert.AreEqual("bamboo", loadout.QuickSlotAt(2));

            Assert.IsFalse(loadout.AssignQuickSlot(1, "unowned_rod"));
        }

        [Test]
        public void ClearQuickSlot_UpdatesActiveRodOrLeavesEmpty()
        {
            var loadout = new RodLoadout();
            loadout.Give("mystic");
            loadout.AssignQuickSlot(1, "mystic");
            loadout.EquipQuickSlot(0);

            Assert.IsTrue(loadout.ClearQuickSlot(0));
            Assert.IsNull(loadout.QuickSlotAt(0));
            Assert.AreEqual("mystic", loadout.CurrentRodId);

            Assert.IsTrue(loadout.ClearQuickSlot(1));
            Assert.IsNull(loadout.CurrentRodId);
            Assert.IsFalse(loadout.EquipQuickSlot(1));
        }

        [Test]
        public void ImportAndExport_RestoresQuickSlots_AndSupportsLegacySaves()
        {
            var loadout = new RodLoadout();
            loadout.Give("feeder");
            loadout.Give("mystic");
            loadout.AssignQuickSlot(2, "mystic");
            loadout.EquipQuickSlot(2);

            List<string> savedRods = new List<string>(loadout.OwnedIds);
            List<string> savedSlots = loadout.ExportQuickSlots();
            string savedCurrent = loadout.CurrentRodId;

            var restored = new RodLoadout();
            restored.Import(savedRods, savedSlots, savedCurrent);

            Assert.AreEqual("bamboo", restored.QuickSlotAt(0));
            Assert.IsNull(restored.QuickSlotAt(1));
            Assert.AreEqual("mystic", restored.QuickSlotAt(2));
            Assert.AreEqual("mystic", restored.CurrentRodId);

            // Старое сохранение без списка quickSlots ставит текущую удочку в слот 1.
            var legacy = new RodLoadout();
            legacy.Import(new[] { "bamboo", "spinning" }, null, "spinning");
            Assert.AreEqual("spinning", legacy.QuickSlotAt(0));
            Assert.AreEqual("spinning", legacy.CurrentRodId);

            // Сохранение с пустым первым слотом не подставляет туда стартовую удочку обратно.
            var customEmptyFirst = new RodLoadout();
            customEmptyFirst.Import(new[] { "bamboo", "spinning" }, new[] { "", "spinning", "" }, "spinning");
            Assert.IsNull(customEmptyFirst.QuickSlotAt(0));
            Assert.AreEqual("spinning", customEmptyFirst.QuickSlotAt(1));
            Assert.AreEqual("spinning", customEmptyFirst.CurrentRodId);
        }

        [Test]
        public void ZoneHelpers_FormatTitlesAndAllowedZoneMasks()
        {
            Assert.AreEqual("Все районы", Zone.FormatMask(ZoneMask.All));
            Assert.AreEqual("Причал, Залив", Zone.FormatMask(ZoneMask.Dock | ZoneMask.Bay));
            Assert.AreEqual("Глубокий омут", Zone.ZoneTitle(ZoneId.Pool));
            Assert.AreEqual("Маячный риф", Zone.ZoneTitle(ZoneId.Reef));
        }

        [Test]
        public void PlaceSack_OrdersBehindWhenFacingDown_AndOnBackWhenFacingUp()
        {
            HeldItemView.PlaceSack(Vector2.down, out Vector2 downPos, out bool downFlip, out int downOrder, out bool downBack);
            Assert.IsTrue(downBack);
            Assert.Less(downOrder, 0);
            Assert.IsFalse(downFlip);
            Assert.Greater(downPos.y, 0.5f);

            HeldItemView.PlaceSack(Vector2.up, out Vector2 upPos, out bool upFlip, out int upOrder, out bool upBack);
            Assert.IsTrue(upBack);
            Assert.Greater(upOrder, 0);
            Assert.IsFalse(upFlip);
            Assert.Greater(upPos.y, 0.5f);

            HeldItemView.PlaceSack(Vector2.right, out Vector2 rightPos, out bool rightFlip, out int rightOrder, out bool rightBack);
            HeldItemView.PlaceSack(Vector2.left, out Vector2 leftPos, out bool leftFlip, out _, out bool leftBack);
            Assert.IsFalse(rightBack);
            Assert.IsFalse(leftBack);
            Assert.IsFalse(rightFlip);
            Assert.IsTrue(leftFlip);
            Assert.Less(rightPos.x, 0f);
            Assert.Greater(leftPos.x, 0f);
            Assert.Less(rightOrder, 0);
        }
    }
}
