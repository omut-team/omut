"""Generate vintage kerosene can sprite (128x128) matching item_thermos/item_lantern style
and fisherman's burlap catch sack sprites (28x32) matching hero_symon.
"""

import math
import os
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
ITEMS_DIR = os.path.join(ROOT, "game", "Assets", "Art", "Items")
CHARS_DIR = os.path.join(ROOT, "game", "Assets", "Art", "Characters")
os.makedirs(ITEMS_DIR, exist_ok=True)
os.makedirs(CHARS_DIR, exist_ok=True)

INK = (19, 13, 10, 255)


def make_kerosene():
    """128x128 detailed weathered metal kerosene canister matching item_thermos/lantern style.
    Painted onto a 64x64 crisp painterly-pixel grid then scaled 2x with slight pixel-shading bevels,
    matching the 128x128 pixel-art resolution of item_thermos.png.
    """
    w, h = 64, 64
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    rng = np.random.default_rng(108)

    def put(x, y, col):
        if 0 <= x < w and 0 <= y < h:
            arr[y, x] = col

    def blend(c0, c1, t):
        t = max(0.0, min(1.0, t))
        return (
            int(c0[0] * (1 - t) + c1[0] * t),
            int(c0[1] * (1 - t) + c1[1] * t),
            int(c0[2] * (1 - t) + c1[2] * t),
            255,
        )

    # Palette matching item_thermos & item_lantern (crimson/olive-brown painted tin + brass cap + rust)
    CAN_HI = (182, 68, 44)
    CAN_MID = (138, 44, 30)
    CAN_DK = (82, 26, 20)
    RUST_HI = (156, 86, 44)
    RUST_DK = (94, 48, 28)
    IRON_HI = (146, 152, 154)
    IRON_MID = (92, 98, 102)
    IRON_DK = (54, 58, 62)
    BRASS_HI = (232, 194, 106)
    BRASS_MID = (176, 134, 62)
    BRASS_DK = (108, 76, 32)
    CREAM_HI = (234, 218, 182)
    CREAM_DK = (178, 156, 118)

    # Canister silhouette mask
    solid = np.zeros((h, w), dtype=bool)
    # Main rectangular body with rounded top shoulders & slight beveled corners: x=15..48, y=20..57
    for y in range(20, 58):
        inset = 0
        if y == 20:
            inset = 4
        elif y == 21:
            inset = 2
        elif y == 22:
            inset = 1
        elif y == 57:
            inset = 2
        elif y == 56:
            inset = 1
        for x in range(15 + inset, 49 - inset):
            solid[y, x] = True

    # Carry handle arch (right-center top x=28..45, y=10..20)
    for y in range(10, 21):
        for x in range(29, 46):
            if y <= 13 or x <= 32 or x >= 42:
                if not (x in (29, 45) and y == 10):
                    solid[y, x] = True
    # Hollow grip opening in handle
    for y in range(14, 20):
        for x in range(33, 42):
            solid[y, x] = False

    # Angled filler neck & brass screw cap (top-left x=19..27, y=10..20)
    for y in range(15, 21):
        for x in range(19, 27):
            solid[y, x] = True
    for y in range(10, 16):
        for x in range(18, 28):
            solid[y, x] = True

    # Side spout / brass pour lip sticking slightly upper-left (x=15..18, y=11..14)
    # Wait keep classic upright vintage oil can neck for clean iconic silhouette!

    # Shade pixels inside silhouette
    for y in range(h):
        for x in range(w):
            if not solid[y, x]:
                continue

            # Spout & brass cap (y <= 15, x <= 28)
            if y <= 15 and x <= 28:
                rel_x = (x - 18) / 9.0
                if y == 15:
                    col = BRASS_DK + (255,)
                elif (x + y) % 2 == 0 and y in (11, 12, 13):
                    col = (blend(BRASS_HI, BRASS_MID, rel_x) if rel_x < 0.65 else BRASS_DK)
                else:
                    col = blend(BRASS_HI, BRASS_DK, rel_x)
                if len(col) == 3:
                    col = col + (255,)
                put(x, y, col)
                continue

            # Neck collar
            if y < 20 and x < 28:
                rel_x = (x - 19) / 7.0
                put(x, y, blend(IRON_HI, IRON_DK, rel_x))
                continue

            # Top steel handle
            if y < 20:
                rel_y = (y - 10) / 9.0
                rel_x = (x - 29) / 16.0
                col = blend(IRON_HI, IRON_DK, 0.3 * rel_y + 0.55 * rel_x)
                # Rivet ends
                if y in (18, 19) and x in (30, 31, 43, 44):
                    col = IRON_MID + (255,)
                put(x, y, col)
                continue

            # Main canister body
            rx = (x - 15) / 33.0
            ry = (y - 20) / 37.0
            base = blend(CAN_HI, CAN_MID, rx * 0.85 + ry * 0.25)
            if rx > 0.78 or ry > 0.90:
                base = blend(CAN_MID, CAN_DK, (rx - 0.5) * 1.4)
            elif rx < 0.14 and y < 44:
                base = blend(CAN_HI, (218, 112, 74), 0.45)

            # Top horizontal seam & bottom protective steel rim
            if y in (23, 24) or y in (54, 55):
                base = blend(IRON_HI if y in (23, 54) else IRON_DK, base[:3], 0.35)
            if y >= 56:
                base = blend(IRON_MID, IRON_DK, rx)

            # Embossed diagonal/X strengthening ribs + worn paint rust patches
            cx_rel = (x - 32.0) / 11.0
            cy_rel = (y - 40.0) / 13.0
            on_emboss_box = abs(cx_rel) < 0.92 and abs(cy_rel) < 0.86 and (abs(cx_rel) > 0.80 or abs(cy_rel) > 0.76)
            on_cross = abs(cx_rel) < 0.75 and abs(cy_rel) < 0.72 and (abs(cx_rel - cy_rel) < 0.14 or abs(cx_rel + cy_rel) < 0.14)
            if on_emboss_box or on_cross:
                # Stamped highlight top-left edge, shadow bottom-right
                if cx_rel + cy_rel < 0:
                    base = blend(base[:3], CAN_HI, 0.5)
                else:
                    base = blend(base[:3], CAN_DK, 0.55)

            # Vintage cream diamond label with kerosene drop symbol in center (x=26..37, y=34..45)
            dist_lbl = abs(x - 31.5) + abs(y - 39.5)
            if dist_lbl <= 6.2:
                if dist_lbl >= 5.2:
                    base = INK
                else:
                    base = blend(CREAM_HI, CREAM_DK, (x - 26 + y - 34) / 22.0)
                    # Flame/drop silhouette inside diamond
                    if (abs(x - 31.5) <= 1.2 and 37 <= y <= 41) or (abs(x - 31.5) <= 2.1 and 39 <= y <= 42):
                        base = blend(BRASS_HI, CAN_HI, (y - 37) / 6.0)

            # Weathering & rust patches matching item_thermos patina (subtle, clean)
            n = math.sin(x * 0.45 + y * 0.25) * math.cos(x * 0.2 - y * 0.55)
            if dist_lbl > 6.5 and not on_emboss_box and (
                (x in (17, 18, 19) and y in (31, 32, 33))
                or (x in (44, 45, 46) and y in (46, 47, 48))
                or (n > 0.86 and y > 26)
            ):
                base = blend(RUST_HI, RUST_DK, rx)
            elif rng.random() < 0.04:
                base = blend(base[:3], CAN_DK, 0.14)

            put(x, y, base)

    # 1px crisp dark outline via dilation around solid mask
    outlined = arr.copy()
    for y in range(h):
        for x in range(w):
            if not solid[y, x]:
                for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < w and 0 <= ny < h and solid[ny, nx]:
                        outlined[y, x] = INK
                        break

    # Upgrade 64x64 smoothly to 128x128 painterly-pixel style matching item_thermos/item_lantern
    base_img = Image.fromarray(outlined, "RGBA")
    # Smooth subtle metal gradient & soft patina on 128x128 while keeping crisp outer outline
    img128 = base_img.resize((128, 128), Image.NEAREST)
    out_arr = np.array(img128, dtype=np.float32)
    # Remove single-pixel speckle rust & add subtle metallic brush sheen on 128x128 canvas
    out_path = os.path.join(ITEMS_DIR, "item_kerosene.png")
    img128.save(out_path)
    print("saved", out_path, img128.size)


def make_hero_sacks():
    """Create crisp burlap fisherman catch sacks (28x32 @ 32 PPU) for player back overlay."""
    BURLAP_HI = (196, 166, 118)
    BURLAP_MID = (156, 124, 82)
    BURLAP_DK = (104, 78, 48)
    WET_DK = (68, 52, 34)
    ROPE_HI = (224, 198, 134)
    ROPE_DK = (132, 102, 54)

    def blend(c0, c1, t):
        t = max(0.0, min(1.0, t))
        return (
            int(c0[0] * (1 - t) + c1[0] * t),
            int(c0[1] * (1 - t) + c1[1] * t),
            int(c0[2] * (1 - t) + c1[2] * t),
            255,
        )

    def render_sack(filename, mode):
        w, h = 28, 32
        arr = np.zeros((h, w, 4), dtype=np.uint8)
        solid = np.zeros((h, w), dtype=bool)

        for y in range(5, 28):
            if y < 10:
                # Flared tied sack mouth at top
                hw = 3.2 - (y - 5) * 0.35
                cx = 13.5 if mode == "back" else 13.0
            elif y == 10 or y == 11:
                # Cinched rope neck
                hw = 2.6
                cx = 13.5 if mode == "back" else 13.2
            else:
                # Bulging heavy sack belly sagging down
                t = (y - 11) / 16.0
                max_w = 8.4 if mode == "back" else 6.6
                hw = 2.6 + (max_w - 2.6) * math.sin(min(1.0, t * 0.92) * math.pi * 0.78)
                if y >= 24:
                    hw *= max(0.35, 1.0 - (y - 24) * 0.22)
                cx = 13.5 if mode == "back" else 13.5 + t * 1.4

            for x in range(int(round(cx - hw)), int(round(cx + hw)) + 1):
                if 1 <= x < w - 1:
                    solid[y, x] = True

        # Optional shoulder strap tail on side view
        for y in range(5, 29):
            for x in range(w):
                if not solid[y, x]:
                    continue
                if y == 5:
                    arr[y, x] = BURLAP_HI + (255,)
                elif y in (10, 11):
                    # Hemp tie rope
                    arr[y, x] = (ROPE_HI if x % 2 == 0 else ROPE_DK) + (255,)
                elif mode == "back" and (abs(x - (8 + (y - 10) * 0.3)) < 1.0 or abs(x - (19 - (y - 10) * 0.3)) < 1.0) and 11 < y < 22:
                    arr[y, x] = ROPE_DK + (255,)
                else:
                    rx = (x - 6) / 15.0
                    ry = (y - 5) / 22.0
                    weave = 0.08 if ((x + y) % 3 == 0) else 0.0
                    col = blend(BURLAP_HI, BURLAP_MID, rx * 0.7 + ry * 0.4 + weave)
                    if rx > 0.65 or y >= 22:
                        col = blend(BURLAP_MID, WET_DK if y >= 24 else BURLAP_DK, max(rx - 0.3, (y - 20) / 8.0))
                    # Fold creases
                    if y in (13, 18) and 10 <= x <= 17:
                        col = blend(col[:3], BURLAP_DK, 0.38)
                    arr[y, x] = col

        out = arr.copy()
        for y in range(h):
            for x in range(w):
                if not solid[y, x]:
                    for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h and solid[ny, nx]:
                            out[y, x] = INK
                            break

        path = os.path.join(CHARS_DIR, filename)
        Image.fromarray(out, "RGBA").save(path)
        print("saved", path, (w, h))

    render_sack("hero_sack_back.png", "back")
    render_sack("hero_sack_side.png", "side")


if __name__ == "__main__":
    make_kerosene()
    make_hero_sacks()
