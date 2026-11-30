"""Текстуры карты мира из одной плоской картинки.

    python -I tools/export_unity_world_map.py tools/world_map_source.png unity/Assets/MythicalWars/Art/Map [папка для превью]

Затем меню «Mythical Wars/Rebuild art».

Маски снимаются по цвету, русла и точки заданы руками в пикселях исходника (1280x685).
Это грубая замена слоям от художника: в игру идут только чистовые слои.

Прямоугольники ниже замерены по исходнику: (x0, y0, x1, y1), x1 и y1 не включаются.
По ним раскладывается экран карты (WorldMapLayout): в сцене x * 1.5, y * 1.5 + 26.25.
"""
import sys
from PIL import Image, ImageDraw, ImageFilter
import numpy as np

# ---------- замеры: центральная панель ----------
PANEL = (377, 588, 857, 673)        # пергамент панели внутри рамки (заклёпки по углам — вне)
CAMP = (409, 591, 529, 671)         # миниатюра лагеря, 120x80 -> living_map_camp.png
PANEL_TITLE = (549, 593, 749, 609)  # «ТРЭНІРОВАЧНЫ ЛАГЕР», по чернилам
PANEL_LINE = (550, 615, 757, 629)   # «Тут пачынаіецца шлях дружынніка.», по чернилам
PANEL_STEPS = (548, 634, 621, 669)  # плашка со следом и «3»
PANEL_BUTTON = (657, 636, 829, 672)  # кнопка «ПАЧАЦЬ» с заклёпками, без тени
# что латается в living_map_frame.png: всё выше с запасом на сглаживание и тени, одной полосой во всю высоту —
# оставленные куски исходника между заплатками видны как столбы и пятна другой фактуры
PANEL_HOLES = [(405, 588, 834, 673)]
PANEL_CLEAN_COLS = [(534, 545), (835, 848)]  # столбцы чистого пергамента от края до края — профиль затемнения

# ---------- замеры: значки HUD ----------
HUD_MEDALLION = (27, 14, 131, 117)   # день и ночь
HUD_PORTRAIT = (20, 570, 129, 671)
HUD_CARDS = (147, 596, 234, 664)
HUD_BOOK = (239, 600, 345, 671)
HUD_CALENDAR = (889, 597, 949, 670)
HUD_HOURGLASS = (967, 600, 1009, 662)
HUD_TRACK = (1012, 621, 1180, 645)   # дорожка дней с огоньком
HUD_HELP = (1188, 603, 1246, 661)    # «?»

src_path, out = sys.argv[1], sys.argv[2]
dbg = sys.argv[3] if len(sys.argv) > 3 else None
src = np.asarray(Image.open(src_path).convert("RGB")).astype(float) / 255
H, W = src.shape[:2]
r, g, b = src[..., 0], src[..., 1], src[..., 2]
mx, mn = src.max(-1), src.min(-1)
sat = (mx - mn) / (mx + 1e-5)
yy, xx = np.mgrid[0:H, 0:W].astype(float)


def img(m):
    return Image.fromarray((np.clip(m, 0, 1) * 255).astype(np.uint8))


def arr(i):
    return np.asarray(i).astype(float) / 255


def blur(m, s):
    return arr(img(m).filter(ImageFilter.GaussianBlur(s)))


def grow(m, px):
    i = img(np.asarray(m, float))
    for _ in range(px):
        i = i.filter(ImageFilter.MaxFilter(3))
    return arr(i) > 0.5


def shrink(m, px):
    i = img(np.asarray(m, float))
    for _ in range(px):
        i = i.filter(ImageFilter.MinFilter(3))
    return arr(i) > 0.5


def close_blur(m, n, s):
    i = img(np.asarray(m, float))
    for _ in range(n):
        i = i.filter(ImageFilter.MaxFilter(5))
    for _ in range(n):
        i = i.filter(ImageFilter.MinFilter(5))
    return arr(i.filter(ImageFilter.GaussianBlur(s)))


def ellipse(cx, cy, rx, ry):
    return np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)


def membrane(values, hole, usable, iters=3000):
    """Гладко продолжает values внутрь hole от соседей из usable (уравнение Лапласа, Якоби)."""
    ys, xs = np.where(hole)
    y0, y1 = max(ys.min() - 2, 0), min(ys.max() + 3, H)
    x0, x1 = max(xs.min() - 2, 0), min(xs.max() + 3, W)
    v = values[y0:y1, x0:x1].copy()
    h = hole[y0:y1, x0:x1]
    known = usable[y0:y1, x0:x1] & ~h
    ok = (known | h).astype(float)
    v[h] = v[known].mean(0) if known.any() else 0
    for _ in range(iters):
        s = np.zeros_like(v)
        c = np.zeros(v.shape[:2])
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            k = np.roll(ok, (dy, dx), (0, 1))
            s += np.roll(v, (dy, dx), (0, 1)) * k[..., None]
            c += k
        v[h] = s[h] / np.maximum(c[h], 1)[:, None]
    res = values.copy()
    res[y0:y1, x0:x1][h] = v[h]
    return res


def component(mask, seeds):
    """Связная область mask, достижимая из seeds (8 соседей)."""
    res = np.zeros_like(mask)
    stack = [s for s in seeds if mask[s[1], s[0]]]
    while stack:
        x, y = stack.pop()
        if res[y, x] or not mask[y, x]:
            continue
        res[y, x] = True
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if 0 <= y + dy < H and 0 <= x + dx < W:
                    stack.append((x + dx, y + dy))
    return res


# ---------- область карты, вода, кроны, огни ----------
area = (xx > 18) & (xx < 1262) & (yy > 18) & (yy < 578)
area &= ~(((xx - 79) ** 2 + (yy - 65) ** 2) < 56 ** 2)
area &= ~((xx > 495) & (xx < 785) & (yy < 60))
area_soft = blur(area.astype(float), 1.5)

water_raw = ((b > r + 0.06) & (b >= g - 0.02) & (sat > 0.12)) & area
water = np.clip((close_blur(water_raw, 2, 1.5) - 0.35) * 2.5, 0, 1) * area
water *= 1 - np.clip(1.3 - ellipse(1103, 305, 22, 42), 0, 1)  # призрак русалки не «плывёт»

tree = (g > r + 0.01) & (g > b + 0.02) & (mx < 0.45) & (sat > 0.2) & area
trees = np.clip((close_blur(tree, 1, 2.5) - 0.25) * 2.2, 0, 1) * area * (1 - water)

# огни берутся по цвету, но только рядом с известными очагами и окнами: иначе «горят» стога и осенняя листва
BRAZIERS = [(166, 300), (150, 505), (459, 532), (661, 349), (968, 495), (1100, 354), (1116, 162), (682, 203)]
WINDOWS = [(120, 275), (147, 274), (132, 232), (121.5, 467.5), (505, 505), (955, 472), (1000, 487), (654, 332), (677, 330)]
near = np.zeros((H, W), bool)
for px, py in BRAZIERS:
    near |= ellipse(px, py, 15, 11) < 1
for px, py in WINDOWS:
    near |= ellipse(px, py, 9, 9) < 1
warm = (r > 0.8) & (g > 0.4) & (b < 0.4) & (sat > 0.55) & area & near
lights = np.clip(blur(warm.astype(float), 1.2) * 2.0, 0, 1)

# ---------- карта течения: русла ломаными по ходу воды, направление — смесь ближайших отрезков ----------
RIVERS = [
    ([(890, 45), (925, 70), (960, 100), (985, 130), (1000, 155), (1030, 185), (1005, 215)], 1.4),
    ([(1262, 250), (1150, 250), (1060, 240), (1000, 225)], 0.8),
    ([(1000, 225), (940, 205), (870, 180), (790, 150), (700, 135), (600, 130), (500, 120), (420, 105),
      (330, 80), (250, 55), (170, 30), (120, 15)], 1.0),
    ([(930, 225), (860, 260), (780, 290), (690, 300), (600, 300), (540, 305), (480, 275), (420, 235),
      (360, 215), (300, 205), (305, 160), (330, 115)], 0.7),
    ([(545, 305), (490, 335), (430, 365), (380, 395), (330, 420), (280, 440), (220, 465), (160, 485),
      (100, 500), (40, 505), (10, 508)], 1.1),
    ([(1262, 340), (1150, 320), (1060, 290), (1000, 250)], 0.25),
    ([(1262, 380), (1150, 370), (1050, 330), (980, 280)], 0.2),
]
acc = np.zeros((H, W, 2))
acc_s = np.zeros((H, W))
wsum = np.full((H, W), 1e-6)
for pts, spd in RIVERS:
    for (x0, y0), (x1, y1) in zip(pts[:-1], pts[1:]):
        dx, dy = x1 - x0, y1 - y0
        L = np.hypot(dx, dy)
        ux, uy = dx / L, dy / L
        tt = np.clip(((xx - x0) * ux + (yy - y0) * uy) / L, 0, 1)
        wt = np.exp(-((xx - (x0 + tt * dx)) ** 2 + (yy - (y0 + tt * dy)) ** 2) / (2 * 22.0 ** 2))
        acc[..., 0] += wt * ux
        acc[..., 1] += wt * uy
        acc_s += wt * spd
        wsum += wt
fv = acc / wsum[..., None]
fv /= np.maximum(np.linalg.norm(fv, axis=-1, keepdims=True), 1e-4)
# v текстуры смотрит вверх, y картинки — вниз
flow = np.dstack([fv[..., 0] * 0.5 + 0.5, -fv[..., 1] * 0.5 + 0.5, np.clip(acc_s / wsum / 1.5, 0, 1)])
flow[water <= 0.01] = [0.5, 0.5, 0]
# альфа карты течения: что не темнеет ночью (призрак русалки светится сам)
ghost = (b > 0.55) & (g > 0.5) & (b >= r + 0.05) & (ellipse(1103, 303, 27, 46) < 1)
keep = np.clip(blur(ghost.astype(float), 1.5) * 1.6, 0, 1)

bg = src.copy()

# ---------- корабль: вырезать, реку под ним залатать куском чистой воды ----------
SX0, SY0, SX1, SY1 = 340, 150, 391, 216
box = np.zeros((H, W), bool)
box[SY0:SY1, SX0:SX1] = True
ship = component((r > b + 0.03) & box, [(365, 185), (365, 203), (366, 162), (372, 205), (355, 204)])
ship = shrink(grow(ship, 1), 1)
hole = grow(ship, 3)
hole |= (xx > 346) & (xx < 390) & (yy > 204) & (yy < 228)  # отражение и канат под корпусом
hole = grow(hole, 1)
river = close_blur(water_raw, 4, 0.5) > 0.5  # блики на реке — тоже вода
clean = shrink(river, 4) & ~grow(hole, 3)
# Сплошного чистого куска реки такого размера на карте нет, поэтому дыра латается в несколько заходов:
# каждый раз берётся сдвиг, закрывающий больше всего оставшегося, и вшивается без шва.
left = hole.copy()
for _ in range(5):
    ring_mean = bg[grow(left, 4) & ~left & river].mean(0)
    best = None
    ly, lx = np.where(left)
    for dy in range(-200, 201, 2):
        for dx in range(-320, 321, 2):
            sy, sx = ly - dy, lx - dx  # откуда берётся каждый пиксель дыры
            if sy.min() < 0 or sx.min() < 0 or sy.max() >= H or sx.max() >= W:
                continue
            ok = clean[sy, sx]
            cover = ok.mean()
            if cover < 0.3:
                continue
            patch_mean = src[sy[ok], sx[ok]].mean(0)
            score = cover - 1.5 * np.abs(patch_mean - ring_mean).sum() - 0.0003 * np.hypot(dx, dy)
            if best is None or score > best[0]:
                best = (score, dy, dx, cover)
    if best is None:
        break
    print("ship patch", best)
    part = left & np.roll(clean, (best[1], best[2]), (0, 1))
    patch = np.roll(src, (best[1], best[2]), (0, 1))
    diff = membrane(bg - patch, part, river & ~left, 1500)
    bg[part] = np.clip(patch + diff, 0, 1)[part]
    left &= ~part
    if not left.any():
        break
if left.any():
    print("ship hole leftover px", left.sum())
    bg = membrane(bg, left, ~left, 600)
seam = grow(hole, 1) & ~shrink(hole, 1)
bg = np.where(seam[..., None], np.dstack([blur(bg[..., c], 0.6) for c in range(3)]), bg)
ship_rgba = np.dstack([src, blur(ship.astype(float), 0.6)])[SY0 - 2:SY1 + 2, SX0 - 2:SX1 + 2]
print("ship sprite", ship_rgba.shape[1], "x", ship_rgba.shape[0])

# ---------- глаза в урочище: закрасить, чтобы моргали отдельные спрайты ----------
EYES = [(1077.5, 75.3), (1100.0, 78.5), (1174.4, 74.8), (1144.3, 94.0)]
eye_hole = np.zeros((H, W), bool)
for ex, ey in EYES:
    eye_hole |= ellipse(ex, ey, 7.5, 4.0) < 1
bg = membrane(bg, eye_hole, ~eye_hole, 800)

# ---------- колесо мельницы: тёмная ниша вместо спиц, спицы — отдельный спрайт ----------
WCX, WCY, WRX, WRY = 72.1, 487.5, 15.3, 20.3
we = ellipse(WCX, WCY, WRX, WRY)
niche = np.clip((1 - we) * 6, 0, 1) * ~((mx > 0.62) & (b > r))  # пену водопада оставить
shade = np.array([0.105, 0.085, 0.075]) * (0.8 + 0.4 * np.clip((WCY - yy) / WRY * 0.5 + 0.5, 0, 1))[..., None]
bg = bg * (1 - niche[..., None]) + shade * niche[..., None]

K, S = 8, 64
C, R = S * K / 2, 30 * K
wheel = Image.new("L", (S * K, S * K), 0)
d = ImageDraw.Draw(wheel)
for i in range(12):
    a = i * np.pi / 6
    d.line([(C + np.cos(a) * 3 * K, C + np.sin(a) * 3 * K), (C + np.cos(a) * R, C + np.sin(a) * R)],
           fill=255, width=int(2.6 * K))
d.ellipse([C - R, C - R, C + R, C + R], outline=255, width=int(3.2 * K))
d.ellipse([C - 5.5 * K, C - 5.5 * K, C + 5.5 * K, C + 5.5 * K], fill=255)
wa = arr(wheel.resize((S, S), Image.LANCZOS))
grain = blur(np.random.default_rng(11).random((S, S)), 1.2)
grain = (grain - grain.min()) / (grain.max() - grain.min())
wy, wx = np.mgrid[0:S, 0:S]
wr = np.hypot(wx - S / 2 + 0.5, wy - S / 2 + 0.5)
wood = np.array([0.60, 0.47, 0.31])[None, None] * (0.78 + 0.4 * grain)[..., None]
wood = wood * (0.85 + 0.15 * np.clip(wr / 30, 0, 1))[..., None]
wood[wr < 3.2] *= 0.55  # ось
wheel_rgba = np.dstack([np.clip(wood, 0, 1), wa])

# ---------- рамка, HUD и таблички — поверх эффектов ----------
frame_a = 1 - area_soft
LABELS = [(62, 309, 201, 346), (582, 236, 693, 274), (581, 353, 752, 390), (1074, 174, 1246, 211),
          (1137, 308, 1227, 344), (65, 518, 194, 554), (438, 541, 584, 578), (904, 504, 1047, 541)]
paper = (r > g) & (g > b) & (r - b > 0.1) & (r - b < 0.5) & (mx > 0.45)
label_a = np.zeros((H, W))
for x0, y0, x1, y1 in LABELS:
    m = paper & (xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1)
    # бумага без тонких кусочков дороги, с залитыми буквами и тёмной каймой
    m = grow(shrink(m, 2), 2)
    m = shrink(grow(m, 6), 6)
    label_a = np.maximum(label_a, grow(m, 2))
label_a = blur(label_a, 0.7)

# ---------- птица: 4 кадра взмаха ----------
BW, BH, BK = 24, 16, 8  # кадр 24x16
sheet = Image.new("L", (BW * 4 * BK, BH * BK), 0)
d = ImageDraw.Draw(sheet)
for f, ang in enumerate([38, 12, -24, 8]):
    cx, cy = (f * BW + BW / 2) * BK, BH / 2 * BK
    for side in (-1, 1):
        a = np.radians(ang)
        pts = [(cx, cy)]
        for t in (0.5, 1.0):
            pts.append((cx + side * 10.5 * BK * t * np.cos(a * (0.6 + 0.6 * t)),
                        cy - 10.5 * BK * t * np.sin(a * (0.6 + 0.9 * t)) + 1.2 * BK * t * t))
        d.line(pts, fill=255, width=int(2.3 * BK), joint="curve")
    d.ellipse([cx - 2.0 * BK, cy - 1.6 * BK, cx + 2.0 * BK, cy + 1.6 * BK], fill=255)
bird_a = arr(sheet.resize((BW * 4, BH), Image.LANCZOS))
bird_rgba = np.dstack([np.full((BH, BW * 4, 3), 0.1), bird_a])

# ---------- центральная панель: чистый пергамент под живые надписи и кнопку, миниатюра — отдельно ----------
# Пергамент панели темнеет к верхнему и нижнему краю. Профиль этого затемнения снимается по чистым столбцам,
# дыры латаются membrane() без него и возвращают его обратно; сверху — мелкое зерно и пятна, как у пергамента.
px0, py0, px1, py1 = PANEL
frame_rgb = src.copy()
panel = (xx >= px0) & (xx < px1) & (yy >= py0) & (yy < py1)
panel_hole = np.zeros((H, W), bool)
for x0, y0, x1, y1 in PANEL_HOLES:
    panel_hole |= (xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1)
panel_hole &= panel
rows = slice(py0, py1)
mid = slice(605 - py0, 655 - py0)
prof = np.mean([src[rows, x0:x1].mean(1) / src[rows, x0:x1].mean(1)[mid].mean(0) for x0, x1 in PANEL_CLEAN_COLS], 0)
vig = np.ones((H, W, 3))
vig[rows] = prof[:, None, :]
flat = src / vig


def gauss(m, s, axes=(0, 1)):
    """Размытие без округления до 8 бит (blur() режет до 8 бит — для слабых перепадов мало)."""
    rad = int(3 * s) + 1
    k = np.exp(-np.arange(-rad, rad + 1) ** 2 / (2 * s * s))
    k /= k.sum()
    for ax in axes:
        m = np.apply_along_axis(np.convolve, ax, m, k, "same")
    return m


# края дыры (левый и правый столбцы) — по чистому пергаменту, размытому вдоль края:
# иначе зерно на границе тянется через всю заплатку полосами, а поперёк размывать нельзя — уйдёт затемнение у рамки
known = (panel & ~panel_hole).astype(float)
flat_soft = (np.dstack([gauss(flat[..., c] * known, 3, (0,)) for c in range(3)])
             / np.maximum(gauss(known, 3, (0,)), 1e-4)[..., None])
fill = membrane(flat_soft, panel_hole, panel, 8000)
rng = np.random.default_rng(17)


def noise(s):
    """Шум с размером зерна s px, среднее 0, разброс 1."""
    n = gauss(rng.random((H, W)), s)
    return (n - n.mean()) / n.std()


feather = blur(shrink(panel_hole, 2).astype(float), 1.5)
tex = 1 + feather * (0.008 * noise(0.7) + 0.02 * noise(5) + 0.012 * noise(14))
patched = np.clip(fill * vig * tex[..., None], 0, 1)
frame_rgb[panel_hole] = patched[panel_hole]
cx0, cy0, cx1, cy1 = CAMP
camp_rgb = src[cy0:cy1, cx0:cx1]

# ---------- частицы ----------
S = 64
y, x = np.mgrid[0:S, 0:S]
rr = np.hypot(x - S / 2 + 0.5, y - S / 2 + 0.5) / (S / 2)
glow_rgba = np.dstack([np.ones((S, S, 3)), np.clip(1 - rr, 0, 1) ** 2])
S = 128
y, x = np.mgrid[0:S, 0:S]
rr = np.hypot(x - S / 2 + 0.5, y - S / 2 + 0.5) / (S / 2)
nz = blur(np.random.default_rng(3).random((S, S)), 6)
nz = (nz - nz.min()) / (nz.max() - nz.min())
smoke_rgba = np.dstack([np.ones((S, S, 3)), np.clip(1 - rr, 0, 1) ** 1.5 * (0.55 + 0.45 * nz)])


def save(name, a):
    a = (np.clip(a, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(a, "RGBA" if a.shape[-1] == 4 else "RGB").save(f"{out}/{name}.png")


save("living_map", bg)
save("living_map_mask", np.dstack([water, trees, lights, area_soft]))
save("living_map_flow", np.dstack([flow, keep]))
save("living_map_ship", ship_rgba)
save("living_map_wheel", wheel_rgba)
save("living_map_frame", np.dstack([frame_rgb, frame_a]))
save("living_map_camp", camp_rgb)
save("living_map_labels", np.dstack([src, label_a]))
save("living_map_bird", bird_rgba)
save("living_map_glow", glow_rgba)
save("living_map_smoke", smoke_rgba)

if dbg:
    def zoom(a, box, k, name):
        i = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).crop(box)
        i.resize(((box[2] - box[0]) * k, (box[3] - box[1]) * k), Image.LANCZOS).save(f"{dbg}/{name}.png")

    def on_pink(rgba):
        pink = np.full(rgba.shape[:2] + (3,), [1, 0, 1.0])
        return pink * (1 - rgba[..., 3:]) + rgba[..., :3] * rgba[..., 3:]

    zoom(bg, (290, 110, 450, 240), 4, "dbg_ship_hole")
    zoom(bg, (20, 430, 140, 540), 6, "dbg_wheel")
    zoom(bg, (1040, 40, 1200, 130), 6, "dbg_eyes")
    zoom(on_pink(ship_rgba), (0, 0, ship_rgba.shape[1], ship_rgba.shape[0]), 8, "dbg_ship")
    ov = src * 0.45
    ov[..., 0] += label_a * 0.55
    ov[..., 2] += frame_a * 0.4
    zoom(ov, (40, 160, 780, 400), 2, "dbg_overlay")
    zoom(ov, (880, 160, 1260, 560), 2, "dbg_overlay2")
    sprites = np.full((64, 160, 3), [1, 0, 1.0])
    sprites[:, :64] = on_pink(wheel_rgba)
    sprites[24:40, 64:] = on_pink(bird_rgba)
    zoom(sprites, (0, 0, 160, 64), 6, "dbg_sprites")
    zoom(src, (360, 570, 870, 685), 3, "dbg_panel_before")
    zoom(frame_rgb, (360, 570, 870, 685), 3, "dbg_panel_after")
