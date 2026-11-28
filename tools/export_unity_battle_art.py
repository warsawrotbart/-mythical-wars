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
from PIL import Image, ImageChops, ImageDraw, ImageFilter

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


def card_back() -> Image.Image:
    image = Image.new('RGBA', (1024, 1536), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((24, 24, 1000, 1512), 70, fill=(20, 34, 48, 255), outline=(176, 128, 62, 255), width=22)
    draw.rounded_rectangle((74, 74, 950, 1462), 48, outline=(92, 70, 40, 255), width=8)
    for radius in range(60, 460, 80):
        draw.ellipse((512 - radius, 768 - radius, 512 + radius, 768 + radius), outline=(176, 128, 62, 255), width=10)
    draw.polygon([(512, 430), (640, 768), (512, 1106), (384, 768)], fill=(120, 30, 40, 255), outline=(214, 170, 96, 255))
    return image.resize((256, 384), Image.LANCZOS)


def board():
    for name, source in {'field_day': 'ART-01_arena_day.webp', 'field_night': 'ART-02_arena_night.webp'}.items():
        path = ART / f'Board/{name}.jpg'
        path.parent.mkdir(parents=True, exist_ok=True)
        Image.open(FIELD / 'board_assets' / source).convert('RGB').save(path, quality=92)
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
        save(Image.open(FIELD / source), f'Board/{name}.png', palette=False)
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
    panel = Image.new('RGBA', (96, 96), (0, 0, 0, 0))
    ImageDraw.Draw(panel).rounded_rectangle((2, 2, 93, 93), 20, fill=(255, 255, 255, 255))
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
        if not re.fullmatch(r'(full|board)/[A-Z]{3}-\d{3}\.png', name):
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
