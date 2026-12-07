"""Regression check for the slider handle's actual rendered aspect ratio."""
import json
from pathlib import Path
from PIL import Image, ImageChops

root = Path(__file__).resolve().parents[1] / "UIReview" / "video-review-demo"
image = Image.open(root / "settings.png").convert("RGB")
scale = image.width / 720
crop = image.crop(tuple(round(v * scale) for v in (30, 290, 690, 410)))
red, green, blue = ImageChops.difference(crop, Image.new("RGB", crop.size, (143, 88, 157))).split()
near = ImageChops.lighter(ImageChops.lighter(red, green), blue).point(lambda v: 255 if v < 12 else 0)
bounds = near.getbbox()
assert bounds, "Purple volume handle is missing"
width, height = bounds[2] - bounds[0], bounds[3] - bounds[1]
assert 0.85 < width / height < 1.18, f"Slider handle is distorted: {width} x {height}"
result = {"passed": True, "check": "Rendered volume handle remains circular", "width": width, "height": height}
(root / "visual-checks.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
print(f"PASS: rendered slider handle is circular ({width} x {height}).")
