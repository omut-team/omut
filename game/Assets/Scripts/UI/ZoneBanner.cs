using Omut.Core;
using Omut.World;
using UnityEngine;
using UnityEngine.UI;

namespace Omut.UI
{
    // Крупное название зоны вверху экрана при въезде: "Глубокий омут", ниже "тревожно".
    public class ZoneBanner : MonoBehaviour
    {
        private const float ShowSeconds = 3f;

        private Image backdrop;
        private Text title;
        private Text subtitle;
        private float timer;

        private void Awake()
        {
            Canvas canvas = UiFactory.CreateCanvas("ZoneBannerCanvas", 25, transform);
            backdrop = UiFactory.HudPanel(canvas.transform, "BannerBackdrop");
            UiFactory.Place(backdrop.rectTransform, new Vector2(0.5f, 1f), new Vector2(680f, 132f), new Vector2(0f, -120f));

            title = UiFactory.HudLabel(backdrop.transform, "", 54, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            UiFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(640f, 74f), new Vector2(0f, -8f));
            subtitle = UiFactory.HudLabel(backdrop.transform, "", 26, TextAnchor.MiddleCenter);
            UiFactory.Place(subtitle.rectTransform, new Vector2(0.5f, 0f), new Vector2(640f, 40f), new Vector2(0f, 10f));
            backdrop.gameObject.SetActive(false);
        }

        private void OnEnable() => GameEvents.ZoneEntered += Show;

        private void OnDisable() => GameEvents.ZoneEntered -= Show;

        private void Show(Zone zone)
        {
            title.text = zone.DisplayName;
            subtitle.text = zone.Data != null ? zone.Data.danger : "";
            timer = ShowSeconds;
            backdrop.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (timer <= 0f)
            {
                if (backdrop.gameObject.activeSelf)
                    backdrop.gameObject.SetActive(false);
                return;
            }

            timer -= Time.deltaTime;
            float a = Mathf.Clamp01(Mathf.Min(timer, ShowSeconds - timer) / 0.5f);
            backdrop.color = new Color(1f, 1f, 1f, a * 0.92f);
            title.color = new Color(1f, 0.95f, 0.85f, a);
            subtitle.color = new Color(0.85f, 0.85f, 0.85f, a);
        }
    }
}
