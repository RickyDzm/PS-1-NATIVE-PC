#!/usr/bin/env python3
"""Wrap a 2048-byte cooked PS1 .iso into a raw 2352-byte MODE2/2352 .bin + .cue.

Required because psxrecomp's probe_disc.py / prepare_disc.py expect raw
2352-byte Redump-style CD sectors (MODE2/2352), whereas several discs in
Release Bahasa Indonesia/ are stored as 2048-byte .iso files.

Sector layout (MODE2 Form 1, 2352 bytes):
  0x000..0x00B : sync pattern (00 FF FF FF FF FF FF FF FF FF FF 00)
  0x00C..0x00E : MSF address (BCD, starting at 00:02:00)
  0x00F        : mode byte (0x02)
  0x010..0x017 : subheader (8 bytes, duplicated 00 00 08 00)
  0x018..0x817 : 2048-byte user data payload from .iso
  0x818..0x92F : EDC + ECC (zero-filled placeholder for Form 1)
"""

from __future__ import annotations

import argparse
from pathlib import Path

SYNC = b"\x00" + b"\xff" * 10 + b"\x00"
SUBHEADER = b"\x00\x00\x08\x00\x00\x00\x08\x00"
ZERO_TAIL = b"\x00" * 280


def to_bcd(n: int) -> int:
    return ((n // 10) << 4) | (n % 10)


def convert_iso(iso_path: Path, out_dir: Path) -> Path:
    out_dir.mkdir(parents=True, exist_ok=True)
    stem = iso_path.stem
    bin_path = out_dir / f"{stem}.bin"
    cue_path = out_dir / f"{stem}.cue"

    lba = 150  # 00:02:00 lead-in offset
    with iso_path.open("rb") as fin, bin_path.open("wb") as fout:
        while True:
            data = fin.read(2048)
            if not data:
                break
            if len(data) < 2048:
                data += b"\x00" * (2048 - len(data))
            m = lba // (60 * 75)
            s = (lba // 75) % 60
            f = lba % 75
            hdr = SYNC + bytes((to_bcd(m), to_bcd(s), to_bcd(f), 0x02)) + SUBHEADER
            fout.write(hdr)
            fout.write(data)
            fout.write(ZERO_TAIL)
            lba += 1

    cue_text = (
        f'FILE "{bin_path.name}" BINARY\n'
        "  TRACK 01 MODE2/2352\n"
        "    INDEX 01 00:00:00\n"
    )
    cue_path.write_text(cue_text, encoding="utf-8", newline="\n")
    return cue_path


def main() -> int:
    ap = argparse.ArgumentParser(description="Convert 2048-byte PS1 .iso to 2352-byte MODE2/2352 .bin/.cue")
    ap.add_argument("iso", type=Path)
    ap.add_argument("--out-dir", type=Path, required=True)
    args = ap.parse_args()
    cue = convert_iso(args.iso, args.out_dir)
    print(f"OK {cue}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
