using System;
using System.Collections.Generic;
using Omut.Fishing;
using Omut.Inventory;
using Omut.NPC;
using Omut.Player;
using UnityEngine;

namespace Omut.Core
{
    // Список всех данных игры в одном ассете (Data/GameDatabase).
    // Сохранения хранят только id ("pike"), а по id отсюда берётся сам FishData.
    // Заполняется меню Omut > Создать данные игры.
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "Omut/Game Database")]
    public class GameDatabase : ScriptableObject
    {
        public List<FishData> fish = new List<FishData>();
        public List<BoatData> boats = new List<BoatData>();
        public List<ItemData> items = new List<ItemData>();
        public List<BaitData> baits = new List<BaitData>();
        public List<Omut.Fishing.RodData> rods = new List<Omut.Fishing.RodData>();
        public List<QuestData> quests = new List<QuestData>();
        public List<NoteData> notes = new List<NoteData>();
        public List<DialogueData> dialogues = new List<DialogueData>();
        public List<Omut.World.ZoneData> zones = new List<Omut.World.ZoneData>();

        [Tooltip("Материал спрайтов без освещения (туман, метки эхолота): Art/Materials/SpriteUnlit")]
        public Material unlitMaterial;

        [NonSerialized] private Dictionary<string, DialogueData> dialogueCache;
        [NonSerialized] private int dialogueCacheCount = -1;
        [NonSerialized] private Dictionary<string, FishData> fishCache;
        [NonSerialized] private List<FishData> journalCache;
        [NonSerialized] private int fishCacheCount = -1;
        [NonSerialized] private Dictionary<string, BoatData> boatCache;
        [NonSerialized] private int boatCacheCount = -1;
        [NonSerialized] private Dictionary<BaitType, BaitData> baitCache;
        [NonSerialized] private int baitCacheCount = -1;
        [NonSerialized] private Dictionary<string, RodData> rodCache;
        [NonSerialized] private int rodCacheCount = -1;
        [NonSerialized] private Dictionary<ItemKind, ItemData> itemCache;
        [NonSerialized] private int itemCacheCount = -1;

        private void OnEnable()
        {
            fishCacheCount = boatCacheCount = baitCacheCount = rodCacheCount = itemCacheCount = dialogueCacheCount = -1;
        }

        public DialogueData FindDialogue(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            if (dialogueCache == null || dialogueCacheCount != dialogues.Count)
            {
                dialogueCache = new Dictionary<string, DialogueData>(dialogues.Count);
                for (int i = 0; i < dialogues.Count; i++)
                    if (dialogues[i] != null && !string.IsNullOrEmpty(dialogues[i].id))
                        dialogueCache[dialogues[i].id] = dialogues[i];
                dialogueCacheCount = dialogues.Count;
            }
            return dialogueCache.TryGetValue(id, out DialogueData d) ? d : null;
        }

        public FishData FindFish(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            EnsureFishCache();
            return fishCache.TryGetValue(id, out FishData f) ? f : null;
        }

        public BoatData FindBoat(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            if (boatCache == null || boatCacheCount != boats.Count)
            {
                boatCache = new Dictionary<string, BoatData>(boats.Count);
                for (int i = 0; i < boats.Count; i++)
                    if (boats[i] != null && !string.IsNullOrEmpty(boats[i].name))
                        boatCache[boats[i].name] = boats[i];
                boatCacheCount = boats.Count;
            }
            return boatCache.TryGetValue(id, out BoatData b) ? b : null;
        }

        public BaitData FindBait(BaitType type)
        {
            if (baitCache == null || baitCacheCount != baits.Count)
            {
                baitCache = new Dictionary<BaitType, BaitData>(baits.Count);
                for (int i = 0; i < baits.Count; i++)
                    if (baits[i] != null)
                        baitCache[baits[i].type] = baits[i];
                baitCacheCount = baits.Count;
            }
            return baitCache.TryGetValue(type, out BaitData b) ? b : null;
        }

        public Omut.Fishing.RodData FindRod(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            if (rodCache == null || rodCacheCount != rods.Count)
            {
                rodCache = new Dictionary<string, RodData>(rods.Count);
                for (int i = 0; i < rods.Count; i++)
                    if (rods[i] != null && !string.IsNullOrEmpty(rods[i].id))
                        rodCache[rods[i].id] = rods[i];
                rodCacheCount = rods.Count;
            }
            return rodCache.TryGetValue(id, out RodData r) ? r : null;
        }

        public ItemData FindItem(ItemKind kind)
        {
            if (itemCache == null || itemCacheCount != items.Count)
            {
                itemCache = new Dictionary<ItemKind, ItemData>(items.Count);
                for (int i = 0; i < items.Count; i++)
                    if (items[i] != null)
                        itemCache[items[i].kind] = items[i];
                itemCacheCount = items.Count;
            }
            return itemCache.TryGetValue(kind, out ItemData item) ? item : null;
        }

        // Записи журнала по порядку (1-14).
        public List<FishData> JournalEntries()
        {
            EnsureFishCache();
            return journalCache;
        }

        private void EnsureFishCache()
        {
            if (fishCache != null && journalCache != null && fishCacheCount == fish.Count)
                return;

            fishCache = new Dictionary<string, FishData>(fish.Count);
            journalCache = new List<FishData>(16);
            for (int i = 0; i < fish.Count; i++)
            {
                FishData f = fish[i];
                if (f == null)
                    continue;
                if (!string.IsNullOrEmpty(f.id))
                    fishCache[f.id] = f;
                if (f.InJournal)
                    journalCache.Add(f);
            }
            journalCache.Sort((a, b) => a.journalNumber.CompareTo(b.journalNumber));
            fishCacheCount = fish.Count;
        }
    }
}
