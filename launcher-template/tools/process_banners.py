from pathlib import Path
from PIL import Image, ImageDraw

art = Path(r"C:\Users\Ricky Saputra\.gemini\antigravity\brain\b77deb81-80c2-4560-814b-1abbe347f5ed")
games = Path(r"D:\2. Kerjaan AI\PS 1 NATIVE\Games")

mapping = [
    ("01_bakusou_*.jpg", "Bakusou Kyoudai Eternal Wings", (30, 144, 255)),
    ("02_bugs_taz_*.jpg", "Bugs Bunny & Taz - Time Busters", (255, 108, 40)),
    ("03_bugs_lost_*.jpg", "Bugs Bunny - Lost in Time", (255, 138, 0)),
    ("04_chicken_run_*.jpg", "Chicken Run", (238, 174, 38)),
    ("05_crash1_*.jpg", "Crash Bandicoot", (255, 106, 24)),
    ("06_crash3_*.jpg", "Crash Bandicoot - Warped", (245, 92, 34)),
    ("warp_room_banner_*.jpg", "Crash Bandicoot 2 - Cortex Strikes Back", (255, 118, 24)),
    ("tropical_cosmic_arena_banner_*.jpg", "Crash Bash", (250, 148, 22)),
    ("cyber_arena_banner_*.jpg", "Digimon Rumble Arena", (255, 128, 0)),
    ("garden_jungle_banner_*.jpg", "Disney-Pixar A Bug's Life", (52, 206, 98)),
    ("toy_space_banner_*.jpg", "Disney-Pixar Toy Story 2 - Buzz Lightyear to the Rescue!", (46, 162, 255)),
    ("london_banner_*.jpg", "Disney's 102 Dalmatians - Puppies to the Rescue", (236, 72, 92)),
    ("hawaiian_alien_banner_*.jpg", "Disney's Lilo & Stitch", (0, 184, 244)),
    ("valley_farm_banner_*.jpg", "Harvest Moon - Back to Nature", (66, 204, 118)),
    ("retro_cyberspace_banner_*.jpg", "Scooby-Doo and the Cyber Chase", (46, 212, 152)),
]

ok = 0
for pat, folder, accent in mapping:
    hits = sorted(art.glob(pat))
    if not hits:
        print("MISS:", pat)
        continue
    src = Image.open(hits[-1]).convert("RGBA").resize((1344, 756), Image.Resampling.LANCZOS)
    w, h = src.size
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    fade_w = int(w * 0.56)
    for x in range(fade_w):
        t = 1.0 - (x / float(fade_w))
        draw.line([(x, 0), (x, h)], fill=(11, 15, 26, int(195 * (t ** 1.45))))
    out_dir = games / folder / "game"
    out_dir.mkdir(parents=True, exist_ok=True)
    Image.alpha_composite(src, overlay).convert("RGB").save(out_dir / "banner.jpg", "JPEG", quality=92, optimize=True)

    cx = int(w * 0.36)
    cw = min(h, w - cx)
    sq = src.crop((cx, 0, cx + cw, cw)).resize((256, 256), Image.Resampling.LANCZOS)
    mask = Image.new("L", (256, 256), 0)
    ImageDraw.Draw(mask).rounded_rectangle((4, 4, 251, 251), radius=46, fill=255)
    ico = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    ico.paste(sq, (0, 0), mask)
    d = ImageDraw.Draw(ico)
    d.rounded_rectangle((4, 4, 251, 251), radius=46, outline=(*accent, 255), width=8)
    d.rounded_rectangle((10, 10, 245, 245), radius=40, outline=(255, 255, 255, 115), width=2)
    ico.save(out_dir / "icon.png", "PNG", optimize=True)
    ico.save(out_dir / "icon.ico", "ICO", sizes=[(256,256),(128,128),(64,64),(48,48),(32,32),(16,16)])
    print("OK:", folder)
    ok += 1
print(f"PROCESSED {ok}/15 games")
