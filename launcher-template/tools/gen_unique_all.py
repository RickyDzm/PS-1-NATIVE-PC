#!/usr/bin/env python3
"""Regenerate ALL 23 PS1 game banners (1344x756) + 23 DISTINCT icons (768x768 -> 256px PNG/ICO)
in a faithful, vibrant CARTOON / stylized 3D-cartoon art style inspired by each original PS1 game.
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
    "border, frame, blurry, lowres, deformed, ugly, bad anatomy, photorealistic, "
    "dark gritty, realistic photo, superman, red cape, S emblem, coca cola"
)
NEG_ICON = (
    "text, letters, words, watermark, signature, blurry, lowres, photorealistic, "
    "realistic photo, messy background, cropped, deformed, superman"
)

# (folder, model, accent_rgb, banner_prompt, icon_prompt)
GAMES = [
    ("Bakusou Kyoudai Eternal Wings", MODEL_ANIME, (30, 144, 255),
     "masterpiece, best quality, vibrant 90s anime cartoon illustration, Bakusou Kyoudai Let's and Go style, two energetic boys in racing goggles cheering beside sleek glossy blue and red mini 4WD Tamiya toy race cars zooming on an orange-and-blue cartoon track, bright dynamic speed lines, vivid colors, bold cel shading, dark left side, no text",
     "masterpiece, best quality, vibrant cartoon anime game icon badge, close-up cute stylized blue-white mini 4WD toy race car front with big glowing wing spoiler and golden lightning sparks, bold cel-shaded outline, dark navy circle background, no text"),
    ("Bugs Bunny & Taz - Time Busters", MODEL_TURBO, (255, 108, 40),
     "vibrant 3D cartoon video game cover art, cheerful grey cartoon bunny and goofy spinning brown cartoon Tasmanian devil leaping beside glowing orange and purple time portals inside a colorful cartoonish medieval castle, bold expressive colors, dark shadowed left side, no text",
     "vibrant 3D cartoon game icon emblem, funny shiny golden cartoon hourglass surrounded by playful orange flames and swirling purple whirlwind tornado, chunky stylized cartoon outline, dark indigo backdrop, no text"),
    ("Bugs Bunny - Lost in Time", MODEL_TURBO, (255, 138, 0),
     "vibrant 3D cartoon video game art, clever grey cartoon rabbit in prehistoric and pirate-themed adventure world stepping out of a glowing golden cartoon time machine clock portal, colorful cartoonish temple, bold bright colors, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, oversized shiny golden cartoon alarm clock wearing a tiny swirling blue time ribbon and a crisp orange cartoon carrot, bold stylized shading, dark navy backdrop, no text"),
    ("Chicken Run", MODEL_TURBO, (238, 174, 38),
     "charming vibrant 3D claymation cartoon art, brave cartoon hens wearing tiny aviator goggles sneaking past a colorful red-and-timber farm barn at bright golden sunset, wooden flying machine contraption, playful comedic adventure mood, dark left side, no text",
     "charming vibrant 3D claymation cartoon game icon emblem, cute expressive cartoon chicken face wearing shiny brass aviator goggles with a tiny white wing badge, warm amber dark brown backdrop, no text"),
    ("Crash Bandicoot", MODEL_TURBO, (255, 106, 24),
     "vibrant 3D cartoon PS1 platformer art, energetic grinning orange cartoon bandicoot marsupial wearing blue shorts and red sneakers spinning happily next to wooden TNT crates, juicy red-orange wumpa fruits, lush sunny tropical jungle island and tiki totems, bold saturated cartoon colors, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, colorful carved wooden tiki mask with bright glowing yellow eyes, goofy grin, and vibrant red-green-yellow feathers sticking out, lush dark green backdrop, bold cartoon shading, no text"),
    ("Crash Bandicoot - Warped", MODEL_TURBO, (245, 92, 34),
     "vibrant 3D cartoon PS1 platformer art, joyful grinning orange cartoon bandicoot riding a cool futuristic jet-ski motorcycle bursting out of a bright golden warp portal connecting cartoon Egyptian pyramids and medieval dragon castle, bold playful colors, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, shiny cartoon purple-and-gold glowing time-warp crystal gem framed by chunky Egyptian scarab wings and stars, dark obsidian backdrop, bold cel-shaded cartoon style, no text"),
    ("Crash Bandicoot 2 - Cortex Strikes Back", MODEL_TURBO, (255, 118, 24),
     "vibrant 3D cartoon PS1 platformer art, cheeky orange cartoon bandicoot jumping happily toward glowing electric magenta-pink and cyan power crystals in a bright colorful cartoon warp room with snowy mountain and jungle doors, playful saturated colors, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, chunky glowing magenta-pink cartoon power crystal sparkling with bright white star glints and blue energy swirl, dark navy backdrop, playful 3D cartoon render, no text"),
    ("Crash Bash", MODEL_TURBO, (250, 148, 22),
     "vibrant 3D cartoon PS1 party game art, cheerful orange cartoon marsupial and friends bouncing on a colorful floating tropical island arena with giant wooden bumper crates, sparkling golden trophies, playful purple-and-orange fireworks in starry sky, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, shiny oversized golden cartoon trophy cup overflowing with colorful confetti stars and purple-orange energy sparkles, dark cosmic backdrop, bold cartoon render, no text"),
    ("Digimon Rumble Arena", MODEL_ANIME, (255, 128, 0),
     "masterpiece, best quality, vibrant 90s anime cartoon battle art, cute fiery orange cartoon dinosaur monster facing off against a fierce blue armored wolf monster on a bright glowing cyber hexagon arena, bold cel-shaded lightning and flames, saturated colors, dark left side, no text",
     "masterpiece, best quality, vibrant anime cartoon game icon emblem, glowing orange-and-blue digital monster crest device icon with bold metallic border and electric sparks, dark matrix backdrop, crisp cel shading, no text"),
    ("Disney-Pixar A Bug's Life", MODEL_TURBO, (52, 206, 98),
     "vibrant 3D animated cartoon movie art, cheerful blue cartoon ant adventurer standing bravely on a giant bright green leaf in a sunlit macro garden jungle, colorful ladybugs and glowing golden pollen, lush saturated colors, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, cute shiny blue cartoon ant helmet with bright green leaf backpack and sparkling golden berry, deep emerald backdrop, glossy cartoon render, no text"),
    ("Disney-Pixar Toy Story 2 - Buzz Lightyear to the Rescue!", MODEL_TURBO, (46, 162, 255),
     "vibrant 3D animated cartoon toy adventure art, heroic chunky white-and-green cartoon space ranger toy flexing beside a smiling cowboy toy on a giant colorful sunlit bedroom shelf, wooden blocks, red cardboard rocket ship, bright blue laser beam, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, glossy cartoon white-green-purple space ranger badge with bright yellow star and chunky rocket wings, midnight blue backdrop, crisp toy-like 3D render, no text"),
    ("Disney's 102 Dalmatians - Puppies to the Rescue", MODEL_TURBO, (236, 72, 92),
     "vibrant 3D cartoon animated art, adorable playful white-and-black spotted dalmatian puppies bouncing happily across a colorful twilight London park street with a bright red toy-like phone booth, golden glowing lamps, charming storybook mood, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, adorable spotted white-and-black cartoon dalmatian puppy face with floppy ears and shiny red collar with golden bone tag, dark royal blue backdrop, glossy cartoon style, no text"),
    ("Disney's Donald Duck - Goin' Quackers", MODEL_TURBO, (36, 144, 255),
     "vibrant 3D cartoon PS1 platformer art, determined cute white cartoon duck wearing a classic blue sailor shirt and hat leaping over a colorful fantasy canyon toward a glowing blue magic portal and whimsical haunted mansion, bright saturated cartoon colors, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, cheerful cartoon blue sailor cap with black ribbon and glowing golden lucky star sparkles, deep indigo backdrop, bold glossy cartoon render, no text"),
    ("Disney's Lilo & Stitch", MODEL_TURBO, (0, 184, 244),
     "vibrant 3D cartoon tropical adventure art, mischievous cute fluffy blue koala-like alien cartoon creature surfing joyfully on a giant turquoise ocean wave at sunny Hawaiian beach, palm trees, bright pink hibiscus flowers, colorful cartoon volcano, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, cute bright turquoise-blue cartoon hibiscus flower with playful big alien paw print and glowing cyan bubbles, dark ocean blue backdrop, crisp cartoon style, no text"),
    ("Harvest Moon - Back to Nature", MODEL_ANIME, (66, 204, 118),
     "masterpiece, best quality, charming bright anime cartoon farming game art, cheerful young farmer boy in blue cap and overalls holding a cute white puppy beside a cozy wooden farm cottage, plump pink cow, golden sunflowers, bright sunlit meadow, dark left side, no text",
     "masterpiece, best quality, cute anime cartoon game icon emblem, plump happy white-and-brown cartoon cow peeking beside a big juicy red strawberry and golden sunflower, warm dark green backdrop, bold cel shading, no text"),
    ("Hugo 2", MODEL_TURBO, (56, 194, 128),
     "vibrant 3D cartoon adventure game art, friendly cheerful cartoon troll in red shirt driving a rattling wooden mine cart down bright snowy Nordic mountain railway tracks beneath glowing green aurora sky, colorful cartoon pine trees, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, shiny brass cartoon miner lantern glowing bright warm gold next to a cute cartoon red hard hat and icy crystal, dark teal backdrop, bold 3D cartoon style, no text"),
    ("Looney Tunes - Sheep Raider", MODEL_TURBO, (232, 164, 46),
     "vibrant 3D cartoon PS1 stealth comedy art, sneaky brown cartoon wolf tiptoeing playfully across a colorful red-rock desert canyon with a fluffy white cartoon sheep tucked under his arm, giant cartoon wooden catapult and painted cardboard bush, bold cel-shaded cartoon style, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, cute fluffy white cartoon sheep grinning playfully with big round cartoon eyes and a tiny wooden shepherd crook, warm dark amber backdrop, bold cartoon shading, no text"),
    ("Mickey's Wild Adventure", MODEL_TURBO, (238, 68, 68),
     "vibrant 3D cartoon classic platformer art, joyful vintage black cartoon mouse wearing bright red shorts and giant yellow shoes leaping excitedly through a glowing golden filmstrip portal into a colorful fairytale castle world, bold playful cartoon colors, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, iconic chunky bright white cartoon glove pointing cheerfully beside a gleaming golden movie star and red film reel, dark burgundy backdrop, crisp cartoon shading, no text"),
    ("Pac-Man World - 20th Anniversary", MODEL_TURBO, (255, 204, 24),
     "vibrant 3D cartoon PS1 platformer art, joyful round yellow cartoon hero with big bright red boots bouncing excitedly along a neon blue checkered island path eating glowing golden dots while colorful cute blue and pink cartoon ghosts chase playfully behind, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, cheerful glossy round bright yellow cartoon character face winking happily beside a glowing red cartoon cherry and tiny blue dots, dark indigo backdrop, bold cartoon render, no text"),
    ("Pepsiman", MODEL_TURBO, (24, 124, 255),
     "vibrant 3D cartoon Japanese PS1 action art, sleek featureless shiny chrome-silver metallic running mannequin figure with glossy blue-white-red racing stripe helmet (completely smooth featureless silver face, NO eyes, NO cape, NO chest letter), sprinting heroically down a sunny cartoon California palm street splashing blue soda waves and flying blank blue-red cans, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, glossy chrome-silver metallic sphere with bold electric blue, crisp white, and bright red dynamic wave curve stripe and splashing frosty blue droplets, dark navy backdrop, bold cartoon gloss, no text"),
    ("Scooby-Doo and the Cyber Chase", MODEL_TURBO, (46, 212, 152),
     "vibrant 3D cartoon PS1 adventure art, goofy happy brown cartoon Great Dane dog with turquoise collar leaping excitedly across a glowing neon green-and-purple cyberspace digital highway with floating holographic computer cubes and electric lightning, bold cartoon style, dark left side, no text",
     "vibrant 3D cartoon game icon emblem, shiny turquoise cartoon dog collar diamond tag glowing with neon emerald digital circuit sparks, dark violet backdrop, bold crisp cartoon render, no text"),
    ("Tomba!", MODEL_ANIME, (255, 68, 142),
     "masterpiece, best quality, vibrant 90s anime cartoon PS1 platformer art, wild energetic boy with spiky bright pink hair wearing green shorts and golden bracelets leaping cheerfully over a cute chubby green-and-pink cartoon pig in a lush sunny tropical island jungle, bright turquoise waterfall, dark left side, no text",
     "masterpiece, best quality, vibrant anime cartoon game icon emblem, cheeky cute chubby pink-haired cartoon adventure boy grinning beside a shiny golden cartoon bracelet and tiny pink piglet, dark plum backdrop, bold cel shading, no text"),
    ("Tomba! 2 - The Evil Swine Return", MODEL_ANIME, (255, 82, 148),
     "masterpiece, best quality, vibrant 90s anime cartoon PS1 platformer art, energetic spiky bright pink-haired adventure boy swinging a glowing cartoon grappling hook through a vivid sky-island village with wooden windmills, sparkling waterfalls, and cute mischievous purple cartoon pigs, dark left side, no text",
     "masterpiece, best quality, vibrant anime cartoon game icon emblem, cute mischievous glowing purple cartoon pig amulet wearing a tiny golden crown with pink-and-cyan magical sparks, dark twilight backdrop, bold cel shading, no text"),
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
        dr.line([(x, 0), (x, h)], fill=(11, 15, 26, int(190 * (t ** 1.45))))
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
        print(f"[{i:02d}/23] ({'TURBO' if is_turbo else 'ANIME'}) {folder} -> cartoon banner + distinct icon ...", flush=True)
        b_raw = gen_img(b_prompt, NEG_BANNER, 1344, 756, is_turbo)
        save_banner(b_raw, out_dir)
        i_raw = gen_img(i_prompt, NEG_ICON, 768, 768, is_turbo)
        save_icon(i_raw, out_dir, accent)
        print(f"[{i:02d}/23] OK ({time.time()-t0:.1f}s)", flush=True)

    print(f"ALL 23 CARTOON BANNERS + 23 DISTINCT ICONS COMPLETE in {(time.time()-t_all)/60:.1f} min!", flush=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
