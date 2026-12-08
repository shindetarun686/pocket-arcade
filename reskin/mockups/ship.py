"""Writes build sprites into Assets/Resources/Reskin with a .meta each (stable guid from the path)."""
import hashlib
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RES = ROOT / "Assets" / "Resources" / "Reskin"
INKSCAPE = "C:/Program Files/Inkscape/bin/inkscape.exe"
TEMPLATE = (ROOT / "Assets/Resources/ReferencePosters/118_RINGSORT.png.meta").read_text(encoding="utf-8")


def guid(path):
    return hashlib.md5(("pocket-arcade-reskin/" + path.relative_to(ROOT).as_posix()).encode()).hexdigest()


def meta(path):
    target = path.with_name(path.name + ".meta")
    if target.exists():
        return
    if path.is_dir():
        text = ("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n"
                "  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % guid(path))
    else:
        text = re.sub(r"guid: \w+", "guid: " + guid(path), TEMPLATE)
    target.write_text(text, encoding="utf-8", newline="\n")


def folder(sub):
    d = RES
    d.mkdir(exist_ok=True)
    meta(d)
    for part in Path(sub).parts:
        d = d / part
        d.mkdir(exist_ok=True)
        meta(d)
    return d


def svg(sub, name, w, h, body, scratch):
    """Renders an SVG body (viewBox 0 0 w h) to Reskin/sub/name.png at w x h."""
    out = folder(sub) / (name + ".png")
    src = Path(scratch) / (name + ".svg")
    src.write_text('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 %d %d">%s</svg>'
                   % (w, h, w, h, body), encoding="utf-8")
    subprocess.run([INKSCAPE, str(src), "-o", str(out)], check=True, capture_output=True)
    meta(out)
    return out


def image(sub, name, im):
    out = folder(sub) / (name + ".png")
    im.save(out)
    meta(out)
    return out
