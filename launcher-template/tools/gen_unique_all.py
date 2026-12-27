#!/usr/bin/env python3
"""Generate 23 UNIQUE banners (1344x756) AND 23 COMPLETELY DIFFERENT emblem icons (512x512 -> 256px PNG/ICO)
using the right local SDXL model per game genre in SD WebUI Forge:
  - Animagine XL 3.1 for Japanese anime / stylized RPG titles
  - DreamShaper XL Turbo v2.1 for 3D cartoon / platformer / adventure titles
"""

from __future__ import annotations

import base64
import io
import json
import sys
import time
import urllib.request
from pathlib import Path

from PIL import Image, ImageDraw

API = "http://127.0.0.1:7860"
GAMES_DIR = Path(r"D:\2. Kerjaan AI\PS 1 NATIVE\Games")

MODEL_ANIME = "animagine-xl-3.1.safetensors"
MODEL_TURBO = "DreamShaperXL_Turbo_v2_1.safetensors"

NEG_BANNER = (
    "text, logo, watermark, typography, letters, words, signature, ui, hud, "
    "border, frame, blurry, lowres, deformed, ugly, bad anatomy, coca cola"
)
NEG_ICON = (
    "text, letters, words, watermark, signature, blurry, lowres, wide shot, "
    "cropped, messy background, human face, deformed"
)

# (folder, model, accent_rgb, banner_prompt, icon_prompt)
GAMES = [
    ("Bakusou Kyoudai Eternal Wings", MODEL_ANIME, (30, 144, 255),
     "masterpiece, best quality, anime key visual, futuristic night mini 4WD racing circuit, sleek blue-and-red aerodynamic toy race cars streaking with electric cyan and crimson speed trails, sparks, dramatic sky, dark empty left side, no text",
     "masterpiece, best quality, centered game icon emblem, glowing metallic blue and crimson winged wheel crest with electric sparks, dark navy circular background, sharp vector-like anime gloss, no text"),
    ("Bugs Bunny & Taz - Time Busters", MODEL_TURBO, (255, 108, 40),
     "stylized 3D animated adventure key art, medieval castle hall with two giant swirling magical hourglass portals crackling with orange fire and violet lightning, volumetric light rays, dark shadowed left side, rich vibrant colors, no text",
     "centered 3D game icon emblem, ornate golden glowing hourglass split between fiery orange flame and violet lightning energy, dark indigo radial backdrop, crisp glossy toy-like lighting, no text"),
    ("Bugs Bunny - Lost in Time", MODEL_TURBO, (255, 138, 0),
     "stylized 3D fantasy adventure key art, glowing golden swirling time machine clockwork portal in an ancient sunlit stone temple courtyard, floating gears and warm amber beams, dark shadowed left side, vibrant colors, no text",
     "centered 3D game icon emblem, shiny brass antique pocket watch swirling with golden time energy vortex and gears, dark deep blue backdrop, glossy stylized lighting, no text"),
    ("Chicken Run", MODEL_TURBO, (238, 174, 38),
     "claymation stop-motion inspired cinematic sunset farm courtyard, wooden barn with glowing warm windows, sweeping watchtower searchlights across amber mist, coiled rope and blueprint ladder, dark shadowed left side, no text",
     "centered 3D game icon emblem, stylized golden rooster wing badge with riveted metal aviators goggles and wooden gear frame, warm dark brown backdrop, crisp lighting, no text"),
    ("Crash Bandicoot", MODEL_TURBO, (255, 106, 24),
     "stylized 3D platformer key art, lush tropical jungle island ruin at golden sunset, glowing orange wooden crates and spinning golden apples near ancient carved tiki statues and volcanic peak, dark shadowed left side, vivid colors, no text",
     "centered 3D game icon emblem, glossy carved orange wooden tiki mask glowing with emerald eyes and golden feathers, vibrant jungle dark green backdrop, crisp stylized lighting, no text"),
    ("Crash Bandicoot - Warped", MODEL_TURBO, (245, 92, 34),
     "stylized 3D game key art, futuristic circular stone time-twister warp chamber revealing ancient Egyptian pyramids and a medieval castle through glowing orange-gold vortex portals, sparks and embers, dark left side, no text",
     "centered 3D game icon emblem, glowing golden and cyan ringed time-warp portal vortex gem framed by ancient bronze compass arcs, dark obsidian backdrop, sharp glossy render, no text"),
    ("Crash Bandicoot 2 - Cortex Strikes Back", MODEL_TURBO, (255, 118, 24),
     "stylized 3D sci-fi platformer key art, high-tech metallic warp chamber with glowing cyan power crystals hovering over energy rings overlooking snowy peaks and jungle waterfall, orange rim light, dark left side, no text",
     "centered 3D game icon emblem, radiant faceted electric cyan power crystal shard radiating blue energy sparkles inside a bronze hexagonal rim, dark navy backdrop, glossy 3D render, no text"),
    ("Crash Bash", MODEL_TURBO, (250, 148, 22),
     "stylized 3D party game key art, glowing tropical floating battle arena suspended in starry cosmic nebula sky, purple and amber mystical energy beams colliding, sparkling golden trophies, waterfalls, dark left side, no text",
     "centered 3D game icon emblem, gleaming golden champion trophy cup surrounded by swirling purple and fiery orange energy lightning, dark cosmic backdrop, crisp glossy render, no text"),
    ("Digimon Rumble Arena", MODEL_ANIME, (255, 128, 0),
     "masterpiece, best quality, anime cyber battle arena floating inside a glowing blue digital matrix sky, blazing orange flame colliding with electric cyan lightning shockwave on hexagonal platform, volumetric fog, dark left side, no text",
     "masterpiece, best quality, centered game icon emblem, futuristic glowing orange-and-cyan digital crest core with metallic hexagonal circuit rings and energy sparks, dark matrix backdrop, no text"),
    ("Disney-Pixar A Bug's Life", MODEL_TURBO, (52, 206, 98),
     "stylized 3D animated movie key art, macro-scale lush sunlit garden jungle from tiny insect view, giant glistening dewdrops on emerald clover leaves, warm golden sunbeams piercing canopy, vivid green palette, dark left side, no text",
     "centered 3D game icon emblem, sparkling crystal dewdrop resting on a vibrant emerald four-leaf clover with tiny golden fireflies, dark forest green backdrop, glossy lighting, no text"),
    ("Disney-Pixar Toy Story 2 - Buzz Lightyear to the Rescue!", MODEL_TURBO, (46, 162, 255),
     "stylized 3D animated adventure key art, warm sunset suburban bedroom blended with miniature toy space station, wooden blocks, launching toy rocket ship, glowing blue laser beams and golden starlight, dark left side, no text",
     "centered 3D game icon emblem, glossy silver-white space ranger wing crest with emerald green and purple cosmic star emblem, deep midnight blue backdrop, crisp 3D render, no text"),
    ("Disney's 102 Dalmatians - Puppies to the Rescue", MODEL_TURBO, (236, 72, 92),
     "stylized 3D cozy twilight London cobblestone street in light rain, glowing warm gas streetlamps, iconic red telephone booth, Big Ben tower in crimson-blue mist, ornate iron park gate, dark left side, no text",
     "centered 3D game icon emblem, cute glossy red-and-gold jeweled puppy collar tag with white-and-black spotted paw print crest, dark royal navy backdrop, sharp lighting, no text"),
    ("Disney's Donald Duck - Goin' Quackers", MODEL_TURBO, (36, 144, 255),
     "stylized 3D whimsical fantasy canyon with glowing blue magic portals, floating golden stars, distant spooky castle silhouette under dramatic warm sunset sky, rich vivid adventure art, dark left side, no text",
     "centered 3D game icon emblem, royal blue sailor ribbon badge framing a radiant golden magic star and glowing cyan lightning bolt, dark indigo backdrop, crisp glossy render, no text"),
    ("Disney's Lilo & Stitch", MODEL_TURBO, (0, 184, 244),
     "stylized 3D tropical Hawaiian beach at starry twilight, glowing bioluminescent cyan ocean waves, swaying palm silhouettes framing a glowing pink-blue alien starship hovering over a volcano, dark left side, no text",
     "centered 3D game icon emblem, glowing neon cyan hibiscus flower wrapped inside a sleek pink-and-silver futuristic alien energy ring, dark starry ocean backdrop, glossy 3D render, no text"),
    ("Harvest Moon - Back to Nature", MODEL_ANIME, (66, 204, 118),
     "masterpiece, best quality, cozy Ghibli-inspired anime valley farm at golden sunrise, charming wooden farmhouse with glowing windows, blooming sunflower fields, sparkling river stream, misty mountains, dark left side, no text",
     "masterpiece, best quality, centered anime game icon emblem, cheerful golden sunflower and glossy red ripe strawberry resting inside a rustic wooden heart wreath, warm dark green backdrop, no text"),
    ("Hugo 2", MODEL_TURBO, (56, 194, 128),
     "stylized 3D fantasy adventure key art, misty Nordic forest railway winding toward a snowy mountain peak beneath glowing emerald aurora borealis, wooden mine cart tracks and warm lanterns, dark left side, no text",
     "centered 3D game icon emblem, gleaming brass miner lantern glowing with warm golden light beside an icy emerald crystal shard, dark Nordic teal backdrop, crisp 3D render, no text"),
    ("Looney Tunes - Sheep Raider", MODEL_TURBO, (232, 164, 46),
     "stylized 3D animated desert canyon adventure key art, dramatic red-rock gorge bridge at sunset, wooden catapult gadget and giant coiled spring trap on cliff ledge, fluffy cartoon sheep herd, dark left side, no text",
     "centered 3D game icon emblem, fluffy white cartoon sheep wearing cute oversized bronze aviator goggles with golden desert sunset glow, dark warm brown backdrop, glossy 3D render, no text"),
    ("Mickey's Wild Adventure", MODEL_TURBO, (238, 68, 68),
     "stylized 3D nostalgic fantasy key art, ornate golden cinema filmstrip archway opening onto an enchanted glowing lake and fairytale castle bathed in crimson and gold twilight magic, dark left side, no text",
     "centered 3D game icon emblem, vintage golden film reel intertwined with glowing crimson velvet magic sparks and floating stars, dark burgundy backdrop, glossy 3D render, no text"),
    ("Pac-Man World - 20th Anniversary", MODEL_TURBO, (255, 204, 24),
     "stylized 3D vibrant arcade adventure key art, glowing golden floating paradise island with neon blue checkered pathways and bright yellow energy spheres leading toward a whimsical sunset castle, dark left side, no text",
     "centered 3D game icon emblem, shiny glossy golden round arcade orb glowing warmly above a tiny electric blue neon grid pedestal with sparkling cherries, dark indigo backdrop, no text"),
    ("Pepsiman", MODEL_TURBO, (24, 124, 255),
     "stylized 3D high-speed action key art, dynamic low-angle view of a sleek silver-and-cobalt superhero runner leaping through a massive splashing icy blue wave down a sunlit coastal palm street, blank blue-red metallic cans flying, dark left side, no text",
     "centered 3D game icon emblem, sleek chrome-silver and electric cobalt-blue metallic sphere split with crimson dynamic wave stripe and frosty water splash, dark navy backdrop, glossy 3D render, no text"),
    ("Scooby-Doo and the Cyber Chase", MODEL_TURBO, (46, 212, 152),
     "stylized 3D retro cyberspace key art, curving neon emerald and violet digital grid highway beneath floating holographic circuit cubes crackling with lightning arcs in spooky futuristic fog, dark left side, no text",
     "centered 3D game icon emblem, glowing neon emerald holographic diamond chip surrounded by crackling violet cyber circuit rings, dark void backdrop, crisp glossy 3D render, no text"),
    ("Tomba!", MODEL_ANIME, (255, 68, 142),
     "masterpiece, best quality, vibrant Japanese anime fantasy jungle island, floating ancient stone ruins, cascading turquoise waterfalls, blooming pink cherry blossoms, warm golden sunset light beams, dark left side, no text",
     "masterpiece, best quality, centered anime game icon emblem, gleaming golden jungle pendant wrapped in vibrant magenta-pink flames and turquoise leaf swirls, dark plum backdrop, glossy anime style, no text"),
    ("Tomba! 2 - The Evil Swine Return", MODEL_ANIME, (255, 82, 148),
     "masterpiece, best quality, vivid Japanese anime sky-island village above clouds, spinning wooden windmills, sparkling waterfalls, glowing pink and cyan magic lanterns under twilight sky, dark left side, no text",
     "masterpiece, best quality, centered anime game icon emblem, radiant pink and cyan magical windmill crystal amulet glowing with golden starlight, dark twilight indigo backdrop, crisp anime gloss, no text"),
]


def wait_ready(timeout_s: int = 240) -> bool:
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


def post_json(path: str, payload: dict) -> dict:
    req = urllib.request.Request(
        f"{API}{path}",
        data=json.dumps(payload).encode("utf-8"),
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=300) as resp:
        return json.loads(resp.read().decode("utf-8"))


def switch_model(model_name: str) -> None:
    print(f"--> Switching checkpoint to: {model_name}", flush=True)
    post_json("/sdapi/v1/options", {"sd_model_checkpoint": model_name})


def gen_img(prompt: str, neg: str, w: int, h: int, is_turbo: bool) -> bytes:
    payload = {
        "prompt": prompt,
        "negative_prompt": neg,
        "width": w,
        "height": h,
        "steps": 8 if is_turbo else 24,
        "cfg_scale": 2.0 if is_turbo else 6.0,
        "sampler_name": "DPM++ SDE Karras" if is_turbo else "DPM++ 2M Karras",
        "batch_size": 1,
        "seed": -1,
    }
    res = post_json("/sdapi/v1/txt2img", payload)
    return base64.b64decode(res["images"][0].split(",", 1)[-1])


def save_banner(raw: bytes, out_dir: Path) -> None:
    src = Image.open(io.BytesIO(raw)).convert("RGBA").resize((1344, 756), Image.Resampling.LANCZOS)
    w, h = src.size
    ov = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dr = ImageDraw.Draw(ov)
    fw = int(w * 0.56)
    for x in range(fw):
        t = 1.0 - (x / float(fw))
        dr.line([(x, 0), (x, h)], fill=(11, 15, 26, int(195 * (t ** 1.45))))
    Image.alpha_composite(src, ov).convert("RGB").save(out_dir / "banner.jpg", "JPEG", quality=92, optimize=True)


def save_icon(raw: bytes, out_dir: Path, accent: tuple[int, int, int]) -> None:
    sq = Image.open(io.BytesIO(raw)).convert("RGBA").resize((256, 256), Image.Resampling.LANCZOS)
    mask = Image.new("L", (256, 256), 0)
    ImageDraw.Draw(mask).rounded_rectangle((4, 4, 251, 251), radius=46, fill=255)
    ico = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    ico.paste(sq, (0, 0), mask)
    d = ImageDraw.Draw(ico)
    d.rounded_rectangle((4, 4, 251, 251), radius=46, outline=(*accent, 255), width=8)
    d.rounded_rectangle((10, 10, 245, 245), radius=40, outline=(255, 255, 255, 115), width=2)
    ico.save(out_dir / "icon.png", "PNG", optimize=True)
    ico.save(out_dir / "icon.ico", "ICO", sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)])


def main() -> int:
    print("Waiting for SD WebUI Forge API...", flush=True)
    if not wait_ready(240):
        print("ERROR: Forge API timeout", file=sys.stderr)
        return 1

    # Group by model to avoid unnecessary checkpoint reloads (huge speedup!)
    ordered = sorted(GAMES, key=lambda g: g[1])
    current_model = None
    t_all = time.time()
    for i, (folder, model, accent, b_prompt, i_prompt) in enumerate(ordered, 1):
        if model != current_model:
            switch_model(model)
            current_model = model
        is_turbo = model == MODEL_TURBO
        out_dir = GAMES_DIR / folder / "game"
        out_dir.mkdir(parents=True, exist_ok=True)
        t0 = time.time()
        print(f"[{i:02d}/23] ({'TURBO' if is_turbo else 'ANIME'}) {folder} -> banner + distinct icon ...", flush=True)
        b_raw = gen_img(b_prompt, NEG_BANNER, 1344, 756, is_turbo)
        save_banner(b_raw, out_dir)
        i_raw = gen_img(i_prompt, NEG_ICON, 768, 768, is_turbo)
        save_icon(i_raw, out_dir, accent)
        print(f"[{i:02d}/23] OK ({time.time()-t0:.1f}s)", flush=True)

    print(f"ALL 23 UNIQUE BANNERS + 23 DISTINCT ICONS COMPLETE in {(time.time()-t_all)/60:.1f} min!", flush=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
