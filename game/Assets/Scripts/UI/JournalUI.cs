using System.Collections.Generic;
using System.Text;
using Omut.Core;
using Omut.Fishing;
using Omut.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Omut.UI
{
    // Журнал рыбака (J): 14 карточек, счётчик "N из 14", описание выбранной рыбы.
    // Вкладка "Дневник" для страниц дневника деда.
    public class JournalUI : GameWindow
    {
        // Текст вкладки "Дневник". Подставляет дневник.
        public static System.Func<string> DiaryText = () => "Страниц дневника пока нет.\nОни лежат в сундучках на дне у рифа.";

        private const int Columns = 7;

        private readonly List<(Image icon, Text label, Image back)> cards = new List<(Image, Text, Image)>();
        private List<FishData> entries = new List<FishData>();
        private Text counter;
        private Text details;
        private Text diary;
        private RectTransform fishTab;
        private RectTransform diaryTab;
        private int selected;

        protected override Key ToggleKey => Controls.Journal;

        protected override RectTransform Build(Transform canvas)
        {
            RectTransform paper = UiFactory.Window(canvas, "Journal", new Vector2(1500f, 900f), "Журнал рыбака", out _);

            counter = UiFactory.Label(paper, "", 30, TextAnchor.UpperRight, UiFactory.Theme.Accent);
            UiFactory.Place(counter.rectTransform, new Vector2(1f, 1f), new Vector2(400f, 50f), new Vector2(-40f, -24f));

            RectTransform tabs = UiFactory.Rect(paper, "Tabs");
            UiFactory.Place(tabs, new Vector2(0f, 1f), new Vector2(560f, 56f), new Vector2(40f, -20f));
            UiFactory.Row(tabs, 10f, TextAnchor.MiddleLeft);
            UiFactory.Button(tabs, "Рыбы", () => ShowTab(false), new Vector2(200f, 50f), 26);
            UiFactory.Button(tabs, "Дневник деда", () => ShowTab(true), new Vector2(260f, 50f), 26);

            fishTab = UiFactory.Rect(paper, "FishTab");
            UiFactory.Stretch(fishTab);
            fishTab.offsetMin = new Vector2(40f, 40f);
            fishTab.offsetMax = new Vector2(-40f, -96f);

            RectTransform grid = UiFactory.Rect(fishTab, "Grid");
            UiFactory.Place(grid, new Vector2(0.5f, 1f), new Vector2(1400f, 470f), Vector2.zero);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(186f, 222f);
            layout.spacing = new Vector2(16f, 16f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = Columns;
            layout.childAlignment = TextAnchor.UpperCenter;

            for (int i = 0; i < Journal.TotalEntries; i++)
            {
                int index = i;
                Image back = UiFactory.Panel(grid, "Card " + (i + 1), UiFactory.Theme.PaperDark);
                var button = back.gameObject.AddComponent<Button>();
                button.onClick.AddListener(() => Select(index));

                Image icon = UiFactory.Icon(back.transform, null, new Vector2(160f, 110f));
                UiFactory.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(160f, 110f), new Vector2(0f, -12f));

                Text label = UiFactory.Label(back.transform, "", 22, TextAnchor.UpperCenter, UiFactory.Theme.Ink);
                UiFactory.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(176f, 92f), new Vector2(0f, 6f));
                cards.Add((icon, label, back));
            }

            Image detailsBack = UiFactory.Panel(fishTab, "Details", new Color(1f, 1f, 1f, 0.35f));
            UiFactory.Place(detailsBack.rectTransform, new Vector2(0.5f, 0f), new Vector2(1400f, 260f), Vector2.zero);
            details = UiFactory.Label(detailsBack.transform, "", 23, TextAnchor.UpperLeft, UiFactory.Theme.Ink);
            UiFactory.Stretch(details.rectTransform, 16f);
            details.supportRichText = true;

            diaryTab = UiFactory.Rect(paper, "DiaryTab");
            UiFactory.Stretch(diaryTab);
            diaryTab.offsetMin = new Vector2(80f, 60f);
            diaryTab.offsetMax = new Vector2(-80f, -110f);
            diary = UiFactory.Label(diaryTab, "", 28, TextAnchor.UpperLeft, UiFactory.Theme.Ink);
            UiFactory.Stretch(diary.rectTransform);
            diary.supportRichText = true;
            diaryTab.gameObject.SetActive(false);

            return (RectTransform)paper.parent;
        }

        protected override void Refresh()
        {
            GameSession session = GameSession.Instance;
            if (session == null)
                return;

            entries = session.Database.JournalEntries();
            Journal journal = session.Journal;
            counter.text = $"Поймано: {journal.CaughtCount} из {Journal.TotalEntries}";

            for (int i = 0; i < cards.Count; i++)
            {
                (Image icon, Text label, Image back) = cards[i];
                FishData fish = i < entries.Count ? entries[i] : null;
                JournalEntry entry = fish != null ? journal.Get(fish.id) : null;

                icon.sprite = fish != null ? fish.sprite : null;
                icon.color = fish == null || fish.sprite == null ? Color.clear : (entry != null ? Color.white : new Color(0f, 0f, 0f, 0.55f));
                label.text = fish == null ? "" : entry != null
                    ? $"{fish.journalNumber}. {fish.displayName}\nрекорд {entry.bestWeight:0.0} кг"
                    : $"{fish.journalNumber}. ???";
                back.color = i == selected ? new Color(0.95f, 0.85f, 0.6f) : UiFactory.Theme.PaperDark;
            }

            ShowDetails();
            diary.text = DiaryText();
        }

        private void Select(int index)
        {
            selected = index;
            Refresh();
        }

        private void ShowTab(bool showDiary)
        {
            fishTab.gameObject.SetActive(!showDiary);
            diaryTab.gameObject.SetActive(showDiary);
            Refresh();
        }

        private void ShowDetails()
        {
            if (selected >= entries.Count)
            {
                details.text = "";
                return;
            }

            FishData fish = entries[selected];
            JournalEntry entry = GameSession.Instance.Journal.Get(fish.id);
            var sb = new StringBuilder();

            if (entry != null)
            {
                sb.Append($"<b>{fish.journalNumber}. {fish.displayName}</b>   ({FishData.RarityName(fish.rarity)})\n");
                sb.Append(fish.description).Append('\n');
                string recordPlace = entry.hasBestDetails
                    ? $" ({ZoneName(entry.bestZone)}, {(entry.bestAtNight ? "ночью" : "днём")})"
                    : "";
                sb.Append($"Поймано: {entry.count} шт., рекорд {entry.bestWeight:0.00} кг{recordPlace}, впервые в день {entry.firstDay}.\n");
                string note = GrandpaNote(fish.id);
                if (!string.IsNullOrEmpty(note))
                    sb.Append($"<i><color=#7c3a16>Заметка деда: «{note}»</color></i>\n");
            }
            else
            {
                sb.Append($"<b>{fish.journalNumber}. ???</b>   ({FishData.RarityName(fish.rarity)})\n");
                sb.Append("Ещё не поймана.\n");
            }

            sb.Append($"Где: {ZoneNames(fish.zones)}.  Когда: {TimeNames(fish.time)}.  Наживка: {BaitName(fish.bait)}.");
            if (fish.minCastDistance > 0f)
                sb.Append($"  Только дальний заброс (от {fish.minCastDistance:0} клеток).");
            sb.Append($"\nВес {fish.minWeight:0.#}–{fish.maxWeight:0.#} кг.  Поведение: {FishBehaviours.Create(fish.behaviour).Name}.");

            details.text = sb.ToString();
        }

        public static string GrandpaNote(string fishId)
        {
            switch (fishId)
            {
                case "crucian": return "Карась чует грозу за версту. Если всплеснул у камыша — не дергай сразу, дай заглотить.";
                case "perch": return "Полосатый матрос жаден до блесны засветло. А на ночь ложится на брюхо и спит до зари.";
                case "bream": return "Лещ осторожен, пузыри со дна пускает. Не торопись, Сымон, пускай червь на дне полежит.";
                case "tench": return "Линь в грязи копается, ленивый. Как подсечешь — словно корягу тянешь, пальцы потом от тины пахнут.";
                case "carp": return "Если карп рванул под днище — дай слабину леске, иначе борт о корягу расшибет или удилище согнет в дугу.";
                case "pike": return "Щучьи зубы остры, как коса на покосе. Против неё нужны крепкие снасти и верный глаз.";
                case "zander": return "Судак — волк омутный. Держится на глубине в сумерках. Без тяжелой блесны и дальнего заброса не взять.";
                case "burbot": return "Налим любит холодную ночную темень, когда нормальный мужик из хаты носа не кажет. Скользкий, как налимья душа.";
                case "glow_eel": return "Эта тварь появилась после аварии на биостанции. Светится мертвым огнем. Веди плавно, иначе леску срежет.";
                case "twohead_perch": return "Две головы — вдвое больше голода. На рифе у затопленных лабораторий не зевай, там вода до сих пор дурная.";
                case "pale_blindfish": return "Глаз нет, зато стук сердца за версту чует. Гаси фонарь, если хочешь подманить ближе.";
                case "black_catfish": return "Черный сом — не просто рыба, Сымон. Он тут царь ночи. На глубине у него целое кладбище лодок.";
                case "grandpa_chest": return "Старый дубовый ящик с кованым замком... Если достанешь со дна рифа — береги дневник, там вся правда.";
                case "lake_master": return "Хозяин Омута помнит ещё князей. Не пытайся тянуть его нахрапом без лучшей удочки — утянет за собой на дно.";
                default: return null;
            }
        }

        public static string ZoneName(ZoneId zone)
        {
            switch (zone)
            {
                case ZoneId.Dock: return "у причала";
                case ZoneId.Bay: return "залив";
                case ZoneId.Pool: return "омут";
                case ZoneId.Reef: return "риф";
                default: return zone.ToString();
            }
        }

        public static string ZoneNames(ZoneMask zones)
        {
            if (zones == ZoneMask.All)
                return "везде";

            var list = new List<string>();
            if ((zones & ZoneMask.Dock) != 0) list.Add("у причала");
            if ((zones & ZoneMask.Bay) != 0) list.Add("залив");
            if ((zones & ZoneMask.Pool) != 0) list.Add("омут");
            if ((zones & ZoneMask.Reef) != 0) list.Add("риф");
            return string.Join(", ", list);
        }

        public static string TimeNames(FishTime time)
        {
            if (time == FishTime.Always)
                return "всегда";

            var list = new List<string>();
            if ((time & FishTime.Day) != 0) list.Add("днём");
            if ((time & FishTime.Dusk) != 0) list.Add("в сумерки");
            if ((time & FishTime.Night) != 0) list.Add("ночью");
            return string.Join(" и ", list);
        }

        public static string BaitName(BaitType bait)
        {
            switch (bait)
            {
                case BaitType.Worm: return "червь";
                case BaitType.Maggot: return "опарыш";
                case BaitType.Dough: return "тесто с анисом";
                case BaitType.Spoon: return "блесна";
                case BaitType.Phosphor: return "фосфорная блесна";
                case BaitType.Leech: return "светящаяся пиявка";
                default: return "любая";
            }
        }
    }
}
