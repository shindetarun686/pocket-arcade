"""Compose evidence comparisons from original frames and actual player captures."""
import json
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "reference-implementation-20261121"
CAPTURES = OUT / "player-captures"
FONT = Path("C:/Windows/Fonts/segoeui.ttf")


def font(size):
    return ImageFont.truetype(str(FONT), size)


def main():
    summary = json.loads((CAPTURES / "capture-summary.json").read_text())
    if not summary.get("passed"):
        raise ValueError("Real player capture did not pass")
    for source in CAPTURES.glob("*.bmp"):
        picture = Image.open(source).convert("RGB")
        if max(high - low for low, high in picture.getextrema()) < 20:
            raise ValueError("Empty/black rendered capture must not be presented: " + source.name)
        picture.save(source.with_suffix(".png"))
    specs = [
        ("menu", "Main menu: original artwork now in the playable Unity build", "012.02", "launcher",
         "Only the existing 20 games are retained; unsupported original cards are omitted."),
        ("water", "Water Sort: reference glass, original control art and real liquid transfer", "048.05", "water-sort",
         "Original: Medium. Our captures: existing Easy board. Rules, level mapping and saves are preserved."),
    ]
    for name, heading, timestamp, capture, note in specs:
        sheet = Image.new("RGB", (1280, 1090), "#f2ece8")
        draw = ImageDraw.Draw(sheet)
        draw.text((30, 20), heading, fill="#3f3444", font=font(25))
        draw.text((30, 60), "Actual original reference and actual Unity captures - not AI-generated game mockups", fill="#7b6b7e", font=font(16))
        panels = [
            ("Original Android recording", "Supplied recording, " + timestamp + "s", ROOT / f"original-recording-20261120/timeline/frame-{timestamp}s.png"),
            ("Earlier Unity review", "Actual review build capture, 19 November", ROOT / f"video-review-demo/{capture}.png"),
            ("Updated Unity player", "Actual tested player capture, 21 November", CAPTURES / f"{capture}.png"),
        ]
        for i, (label, provenance, image_path) in enumerate(panels):
            x = 30 + i * 416
            draw.rounded_rectangle((x, 101, x + 388, 1024), radius=18, fill="white")
            draw.text((x + 13, 112), label, fill="#443548", font=font(20))
            draw.text((x + 13, 142), provenance, fill="#8d7c91", font=font(12))
            picture = Image.open(image_path).convert("RGB")
            picture.thumbnail((364, 839), Image.Resampling.LANCZOS)
            sheet.paste(picture, (x + (388 - picture.width) // 2, 174))
        draw.text((30, 1040), note, fill="#6c5d70", font=font(15))
        draw.text((30, 1064), "20 existing games only. Other 19 gameplay screens are not certified as original matches.", fill="#8d7c91", font=font(12))
        sheet.save(OUT / f"{name}-original-before-after.png")
    print("Saved source-labeled original/before/actual-after comparison images.")


if __name__ == "__main__":
    main()
