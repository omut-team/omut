using Omut.Core;
using Omut.Fishing;
using UnityEngine;
using UnityEngine.UI;

namespace Omut.UI
{
    // Стилизованный сигнал поклёвки с убывающей шкалой реакции + подсказки до и во время ожидания.
    public class BitePrompt : MonoBehaviour
    {
        private const float Scale = 3f;
        private const float BannerW = 280f * Scale; // 840
        private const float BannerH = 42f * Scale;  // 126

        private Image bigPanel;
        private Text big;
        private Image fuseFill;
        private Text hint;

        private void Awake()
        {
            UiSkin skin = UiSkin.Current;
            Canvas canvas = UiFactory.CreateCanvas("BitePromptCanvas", 31, transform);

            if (skin != null && skin.biteBanner != null)
            {
                bigPanel = UiFactory.Panel(canvas.transform, "BiteBadge", Color.white);
                bigPanel.sprite = skin.biteBanner;
                bigPanel.type = Image.Type.Simple;
                UiFactory.Place(bigPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(BannerW, BannerH), new Vector2(0f, 180f));
            }
            else
            {
                bigPanel = UiFactory.HudPanel(canvas.transform, "BiteBadge");
                UiFactory.Place(bigPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(BannerW, BannerH), new Vector2(0f, 180f));
            }
            bigPanel.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            big = UiFactory.HudLabel(bigPanel.transform, "КЛЮЁТ! Жми Space!", 46, TextAnchor.MiddleCenter);
            big.color = UiFactory.Theme.Gold;
            big.fontStyle = FontStyle.Bold;
            UiFactory.Place(big.rectTransform, new Vector2(0.5f, 1f), new Vector2(BannerW - 140f, 64f), new Vector2(0f, -22f));

            // Таймер подсечки внутри нижней полосы баннера (x:16..263 -> 48..792, y:33..36).
            RectTransform fuseArea = UiFactory.Rect(bigPanel.transform, "BiteFuseArea");
            UiFactory.Place(fuseArea, new Vector2(0f, 1f), new Vector2(248f * Scale, 4f * Scale), new Vector2(16f * Scale, -33f * Scale));

            fuseFill = UiFactory.Panel(fuseArea, "BiteFuseFill", UiFactory.Theme.Gold);
            fuseFill.raycastTarget = false;
            fuseFill.rectTransform.anchorMin = Vector2.zero;
            fuseFill.rectTransform.anchorMax = Vector2.one;
            fuseFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fuseFill.rectTransform.offsetMin = fuseFill.rectTransform.offsetMax = Vector2.zero;

            hint = UiFactory.HudLabel(canvas.transform, "", 27, TextAnchor.MiddleCenter);
            UiFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(1400f, 44f), new Vector2(0f, 160f));
        }

        private void Update()
        {
            FishingController fishing = FishingController.Instance;
            GameManager game = GameManager.Instance;
            bool biting = fishing != null && fishing.IsBiting;

            bigPanel.gameObject.SetActive(biting);
            if (biting)
            {
                float ratio = fishing.BiteWindow > 0.01f
                    ? Mathf.Clamp01(fishing.BiteTimerRemaining / fishing.BiteWindow)
                    : 0f;
                UiFactory.SetBar(fuseFill, ratio);
                fuseFill.color = Color.Lerp(new Color(1f, 0.25f, 0.18f), UiFactory.Theme.Gold, ratio);

                float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 22f);
                float tilt = Mathf.Sin(Time.time * 28f) * 1.4f;
                bigPanel.transform.localScale = Vector3.one * pulse;
                bigPanel.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }

            string text = "";
            if (fishing != null && game != null)
            {
                if (fishing.State == fishing.Waiting)
                    text = "Ждём поклёвку...   Space: вытащить снасть";
                else if (fishing.State == fishing.Idle && game.CurrentState == GameState.Sailing && FishingController.CanFishHere())
                    text = "Зажми Space, чтобы забросить (целься мышью или стрелками)";
            }

            hint.text = text;
        }
    }
}
