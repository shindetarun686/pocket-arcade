"""Extract timestamped original frames and contact sheets for visual inspection."""

import argparse
import hashlib
import json
from pathlib import Path

import cv2
from PIL import Image, ImageDraw


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("video", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--step", type=float, default=2.0)
    args = parser.parse_args()
    if args.step <= 0:
        parser.error("step must be positive")
    args.output.mkdir(parents=True, exist_ok=False)
    cap = cv2.VideoCapture(str(args.video))
    if not cap.isOpened():
        raise RuntimeError("Cannot open recording")
    fps = cap.get(cv2.CAP_PROP_FPS)
    count = int(cap.get(cv2.CAP_PROP_FRAME_COUNT))
    duration = count / fps
    manifest = {
        "source": str(args.video.resolve()),
        "width": int(cap.get(cv2.CAP_PROP_FRAME_WIDTH)),
        "height": int(cap.get(cv2.CAP_PROP_FRAME_HEIGHT)),
        "reported_fps": fps,
        "reported_frame_count": count,
        "estimated_duration_seconds": duration,
        "limitations": ["Sampled frames omit intermediate motion and states.",
                        "Frames are decoded sequentially and timestamped by the video decoder."],
        "frames": [],
    }
    with args.video.open("rb") as source:
        manifest["sha256"] = hashlib.file_digest(source, "sha256").hexdigest()
    thumbnails = []
    next_sample = 0.0
    decoded_count = 0
    last_time = 0.0
    while True:
        ok, frame = cap.read()
        if not ok:
            break
        t = cap.get(cv2.CAP_PROP_POS_MSEC) / 1000
        decoded_count += 1
        last_time = t
        if t < next_sample:
            continue
        name = f"frame-{t:06.2f}s.png"
        img = Image.fromarray(cv2.cvtColor(frame, cv2.COLOR_BGR2RGB))
        img.save(args.output / name)
        thumb = img.copy()
        thumb.thumbnail((240, 538))
        thumbnails.append((t, thumb))
        manifest["frames"].append({"sample_threshold_seconds": next_sample,
                                   "decoder_seconds": t,
                                   "frame_index": decoded_count - 1,
                                   "file": name})
        next_sample = (int(t / args.step) + 1) * args.step
    cap.release()
    manifest["decoded_frame_count"] = decoded_count
    manifest["last_frame_timestamp_seconds"] = last_time
    manifest["contact_sheets"] = []
    for start in range(0, len(thumbnails), 18):
        page = thumbnails[start:start + 18]
        sheet = Image.new("RGB", (6 * 248, 3 * 568), "#e6e6e6")
        draw = ImageDraw.Draw(sheet)
        for i, (timestamp, thumb) in enumerate(page):
            x, y = (i % 6) * 248 + 4, (i // 6) * 568
            draw.text((x + 4, y + 6), f"{timestamp:.2f}s", fill="black")
            sheet.paste(thumb, (x, y + 26))
        name = f"contact-sheet-{start // 18 + 1:02d}.jpg"
        sheet.save(args.output / name, quality=92)
        manifest["contact_sheets"].append(name)
    (args.output / "manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print(json.dumps({"output": str(args.output), "frames": len(thumbnails),
                      "contact_sheets": manifest["contact_sheets"],
                      "estimated_duration_seconds": duration}))


if __name__ == "__main__":
    main()
