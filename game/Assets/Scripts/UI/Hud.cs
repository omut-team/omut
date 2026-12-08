using System;
using System.Collections.Generic;
using System.Text;
using Omut.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Omut.UI
{
    // Панель слева сверху (монеты, наживка, прочность...) и подсказка "E: ..." внизу экрана.
    // Системы сами добавляют свои строки: Hud.AddLine(() => "Монеты: 120").
    // Подсказку ставят каждый кадр: Hud.SetPrompt("E: поговорить"), она гаснет сама, если её не ставить.
    public class Hud : MonoBehaviour
    {
        private static readonly List<Func<string>> lines = new List<Func<string>>();
        private static string prompt;
        private static int promptPriority = int.MinValue;

        private Image panel;
        private LayoutElement panelLayout;
        private Text panelText;
        private Text promptText;
        private readonly StringBuilder sb = new StringBuilder(160);
        private string lastText = "";
        private string lastPrompt = "";
        private bool panelVisible;

        // Добавить строку на панель. Возвращать null или "", если строку сейчас не показывать.
        public static void AddLine(Func<string> line)
        {
            if (!lines.Contains(line))
                lines.Add(line);
        }

        public static void RemoveLine(Func<string> line) => lines.Remove(line);

        // Подсказка внизу. Если за кадр поставили несколько, показывается с большим priority.
        public static void SetPrompt(string text, int priority = 0)
        {
            if (priority >= promptPriority)
            {
                prompt = text;
                promptPriority = priority;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lines.Clear();
            prompt = null;
            promptPriority = int.MinValue;
        }

        private void Awake()
        {
            panel = HudLayout.AddPanel(HudLayout.Left, "Stats", 470f, 100f);
            panelLayout = panel.GetComponent<LayoutElement>();
            panel.transform.SetAsFirstSibling(); // монеты всегда сверху, страх под ними
            panelText = UiFactory.HudLabel(panel.transform, "", 27, TextAnchor.UpperLeft);
            UiFactory.Stretch(panelText.rectTransform, 22f);
            panelText.supportRichText = true;
            panelText.lineSpacing = 1.1f;

            Canvas canvas = UiFactory.CreateCanvas("PromptCanvas", 22, transform);
            promptText = UiFactory.HudLabel(canvas.transform, "", 34, TextAnchor.MiddleCenter);
            promptText.color = UiFactory.Theme.Gold;
            UiFactory.Place(promptText.rectTransform, new Vector2(0.5f, 0f), new Vector2(1500f, 92f), new Vector2(0f, 200f));
            panel.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            GameManager game = GameManager.Instance;
            bool visible = game == null || game.CurrentState != GameState.Menu;

            if (visible)
            {
                sb.Clear();
                for (int i = 0; i < lines.Count; i++)
                {
                    string text = lines[i]();
                    if (string.IsNullOrEmpty(text))
                        continue;
                    if (sb.Length > 0)
                        sb.Append('\n');
                    sb.Append(text);
                }

                string result = sb.ToString();
                if (result != lastText)
                {
                    lastText = result;
                    bool hasLines = result.Length > 0;
                    if (panelVisible != hasLines)
                    {
                        panelVisible = hasLines;
                        panel.gameObject.SetActive(hasLines);
                    }
                    panelText.text = result;
                    if (panelLayout != null)
                        panelLayout.preferredHeight = hasLines ? panelText.preferredHeight + 44f : 0f;
                }
                else if (!panelVisible && result.Length > 0)
                {
                    panelVisible = true;
                    panel.gameObject.SetActive(true);
                }
            }
            else if (panelVisible)
            {
                panelVisible = false;
                panel.gameObject.SetActive(false);
            }

            string nextPrompt = visible && game != null && game.CurrentState == GameState.Sailing ? prompt ?? "" : "";
            if (nextPrompt != lastPrompt)
            {
                lastPrompt = nextPrompt;
                promptText.text = nextPrompt;
            }
            prompt = null;
            promptPriority = int.MinValue;
        }
    }
}
