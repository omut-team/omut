using Omut.Core;
using Omut.Fishing;
using UnityEngine;
using UnityEngine.UI;

namespace Omut.UI
{
    // Подсказки рыбалки: "КЛЮЁТ! Space" во время поклёвки и что делать, пока ждём.
    public class BitePrompt : MonoBehaviour
    {
        private Image bigPanel;
        private Text big;
        private Text hint;

        private void Awake()
        {
            Canvas canvas = UiFactory.CreateCanvas("BitePromptCanvas", 31, transform);

            bigPanel = UiFactory.HudPanel(canvas.transform, "BiteBadge");
            UiFactory.Place(bigPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(620f, 92f), new Vector2(0f, 180f));

            big = UiFactory.HudLabel(bigPanel.transform, "КЛЮЁТ! Жми Space!", 52, TextAnchor.MiddleCenter);
            big.color = UiFactory.Theme.Gold;
            big.fontStyle = FontStyle.Bold;
            UiFactory.Stretch(big.rectTransform, 8f);

            hint = UiFactory.HudLabel(canvas.transform, "", 28, TextAnchor.MiddleCenter);
            UiFactory.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(1400f, 44f), new Vector2(0f, 160f));
        }

        private void Update()
        {
            FishingController fishing = FishingController.Instance;
            GameManager game = GameManager.Instance;
            bool biting = fishing != null && fishing.IsBiting;

            bigPanel.gameObject.SetActive(biting);
            if (biting)
                bigPanel.transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.time * 16f));

            string text = "";
            if (fishing != null && game != null)
            {
                if (fishing.State == fishing.Waiting)
                    text = "Ждём поклёвку...   Space: вытащить снасть";
                else if (fishing.State == fishing.Idle && game.CurrentState == GameState.Sailing && FishingController.CanFishHere())
                    text = "Зажми Space, чтобы забросить (целься мышью)";
            }

            hint.text = text;
        }
    }
}
