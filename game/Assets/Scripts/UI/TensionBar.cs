using Omut.Fishing;
using UnityEngine;
using UnityEngine.UI;

namespace Omut.UI
{
    // Широкая мини-игра вываживания (без показа вида добычи на крючке):
    // деревянно-латунная панель во всю ширину низа экрана, подвижный зелёный коридор,
    // управляемый поплавок (ЛКМ/ПКМ или стрелки клавиатуры) и шкала прогресса.
    public class TensionBar : MonoBehaviour
    {
        // Нативные пиксельные размеры ui_fish_frame (520x88), выводятся 3x -> 1560x264 на 1920x1080.
        private const float Scale = 3f;
        private const float FrameW = 520f * Scale; // 1560
        private const float FrameH = 88f * Scale;  // 264

        private const float ChannelX = 54f * Scale;  // 162
        private const float ChannelY = -26f * Scale; // -78
        private const float ChannelW = 459f * Scale; // 1377
        private const float ChannelH = 26f * Scale;  // 78

        private RectTransform root;
        private Image reelIcon;
        private Text winchTopTag;
        private Text winchTension;
        private Text headerTitle;
        private Text behaviourTag;
        private Text percentLabel;

        private RawImage waterFlow;
        private Image escapeMist;
        private Image dangerZone;
        private Image catchZone;
        private Image bullseyeZone;
        private RectTransform targetMarkerRect;
        private Image targetMarkerImage;

        private RectTransform bobberAnchor;
        private RectTransform bobberVisual;
        private Image bobberImage;
        private Image bobberAura;
        private RectTransform tackleLine;

        private Image progressFill;
        private Text statusText;
        private Text controlsText;

        private float waterScroll;
        private float reelAngle;
        private readonly Vector2 baseRootPos = new Vector2(0f, 32f);
        private int lastPct = -1;
        private int lastTensionPct = -1;
        private int lastWinchColorKey = -1;
        private int lastBehaviourKey = -1;
        private int lastStatusKey = -1;
        private int lastRedDeci = -1;
        private bool? lastControlsInverted;

        private void Awake()
        {
            UiSkin skin = UiSkin.Current;
            bool hasCustomSkin = skin != null && skin.fishFrame != null;

            Canvas canvas = UiFactory.CreateCanvas("TensionCanvas", 32, transform);
            root = UiFactory.Rect(canvas.transform, "TensionRoot");
            UiFactory.Place(root, new Vector2(0.5f, 0f), new Vector2(FrameW, FrameH), baseRootPos);

            BuildChassis(skin, hasCustomSkin);
            BuildHeader();
            BuildWaterChannel(skin);
            BuildProgressAndFooter(skin);

            root.gameObject.SetActive(false);
        }

        private void BuildChassis(UiSkin skin, bool hasCustomSkin)
        {
            if (hasCustomSkin)
            {
                Image frame = UiFactory.Panel(root, "Frame", Color.white);
                frame.sprite = skin.fishFrame;
                frame.type = Image.Type.Simple;
                frame.raycastTarget = false;
                UiFactory.Stretch(frame.rectTransform);
            }
            else
            {
                Image back = UiFactory.HudPanel(root, "FallbackFrame");
                UiFactory.Stretch(back.rectTransform);
            }

            // Левый блок лебёдки (без портрета добычи): плашка сверху, катушка по центру, натяжение снизу.
            winchTopTag = UiFactory.HudLabel(root, "ТЯГА", 16, TextAnchor.MiddleCenter);
            winchTopTag.color = UiFactory.Theme.Gold;
            UiFactory.Place(winchTopTag.rectTransform, new Vector2(0f, 1f), new Vector2(41f * Scale, 14f * Scale), new Vector2(5f * Scale, -5f * Scale));

            if (skin != null && skin.fishReelIcon != null)
            {
                Image reel = UiFactory.Icon(root, skin.fishReelIcon, new Vector2(28f * Scale, 28f * Scale));
                reel.rectTransform.anchorMin = reel.rectTransform.anchorMax = new Vector2(0f, 1f);
                reel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                reel.rectTransform.anchoredPosition = new Vector2(25.5f * Scale, -41f * Scale);
                reelIcon = reel;
            }

            winchTension = UiFactory.HudLabel(root, "50%", 18, TextAnchor.MiddleCenter);
            UiFactory.Place(winchTension.rectTransform, new Vector2(0f, 1f), new Vector2(41f * Scale, 19f * Scale), new Vector2(5f * Scale, -64f * Scale));
        }

        private void BuildHeader()
        {
            RectTransform header = UiFactory.Rect(root, "Header");
            UiFactory.Place(header, new Vector2(0f, 1f), new Vector2(ChannelW, 14f * Scale), new Vector2(ChannelX, -6f * Scale));

            headerTitle = UiFactory.HudLabel(header, "На крючке — вываживай!", 22, TextAnchor.MiddleLeft);
            headerTitle.font = UiFactory.TitleFont;
            headerTitle.fontStyle = FontStyle.Bold;
            headerTitle.color = new Color(0.98f, 0.94f, 0.84f);
            UiFactory.Place(headerTitle.rectTransform, new Vector2(0f, 0.5f), new Vector2(360f, 38f), new Vector2(14f, 0f));

            behaviourTag = UiFactory.HudLabel(header, "", 20, TextAnchor.MiddleCenter);
            behaviourTag.resizeTextForBestFit = true;
            behaviourTag.resizeTextMinSize = 15;
            behaviourTag.resizeTextMaxSize = 21;
            UiFactory.Place(behaviourTag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(440f, 36f), Vector2.zero);

            percentLabel = UiFactory.HudLabel(header, "0%", 24, TextAnchor.MiddleRight);
            percentLabel.color = UiFactory.Theme.Gold;
            UiFactory.Place(percentLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(140f, 38f), new Vector2(-14f, 0f));
        }

        private void BuildWaterChannel(UiSkin skin)
        {
            RectTransform waterMask = UiFactory.Rect(root, "WaterMask");
            UiFactory.Place(waterMask, new Vector2(0f, 1f), new Vector2(ChannelW, ChannelH), new Vector2(ChannelX, ChannelY));
            waterMask.gameObject.AddComponent<RectMask2D>();

            if (skin != null && skin.fishWater != null && skin.fishWater.texture != null)
            {
                RectTransform flowRect = UiFactory.Rect(waterMask, "WaterStream");
                UiFactory.Stretch(flowRect);
                waterFlow = flowRect.gameObject.AddComponent<RawImage>();
                waterFlow.texture = skin.fishWater.texture;
                waterFlow.raycastTarget = false;
            }
            else
            {
                Image bg = UiFactory.Panel(waterMask, "WaterBg", new Color(0.08f, 0.16f, 0.21f, 0.96f));
                UiFactory.Stretch(bg.rectTransform);
            }

            // Левый край: риск схода при потере натяжения.
            escapeMist = UiFactory.Panel(waterMask, "EscapeMist", new Color(0.18f, 0.35f, 0.62f, 0.28f));
            escapeMist.rectTransform.anchorMin = new Vector2(0f, 0f);
            escapeMist.rectTransform.anchorMax = new Vector2(0.09f, 1f);
            escapeMist.rectTransform.offsetMin = escapeMist.rectTransform.offsetMax = Vector2.zero;
            escapeMist.raycastTarget = false;

            // Правая красная зона обрыва лески.
            dangerZone = UiFactory.Panel(waterMask, "DangerZone", Color.white);
            if (skin != null && skin.fishDanger != null)
            {
                dangerZone.sprite = skin.fishDanger;
                dangerZone.type = Image.Type.Sliced;
                dangerZone.pixelsPerUnitMultiplier = 0.33f;
            }
            else
            {
                dangerZone.color = new Color(0.75f, 0.18f, 0.14f, 0.85f);
            }
            dangerZone.rectTransform.anchorMin = new Vector2(TensionModel.RedStart, 0f);
            dangerZone.rectTransform.anchorMax = new Vector2(1f, 1f);
            dangerZone.rectTransform.offsetMin = dangerZone.rectTransform.offsetMax = Vector2.zero;
            dangerZone.raycastTarget = false;

            // Подвижный зелёный коридор поимки.
            catchZone = UiFactory.Panel(waterMask, "CatchZone", Color.white);
            if (skin != null && skin.fishZone != null)
            {
                catchZone.sprite = skin.fishZone;
                catchZone.type = Image.Type.Sliced;
                catchZone.pixelsPerUnitMultiplier = 0.33f;
            }
            else
            {
                catchZone.color = new Color(0.24f, 0.60f, 0.34f, 0.88f);
            }
            catchZone.raycastTarget = false;

            // Золотое ядро «в яблочко» в центре коридора.
            bullseyeZone = UiFactory.Panel(catchZone.transform, "Bullseye", new Color(0.98f, 0.85f, 0.35f, 0.22f));
            bullseyeZone.rectTransform.anchorMin = new Vector2(0.325f, 0f);
            bullseyeZone.rectTransform.anchorMax = new Vector2(0.675f, 1f);
            bullseyeZone.rectTransform.offsetMin = bullseyeZone.rectTransform.offsetMax = Vector2.zero;
            bullseyeZone.raycastTarget = false;

            // Нейтральный латунно-изумрудный маячок цели (не показывает, что именно на крючке).
            targetMarkerImage = UiFactory.Panel(catchZone.transform, "TargetMarker", Color.white);
            targetMarkerImage.raycastTarget = false;
            targetMarkerImage.preserveAspect = true;
            if (skin != null && skin.fishTarget != null)
                targetMarkerImage.sprite = skin.fishTarget;
            else
                targetMarkerImage.color = UiFactory.Theme.Gold;
            targetMarkerRect = targetMarkerImage.rectTransform;
            targetMarkerRect.anchorMin = targetMarkerRect.anchorMax = new Vector2(0.5f, 0.5f);
            targetMarkerRect.pivot = new Vector2(0.5f, 0.5f);
            targetMarkerRect.sizeDelta = new Vector2(46f, 46f);

            // Слой поверх маски для поплавка и лески.
            RectTransform overlay = UiFactory.Rect(root, "BobberOverlay");
            UiFactory.Place(overlay, new Vector2(0f, 1f), new Vector2(ChannelW, ChannelH), new Vector2(ChannelX, ChannelY));

            bobberAnchor = UiFactory.Rect(overlay, "BobberAnchor");
            bobberAnchor.anchorMin = new Vector2(0.5f, 0f);
            bobberAnchor.anchorMax = new Vector2(0.5f, 1f);
            bobberAnchor.sizeDelta = new Vector2(72f, 0f);

            Image aura = UiFactory.Panel(bobberAnchor, "Aura", new Color(0.35f, 0.95f, 0.55f, 0.25f));
            aura.raycastTarget = false;
            bobberAura = aura;
            bobberAura.rectTransform.anchorMin = bobberAura.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bobberAura.rectTransform.sizeDelta = new Vector2(36f, 70f);

            Image lineImg = UiFactory.Panel(bobberAnchor, "TackleLine", new Color(0.95f, 0.91f, 0.78f, 0.85f));
            lineImg.raycastTarget = false;
            tackleLine = lineImg.rectTransform;
            tackleLine.anchorMin = tackleLine.anchorMax = new Vector2(0.5f, 1f);
            tackleLine.pivot = new Vector2(0.5f, 1f);
            tackleLine.sizeDelta = new Vector2(2f, 18f);
            tackleLine.anchoredPosition = new Vector2(0f, 8f);

            bobberImage = UiFactory.Panel(bobberAnchor, "Bobber", Color.white);
            bobberImage.raycastTarget = false;
            bobberImage.preserveAspect = true;
            if (skin != null && skin.fishBobber != null)
            {
                bobberImage.sprite = skin.fishBobber;
                bobberImage.rectTransform.sizeDelta = new Vector2(56f, 82f);
            }
            else
            {
                bobberImage.rectTransform.sizeDelta = new Vector2(18f, 82f);
            }
            bobberVisual = bobberImage.rectTransform;
            bobberVisual.anchorMin = bobberVisual.anchorMax = new Vector2(0.5f, 0.5f);
            bobberVisual.pivot = new Vector2(0.5f, 0.5f);
        }

        private void BuildProgressAndFooter(UiSkin skin)
        {
            RectTransform progBack = UiFactory.Rect(root, "ProgressSlot");
            UiFactory.Place(progBack, new Vector2(0f, 1f), new Vector2(ChannelW, 9f * Scale), new Vector2(ChannelX, -58f * Scale));

            progressFill = UiFactory.Panel(progBack, "ProgressFill", Color.white);
            if (skin != null && skin.fishProgress != null)
            {
                progressFill.sprite = skin.fishProgress;
                progressFill.type = Image.Type.Sliced;
                progressFill.pixelsPerUnitMultiplier = 0.33f;
            }
            else
            {
                progressFill.color = UiFactory.Theme.Gold;
            }
            progressFill.raycastTarget = false;
            progressFill.rectTransform.anchorMin = Vector2.zero;
            progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            progressFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            progressFill.rectTransform.offsetMin = progressFill.rectTransform.offsetMax = Vector2.zero;

            RectTransform footer = UiFactory.Rect(root, "Footer");
            UiFactory.Place(footer, new Vector2(0f, 1f), new Vector2(ChannelW, 12f * Scale), new Vector2(ChannelX, -71f * Scale));

            statusText = UiFactory.HudLabel(footer, "", 20, TextAnchor.MiddleLeft);
            statusText.resizeTextForBestFit = true;
            statusText.resizeTextMinSize = 14;
            statusText.resizeTextMaxSize = 20;
            UiFactory.Place(statusText.rectTransform, new Vector2(0f, 0.5f), new Vector2(680f, 34f), new Vector2(14f, 0f));

            controlsText = UiFactory.HudLabel(footer, "", 19, TextAnchor.MiddleRight);
            controlsText.resizeTextForBestFit = true;
            controlsText.resizeTextMinSize = 14;
            controlsText.resizeTextMaxSize = 19;
            UiFactory.Place(controlsText.rectTransform, new Vector2(1f, 0.5f), new Vector2(650f, 34f), new Vector2(-14f, 0f));
        }

        private void Update()
        {
            FishingController fishing = FishingController.Instance;
            TensionModel reel = fishing != null ? fishing.Reel : null;

            bool active = reel != null;
            if (root.gameObject.activeSelf != active)
            {
                root.gameObject.SetActive(active);
                if (active)
                    ResetLabelCache();
            }
            if (!active)
                return;

            float dt = Time.deltaTime;
            UpdateWaterAndZones(reel, dt);
            UpdateBobber(reel, fishing.IsReelingInputActive, dt);
            UpdateLabels(reel);
        }

        private void ResetLabelCache()
        {
            lastPct = -1;
            lastTensionPct = -1;
            lastWinchColorKey = -1;
            lastBehaviourKey = -1;
            lastStatusKey = -1;
            lastRedDeci = -1;
            lastControlsInverted = null;
        }

        private void UpdateWaterAndZones(TensionModel reel, float dt)
        {
            if (waterFlow != null)
            {
                waterScroll += (0.08f + reel.BobberVelocity * 0.05f) * dt;
                waterFlow.uvRect = new Rect(waterScroll, 0f, 1f, 1f);
            }

            catchZone.rectTransform.anchorMin = new Vector2(reel.CurrentGreenMin, 0f);
            catchZone.rectTransform.anchorMax = new Vector2(reel.CurrentGreenMax, 1f);
            catchZone.rectTransform.offsetMin = catchZone.rectTransform.offsetMax = Vector2.zero;

            catchZone.color = reel.InGreen
                ? new Color(1f, 1f, 1f, 1f)
                : new Color(0.75f, 0.85f, 0.78f, 0.82f);

            bullseyeZone.color = reel.InBullseye
                ? new Color(1f, 0.88f, 0.35f, 0.48f + 0.15f * Mathf.Sin(Time.time * 14f))
                : new Color(0.95f, 0.82f, 0.35f, 0.14f);

            float dangerPulse = reel.InRed ? 0.75f + 0.25f * Mathf.Sin(Time.time * 18f) : (reel.Tension > 0.72f ? 0.9f : 0.65f);
            dangerZone.color = new Color(1f, reel.InRed ? 0.95f : 0.75f, reel.InRed ? 0.95f : 0.75f, dangerPulse);

            float slackAlpha = reel.Tension < 0.22f ? 0.35f + 0.25f * Mathf.Sin(Time.time * 12f) : 0.16f;
            escapeMist.color = new Color(0.22f, 0.45f, 0.78f, slackAlpha);

            if (targetMarkerRect != null)
            {
                float pulse = 1f + 0.08f * Mathf.Sin(reel.Time * (reel.IsSurging ? 16f : 6f));
                targetMarkerRect.localScale = Vector3.one * pulse;
                targetMarkerRect.localRotation = Quaternion.Euler(0f, 0f, reel.Time * (reel.IsSurging ? 120f : 35f));
                targetMarkerImage.color = reel.IsSurging ? new Color(1f, 0.72f, 0.40f, 1f) : Color.white;
            }

            UiFactory.SetBar(progressFill, reel.Progress);
        }

        private void UpdateBobber(TensionModel reel, bool reelingIn, float dt)
        {
            bobberAnchor.anchorMin = new Vector2(reel.Tension, 0f);
            bobberAnchor.anchorMax = new Vector2(reel.Tension, 1f);
            bobberAnchor.offsetMin = new Vector2(-36f, 0f);
            bobberAnchor.offsetMax = new Vector2(36f, 0f);

            float tilt = Mathf.Clamp(-reel.BobberVelocity * 4.2f, -11f, 11f);
            float floatBob = Mathf.Sin(Time.time * 6f) * 2f;
            float panicShakeX = reel.InRed ? Mathf.Sin(Time.time * 36f) * 2f : 0f;

            bobberVisual.anchoredPosition = new Vector2(panicShakeX, floatBob);
            bobberVisual.localRotation = Quaternion.Euler(0f, 0f, tilt);

            if (bobberImage.sprite == null)
                bobberImage.color = reel.InRed ? UiFactory.Theme.Bad : (reel.InGreen ? UiFactory.Theme.Good : new Color(0.75f, 0.86f, 0.95f));

            if (reel.InRed)
                bobberAura.color = new Color(1f, 0.30f, 0.22f, 0.45f + 0.2f * Mathf.Sin(Time.time * 22f));
            else if (reel.InBullseye)
                bobberAura.color = new Color(1f, 0.85f, 0.30f, 0.42f);
            else if (reel.InGreen)
                bobberAura.color = new Color(0.32f, 0.92f, 0.48f, 0.30f);
            else
                bobberAura.color = new Color(0.35f, 0.65f, 0.95f, 0.14f);

            if (tackleLine != null)
                tackleLine.localRotation = Quaternion.Euler(0f, 0f, tilt * 0.4f);

            if (reelIcon != null)
            {
                float spinSpeed = reelingIn ? -320f : (reel.BobberVelocity > 0.2f ? 180f : -reel.BobberVelocity * 90f);
                reelAngle = (reelAngle + spinSpeed * dt) % 360f;
                reelIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, reelAngle);
                reelIcon.color = reel.InRed ? new Color(1f, 0.55f, 0.45f, 1f) : Color.white;
            }

            if (reel.InRed && reel.RedTimer > 0.35f)
            {
                float amp = Mathf.Lerp(2f, 5.5f, reel.RedTimer / TensionModel.BreakSeconds);
                root.anchoredPosition = baseRootPos + new Vector2(Mathf.Sin(Time.time * 55f) * amp, Mathf.Cos(Time.time * 47f) * amp * 0.6f);
            }
            else
            {
                root.anchoredPosition = baseRootPos;
            }
        }

        private void UpdateLabels(TensionModel reel)
        {
            int pct = Mathf.RoundToInt(reel.Progress * 100f);
            if (pct != lastPct)
            {
                lastPct = pct;
                percentLabel.text = pct + "%";
            }

            int tensionPct = Mathf.RoundToInt(reel.Tension * 100f);
            if (tensionPct != lastTensionPct)
            {
                lastTensionPct = tensionPct;
                winchTension.text = tensionPct + "%";
            }

            int winchColorKey = reel.InRed ? 2 : (reel.InGreen ? 1 : 0);
            if (winchColorKey != lastWinchColorKey)
            {
                lastWinchColorKey = winchColorKey;
                winchTension.color = reel.InRed ? new Color(1f, 0.42f, 0.32f) : (reel.InGreen ? new Color(0.58f, 0.96f, 0.62f) : Color.white);
                winchTopTag.text = reel.InRed ? "ОПАСНО" : "НАТЯЖ.";
                winchTopTag.color = reel.InRed ? new Color(1f, 0.45f, 0.35f) : UiFactory.Theme.Gold;
            }

            int behaviourKey = reel.ControlsInverted ? 2 : (reel.IsSurging ? 1 : 0);
            if (behaviourKey != lastBehaviourKey)
            {
                lastBehaviourKey = behaviourKey;
                if (behaviourKey == 2)
                {
                    behaviourTag.text = "⚠ ОБРАТНАЯ ШКАЛА";
                    behaviourTag.color = new Color(0.58f, 1f, 0.82f);
                }
                else if (behaviourKey == 1)
                {
                    behaviourTag.text = "⚡ СИЛЬНЫЙ РЫВОК!";
                    behaviourTag.color = new Color(1f, 0.72f, 0.32f);
                }
                else
                {
                    behaviourTag.text = "";
                }
            }

            if (reel.InRed)
            {
                int redDeci = Mathf.Max(0, Mathf.RoundToInt((TensionModel.BreakSeconds - reel.RedTimer) * 10f));
                if (lastStatusKey != 0 || redDeci != lastRedDeci)
                {
                    lastStatusKey = 0;
                    lastRedDeci = redDeci;
                    statusText.text = $"ОБРЫВ ЧЕРЕЗ {redDeci / 10f:0.0} с! Стравливай!";
                    statusText.color = new Color(1f, 0.42f, 0.32f);
                }
            }
            else
            {
                lastRedDeci = -1;
                int statusKey = reel.Tension < reel.CurrentGreenMin ? (reel.Tension < 0.18f ? 1 : 2)
                    : (reel.InBullseye ? 3 : (reel.InGreen ? 4 : 5));
                if (statusKey != lastStatusKey)
                {
                    lastStatusKey = statusKey;
                    switch (statusKey)
                    {
                        case 1:
                            statusText.text = "ВОТ-ВОТ СОЙДЁТ! Подтягивай!";
                            statusText.color = new Color(0.65f, 0.86f, 1f);
                            break;
                        case 2:
                            statusText.text = "Леска провисла — подтяни в коридор";
                            statusText.color = new Color(0.65f, 0.86f, 1f);
                            break;
                        case 3:
                            statusText.text = "В яблочко! Идеальное вываживание";
                            statusText.color = UiFactory.Theme.Gold;
                            break;
                        case 4:
                            statusText.text = "Держи поплавок в зелёном коридоре";
                            statusText.color = new Color(0.58f, 0.96f, 0.62f);
                            break;
                        default:
                            statusText.text = "Опасно близко к перетягу!";
                            statusText.color = new Color(1f, 0.80f, 0.42f);
                            break;
                    }
                }
            }

            bool inverted = reel.ControlsInverted;
            if (!lastControlsInverted.HasValue || lastControlsInverted.Value != inverted)
            {
                lastControlsInverted = inverted;
                controlsText.text = inverted
                    ? "← ↓ / ПКМ: тянуть  |  ЛКМ / ↑ →: стравить"
                    : "← ↓ / ПКМ: стравить  |  ЛКМ / ↑ →: тянуть";
                controlsText.color = inverted ? new Color(0.58f, 1f, 0.82f) : new Color(0.92f, 0.88f, 0.76f);
            }
        }
    }
}
