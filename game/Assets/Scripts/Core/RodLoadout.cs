using System.Collections.Generic;

namespace Omut.Core
{
    // Инвентарь удочек игрока и 3 динамических быстрых слота.
    // Обычный C#-класс, покрывается юнит-тестами (RodLoadoutTests).
    public class RodLoadout
    {
        public const int QuickSlotCount = 3;
        public const string StarterRodId = "bamboo";

        private readonly HashSet<string> owned = new HashSet<string>();
        private readonly string[] quickSlots = new string[QuickSlotCount];

        public string CurrentRodId { get; private set; }

        public RodLoadout()
        {
            Reset();
        }

        public void Reset(string starterId = StarterRodId)
        {
            owned.Clear();
            if (!string.IsNullOrEmpty(starterId))
                owned.Add(starterId);

            quickSlots[0] = starterId;
            for (int i = 1; i < QuickSlotCount; i++)
                quickSlots[i] = null;

            CurrentRodId = starterId;
        }

        public bool Owns(string rodId) => !string.IsNullOrEmpty(rodId) && owned.Contains(rodId);

        public IReadOnlyCollection<string> OwnedIds => owned;

        public string QuickSlotAt(int slot)
        {
            return slot >= 0 && slot < QuickSlotCount ? quickSlots[slot] : null;
        }

        public int QuickSlotOf(string rodId)
        {
            if (string.IsNullOrEmpty(rodId))
                return -1;
            for (int i = 0; i < QuickSlotCount; i++)
            {
                if (quickSlots[i] == rodId)
                    return i;
            }

            return -1;
        }

        public bool Give(string rodId, bool equip = false)
        {
            if (string.IsNullOrEmpty(rodId))
                return false;

            owned.Add(rodId);
            if (!equip)
                return true;

            if (QuickSlotOf(rodId) < 0)
            {
                int free = FirstEmptySlot();
                AssignQuickSlot(free >= 0 ? free : 0, rodId);
            }

            return Equip(rodId);
        }

        public bool AssignQuickSlot(int slot, string rodId)
        {
            if (slot < 0 || slot >= QuickSlotCount || !Owns(rodId))
                return false;

            int existing = QuickSlotOf(rodId);
            if (existing == slot)
                return true;

            if (existing >= 0)
                quickSlots[existing] = quickSlots[slot];

            quickSlots[slot] = rodId;
            if (string.IsNullOrEmpty(CurrentRodId) || QuickSlotOf(CurrentRodId) < 0)
                CurrentRodId = rodId;
            return true;
        }

        public bool ClearQuickSlot(int slot)
        {
            if (slot < 0 || slot >= QuickSlotCount || string.IsNullOrEmpty(quickSlots[slot]))
                return false;

            string removed = quickSlots[slot];
            quickSlots[slot] = null;
            if (CurrentRodId == removed)
                CurrentRodId = FirstOccupiedSlotId();
            return true;
        }

        public bool Equip(string rodId)
        {
            if (!Owns(rodId))
                return false;
            CurrentRodId = rodId;
            return true;
        }

        public bool EquipQuickSlot(int slot)
        {
            string rodId = QuickSlotAt(slot);
            if (string.IsNullOrEmpty(rodId) || !Owns(rodId))
                return false;
            CurrentRodId = rodId;
            return true;
        }

        public List<string> ExportQuickSlots()
        {
            var list = new List<string>(QuickSlotCount);
            for (int i = 0; i < QuickSlotCount; i++)
                list.Add(quickSlots[i] ?? "");
            return list;
        }

        public void Import(IReadOnlyList<string> savedOwned, IReadOnlyList<string> savedSlots, string savedCurrent)
        {
            Reset();

            if (savedOwned != null)
            {
                foreach (string id in savedOwned)
                {
                    if (!string.IsNullOrEmpty(id))
                        owned.Add(id);
                }
            }

            if (savedSlots != null && savedSlots.Count > 0)
            {
                for (int i = 0; i < QuickSlotCount; i++)
                    quickSlots[i] = null;

                for (int i = 0; i < QuickSlotCount; i++)
                {
                    string candidate = i < savedSlots.Count ? savedSlots[i] : null;
                    if (!string.IsNullOrEmpty(candidate) && owned.Contains(candidate) && QuickSlotOf(candidate) < 0)
                        quickSlots[i] = candidate;
                }
            }
            else if (!string.IsNullOrEmpty(savedCurrent) && owned.Contains(savedCurrent))
            {
                quickSlots[0] = savedCurrent;
            }

            if (!string.IsNullOrEmpty(savedCurrent) && owned.Contains(savedCurrent) && QuickSlotOf(savedCurrent) >= 0)
                CurrentRodId = savedCurrent;
            else
                CurrentRodId = FirstOccupiedSlotId();
        }

        private int FirstEmptySlot()
        {
            for (int i = 0; i < QuickSlotCount; i++)
            {
                if (string.IsNullOrEmpty(quickSlots[i]))
                    return i;
            }

            return -1;
        }

        private string FirstOccupiedSlotId()
        {
            for (int i = 0; i < QuickSlotCount; i++)
            {
                if (!string.IsNullOrEmpty(quickSlots[i]))
                    return quickSlots[i];
            }

            return null;
        }
    }
}
