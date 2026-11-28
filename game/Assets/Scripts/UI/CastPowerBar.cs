using Omut.Fishing;
using UnityEngine;
using UnityEngine.UI;

namespace Omut.UI
{
    // Шкала силы заброса и живой прицел на воде (зелёный по кругам, золотой по воде, красный по берегу).
    public class CastPowerBar : MonoBehaviour
    {
        private const float Scale = 3f;
        private const float FrameW = 380f * Scale; // 1140
        private const float FrameH = 36f * Scale;  // 108

        [SerializeField] private Sprite aimSprite;

        private RectTransform root;
        private Image fill;
        private RectTransform bobberMarker;
        private Text caption;
        private SpriteRenderer aim;
        private SpriteRenderer aim2;

        private void Awake()
        {
            UiSkin skin = UiSkin.Current;
            if (skin != null && skin.castAim != null)
                aimSprite = skin.castAim;

            Canvas canvas = UiFactory.CreateCanvas("CastPowerCanvas", 30, transform);
            root = UiFactory.Rect(canvas.transform, "CastPower");
            UiFactory.Place(root, new Vector2(0.5f, 0f), new Vector2(FrameW, FrameH), new Vector2(0f, 48f));

            if (skin != null && skin.castFrame != null)
            {
                Image frame = UiFactory.Panel(root, "Frame", Color.white);
                frame.sprite = skin.castFrame;
                frame.type = Image.Type.Simple;
                frame.raycastTarget = false;
                UiFactory.Stretch(frame.rectTransform);
            }
            else
            {
                Image back = UiFactory.HudPanel(root, "FallbackFrame");
                UiFactory.Stretch(back.rectTransform);
            }

            caption = UiFactory.HudLabel(root, "Сила заброса", 23, TextAnchor.MiddleCenter);
            caption.font = UiFactory.BoldFont;
            UiFactory.Place(caption.rectTransform, new Vector2(0f, 1f), new Vector2(356f * Scale, 12f * Scale), new Vector2(12f * Scale, -3f * Scale));

            // Внутренний паз для градиентной полосы (x:12..367, y:19..28 -> 1068x30).
            RectTransform barArea = UiFactory.Rect(root, "FillArea");
            UiFactory.Place(barArea, new Vector2(0f, 1f), new Vector2(356f * Scale, 10f * Scale), new Vector2(12f * Scale, -19f * Scale));

            fill = UiFactory.Panel(barArea, "Fill", Color.white);
            fill.raycastTarget = false;
            if (skin != null && skin.castFill != null)
            {
                fill.sprite = skin.castFill;
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                fill.fillAmount = 0f;
            }
            else
            {
                fill.color = UiFactory.Theme.Gold;
            }
            UiFactory.Stretch(fill.rectTransform);

            // Мини-поплавок на конце шкалы силы.
            Image marker = UiFactory.Panel(barArea, "BobberMarker", Color.white);
            marker.raycastTarget = false;
            marker.preserveAspect = true;
            if (skin != null && skin.fishBobber != null)
                marker.sprite = skin.fishBobber;
            bobberMarker = marker.rectTransform;
            bobberMarker.anchorMin = bobberMarker.anchorMax = new Vector2(0f, 0.5f);
            bobberMarker.pivot = new Vector2(0.5f, 0.5f);
            bobberMarker.sizeDelta = new Vector2(28f, 40f);

            aim = CreateAim("CastAim");
            aim2 = CreateAim("CastAimSecondary");

            root.gameObject.SetActive(false);
        }

        private SpriteRenderer CreateAim(string objectName)
        {
            var aimObject = new GameObject(objectName);
            aimObject.transform.SetParent(transform, false);
            var sr = aimObject.AddComponent<SpriteRenderer>();
            sr.sprite = aimSprite;
            sr.sortingOrder = 225;
            sr.transform.localScale = Vector3.one;
            sr.enabled = false;
            return sr;
        }

        private void Update()
        {
            FishingController fishing = FishingController.Instance;
            bool charging = fishing != null && fishing.State == fishing.Charging;

            root.gameObject.SetActive(charging);
            aim.enabled = charging;
            bool showTwin = charging && fishing.HasTwinBobbers;
            aim2.enabled = showTwin;
            if (!charging)
                return;

            // Если в сцене всё ещё привязан старый fx_soft_circle, подхватить новый прицел при наличии в UiSkin.
            if (UiSkin.Current != null && UiSkin.Current.castAim != null && aim.sprite != UiSkin.Current.castAim)
            {
                aim.sprite = UiSkin.Current.castAim;
                aim2.sprite = UiSkin.Current.castAim;
            }

            float power = Mathf.Clamp01(fishing.CastPower);
            if (fill.type == Image.Type.Filled)
                fill.fillAmount = power;
            else
                UiFactory.SetBar(fill, power);

            bobberMarker.anchorMin = bobberMarker.anchorMax = new Vector2(power, 0.5f);
            bobberMarker.anchoredPosition = new Vector2(0f, Mathf.Sin(Time.time * 10f) * 1.5f);

            Vector2 target = fishing.AimTarget;
            bool isWater = fishing.IsWater(target);
            bool inSpot = isWater && FishingSpot.FindAt(target) != null;

            float distance = Vector2.Distance(fishing.transform.position, target);
            string tag = !isWater ? "  [Берег!]" : (inSpot ? "  [Круги!]" : "");
            if (showTwin)
                tag += "  [2 поплавка]";
            caption.text = $"Заброс: {Mathf.RoundToInt(power * 100f)}%  ({distance:0.0} кл.){tag}   •   Отпусти Space";
            caption.color = !isWater
                ? new Color(1f, 0.45f, 0.35f)
                : (inSpot ? new Color(0.55f, 1f, 0.80f) : new Color(0.98f, 0.94f, 0.82f));

            UpdateAimSprite(aim, target, isWater, inSpot);
            if (showTwin)
                UpdateAimSprite(aim2, fishing.TwinSecondaryTarget(fishing.transform.position, target), isWater, inSpot);
        }

        private void UpdateAimSprite(SpriteRenderer sr, Vector2 pos, bool isWater, bool inSpot)
        {
            sr.transform.position = pos;
            float pulse = 1f + 0.10f * Mathf.Sin(Time.time * 9f);
            bool customAim = UiSkin.Current != null && sr.sprite == UiSkin.Current.castAim;
            sr.transform.localScale = customAim
                ? new Vector3(1.1f * pulse, 1.1f * pulse, 1f)
                : new Vector3(0.36f * pulse, 0.18f * pulse, 1f);
            sr.color = !isWater
                ? new Color(1f, 0.34f, 0.28f, 0.92f)
                : (inSpot ? new Color(0.42f, 1f, 0.78f, 0.95f) : new Color(1f, 0.90f, 0.42f, 0.90f));
        }
    }
}
