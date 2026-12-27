#!/usr/bin/env python3
"""Batch-generate cinematic 1344x756 banners & multi-size icon.ico for all 23 PS1 Native games
using the local SD WebUI Forge API (http://127.0.0.1:7860)."""

from __future__ import annotations

import base64
import io
import json
import sys
import time
import urllib.request
from pathlib import Path

from PIL import Image, ImageDraw, ImageOps

API = "http://127.0.0.1:7860"
GAMES_DIR = Path(r"D:\2. Kerjaan AI\PS 1 NATIVE\Games")
NEGATIVE = (
    "text, logo, watermark, typography, letters, words, ui, hud, border, frame, "
    "blurry, lowres, deformed, ugly, bad anatomy, cropped, signature, monochrome"
)

# (folder_name, accent_rgb, prompt)
GAMES = [
    ("Bakusou Kyoudai Eternal Wings", (30, 144, 255),
     "cinematic anime-realistic mini 4WD toy race car speeding with electric blue and crimson glowing trails on a futuristic elevated circuit track at night, sparks flying, dramatic lighting, dark moody empty left side, ultra detailed digital art, no text"),
    ("Bugs Bunny - Lost in Time", (255, 138, 0),
     "cinematic 3D fantasy adventure scene of a glowing golden swirling time portal clock in an ancient stone temple courtyard, flying golden clocks and warm amber light rays, dark shadowed left side, stylized game key art, no text"),
    ("Bugs Bunny & Taz - Time Busters", (255, 108, 40),
     "cinematic 3D adventure scene of two ancient magical hourglass portals swirling with orange fire and violet lightning inside a medieval castle ruin, vibrant volumetric lighting, dark empty left side, epic game art, no text"),
    ("Chicken Run", (238, 174, 38),
     "cinematic stop-motion inspired farm courtyard at dramatic sunset, wooden barn, searchlight beams sweeping across misty sky, warm golden amber glow, coiled rope and blueprint ladder, dark shadowed left side, ultra detailed, no text"),
    ("Crash Bandicoot", (255, 106, 24),
     "cinematic tropical jungle island ruin at sunset, glowing orange wooden crates and golden spinning fruit floating near ancient tiki temple totems, lush green palms, volcanic mountain in distance, dark shadowed left side, game key art, no text"),
    ("Crash Bandicoot - Warped", (245, 92, 34),
     "cinematic time-twister futuristic stone chamber connecting ancient Egyptian pyramids and medieval castle portals, glowing orange and golden warp vortex, sparks and embers, dark moody left side, epic video game concept art, no text"),
    ("Crash Bandicoot 2 - Cortex Strikes Back", (255, 118, 24),
     "cinematic high-tech space warp room overlooking snowy mountain peaks and lush jungle, glowing cyan power crystals floating above metallic floor plates, warm orange rim lighting, dark shadowed left side, game key art, no text"),
    ("Crash Bash", (250, 148, 22),
     "cinematic glowing tropical floating battle arena suspended in starry cosmic sky, purple and amber mystical energy beams colliding, sparkling golden trophies, vibrant neon rim light, dark empty left side, game key art, no text"),
    ("Digimon Rumble Arena", (255, 128, 0),
     "cinematic digital cyber battle arena floating inside a glowing blue matrix sky, orange fire energy colliding with electric cyan lightning shockwave on hexagonal platform, dramatic volumetric fog, dark shadowed left side, game art, no text"),
    ("Disney-Pixar A Bug's Life", (52, 206, 98),
     "cinematic macro-scale lush sunlit garden jungle seen from tiny insect perspective, giant dewdrops on emerald leaves, warm golden sunbeams piercing through clover canopy, vibrant Pixar-like lighting, dark shadowed left side, no text"),
    ("Disney-Pixar Toy Story 2 - Buzz Lightyear to the Rescue!", (46, 162, 255),
     "cinematic vibrant suburban bedroom and futuristic toy space station at sunset, glowing blue laser beams and golden starlight floating around miniature wooden blocks and toy rocket ship, warm lighting, dark left side, no text"),
    ("Disney's 102 Dalmatians - Puppies to the Rescue", (236, 72, 92),
     "cinematic cozy rainy London cobblestone street at twilight with glowing warm streetlamps, red telephone booth, Big Ben silhouette in mist, playful spotted silhouettes near park gate, dramatic crimson-blue palette, dark left side, no text"),
    ("Disney's Donald Duck - Goin' Quackers", (36, 144, 255),
     "cinematic whimsical magical forest canyon with glowing blue portals, floating golden stars, distant haunted mansion silhouette under dramatic sunset sky, vibrant stylized adventure game art, dark shadowed left side, no text"),
    ("Disney's Lilo & Stitch", (0, 184, 244),
     "cinematic tropical Hawaiian beach at starry twilight, glowing bioluminescent cyan ocean waves, palm trees framing a distant glowing pink-blue alien spaceship hovering over volcano, lush vivid art, dark shadowed left side, no text"),
    ("Harvest Moon - Back to Nature", (66, 204, 118),
     "cinematic cozy idyllic valley farm at golden hour sunrise, wooden farmhouse with glowing warm windows, rolling green fields, blooming sunflowers, clear stream and distant misty mountains, peaceful Ghibli-inspired game art, dark left side, no text"),
    ("Hugo 2", (56, 194, 128),
     "cinematic magical misty European forest railway winding toward a snowy mountain peak at twilight, glowing emerald lanterns, wooden mine cart tracks, whimsical fantasy adventure art, dark shadowed left side, no text"),
    ("Looney Tunes - Sheep Raider", (232, 164, 46),
     "cinematic desert red-rock canyon at golden sunset, grassy cliff ledges, fluffy white sheep grazing near a glowing catapult gadget, dramatic warm clouds and deep shadows, stylized cartoon-3D game art, dark shadowed left side, no text"),
    ("Mickey's Wild Adventure", (238, 68, 68),
     "cinematic magical filmstrip portal blending vintage sepia steamboat river into vivid crimson and gold enchanted castle world, glowing sparkles and floating movie reels, epic nostalgia game art, dark shadowed left side, no text"),
    ("Pac-Man World - 20th Anniversary", (255, 204, 24),
     "cinematic glowing golden floating island paradise with neon blue checkered pathways, glowing yellow energy pellets trailing toward a whimsical haunted castle in the distance, vibrant sunset sky, dark shadowed left side, no text"),
    ("Pepsiman", (24, 124, 255),
     "cinematic sunlit American coastal city street with flying metallic soda cans and splashing icy blue liquid wave streaking past billboards and sports cars, high-speed motion blur, electric blue and crimson glow, dark left side, no text"),
    ("Scooby-Doo and the Cyber Chase", (46, 212, 152),
     "cinematic glowing retro cyberspace digital highway made of neon emerald and purple grid lines, floating holographic computer cubes, electric lightning arcs, spooky futuristic atmosphere, dark shadowed left side, game art, no text"),
    ("Tomba!", (255, 68, 142),
     "cinematic lush vibrant fantasy jungle island with floating stone ruins, cascading turquoise waterfalls, glowing pink cherry blossoms and warm golden sunset beams, whimsical Japanese adventure RPG key art, dark shadowed left side, no text"),
    ("Tomba! 2 - The Evil Swine Return", (255, 82, 148),
     "cinematic vivid sky-island village over clouds with wooden windmills, sparkling waterfall, glowing pink and cyan magic lanterns under dramatic twilight sky, epic stylized adventure game key art, dark shadowed left side, no text"),
]


def wait_ready(timeout_s: int = 180) -> bool:
    t0 = time.time()
    while time.time() - t0 < timeout_s:
        try:
            with urllib.request.urlopen(f"{API}/sdapi/v1/progress", timeout=5) as r:
                if r.status == 200:
                    return True
        except Exception:
            pass
        time.sleep(2)
    return False


def txt2img(prompt: str) -> bytes:
    payload = {
        "prompt": prompt,
        "negative_prompt": NEGATIVE,
        "width": 1344,
        "height": 756,
        "steps": 24,
        "cfg_scale": 5.5,
        "sampler_name": "DPM++ 2M Karras",
        "batch_size": 1,
        "seed": -1,
    }
    req = urllib.request.Request(
        f"{API}/sdapi/v1/txt2img",
        data=json.dumps(payload).encode("utf-8"),
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=300) as resp:
        data = json.loads(resp.read().decode("utf-8"))
    return base64.b64decode(data["images"][0].split(",", 1)[-1])


def save_banner_and_icon(raw_bytes: bytes, game_dir: Path, accent: tuple[int, int, int]) -> None:
    game_dir.mkdir(parents=True, exist_ok=True)
    src = Image.open(io.BytesIO(raw_bytes)).convert("RGBA")

    # 1. Banner JPG with smooth dark left fade
    w, h = src.size
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    fade_w = int(w * 0.58)
    for x in range(fade_w):
        t = 1.0 - (x / float(fade_w))
        alpha = int(210 * (t ** 1.45))
        draw.line([(x, 0), (x, h)], fill=(11, 15, 26, alpha))
    banner = Image.alpha_composite(src, overlay).convert("RGB")
    banner.save(game_dir / "banner.jpg", format="JPEG", quality=92, optimize=True)

    # 2. Icon ICO cropped from focal right-center region with rounded accent border
    crop_x = int(w * 0.34)
    crop_w = min(h, w - crop_x)
    crop_box = (crop_x, 0, crop_x + crop_w, crop_w)
    sq = src.crop(crop_box).resize((256, 256), Image.Resampling.LANCZOS)

    mask = Image.new("L", (256, 256), 0)
    mdraw = ImageDraw.Draw(mask)
    mdraw.rounded_rectangle((4, 4, 251, 251), radius=46, fill=255)

    icon_img = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    icon_img.paste(sq, (0, 0), mask)
    idraw = ImageDraw.Draw(icon_img)
    idraw.rounded_rectangle((4, 4, 251, 251), radius=46, outline=(*accent, 255), width=8)
    idraw.rounded_rectangle((10, 10, 245, 245), radius=40, outline=(255, 255, 255, 110), width=2)

    icon_img.save(game_dir / "icon.png", format="PNG", optimize=True)
    icon_img.save(
        game_dir / "icon.ico",
        format="ICO",
        sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)],
    )


def main() -> int:
    print("Waiting for SD WebUI Forge API at", API, "...", flush=True)
    if not wait_ready(240):
        print("ERROR: Forge API did not become ready in time.", file=sys.stderr)
        return 1
    print("Forge API READY!", flush=True)

    done = 0
    for idx, (folder, accent, prompt) in enumerate(GAMES, 1):
        out_dir = GAMES_DIR / folder / "game"
        if (out_dir / "banner.jpg").is_file() and (out_dir / "icon.ico").is_file():
            print(f"[{idx:02d}/23] SKIP (exists): {folder}", flush=True)
            done += 1
            continue
        t0 = time.time()
        print(f"[{idx:02d}/23] Generating: {folder} ...", flush=True)
        try:
            raw = txt2img(prompt)
            save_banner_and_icon(raw, out_dir, accent)
            print(f"[{idx:02d}/23] OK ({time.time()-t0:.1f}s): {folder}", flush=True)
            done += 1
        except Exception as exc:
            print(f"[{idx:02d}/23] FAIL: {folder} -> {exc}", flush=True)

    print(f"DONE: {done}/23 games have banner.jpg + icon.ico", flush=True)
    return 0 if done == len(GAMES) else 1


if __name__ == "__main__":
    raise SystemExit(main())
