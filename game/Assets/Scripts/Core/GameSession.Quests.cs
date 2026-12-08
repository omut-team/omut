using System;
using System.Collections.Generic;
using Omut.Fishing;
using Omut.Inventory;
using Omut.NPC;
using Omut.UI;
using UnityEngine;

namespace Omut.Core
{
    // Задания, сюжетные отметки и "тайна за редкую рыбу".
    public partial class GameSession : IQuestContext
    {
        private readonly HashSet<string> flags = new HashSet<string>();

        public QuestManager Quests { get; private set; }

        // Сколько кусков тайны озера рассказал Тарас.
        public int LorePieces { get; private set; }

        public bool HasFlag(string flag) => flags.Contains(flag);

        public void SetFlag(string flag) => flags.Add(flag);

        public void ClearFlag(string flag) => flags.Remove(flag);

        // IQuestContext
        public int HoldCount(string fishId) => Hold.CountOf(fishId);
        int IQuestContext.TotalEarned => Wallet.TotalEarned;

        private int yadvigaTeaDay;

        private void ResetQuests()
        {
            flags.Clear();
            LorePieces = 0;
            yadvigaTeaDay = 0;
            Quests = new QuestManager(BuildQuestList(database != null ? database.quests : null));
            // Поймал нужную рыбу: сразу видно, сколько осталось.
            Quests.ProgressChanged += q =>
            {
                int done = Quests.Progress(q, this);
                Notifications.Show(done >= q.count ? $"Задание «{q.title}» выполнено! Сдай: {Objectives.GiverName(q.giver)}"
                    : $"{q.title}: {done} из {q.count}", UiFactory.Theme.Gold);
            };
        }

        private static List<QuestData> BuildQuestList(List<QuestData> source)
        {
            var list = new List<QuestData>();
            bool hasYadviga = false;
            if (source != null)
            {
                foreach (QuestData q in source)
                {
                    if (q == null) continue;
                    list.Add(q);
                    if (q.id == "q6_yadviga_bream")
                        hasYadviga = true;
                }
            }

            if (!hasYadviga)
            {
                QuestData q = ScriptableObject.CreateInstance<QuestData>();
                q.id = "q6_yadviga_bream";
                q.title = "Уха для соседки";
                q.giver = NpcId.Yadviga;
                q.description = "Принести Ядвиге 2 лещей. Залив или омут, на червя.";
                q.goal = QuestGoal.DeliverFish;
                q.fishId = "bream";
                q.count = 2;
                q.rewardMoney = 110;
                q.rewardBait = BaitType.Dough;
                q.rewardBaitCount = 4;
                q.giveText = "Ноги уже не те к берегу ходить, Сымон. Поймай мне пару лещей на уху — я тебе наживки замешу и монет дам.";
                q.completeText = "Вот спасибо, золотой ты мой! Держи монеты и мякиш — на тесто карась и лещ охотнее идут.";
                list.Add(q);
            }

            return list;
        }

        private void CaptureQuests(SaveData data)
        {
            data.flags = new List<string>(flags);
            data.activeQuests = Quests.ActiveIds();
            data.doneQuests = Quests.DoneIds();
            data.questProgress = Quests.ProgressList();
            data.lorePieces = LorePieces;
            data.yadvigaTeaDay = yadvigaTeaDay;
        }

        private void ApplyQuests(SaveData data)
        {
            flags.Clear();
            if (data.flags != null)
                flags.UnionWith(data.flags);
            Quests.Load(data.activeQuests, data.doneQuests, data.questProgress);
            LorePieces = Mathf.Clamp(data.lorePieces, 0, LoreNotes().Count);
            yadvigaTeaDay = data.yadvigaTeaDay;
        }

        // Строка задания на HUD.
        private string QuestHudLine()
        {
            List<QuestData> active = Quests.WithState(QuestState.Active);
            if (active.Count == 0)
                return null;

            QuestData q = active[0];
            string done = Quests.IsComplete(q, this) ? " <color=#f2c94c>сдать!</color>" : "";
            return $"Задание: {q.title} ({Quests.Progress(q, this)}/{q.count}){done}";
        }

        // Пункты меню разговора про задания этого NPC.
        public List<(string, Action)> QuestOptions(Npc npc, DialogueUI ui)
        {
            var list = new List<(string, Action)>();

            foreach (QuestData q in Quests.WithState(QuestState.Active, npc.Id))
            {
                QuestData quest = q;
                if (Quests.IsComplete(quest, this))
                    list.Add(("Сдать: " + quest.title, () => CompleteQuest(quest, ui)));
                else
                    list.Add(("Про задание: " + quest.title, () =>
                        ui.Say($"{quest.description}\nСделано: {Quests.Progress(quest, this)} из {quest.count}.")));
            }

            foreach (QuestData q in Quests.WithState(QuestState.Available, npc.Id))
            {
                QuestData quest = q;
                list.Add(("Задание: " + quest.title, () => ui.Ask(quest.giveText,
                    ("Возьмусь", () =>
                    {
                        Quests.Accept(quest);
                        // Нужная рыба уже в трюме: засчитываем сразу, чтобы не ловить заново.
                        if (quest.goal == QuestGoal.CatchFish)
                            Quests.SetProgressAtLeast(quest, Hold.CountOf(quest.fishId));
                        Notifications.Show("Новое задание: " + quest.title, UiFactory.Theme.Gold);
                        AutoSave("новое задание");
                        ui.ShowMenu("Договорились.");
                    }),
                    ("Не сейчас", () => ui.ShowMenu("Как знаешь.")))));
            }

            return list;
        }

        public void CompleteQuest(QuestData q, DialogueUI ui)
        {
            // Сначала проверяем, что всё готово (рыба и железо ещё лежат в трюме), и только потом забираем.
            // Раньше было наоборот: железо уходило из трюма, проверка падала, и оно пропадало.
            if (!Quests.TryComplete(q, this))
            {
                ui?.Say($"Пока не всё. Сделано: {Quests.Progress(q, this)} из {q.count}.");
                return;
            }

            // Задание "принести": рыба или железо уходят из трюма.
            if (q.goal == QuestGoal.DeliverFish)
            {
                int left = q.count;
                foreach (GridItem item in new List<GridItem>(Hold.Items))
                {
                    if (left > 0 && item.catchInfo.fishId == q.fishId)
                    {
                        Hold.Remove(item);
                        left--;
                    }
                }
            }

            var reward = new List<string>();
            if (q.rewardMoney > 0)
            {
                Wallet.Earn(q.rewardMoney);
                reward.Add(q.rewardMoney + " мон.");
            }

            if (q.rewardBaitCount > 0)
            {
                Tackle.Add(q.rewardBait, q.rewardBaitCount);
                reward.Add($"{BaitTitle(q.rewardBait)} x{q.rewardBaitCount}");
            }

            if (!string.IsNullOrEmpty(q.rewardFlag))
            {
                SetFlag(q.rewardFlag);
                if (q.rewardFlag == "free_repair")
                    reward.Add("бесплатный ремонт у Михалыча");
            }

            GameEvents.RaisePlaySound("quest");
            Notifications.Show("Задание выполнено: " + q.title, UiFactory.Theme.Gold);
            ui?.Say(q.completeText + (reward.Count > 0 ? "\n<b>Награда:</b> " + string.Join(", ", reward) : ""));
            AutoSave("задание сдано");
        }

        // ---------- тайна за редкую рыбу ----------

        public List<NoteData> LoreNotes()
        {
            List<NoteData> list = database.notes.FindAll(n => n != null && n.kind == NoteKind.Lore);
            list.Sort((a, b) => a.order.CompareTo(b.order));
            return list;
        }

        // Редкая ночная рыба в трюме, которую можно отдать Тарасу за кусок тайны.
        private GridItem FindRareNightFish()
        {
            foreach (GridItem item in Hold.Items)
            {
                FishData fish = item.catchInfo.fish;
                if (fish != null && item.catchInfo.caughtAtNight && fish.rarity >= Rarity.Rare && !fish.isChest)
                    return item;
            }

            return null;
        }

        public (string, Action)? LoreOption(DialogueUI ui)
        {
            List<NoteData> notes = LoreNotes();
            if (LorePieces >= notes.Count)
                return null;

            return ("Расскажи про озеро (отдать редкую ночную рыбу)", () =>
            {
                GridItem fish = FindRareNightFish();
                if (fish == null)
                {
                    ui.Say("Задаром не рассказываю. Принеси редкую рыбу, пойманную ночью: светящегося угря, двухголового окуня, слепыша или чёрного сома. Тогда поговорим.");
                    return;
                }

                Hold.Remove(fish);
                NoteData note = notes[LorePieces];
                LorePieces++;
                Notifications.Show($"Тайна озера: {LorePieces} из {notes.Count}", UiFactory.Theme.Gold);
                GameEvents.RaisePlaySound("quest");
                AutoSave("тайна озера");
                ui.PlayLines(new List<DialogueLine>
                {
                    new DialogueLine("Тарас", $"{fish.catchInfo.Title}... Ну, раз принёс, слушай."),
                    new DialogueLine("Тарас", $"<b>{note.title}.</b> {note.text}")
                }, () => ui.ShowMenu("Остальное в другой раз."));
            });
        }

        // ---------- травяной чай у Ядвиги ----------

        public (string, Action)? TeaOption(DialogueUI ui)
        {
            return ("Попросить травяного чая (раз в день)", () =>
            {
                int day = Omut.World.DayNightCycle.Instance != null ? Omut.World.DayNightCycle.Instance.Clock.Day : 1;
                if (yadvigaTeaDay == day)
                {
                    ui.Say("Сегодня я уже заварила тебе чайник, милок. Приходи завтра, как рассветёт.");
                    return;
                }

                yadvigaTeaDay = day;
                Panic.Calm();
                bool gaveThermos = Thermos < MaxThermos;
                if (gaveThermos)
                    Thermos++;

                GameEvents.RaisePlaySound("drink");
                AutoSave("чай у Ядвиги");
                ui.Say(gaveThermos
                    ? "Выпей тёплого зверобоя с мятой, Сымон. И термос я тебе с собой налью — на воде пригодится.\n<b>Паника снижена, +1 термос.</b>"
                    : "Выпей тёплого зверобоя с мятой, Сымон. Отпустит тревога, а термос у тебя и так полон.\n<b>Паника снижена.</b>");
            });
        }
    }
}
