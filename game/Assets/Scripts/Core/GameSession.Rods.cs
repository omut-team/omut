using System.Collections.Generic;
using Omut.Fishing;
using Omut.NPC;
using Omut.UI;
using Omut.World;

namespace Omut.Core
{
    // Удочки Лизы: все купленные лежат в сумке, а на панель вынесены 3 динамических быстрых слота.
    public partial class GameSession
    {
        // Мир по карте Ульяны (для старых сохранений, см. Apply).
        public const int MapVersion = 2;
        public const int QuickSlotCount = RodLoadout.QuickSlotCount;

        private readonly RodLoadout rodLoadout = new RodLoadout();

        public RodData CurrentRod => ResolveRod(rodLoadout.CurrentRodId);

        public bool OwnsRod(string id) => rodLoadout.Owns(id);

        public RodData RodInQuickSlot(int slot) => ResolveRod(rodLoadout.QuickSlotAt(slot));

        public int QuickSlotOf(string rodId) => rodLoadout.QuickSlotOf(rodId);

        private RodData ResolveRod(string id)
        {
            return database != null && !string.IsNullOrEmpty(id) ? database.FindRod(id) : null;
        }

        private void ResetRods()
        {
            rodLoadout.Reset(RodLoadout.StarterRodId);
        }

        public List<RodData> OwnedRods()
        {
            var list = new List<RodData>();
            if (database == null)
                return list;
            foreach (RodData rod in database.rods)
                if (rod != null && rodLoadout.Owns(rod.id))
                    list.Add(rod);
            return list;
        }

        public void GiveRod(RodData rod, bool equip = false)
        {
            if (rod == null)
                return;
            rodLoadout.Give(rod.id, equip);
            if (equip && CurrentRod == rod)
                Notifications.Show("В руке: " + rod.displayName);
        }

        public bool AssignQuickSlot(int slot, RodData rod)
        {
            if (rod == null || !rodLoadout.AssignQuickSlot(slot, rod.id))
                return false;
            Notifications.Show($"«{rod.displayName}» поставлена в быстрый слот {slot + 1}.");
            return true;
        }

        public bool ClearQuickSlot(int slot)
        {
            return rodLoadout.ClearQuickSlot(slot);
        }

        public bool EquipQuickSlot(int slot)
        {
            if (!rodLoadout.EquipQuickSlot(slot))
                return false;
            RodData rod = CurrentRod;
            if (rod != null)
                Notifications.Show("В руке: " + rod.displayName);
            return true;
        }

        public bool EquipRod(RodData rod)
        {
            if (rod == null || !rodLoadout.Equip(rod.id))
                return false;
            Notifications.Show("В руке: " + rod.displayName);
            return true;
        }

        public static string RodStats(RodData rod)
        {
            var parts = new List<string>();
            if (rod.twinBobbers) parts.Add("2 поплавка, двойной улов");
            if (rod.castBonus > 0f) parts.Add($"заброс +{rod.castBonus:0.#}");
            if (rod.biteSpeed < 1f) parts.Add($"клюёт быстрее на {UnityEngine.Mathf.RoundToInt((1f - rod.biteSpeed) * 100f)}%");
            if (rod.pull < 1f) parts.Add($"тянуть легче на {UnityEngine.Mathf.RoundToInt((1f - rod.pull) * 100f)}%");
            parts.Add("районы: " + Zone.FormatMask(rod.allowedZones));
            return string.Join(", ", parts);
        }

        // Удочки в лавке Тараса.
        private void AddRodGoods(List<ShopGood> goods)
        {
            if (database == null)
                return;
            foreach (RodData rod in database.rods)
            {
                RodData r = rod;
                if (r == null || !r.inShop)
                    continue;
                goods.Add(new ShopGood
                {
                    Title = r.displayName,
                    Description = r.description + " (" + RodStats(r) + ")",
                    Price = r.price,
                    Icon = r.sprite,
                    Owned = () => OwnsRod(r.id) ? "(уже есть)" : "",
                    CannotBuyReason = () => OwnsRod(r.id) ? "Эта удочка у тебя уже есть." : null,
                    OnBuy = () =>
                    {
                        GiveRod(r, equip: false);
                        Notifications.Show($"«{r.displayName}» в сумке (B). Переложи её в быстрый слот 1–3.");
                    }
                });
            }
        }

        private void CaptureRods(SaveData data)
        {
            data.rods = new List<string>(rodLoadout.OwnedIds);
            data.quickSlots = rodLoadout.ExportQuickSlots();
            data.rod = CurrentRod != null ? CurrentRod.id : "";
        }

        private void ApplyRods(SaveData data)
        {
            rodLoadout.Import(data.rods, data.quickSlots, data.rod);
        }
    }
}
