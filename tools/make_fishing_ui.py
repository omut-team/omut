"""Generate bespoke pixel-art UI and world sprites for the reworked Omut fishing minigame.

Outputs:
  game/Assets/Art/UI/Fishing/ui_fish_frame.png     (520x88, 3x -> 1560x264 wide instrument panel)
  game/Assets/Art/UI/Fishing/ui_fish_water.png     (459x26, tiled horizontal stream)
  game/Assets/Art/UI/Fishing/ui_fish_zone.png      (48x26, 9-slice emerald catch corridor)
  game/Assets/Art/UI/Fishing/ui_fish_danger.png    (48x26, 9-slice crimson tension zone)
  game/Assets/Art/UI/Fishing/ui_fish_bobber.png    (22x32, movable cork/crimson bobber)
  game/Assets/Art/UI/Fishing/ui_fish_target.png    (20x20, abstract brass-gold target prism)
  game/Assets/Art/UI/Fishing/ui_fish_progress.png  (64x9, 9-slice braided gold progress fill)
  game/Assets/Art/UI/Fishing/ui_fish_reel_icon.png (28x28, spinning brass reel spool)
  game/Assets/Art/UI/Fishing/ui_cast_frame.png     (380x36, 3x -> 1140x108 wide cast meter)
  game/Assets/Art/UI/Fishing/ui_cast_fill.png      (128x10, gradient fill)
  game/Assets/Art/UI/Fishing/ui_bite_banner.png    (280x42, 3x -> 840x126 wide bite alert)
  game/Assets/Art/UI/Fishing/fx_cast_aim.png       (48x48, crisp 2:1 water crosshair)
  game/Assets/Art/Placeholders/obj_bobber.png      (16x16, crisp world water bobber)
  game/Assets/Art/Placeholders/fx_bite.png         (16x24, crisp bite alert mark)
"""

import math
import os
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
FISHING_UI = os.path.join(ROOT, "game", "Assets", "Art", "UI", "Fishing")
PLACEHOLDERS = os.path.join(ROOT, "game", "Assets", "Art", "Placeholders")
os.makedirs(FISHING_UI, exist_ok=True)
os.makedirs(PLACEHOLDERS, exist_ok=True)

# Palette harmonized with Omut's carved oak / antique brass / slate / Slavic lake aesthetic
INK = (16, 11, 8, 255)
WOOD_VDARK = (30, 20, 12, 255)
WOOD_DARK = (46, 31, 19, 255)
WOOD_MID = (66, 45, 28, 255)
WOOD_LIGHT = (88, 60, 37, 255)

BRASS_DARK = (102, 74, 34, 255)
BRASS_MID = (164, 125, 62, 255)
BRASS_LIGHT = (212, 174, 96, 255)
BRASS_GLINT = (246, 224, 152, 255)

SLATE_BG = (20, 27, 31, 255)
SLATE_INNER = (28, 37, 42, 255)
SLATE_EDGE = (42, 53, 58, 255)

IRON_DARK = (26, 29, 32, 255)
IRON_MID = (56, 63, 68, 255)
IRON_LIGHT = (96, 106, 112, 255)


def new_canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def draw_wood_plate(img, x0, y0, x1, y1, seed=7):
    """Fill a dark carved oak plate with crisp top-left->bottom-right shading & wood grain."""
    arr = np.array(img, dtype=np.uint8)
    rng = np.random.default_rng(seed)
    w = x1 - x0 + 1
    h = y1 - y0 + 1

    yy, xx = np.mgrid[0:h, 0:w]
    grain = np.sin(xx * 0.16 + np.sin(yy * 0.65) * 1.6) * 4.5 + rng.integers(-3, 4, size=(h, w))
    top_fade = np.clip(1.0 - yy / max(1, h - 1), 0.0, 1.0)
    base_r = WOOD_MID[0] + (top_fade - 0.5) * 14 + grain
    base_g = WOOD_MID[1] + (top_fade - 0.5) * 10 + grain * 0.75
    base_b = WOOD_MID[2] + (top_fade - 0.5) * 7 + grain * 0.55

    arr[y0 : y1 + 1, x0 : x1 + 1, 0] = np.clip(base_r, 22, 110)
    arr[y0 : y1 + 1, x0 : x1 + 1, 1] = np.clip(base_g, 14, 80)
    arr[y0 : y1 + 1, x0 : x1 + 1, 2] = np.clip(base_b, 8, 52)
    arr[y0 : y1 + 1, x0 : x1 + 1, 3] = 255

    arr[y0 + 1, x0 + 1 : x1, :4] = WOOD_LIGHT
    arr[y0 + 1 : y1, x0 + 1, :4] = WOOD_LIGHT
    arr[y1 - 1, x0 + 1 : x1, :4] = WOOD_DARK
    arr[y0 + 1 : y1, x1 - 1, :4] = WOOD_DARK

    arr[y0, x0 + 1 : x1, :4] = INK
    arr[y1, x0 + 1 : x1, :4] = INK
    arr[y0 + 1 : y1, x0, :4] = INK
    arr[y0 + 1 : y1, x1, :4] = INK
    for cx, cy in ((x0, y0), (x1, y0), (x0, y1), (x1, y1)):
        arr[cy, cx] = (0, 0, 0, 0)
    for cx, cy in ((x0 + 1, y0 + 1), (x1 - 1, y0 + 1), (x0 + 1, y1 - 1), (x1 - 1, y1 - 1)):
        arr[cy, cx] = INK

    return Image.fromarray(arr, "RGBA")


def draw_brass_corner(d, cx, cy, sx, sy, arm=7):
    """Crisp pixel-art L-shaped antique brass corner bracket + rivet."""
    for i in range(arm):
        d.point((cx + sx * i, cy), fill=BRASS_LIGHT if i < arm - 2 else BRASS_MID)
        d.point((cx + sx * i, cy + sy), fill=BRASS_DARK)
        d.point((cx, cy + sy * i), fill=BRASS_LIGHT if i < arm - 2 else BRASS_MID)
        d.point((cx + sx, cy + sy * i), fill=BRASS_DARK)
    d.point((cx, cy), fill=BRASS_GLINT)
    d.point((cx + sx * 2, cy + sy * 2), fill=BRASS_GLINT)


def draw_recessed_slot(d, x0, y0, x1, y1, fill_col=SLATE_BG, rim_col=BRASS_DARK, inner_hi=SLATE_EDGE):
    d.rectangle([x0, y0, x1, y1], fill=INK)
    d.rectangle([x0 + 1, y0 + 1, x1 - 1, y1 - 1], fill=rim_col)
    d.rectangle([x0 + 2, y0 + 2, x1 - 2, y1 - 2], fill=fill_col)
    d.line([(x0 + 2, y0 + 2), (x1 - 2, y0 + 2)], fill=INK)
    d.line([(x0 + 2, y1 - 2), (x1 - 2, y1 - 2)], fill=inner_hi)


def make_fish_frame():
    """520x88 (3x -> 1560x264) wide instrument panel with left brass winch bay & wide water channel."""
    w, h = 520, 88
    img = draw_wood_plate(new_canvas(w, h), 0, 0, w - 1, h - 1, seed=42)
    d = ImageDraw.Draw(img)

    d.rectangle([2, 2, w - 3, h - 3], outline=BRASS_DARK)
    d.line([(3, 2), (w - 4, 2)], fill=BRASS_MID)
    d.line([(2, 3), (2, h - 4)], fill=BRASS_MID)

    draw_brass_corner(d, 2, 2, 1, 1, arm=11)
    draw_brass_corner(d, w - 3, 2, -1, 1, arm=11)
    draw_brass_corner(d, 2, h - 3, 1, -1, arm=11)
    draw_brass_corner(d, w - 3, h - 3, -1, -1, arm=11)

    # Vertical brass/oak divider separating left winch bay from wide gauges (x=48..50)
    d.line([(48, 4), (48, h - 5)], fill=INK)
    d.line([(49, 4), (49, h - 5)], fill=BRASS_DARK)
    d.point((48, 5), fill=BRASS_LIGHT)
    d.point((48, h - 6), fill=BRASS_LIGHT)

    # --- Left Brass Winch Bay (no hooked fish preview! Purely mechanical reel + tension status) ---
    # Top nameplate cap above winch (x: 5..45, y: 5..18)
    draw_recessed_slot(d, 5, 5, 45, 18, fill_col=SLATE_BG, rim_col=BRASS_MID, inner_hi=SLATE_EDGE)
    # Center Winch Porthole (x: 5..45, y: 21..61 -> inner circle/octagonal socket centered at 25.5, 41)
    d.rectangle([5, 21, 45, 61], fill=WOOD_VDARK, outline=INK)
    d.rectangle([6, 22, 44, 60], outline=BRASS_MID)
    d.rectangle([7, 23, 43, 59], outline=BRASS_DARK)
    d.rectangle([8, 24, 42, 58], fill=(16, 21, 25, 255), outline=INK)
    for rx, ry in ((7, 23), (43, 23), (7, 59), (43, 59)):
        d.point((rx, ry), fill=BRASS_GLINT)
    # Bottom Winch Tension/Progress Badge (x: 5..45, y: 64..82)
    draw_recessed_slot(d, 5, 64, 45, 82, fill_col=(18, 23, 27, 255), rim_col=BRASS_MID, inner_hi=SLATE_EDGE)

    # --- Wide Right Tracks Complex (x: 52..514 -> inner 54..512 = 459px!) ---
    # Top Header Slot (x: 52..514, y: 5..21)
    draw_recessed_slot(d, 52, 5, 514, 21, fill_col=SLATE_BG, rim_col=BRASS_DARK, inner_hi=(34, 44, 50, 255))

    # Main Water Channel Trough (outer bezel 51..515 x 23..54, inner water 54..512 (459px) x 26..51 (26px))
    d.rectangle([51, 23, 515, 54], fill=INK)
    d.rectangle([52, 24, 514, 53], outline=BRASS_LIGHT)
    d.rectangle([53, 25, 513, 52], outline=INK)
    d.rectangle([54, 26, 512, 51], fill=(12, 22, 28, 255))

    # Brass ruler graduation ticks along top & bottom bezels
    inner_x0, inner_w = 54, 459
    for frac, tick_col in (
        (0.10, IRON_LIGHT),
        (0.25, BRASS_MID),
        (0.50, BRASS_GLINT),
        (0.75, BRASS_MID),
        (0.84, (235, 92, 68, 255)),
    ):
        tx = inner_x0 + int(round(frac * (inner_w - 1)))
        d.line([(tx, 23), (tx, 25)], fill=tick_col)
        d.line([(tx, 52), (tx, 54)], fill=tick_col)

    d.line([(53, 27), (53, 50)], fill=(75, 105, 130, 255))
    d.line([(513, 27), (513, 50)], fill=(190, 60, 44, 255))

    # Wide Progress Groove (x: 52..514, y: 56..68, inner fill x:54..512 (459px), y:58..66 (9px))
    draw_recessed_slot(d, 52, 56, 514, 68, fill_col=(13, 17, 20, 255), rim_col=BRASS_MID, inner_hi=(34, 42, 46, 255))

    # Wide Bottom Controls Legend Plinth (x: 52..514, y: 71..83)
    draw_recessed_slot(d, 52, 71, 514, 83, fill_col=(18, 22, 25, 255), rim_col=WOOD_VDARK, inner_hi=(32, 38, 42, 255))
    d.point((54, 77), fill=BRASS_MID)
    d.point((512, 77), fill=BRASS_MID)

    img.save(os.path.join(FISHING_UI, "ui_fish_frame.png"))
    print("saved ui_fish_frame.png", img.size)


def make_fish_water():
    """459x26 horizontally seamless northern-lake dark water track matching the wide channel."""
    w, h = 459, 26
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    for y in range(h):
        t = y / (h - 1)
        r = int(42 * (1 - t) ** 1.3 + 11 * t)
        g = int(84 * (1 - t) ** 1.15 + 22 * t)
        b = int(96 * (1 - t) ** 1.1 + 28 * t)
        for x in range(w):
            ang1 = 2 * math.pi * (x * 11 / w) + y * 0.45
            ang2 = 2 * math.pi * (x * 19 / w) - y * 0.35
            caustic = math.sin(ang1) * 0.55 + math.cos(ang2) * 0.45
            hi = 0
            if y == 1 or y == 2:
                hi = 10 if caustic > 0.25 else 0
            elif 3 <= y <= 14 and caustic > 0.62:
                hi = 16
            elif y >= 21:
                reed = math.sin(2 * math.pi * (x * 15 / w)) + math.cos(2 * math.pi * (x * 9 / w))
                if reed > (25 - y) * 0.38:
                    hi = -10
            arr[y, x] = (
                max(6, min(255, r + int(hi * 0.7))),
                max(12, min(255, g + hi)),
                max(16, min(255, b + int(hi * 1.1))),
                255,
            )

    for x in range(w):
        foam = math.sin(2 * math.pi * (x * 14 / w))
        arr[0, x] = (92, 148, 162, 220) if foam > 0.1 else (54, 98, 112, 220)

    Image.fromarray(arr, "RGBA").save(os.path.join(FISHING_UI, "ui_fish_water.png"))
    print("saved ui_fish_water.png", (w, h))


def make_fish_zone():
    """48x26 9-slice emerald catch window with brass-jade clamps & crisp semi-transparent center."""
    w, h = 48, 26
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    for y in range(h):
        for x in range(w):
            if x < 4 or x >= w - 4:
                edge_x = x if x < 4 else (w - 1 - x)
                if edge_x == 0:
                    arr[y, x] = INK
                elif edge_x == 1:
                    arr[y, x] = (96, 212, 116, 255) if 1 <= y <= h - 2 else INK
                elif edge_x == 2:
                    arr[y, x] = BRASS_GLINT if (y in (1, 2, h - 3, h - 2) or y % 4 == 0) else BRASS_MID
                else:
                    arr[y, x] = BRASS_DARK
            else:
                if y == 0 or y == h - 1:
                    arr[y, x] = (128, 238, 142, 235)
                elif y == 1 or y == h - 2:
                    arr[y, x] = (64, 174, 88, 175)
                else:
                    glow = math.sin((y - 2) / (h - 5) * math.pi)
                    arr[y, x] = (46, 150, 74, int(92 + 45 * glow))

    cx = w // 2
    for y in range(2, h - 2):
        arr[y, cx] = (232, 245, 168, 140) if y % 3 != 0 else (246, 224, 152, 200)

    Image.fromarray(arr, "RGBA").save(os.path.join(FISHING_UI, "ui_fish_zone.png"))
    print("saved ui_fish_zone.png", (w, h))


def make_fish_danger():
    """48x26 9-slice crimson tension hazard zone with crisp diagonal danger chevrons."""
    w, h = 48, 26
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    for y in range(h):
        for x in range(w):
            if x == 0:
                arr[y, x] = (255, 115, 82, 255)
            elif x == 1:
                arr[y, x] = (180, 40, 32, 240)
            elif y == 0 or y == h - 1:
                arr[y, x] = (238, 86, 62, 230)
            else:
                stripe = ((x + y) % 8) < 3
                fade = 0.55 + 0.45 * (x / (w - 1))
                if stripe:
                    arr[y, x] = (212, 54, 40, int(175 * fade))
                else:
                    arr[y, x] = (126, 24, 22, int(145 * fade))

    Image.fromarray(arr, "RGBA").save(os.path.join(FISHING_UI, "ui_fish_danger.png"))
    print("saved ui_fish_danger.png", (w, h))


def make_fish_bobber():
    """22x32 hand-crafted pixel-art Slavic cork & crimson bobber slider."""
    w, h = 22, 32
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)

    d.ellipse([8, 1, 13, 5], outline=INK, fill=BRASS_MID)
    d.point((10, 2), fill=BRASS_GLINT)
    d.point((11, 2), fill=BRASS_GLINT)
    d.rectangle([10, 3, 11, 3], fill=(0, 0, 0, 0))

    d.rectangle([9, 5, 12, 8], fill=INK)
    d.rectangle([10, 5, 11, 8], fill=BRASS_LIGHT)

    body = [
        (8, 3.0, "red"),
        (9, 4.5, "red"),
        (10, 5.5, "red"),
        (11, 6.5, "red"),
        (12, 7.0, "red"),
        (13, 7.5, "red"),
        (14, 7.5, "red"),
        (15, 7.5, "red"),
        (16, 7.5, "gold"),
        (17, 7.0, "gold"),
        (18, 6.5, "cream"),
        (19, 6.0, "cream"),
        (20, 5.5, "cream"),
        (21, 5.0, "cream"),
        (22, 4.0, "cream"),
        (23, 3.0, "wood"),
        (24, 2.0, "wood"),
    ]
    cx = 10.5
    for y, hw, zone in body:
        x0 = int(round(cx - hw))
        x1 = int(round(cx + hw))
        for x in range(x0, x1 + 1):
            is_edge = x == x0 or x == x1 or y == 8 or y == 24
            if is_edge:
                d.point((x, y), fill=INK)
                continue
            rel = (x - x0) / max(1, (x1 - x0))
            if zone == "red":
                if rel < 0.25 and y in (10, 11, 12, 13):
                    col = (255, 154, 122, 255)
                elif rel < 0.62:
                    col = (224, 58, 42, 255)
                else:
                    col = (146, 26, 22, 255)
            elif zone == "gold":
                col = BRASS_GLINT if rel < 0.35 else (BRASS_LIGHT if rel < 0.7 else BRASS_DARK)
            elif zone == "cream":
                if rel < 0.3:
                    col = (248, 240, 218, 255)
                elif rel < 0.68:
                    col = (220, 206, 174, 255)
                else:
                    col = (162, 146, 116, 255)
            else:
                col = WOOD_LIGHT if rel < 0.5 else WOOD_DARK
            d.point((x, y), fill=col)

    for y in range(25, 29):
        hw = 2 if y == 27 else 1
        d.line([(10 - hw, y), (11 + hw, y)], fill=INK)
        col = IRON_LIGHT if y == 27 else IRON_MID
        d.line([(10 - hw + 1, y), (11 + hw - 1, y)], fill=col)
    d.point((10, 27), fill=(165, 178, 186, 255))

    for sx in (3, 4, 17, 18):
        d.point((sx, 21), fill=(195, 236, 242, 215))
    for sx in (5, 16):
        d.point((sx, 22), fill=(138, 204, 216, 200))

    img.save(os.path.join(FISHING_UI, "ui_fish_bobber.png"))
    print("saved ui_fish_bobber.png", img.size)


def make_fish_target():
    """20x20 abstract brass-gold & jade diamond target reticle (never reveals what's on the hook)."""
    w, h = 20, 20
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)

    # Outer concentric ripple diamond/ring (subtle depth shimmer, completely neutral for fish/chest/junk)
    cx, cy = 9.5, 9.5
    for r_ring, col in ((8.0, (140, 230, 170, 95)), (5.5, INK), (4.5, BRASS_LIGHT), (3.0, INK), (2.2, BRASS_GLINT)):
        for y in range(h):
            for x in range(w):
                dist = abs(x - cx) + abs(y - cy)
                if abs(dist - r_ring) <= 0.75:
                    d.point((x, y), fill=col)

    # Cardinal ticks + glowing gold bullseye core
    for x0, y0, x1, y1 in ((2, 9, 4, 10), (15, 9, 17, 10), (9, 2, 10, 4), (9, 15, 10, 17)):
        d.rectangle([x0, y0, x1, y1], fill=BRASS_GLINT)
    d.rectangle([8, 8, 11, 11], fill=INK)
    d.rectangle([9, 9, 10, 10], fill=(120, 248, 165, 255))

    img.save(os.path.join(FISHING_UI, "ui_fish_target.png"))
    print("saved ui_fish_target.png", img.size)


def make_fish_progress():
    """64x9 9-slice braided antique-gold catch progress fill."""
    w, h = 64, 9
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    for y in range(h):
        for x in range(w):
            chevron = ((x + y) % 6) < 2
            if y == 0:
                arr[y, x] = BRASS_GLINT
            elif y <= 2:
                arr[y, x] = (244, 208, 92, 255) if not chevron else (252, 228, 126, 255)
            elif y <= h - 3:
                arr[y, x] = (206, 154, 48, 255) if not chevron else (228, 178, 62, 255)
            else:
                arr[y, x] = (138, 94, 24, 255)
    Image.fromarray(arr, "RGBA").save(os.path.join(FISHING_UI, "ui_fish_progress.png"))
    print("saved ui_fish_progress.png", (w, h))


def make_fish_reel_icon():
    """28x28 brass & dark walnut spoked winch reel icon."""
    w, h = 28, 28
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)

    d.ellipse([1, 1, 26, 26], fill=WOOD_VDARK, outline=INK)
    d.ellipse([2, 2, 25, 25], outline=BRASS_LIGHT)
    d.ellipse([3, 3, 24, 24], outline=BRASS_DARK)
    d.ellipse([5, 5, 22, 22], fill=(20, 26, 30, 255), outline=INK)

    d.rectangle([12, 5, 15, 22], fill=BRASS_MID)
    d.rectangle([5, 12, 22, 15], fill=BRASS_MID)
    d.line([(13, 5), (13, 22)], fill=BRASS_LIGHT)
    d.line([(5, 13), (22, 13)], fill=BRASS_LIGHT)

    d.ellipse([10, 10, 17, 17], fill=BRASS_LIGHT, outline=INK)
    d.ellipse([12, 12, 15, 15], fill=BRASS_GLINT)
    for hx, hy in ((13, 7), (13, 20)):
        d.ellipse([hx - 2, hy - 2, hx + 2, hy + 2], fill=WOOD_LIGHT, outline=INK)
        d.point((hx, hy), fill=BRASS_GLINT)

    img.save(os.path.join(FISHING_UI, "ui_fish_reel_icon.png"))
    print("saved ui_fish_reel_icon.png", img.size)


def make_cast_assets():
    """Significantly wider cast power frame (380x36 -> 1140x108) & gradient fill."""
    w, h = 380, 36
    img = draw_wood_plate(new_canvas(w, h), 0, 0, w - 1, h - 1, seed=19)
    d = ImageDraw.Draw(img)
    d.rectangle([2, 2, w - 3, h - 3], outline=BRASS_DARK)
    d.line([(3, 2), (w - 4, 2)], fill=BRASS_MID)
    draw_brass_corner(d, 2, 2, 1, 1, arm=8)
    draw_brass_corner(d, w - 3, 2, -1, 1, arm=8)
    draw_brass_corner(d, 2, h - 3, 1, -1, arm=8)
    draw_brass_corner(d, w - 3, h - 3, -1, -1, arm=8)

    # Inner recessed bar slot (x: 10..369, y: 17..30 -> fill area x:12..367 (356px), y:19..28 (10px))
    draw_recessed_slot(d, 10, 17, w - 11, 30, fill_col=SLATE_BG, rim_col=BRASS_MID, inner_hi=SLATE_EDGE)
    fill_w = w - 24
    for frac in (0.25, 0.50, 0.75):
        tx = 12 + int(round(frac * (fill_w - 1)))
        d.line([(tx, 16), (tx, 18)], fill=BRASS_LIGHT)
        d.line([(tx, 29), (tx, 31)], fill=BRASS_LIGHT)
    max_x = 12 + int(round(0.85 * (fill_w - 1)))
    d.rectangle([max_x, 16, w - 11, 17], fill=BRASS_GLINT)
    d.rectangle([max_x, 30, w - 11, 31], fill=BRASS_GLINT)

    img.save(os.path.join(FISHING_UI, "ui_cast_frame.png"))
    print("saved ui_cast_frame.png", img.size)

    fw, fh = 128, 10
    arr = np.zeros((fh, fw, 4), dtype=np.uint8)
    stops = [
        (0.0, (56, 152, 146)),
        (0.45, (72, 186, 98)),
        (0.78, (238, 198, 66)),
        (1.0, (242, 102, 54)),
    ]
    for x in range(fw):
        t = x / (fw - 1)
        c = stops[-1][1]
        for i in range(len(stops) - 1):
            t0, c0 = stops[i]
            t1, c1 = stops[i + 1]
            if t0 <= t <= t1:
                k = (t - t0) / (t1 - t0)
                c = tuple(int(c0[j] * (1 - k) + c1[j] * k) for j in range(3))
                break
        for y in range(fh):
            shade = 1.18 if y <= 2 else (1.0 if y <= 6 else 0.68)
            arr[y, x] = (
                min(255, int(c[0] * shade)),
                min(255, int(c[1] * shade)),
                min(255, int(c[2] * shade)),
                255,
            )
    Image.fromarray(arr, "RGBA").save(os.path.join(FISHING_UI, "ui_cast_fill.png"))
    print("saved ui_cast_fill.png", (fw, fh))


def make_bite_banner():
    """280x42 (3x -> 840x126) wider dramatic bite banner with bottom fuse slot."""
    w, h = 280, 42
    img = draw_wood_plate(new_canvas(w, h), 0, 0, w - 1, h - 1, seed=88)
    d = ImageDraw.Draw(img)

    d.rectangle([2, 2, w - 3, h - 3], outline=(168, 52, 36, 255))
    d.rectangle([3, 3, w - 4, h - 4], outline=BRASS_LIGHT)
    draw_brass_corner(d, 2, 2, 1, 1, arm=8)
    draw_brass_corner(d, w - 3, 2, -1, 1, arm=8)
    draw_brass_corner(d, 2, h - 3, 1, -1, arm=8)
    draw_brass_corner(d, w - 3, h - 3, -1, -1, arm=8)

    draw_recessed_slot(d, 7, 6, w - 8, h - 12, fill_col=(24, 18, 19, 245), rim_col=BRASS_MID, inner_hi=(68, 38, 34, 255))

    for bx in (15, w - 20):
        d.rectangle([bx, 11, bx + 4, 20], fill=INK)
        d.rectangle([bx + 1, 12, bx + 3, 19], fill=BRASS_GLINT)
        d.rectangle([bx, 22, bx + 4, 26], fill=INK)
        d.rectangle([bx + 1, 23, bx + 3, 25], fill=(242, 86, 58, 255))

    draw_recessed_slot(d, 14, 31, w - 15, h - 5, fill_col=(14, 12, 14, 255), rim_col=BRASS_DARK, inner_hi=(42, 28, 26, 255))

    img.save(os.path.join(FISHING_UI, "ui_bite_banner.png"))
    print("saved ui_bite_banner.png", img.size)


def make_cast_aim():
    w, h = 48, 48
    img = new_canvas(w, h)
    d = ImageDraw.Draw(img)

    d.ellipse([3, 13, 44, 34], outline=(24, 42, 50, 190), width=2)
    d.ellipse([4, 14, 43, 33], outline=(228, 244, 246, 225), width=1)
    d.ellipse([11, 17, 36, 30], outline=(24, 42, 50, 200), width=2)
    d.ellipse([12, 18, 35, 29], outline=BRASS_GLINT, width=1)

    for pts in (((2, 23), (8, 24)), ((39, 23), (45, 24)), ((23, 11), (24, 15)), ((23, 32), (24, 36))):
        d.rectangle([pts[0][0], pts[0][1], pts[1][0], pts[1][1]], fill=INK)
    for x0, y0, x1, y1 in ((3, 23, 7, 24), (40, 23, 44, 24), (23, 12, 24, 14), (23, 33, 24, 35)):
        d.rectangle([x0, y0, x1, y1], fill=BRASS_GLINT)
    d.rectangle([22, 22, 25, 25], fill=INK)
    d.rectangle([23, 23, 24, 24], fill=(255, 110, 80, 255))

    img.save(os.path.join(FISHING_UI, "fx_cast_aim.png"))
    print("saved fx_cast_aim.png", img.size)


def make_world_bobber_and_bite():
    b = new_canvas(16, 16)
    d = ImageDraw.Draw(b)
    d.line([(7, 0), (8, 0)], fill=INK)
    d.rectangle([7, 1, 8, 3], fill=BRASS_LIGHT)
    d.point((6, 1), fill=INK)
    d.point((9, 1), fill=INK)
    d.point((6, 2), fill=INK)
    d.point((9, 2), fill=INK)
    rows = [
        (3, 5, 10, "red"),
        (4, 4, 11, "red"),
        (5, 3, 12, "red"),
        (6, 3, 12, "red"),
        (7, 3, 12, "gold"),
        (8, 3, 12, "cream"),
        (9, 4, 11, "cream"),
        (10, 4, 11, "cream"),
        (11, 5, 10, "cream"),
        (12, 6, 9, "dark"),
    ]
    for y, x0, x1, kind in rows:
        for x in range(x0, x1 + 1):
            if x == x0 or x == x1 or (y == 12):
                d.point((x, y), fill=INK)
                continue
            rel = (x - x0) / max(1, (x1 - x0))
            if kind == "red":
                col = (255, 148, 112, 255) if (rel < 0.3 and y in (4, 5)) else ((226, 56, 40, 255) if rel < 0.65 else (152, 28, 22, 255))
            elif kind == "gold":
                col = BRASS_GLINT if rel < 0.45 else BRASS_MID
            elif kind == "cream":
                col = (246, 238, 214, 255) if rel < 0.4 else ((218, 206, 176, 255) if rel < 0.72 else (164, 148, 118, 255))
            else:
                col = WOOD_DARK
            d.point((x, y), fill=col)
    d.line([(2, 13), (4, 13)], fill=(190, 235, 242, 220))
    d.line([(11, 13), (13, 13)], fill=(190, 235, 242, 220))
    d.line([(4, 14), (11, 14)], fill=(140, 205, 218, 195))
    b.save(os.path.join(PLACEHOLDERS, "obj_bobber.png"))
    print("saved obj_bobber.png", b.size)

    f = new_canvas(16, 24)
    fd = ImageDraw.Draw(f)
    fd.rectangle([5, 1, 10, 15], fill=INK)
    fd.rectangle([4, 2, 11, 13], fill=INK)
    fd.rectangle([5, 2, 10, 13], fill=(242, 162, 42, 255))
    fd.rectangle([6, 3, 9, 12], fill=(255, 222, 92, 255))
    fd.rectangle([6, 3, 7, 9], fill=(255, 248, 186, 255))
    fd.rectangle([5, 17, 10, 22], fill=INK)
    fd.rectangle([6, 18, 9, 21], fill=(238, 72, 48, 255))
    fd.rectangle([6, 18, 7, 19], fill=(255, 165, 120, 255))
    f.save(os.path.join(PLACEHOLDERS, "fx_bite.png"))
    print("saved fx_bite.png", f.size)


if __name__ == "__main__":
    make_fish_frame()
    make_fish_water()
    make_fish_zone()
    make_fish_danger()
    make_fish_bobber()
    make_fish_target()
    make_fish_progress()
    make_fish_reel_icon()
    make_cast_assets()
    make_bite_banner()
    make_cast_aim()
    make_world_bobber_and_bite()
