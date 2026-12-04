# -*- coding: utf-8 -*-
"""Generate demo.gif: a scripted animation of SlashOne tidying desktop icons.

Renders at 2x and downsamples for anti-aliasing. No text is drawn, so the
same GIF works for both the Chinese and English halves of the README.
"""
import os
import math
import random
from PIL import Image, ImageDraw, ImageFilter

W, H = 720, 405
S = 2                      # supersample factor
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "demo.gif")

NAVY = (30, 58, 110)
MINT = (110, 231, 215)
INK = (28, 38, 52)


def px(v):
    return int(round(v * S))


def box(b):
    return tuple(px(v) for v in b)


# ---------------------------------------------------------------- wallpaper
def make_wallpaper():
    w, h = px(W), px(H)
    small = Image.new("RGB", (2, 2))
    small.putpixel((0, 0), (16, 36, 61))
    small.putpixel((1, 0), (37, 87, 120))
    small.putpixel((0, 1), (12, 27, 46))
    small.putpixel((1, 1), (24, 66, 90))
    im = small.resize((w, h), Image.BICUBIC).convert("RGBA")

    # soft mint glow, bottom left
    glow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dg = ImageDraw.Draw(glow)
    dg.ellipse(box((-160, 250, 340, 700)), fill=(110, 231, 215, 46))
    glow = glow.filter(ImageFilter.GaussianBlur(px(70)))
    im = Image.alpha_composite(im, glow)

    # soft blue highlight, top right
    glow2 = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dg2 = ImageDraw.Draw(glow2)
    dg2.ellipse(box((400, -220, 900, 220)), fill=(120, 190, 235, 40))
    glow2 = glow2.filter(ImageFilter.GaussianBlur(px(80)))
    im = Image.alpha_composite(im, glow2)

    # vignette
    vig = Image.new("L", (w, h), 0)
    ImageDraw.Draw(vig).ellipse(box((-260, -180, W + 260, H + 180)), fill=255)
    vig = vig.filter(ImageFilter.GaussianBlur(px(90)))
    alpha = vig.point(lambda v: int((255 - v) * 0.42))
    shade = Image.new("RGBA", (w, h), (4, 12, 22, 255))
    shade.putalpha(alpha)
    im = Image.alpha_composite(im, shade)
    return im


# -------------------------------------------------------------------- icons
def _shadow(size):
    sh = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle(
        (size * 0.19, size * 0.26, size * 0.82, size * 0.85),
        radius=size * 0.12, fill=(0, 0, 0, 80))
    return sh.filter(ImageFilter.GaussianBlur(size * 0.055))


def _base(size):
    return Image.new("RGBA", (size, size), (0, 0, 0, 0))


def icon_folder(size=128):
    s = size
    layer = _base(s)
    d = ImageDraw.Draw(layer)
    d.rounded_rectangle((22, 34, 68, 50), radius=5, fill=(200, 137, 40))
    d.rounded_rectangle((22, 42, 106, 100), radius=9, fill=(226, 160, 48))
    d.rounded_rectangle((22, 56, 106, 100), radius=9, fill=(247, 195, 88))
    d.rounded_rectangle((30, 62, 98, 66), radius=2, fill=(255, 220, 140))
    return Image.alpha_composite(_shadow(s), layer)


def _page(d, size, tint=(248, 250, 253), edge=(211, 221, 233)):
    pts = [(30, 26), (86, 26), (102, 42), (102, 102), (30, 102)]
    d.polygon(pts, fill=tint)
    d.polygon([(86, 26), (102, 42), (86, 42)], fill=edge)
    d.line([(30, 26), (86, 26)], fill=(255, 255, 255), width=1)


def icon_doc(size=128):
    layer = _base(size)
    d = ImageDraw.Draw(layer)
    _page(d, size)
    d.rounded_rectangle((42, 54, 90, 59), radius=2, fill=(76, 134, 198))
    d.rounded_rectangle((42, 70, 84, 75), radius=2, fill=(190, 202, 216))
    d.rounded_rectangle((42, 84, 72, 89), radius=2, fill=(190, 202, 216))
    return Image.alpha_composite(_shadow(size), layer)


def icon_image(size=128):
    layer = _base(size)
    d = ImageDraw.Draw(layer)
    _page(d, size)
    d.ellipse((42, 46, 58, 62), fill=(242, 201, 76))
    d.polygon([(38, 96), (60, 64), (78, 88), (88, 76), (100, 96)], fill=(79, 169, 143))
    return Image.alpha_composite(_shadow(size), layer)


def icon_zip(size=128):
    layer = _base(size)
    d = ImageDraw.Draw(layer)
    _page(d, size, tint=(252, 245, 231), edge=(226, 210, 180))
    d.rounded_rectangle((30, 26, 102, 40), radius=0, fill=(236, 182, 84))
    for y in range(46, 96, 12):
        d.rounded_rectangle((60, y, 72, y + 7), radius=1, fill=(176, 148, 108))
    d.rounded_rectangle((56, 92, 76, 104), radius=3, fill=(160, 132, 94))
    return Image.alpha_composite(_shadow(size), layer)


def icon_app(size=128):
    layer = _base(size)
    d = ImageDraw.Draw(layer)
    d.rounded_rectangle((24, 30, 104, 102), radius=15, fill=(62, 123, 184))
    d.rounded_rectangle((34, 42, 94, 92), radius=6, fill=(234, 242, 250))
    d.rounded_rectangle((34, 42, 94, 56), radius=6, fill=(44, 92, 143))
    d.rounded_rectangle((34, 56, 94, 58), radius=0, fill=(44, 92, 143))
    d.rounded_rectangle((42, 66, 62, 84), radius=3, fill=(110, 231, 215))
    d.rounded_rectangle((68, 66, 86, 74), radius=2, fill=(174, 190, 208))
    d.rounded_rectangle((68, 78, 86, 84), radius=2, fill=(202, 214, 228))
    return Image.alpha_composite(_shadow(size), layer)


ICON_FACTORY = {
    "doc": icon_doc,
    "img": icon_image,
    "zip": icon_zip,
    "app": icon_app,
    "folder": icon_folder,
}

# logical icon size on screen
TILE = 52

CAT_COLOR = {
    "doc": (96, 154, 222),
    "img": (104, 199, 168),
    "zip": (236, 182, 84),
    "app": (110, 231, 215),
}


# ---------------------------------------------------------------- geometry
CARDS = [
    ("doc", (40, 52, 350, 182)),
    ("img", (370, 52, 680, 182)),
    ("zip", (40, 198, 350, 328)),
    ("app", (370, 198, 680, 328)),
]

PANEL = (270, 344, 450, 390)
BRAND = (284, 351, 316, 383)
BTN1 = (366, 351, 398, 383)
BTN2 = (404, 351, 436, 383)
BTN1_C = (382, 367)
BTN2_C = (420, 367)

CURSOR_START = (648, 296)


def tidy_slots(card, n=4):
    """Icon centres inside a card."""
    x0, y0, x1, y1 = card
    cw = x1 - x0
    gap = 18
    total = TILE * n + gap * (n - 1)
    left = x0 + (cw - total) / 2 + TILE / 2
    cy = y0 + 80
    return [(left + i * (TILE + gap), cy) for i in range(n)]


def build_scatter():
    rnd = random.Random(11)
    slots = []
    for kind, card in CARDS:
        for p in tidy_slots(card):
            slots.append((kind, p))
    pts = []
    tries = 0
    while len(pts) < len(slots) and tries < 8000:
        tries += 1
        x = rnd.uniform(66, W - 66)
        y = rnd.uniform(50, 302)
        if any((x - a) ** 2 + (y - b) ** 2 < 76 ** 2 for a, b in pts):
            continue
        pts.append((x, y))
    out = []
    for i, (kind, target) in enumerate(slots):
        x, y = pts[i]
        out.append({
            "kind": kind,
            "messy": (x, y),
            "target": target,
            "angle": rnd.uniform(-13, 13),
            "delay": (i % 3) * 0.06,
        })
    return out


ITEMS = build_scatter()
TILES = {k: f() for k, f in ICON_FACTORY.items()}


# ------------------------------------------------------------------- easing
def ease_out(u):
    return 1 - (1 - u) ** 3


def ease_in_out(u):
    return u * u * (3 - 2 * u)


def lerp(a, b, u):
    return a + (b - a) * u


# ------------------------------------------------------------------ drawing
def paste_icon(im, base, center, angle, scale):
    size = int(round(px(TILE) * scale))
    t = base
    if abs(angle) > 0.4:
        t = base.rotate(angle, resample=Image.BICUBIC, expand=True)
    if t.size[0] != size:
        t = t.resize((size, size), Image.LANCZOS)
    cx, cy = px(center[0]), px(center[1])
    im.alpha_composite(t, (cx - size // 2, cy - size // 2))


def draw_cards(im, alpha):
    if alpha <= 0:
        return
    ov = Image.new("RGBA", im.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    for kind, card in CARDS:
        col = CAT_COLOR[kind]
        d.rounded_rectangle(
            box(card), radius=px(16),
            fill=(9, 21, 37, int(76 * alpha)),
            outline=col + (int(165 * alpha),), width=px(1.5))
        # category chip plus a short label bar
        cx0, cy0 = card[0] + 16, card[1] + 14
        d.rounded_rectangle((px(cx0), px(cy0), px(cx0 + 15), px(cy0 + 15)),
                            radius=px(4), fill=col + (int(235 * alpha),))
        d.rounded_rectangle((px(cx0 + 22), px(cy0 + 5), px(cx0 + 66), px(cy0 + 10)),
                            radius=px(2), fill=(255, 255, 255, int(74 * alpha)))
    im.alpha_composite(ov)


def draw_panel(im, pressed=None, active=None):
    x0, y0, x1, y1 = PANEL
    shadow = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle(
        (px(x0), px(y0 + 4), px(x1), px(y1 + 8)), radius=px(18), fill=(0, 0, 0, 90))
    shadow = shadow.filter(ImageFilter.GaussianBlur(px(9)))
    im.alpha_composite(shadow)

    ov = Image.new("RGBA", im.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    d.rounded_rectangle(box(PANEL), radius=px(18), fill=(248, 251, 255, 238))
    d.rounded_rectangle(box(PANEL), radius=px(18), outline=(255, 255, 255, 120), width=px(1))

    # brand mark
    bx0, by0, bx1, by1 = BRAND
    d.rounded_rectangle(box(BRAND), radius=px(8), fill=NAVY)
    d.line([(px(bx0 + 22), px(by0 + 7)), (px(bx0 + 11), px(by1 - 7))],
           fill=MINT, width=px(4))

    for idx, (btn, active_flag) in enumerate([(BTN1, active == 1), (BTN2, active == 2)]):
        pressed_this = pressed == idx + 1
        fill = (226, 238, 248) if not active_flag else MINT
        if pressed_this:
            fill = (206, 222, 238) if not active_flag else (74, 205, 190)
        d.rounded_rectangle(box(btn), radius=px(7), fill=fill)
        cx = (btn[0] + btn[2]) / 2
        cy = (btn[1] + btn[3]) / 2 + (1 if pressed_this else 0)
        if idx == 0:
            # 2x2 grid glyph
            for gx in (-5, 1):
                for gy in (-5, 1):
                    d.rounded_rectangle(
                        (px(cx + gx), px(cy + gy), px(cx + gx + 4.6), px(cy + gy + 4.6)),
                        radius=px(1.2),
                        fill=(34, 64, 110) if not active_flag else (16, 52, 92))
        else:
            # restore glyph: arc + arrow head
            d.arc([px(cx - 6.4), px(cy - 6.4), px(cx + 6.4), px(cy + 6.4)],
                  start=40, end=330, fill=(34, 64, 110) if not active_flag else (16, 52, 92),
                  width=px(2))
            d.polygon([(px(cx + 6.6), px(cy - 7.6)), (px(cx + 9.6), px(cy - 1.2)),
                       (px(cx + 3.6), px(cy - 1.6))], fill=(34, 64, 110) if not active_flag else (16, 52, 92))
    im.alpha_composite(ov)


CURSOR_PTS = [(0, 0), (0, 15.6), (4.2, 11.9), (6.7, 17.4), (9.3, 16.2),
              (6.9, 11.0), (11.6, 11.0)]


def draw_cursor(im, pos, click=0.0):
    if click > 0:
        ov = Image.new("RGBA", im.size, (0, 0, 0, 0))
        d = ImageDraw.Draw(ov)
        r = px(9 + 16 * click)
        cx, cy = px(pos[0]), px(pos[1])
        a = int(150 * (1 - click))
        d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=(110, 231, 215, a), width=px(2))
        im.alpha_composite(ov)

    s = S * 1.05
    pts = [(px(pos[0]) + int(x * s), px(pos[1]) + int(y * s)) for x, y in CURSOR_PTS]
    ov = Image.new("RGBA", im.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    d.polygon(pts, fill=(255, 255, 255, 255))
    d.line(pts + [pts[0]], fill=(24, 30, 40, 255), width=px(1.1) * 2, joint="curve")
    im.alpha_composite(ov)


# ------------------------------------------------------------------- frames
def render(messy_u, card_alpha, cursor, pressed=0, active=0, click=0.0):
    """messy_u: 0 = fully scattered, 1 = fully tidied."""
    im = WALL.copy()
    draw_cards(im, card_alpha)

    order = sorted(ITEMS, key=lambda it: it["messy"][1] if messy_u < 0.5 else it["target"][1])
    for it in order:
        u = messy_u
        if 0 < u < 1:
            local = (u - it["delay"]) / (1 - 0.06 * 2)
            local = max(0.0, min(1.0, local))
            e = ease_out(local)
        else:
            e = u
        mx, my = it["messy"]
        tx, ty = it["target"]
        pos = (lerp(mx, tx, e), lerp(my, ty, e))
        angle = it["angle"] * (1 - e)
        # small lift while moving
        moving = 0 < u < 1
        lift = 1.0 + (0.10 * math.sin(math.pi * e) if moving else 0.0)
        paste_icon(im, TILES[it["kind"]], pos, angle, lift)

    draw_panel(im, pressed=pressed, active=active)
    draw_cursor(im, cursor, click)
    return im.resize((W, H), Image.LANCZOS)


def build():
    frames, durations = [], []

    def add(im, ms):
        frames.append(im.convert("RGB"))
        durations.append(ms)

    # 1. messy desktop holds
    add(render(0, 0, CURSOR_START), 700)

    def move(p0, p1, n, frames_ms, pressed=0, active=0):
        for i in range(1, n + 1):
            u = ease_in_out(i / n)
            add(render(0, 0, (lerp(p0[0], p1[0], u), lerp(p0[1], p1[1], u)),
                       pressed=pressed, active=active), frames_ms)

    # 2. cursor to the tidy button
    move(CURSOR_START, BTN1_C, 9, 34)

    # 3. press and release
    add(render(0, 0, BTN1_C, pressed=1, click=0.30), 55)
    add(render(0, 0, BTN1_C, pressed=1, click=0.65), 55)
    add(render(0, 0, BTN1_C, pressed=1, click=1.00), 45)

    # 4. cards fade in, icons fly to their regions
    N = 20
    for i in range(1, N + 1):
        u = i / N
        ca = min(1.0, u / 0.45)
        add(render(ease_out(u), ca, BTN1_C, active=1), 46)

    # 5. tidied holds
    add(render(1, 1, (604, 244), active=1), 1500)

    # 6. cursor to the restore button
    start = (604, 244)
    for i in range(1, 10):
        u = ease_in_out(i / 9)
        add(render(1, 1, (lerp(start[0], BTN2_C[0], u), lerp(start[1], BTN2_C[1], u)),
                   active=1), 32)

    # 7. press restore
    add(render(1, 1, BTN2_C, pressed=2, active=1, click=0.30), 55)
    add(render(1, 1, BTN2_C, pressed=2, active=1, click=0.70), 55)

    # 8. icons fly back, cards fade out
    N2 = 18
    for i in range(1, N2 + 1):
        u = i / N2
        add(render(1 - ease_in_out(u), max(0.0, 1 - u / 0.5), BTN2_C,
                   pressed=2 if u < 0.2 else 0, active=1 if u < 0.6 else 0), 44)

    # 9. cursor drifts home so the loop is seamless
    home0 = (BTN2_C[0] - 8, BTN2_C[1] - 26)
    for i in range(1, 7):
        u = ease_in_out(i / 6)
        add(render(0, 0, (lerp(home0[0], CURSOR_START[0], u),
                          lerp(home0[1], CURSOR_START[1], u))), 40)

    # 10. final hold, identical to the opening frame
    add(render(0, 0, CURSOR_START), 700)

    return frames, durations


if __name__ == "__main__":
    WALL = make_wallpaper()
    frames, durations = build()
    pal_frames = []
    for f in frames:
        pal_frames.append(f.quantize(colors=96, method=Image.MEDIANCUT, dither=Image.NONE))

    frames[0].save(
        OUT, save_all=True, append_images=pal_frames[1:],
        duration=durations, loop=0, optimize=True, disposal=1,
    )
    print("frames:", len(frames), "duration:", sum(durations), "ms")
    print("size:", os.path.getsize(OUT) / 1024 / 1024, "MB", "->", os.path.abspath(OUT))
