using Omut.Fishing;
using UnityEngine;
using UnityEngine.UI;

namespace Omut.UI
{
    // Шкала натяжения при вываживании: зелёный коридор, красная зона, стрелка натяжения,
    // под ней шкала прогресса до 100% и таймер обрыва лески.
    public class TensionBar : MonoBehaviour
    {
        private const float Width = 900f;

        private RectTransform root;
        private RectTransform needle;
        private Image needleCore;
        private Image progressFill;
        private Text title;
        private Text warning;
        private Text controls;

        private void Awake()
        {
            Canvas canvas = UiFactory.CreateCanvas("TensionCanvas", 32, transform);
            root = UiFactory.Rect(canvas.transform, "Tension");
            UiFactory.Place(root, new Vector2(0.5f, 0f), new Vector2(Width, 230f), new Vector2(0f, 70f));

            Image back = UiFactory.HudPanel(root, "Back");
            UiFactory.Stretch(back.rectTransform, -28f);

            title = UiFactory.HudLabel(root, "", 30, TextAnchor.UpperCenter);
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(Width, 40f), new Vector2(0f, 0f));

            // Шкала натяжения в деревянной рамке: тёмная основа, зелёный коридор, красная зона и риски.
            Image frame = UiFactory.Panel(root, "TensionBarFrame", new Color(0.10f, 0.09f, 0.08f, 0.92f));
            UiFactory.Place(frame.rectTransform, new Vector2(0.5f, 1f), new Vector2(Width, 46f), new Vector2(0f, -48f));
            float inset = 3f;
            if (UiSkin.Current != null && UiSkin.Current.bar != null)
            {
                frame.sprite = UiSkin.Current.bar;
                frame.type = Image.Type.Sliced;
                frame.pixelsPerUnitMultiplier = 2.5f;
                frame.color = Color.white;
                inset = 5f;
            }

            RectTransform barArea = UiFactory.Stretch(UiFactory.Rect(frame.transform, "Area"), inset);
            Zone(barArea, 0f, TensionModel.GreenMin, new Color(0.14f, 0.16f, 0.17f, 0.95f));
            Zone(barArea, TensionModel.GreenMin, TensionModel.GreenMax, new Color(0.24f, 0.56f, 0.30f, 0.95f));
            Zone(barArea, TensionModel.GreenMax, TensionModel.RedStart, new Color(0.45f, 0.40f, 0.18f, 0.90f));
            Zone(barArea, TensionModel.RedStart, 1f, new Color(0.68f, 0.18f, 0.14f, 0.95f));
            Tick(barArea, TensionModel.GreenMin);
            Tick(barArea, TensionModel.GreenMax);
            Tick(barArea, TensionModel.RedStart);

            // Составной бегунок натяжения: тёмный корпус + яркое ядро + верхний/нижний указатель.
            Image needleFrame = UiFactory.Panel(barArea, "Needle", new Color(0.12f, 0.09f, 0.07f, 1f));
            needle = needleFrame.rectTransform;
            needle.anchorMin = new Vector2(0f, -0.22f);
            needle.anchorMax = new Vector2(0f, 1.22f);
            needle.sizeDelta = new Vector2(12f, 0f);

            needleCore = UiFactory.Panel(needle, "Core", Color.white);
            UiFactory.Stretch(needleCore.rectTransform, 2f);

            Image capTop = UiFactory.Panel(needle, "CapTop", UiFactory.Theme.Gold);
            capTop.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            capTop.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            capTop.rectTransform.sizeDelta = new Vector2(18f, 6f);
            capTop.gameObject.AddComponent<Outline>().effectColor = UiFactory.Theme.Ink;

            progressFill = UiFactory.Bar(root, "Progress", new Vector2(Width, 22f), new Color(0f, 0f, 0f, 0.6f), UiFactory.Theme.Gold);
            UiFactory.Place(UiFactory.BarRoot(progressFill), new Vector2(0.5f, 1f), new Vector2(Width, 22f), new Vector2(0f, -112f));

            warning = UiFactory.HudLabel(root, "", 30, TextAnchor.MiddleCenter);
            warning.color = new Color(1f, 0.45f, 0.35f);
            UiFactory.Place(warning.rectTransform, new Vector2(0.5f, 1f), new Vector2(Width, 40f), new Vector2(0f, -140f));

            controls = UiFactory.HudLabel(root, "", 26, TextAnchor.MiddleCenter);
            UiFactory.Place(controls.rectTransform, new Vector2(0.5f, 0f), new Vector2(Width, 36f), new Vector2(0f, 0f));

            root.gameObject.SetActive(false);
        }

        private static void Zone(RectTransform bar, float from, float to, Color color)
        {
            Image zone = UiFactory.Panel(bar, "Zone", color);
            zone.rectTransform.anchorMin = new Vector2(from, 0f);
            zone.rectTransform.anchorMax = new Vector2(to, 1f);
            zone.rectTransform.offsetMin = zone.rectTransform.offsetMax = Vector2.zero;
        }

        private static void Tick(RectTransform bar, float at)
        {
            Image tick = UiFactory.Panel(bar, "Tick", new Color(0.95f, 0.90f, 0.78f, 0.55f));
            tick.rectTransform.anchorMin = new Vector2(at, 0f);
            tick.rectTransform.anchorMax = new Vector2(at, 1f);
            tick.rectTransform.sizeDelta = new Vector2(2f, 0f);
        }

        private void Update()
        {
            FishingController fishing = FishingController.Instance;
            TensionModel reel = fishing != null ? fishing.Reel : null;

            root.gameObject.SetActive(reel != null);
            if (reel == null)
                return;

            needle.anchorMin = new Vector2(reel.Tension, -0.22f);
            needle.anchorMax = new Vector2(reel.Tension, 1.22f);
            needleCore.color = reel.InRed ? new Color(1f, 0.38f, 0.28f) : (reel.InGreen ? new Color(0.98f, 0.96f, 0.86f) : new Color(0.65f, 0.82f, 0.95f));

            UiFactory.SetBar(progressFill, reel.Progress);
            title.text = $"Вываживание: {Mathf.RoundToInt(reel.Progress * 100f)}%   Рыба тянет: {reel.Behaviour.Name}";

            if (reel.InRed)
                warning.text = $"Леска трещит! Обрыв через {Mathf.Max(0f, TensionModel.BreakSeconds - reel.RedTimer):0.0} с. Стравливай!";
            else if (reel.Tension < TensionModel.GreenMin)
                warning.text = "Леска провисла, рыба уходит. Подтягивай!";
            else
                warning.text = "";

            controls.text = reel.ControlsInverted
                ? "ОБРАТНАЯ ШКАЛА!  ПКМ: тянуть   ЛКМ: стравить"
                : "ЛКМ: тянуть   ПКМ: стравить   держи стрелку в зелёном";
            controls.color = reel.ControlsInverted ? new Color(0.6f, 1f, 0.8f) : Color.white;
        }
    }
}
