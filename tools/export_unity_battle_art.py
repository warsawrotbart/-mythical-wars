#!/usr/bin/env python3
"""Builds unity/Assets/MythicalWars/Art from the approved web art.

Card faces and board portraits are drawn by the web renderer, so they come from the browser:
  1. py -3 tools/export_unity_battle_art.py --serve <folder>      receives the pictures
  2. open http://127.0.0.1:8000/index.html (mw-local), run tools/export_unity_card_faces.js in its console
  3. py -3 tools/export_unity_battle_art.py --faces <folder>      writes Art/Cards and Art/Portraits
Board, clock and hero pictures (needs the unpacked battlefield-v02):
  py -3 tools/export_unity_battle_art.py --board
"""
from __future__ import annotations
import argparse, http.server, re
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'unity/Assets/MythicalWars/Art'
FIELD = ROOT / 'battlefield-v02'
HEROES = ROOT / 'assets/hero-art-v2.1K'


def save(image: Image.Image, name: str, palette: bool = True):
    path = ART / name
    path.parent.mkdir(parents=True, exist_ok=True)
    size = tuple(side + -side % 4 for side in image.size)  # block compression needs multiples of 4
    if size != image.size:
        image = image.convert('RGBA').resize(size, Image.LANCZOS)
    if palette:
        image = image.convert('RGBA').quantize(256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.FLOYDSTEINBERG)
    image.save(path, optimize=True)


def faces(folder: Path):
    for path in sorted((folder / 'textless').glob('*.png')):
        save(Image.open(path).convert('RGBA').resize((400, 600), Image.LANCZOS), f'CardTemplates/{path.stem}.png')
    for path in sorted((folder / 'full').glob('*.png')):
        save(Image.open(path).convert('RGBA').resize((400, 600), Image.LANCZOS), f'Cards/{path.stem}.png')
    for path in sorted((folder / 'board').glob('*.png')):
        save(Image.open(path).convert('RGBA'), f'Portraits/{path.stem}.png')


def disc(image: Image.Image, size: int, focus: float = .5) -> Image.Image:
    """Round cut of the largest square; focus 0 keeps the top, .5 the middle."""
    side = min(image.size)
    left, top = (image.width - side) // 2, int((image.height - side) * focus)
    square = image.convert('RGBA').crop((left, top, left + side, top + side)).resize((size, size), Image.LANCZOS)
    mask = Image.new('L', (size * 4, size * 4), 0)
    ImageDraw.Draw(mask).ellipse((4, 4, size * 4 - 5, size * 4 - 5), fill=255)
    square.putalpha(ImageChops.multiply(square.getchannel('A'), mask.resize((size, size), Image.LANCZOS)))
    return square


def glow(size, shape, inset: int, blur: int) -> Image.Image:
    """White soft outline, tinted in Unity."""
    outer = Image.new('L', size, 0)
    draw = ImageDraw.Draw(outer)
    box = (inset, inset, size[0] - inset - 1, size[1] - inset - 1)
    draw.ellipse(box, fill=255) if shape == 'oval' else draw.rounded_rectangle(box, 22, fill=255)
    image = Image.new('RGBA', size, (255, 255, 255, 0))
    image.putalpha(outer.filter(ImageFilter.GaussianBlur(blur)))
    return image


def grade(image: Image.Image, saturation: float, light: float) -> Image.Image:
    """The grim palette of the Unity version; the web art stays as it is."""
    image = image.convert('RGBA')
    alpha = image.getchannel('A')
    color = ImageEnhance.Brightness(ImageEnhance.Color(image.convert('RGB')).enhance(saturation)).enhance(light)
    color.putalpha(alpha)
    return color


def vignette(image: Image.Image, strength: float) -> Image.Image:
    """Darkens the edges."""
    size = image.size
    mask = Image.new('L', (size[0] // 8, size[1] // 8), 0)
    ImageDraw.Draw(mask).ellipse((mask.width * .02, -mask.height * .05, mask.width * .98, mask.height * 1.05), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(22)).resize(size, Image.LANCZOS)
    dark = ImageEnhance.Brightness(image).enhance(1 - strength)
    return Image.composite(image, dark, mask)


BRONZE, SHADE, LEATHER = (150, 118, 72, 255), (70, 54, 34, 255), (24, 20, 18, 255)


def rhombus(draw: ImageDraw.ImageDraw, x: float, y: float, w: float, h: float, **kw):
    draw.polygon([(x, y - h), (x + w, y), (x, y + h), (x - w, y)], **kw)


def card_back() -> Image.Image:
    """Dark leather, bronze lines and the sown-field rhombus."""
    image = Image.new('RGBA', (1024, 1536), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((16, 16, 1008, 1520), 40, fill=LEATHER, outline=BRONZE, width=14)
    draw.rounded_rectangle((64, 64, 960, 1472), 18, outline=SHADE, width=6)
    draw.rounded_rectangle((88, 88, 936, 1448), 10, outline=(110, 86, 52, 255), width=5)
    for y in (170, 1366):
        for x in range(162, 900, 100):
            rhombus(draw, x, y, 34, 34, outline=SHADE, width=6)
    for side, width in ((1, 14), (.84, 5)):
        rhombus(draw, 512, 768, 300 * side, 440 * side, outline=BRONZE if side == 1 else SHADE, width=width)
    draw.line((362, 548, 662, 988), fill=(120, 94, 58, 255), width=9)
    draw.line((662, 548, 362, 988), fill=(120, 94, 58, 255), width=9)
    for x, y in ((512, 548), (512, 988), (362, 768), (662, 768)):
        rhombus(draw, x, y, 38, 54, fill=(98, 26, 22, 255), outline=BRONZE, width=6)
    return vignette(image, .35).resize((256, 384), Image.LANCZOS)


def frame() -> Image.Image:
    """Double line with notched corners, sliced and tinted in Unity."""
    size, scale = 96, 4
    image = Image.new('RGBA', (size * scale, size * scale), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    last = size * scale - 1
    draw.rectangle((4, 4, last - 4, last - 4), outline=(255, 255, 255, 255), width=8)
    draw.rectangle((24, 24, last - 24, last - 24), outline=(120, 120, 120, 255), width=4)
    for x in (14, last - 14):
        for y in (14, last - 14):
            rhombus(draw, x, y, 26, 26, fill=LEATHER, outline=(255, 255, 255, 255), width=6)
    return image.resize((size, size), Image.LANCZOS)


def board():
    for name, source in {'field_day': 'ART-01_arena_day.webp', 'field_night': 'ART-02_arena_night.webp'}.items():
        path = ART / f'Board/{name}.jpg'
        path.parent.mkdir(parents=True, exist_ok=True)
        picture = grade(Image.open(FIELD / 'board_assets' / source), .5, .56 if 'day' in name else .72)
        vignette(picture.convert('RGB'), .55).save(path, quality=92)
    for name, source in {
        'divider': 'board_assets/ART-04_arena_divider.png', 'mana_empty': 'board_assets/ART-13_mana_empty.png',
        'mana_full': 'board_assets/ART-13_mana_full.png', 'end_turn': 'board_assets/ART-18_end_turn_idle.png',
        'end_turn_hover': 'board_assets/ART-18_end_turn_hover.png', 'end_turn_off': 'board_assets/ART-18_end_turn_disabled.png',
        'deck': 'board_assets/ART-19_deck_stand.png', 'clock_frame': 'clock_assets/ART-15_clock_frame_v2.png',
        'clock_day': 'clock_assets/ART-16_clock_day_dial_v2.png', 'clock_night': 'clock_assets/ART-16_clock_night_dial_v2.png',
        'clock_pointer': 'clock_assets/ART-17_clock_pointer.png', 'sun': 'clock_assets/ART-15_clock_day_marker_on_v2.png',
        'moon': 'clock_assets/ART-15_clock_night_marker_on_v2.png', 'hero_frame': 'hero/layers/hero_frame.png',
        'health': 'hero/layers/hero_hp.png', 'armor': 'hero/layers/hero_armor.png', 'attack': 'hero/layers/weapon_attack.png',
        'durability': 'hero/layers/weapon_durability.png', 'cost': 'hero/layers/power_cost.png',
        'weapon_frame': 'hero/layers/weapon_frame.png', 'power_frame': 'hero/layers/power_frame_day.png',
    }.items():
        saturation, light = (.4, .62) if name.startswith('end_turn') else (.6, .72) if name == 'health' else (.7, .85)
        save(grade(Image.open(FIELD / source), saturation, light), f'Board/{name}.png', palette=False)
    for name, source, focus in (
        ('warrior_day', HEROES / 'warrior_day_test.webp', .1), ('warrior_night', HEROES / 'warrior_night_test.webp', .1),
        ('warlock', HEROES / 'warlock_keeper_test.webp', .1), ('necromancer', HEROES / 'necro_portrait_test_v01.png', .1),
        ('power_necromancer_day', HEROES / 'necro_power_day_test_v01.png', .5),
        ('power_necromancer_night', HEROES / 'necro_power_night_test_v01.png', .5),
        ('power_warlock', HEROES / 'warlock_ability_void_test.webp', .5),
    ):
        image = Image.open(source)
        if 'power_necromancer' in name:  # the source holds its own frame and gem
            w, h = image.size
            image = image.crop((int(w * .24), int(h * .28), int(w * .76), int(h * .80)))
        save(disc(image, 320, focus), f'Heroes/{name}.png')
    for name in ('power_art_day', 'power_art_night'):
        image = Image.open(FIELD / f'hero/layers/{name}.png').convert('RGBA')
        save(disc(image.crop(image.getbbox()), 320), f'Heroes/{name.replace("art", "warrior")}.png')
    save(glow((304, 352), 'oval', 24, 10), 'Board/glow_oval.png', palette=False)
    save(glow((320, 480), 'card', 24, 10), 'Board/glow_card.png', palette=False)
    save(glow((256, 256), 'oval', 24, 10), 'Board/glow_round.png', palette=False)
    save(card_back(), 'Board/card_back.png')
    save(disc(Image.new('RGBA', (256, 256), (255, 255, 255, 255)), 256), 'Board/disc.png', palette=False)
    for name, source in {'necromancer': HEROES / 'necro_portrait_test_v01.png', 'rider': ROOT / 'test-art/CHR-028.webp',
                         'prince': ROOT / 'test-art/NCR-014.webp'}.items():
        path = ART / f'Menu/{name}.jpg'
        path.parent.mkdir(parents=True, exist_ok=True)
        grade(ImageOps.fit(Image.open(source), (1080, 1080), Image.LANCZOS, centering=(.5, .15)), .75, .85).convert('RGB').save(path, quality=90)
    save(frame(), 'Board/frame.png', palette=False)
    panel = Image.new('RGBA', (96, 96), (0, 0, 0, 0))
    ImageDraw.Draw(panel).rounded_rectangle((1, 1, 94, 94), 4, fill=(255, 255, 255, 255))
    save(panel, 'Board/panel.png', palette=False)


class Receiver(http.server.BaseHTTPRequestHandler):
    folder = Path('.')

    def headers_out(self, code):
        self.send_response(code)
        self.send_header('Access-Control-Allow-Origin', 'http://127.0.0.1:8000')
        self.send_header('Access-Control-Allow-Headers', '*')
        self.end_headers()

    def do_OPTIONS(self):
        self.headers_out(204)

    def do_POST(self):
        name = self.path.strip('/')
        if not re.fullmatch(r'(full|board|textless)/[A-Z]{3}-\d{3}\.png', name):
            return self.headers_out(400)
        path = self.folder / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(self.rfile.read(int(self.headers['Content-Length'])))
        self.headers_out(200)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--serve', type=Path)
    parser.add_argument('--faces', type=Path)
    parser.add_argument('--board', action='store_true')
    args = parser.parse_args()
    if args.serve:
        Receiver.folder = args.serve
        http.server.ThreadingHTTPServer(('127.0.0.1', 8765), Receiver).serve_forever()
    if args.faces:
        faces(args.faces)
    if args.board:
        board()
