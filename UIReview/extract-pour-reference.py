"""Sequentially decode the supplied recording's two bounded Water Sort windows.

This is an external video inspection, not a live REA capture. No seeking is used,
because the recording has a variable frame rate. Outputs retain decoder times.
"""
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
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=False)
    windows = [(48.5, 53.5), (62.0, 66.4)]
    cap = cv2.VideoCapture(str(args.video))
    if not cap.isOpened():
        raise RuntimeError("Cannot open supplied recording")
    manifest = {"source": str(args.video.resolve()),
                "sha256": hashlib.sha256(args.video.read_bytes()).hexdigest(),
                "kind": "external-sequential-video-inspection",
                "windows_seconds": windows, "step_seconds": 0.15,
                "limitations": ["Recorded play only, not a live emulator capture.",
                                "Frame timestamps are decoder observations, not game engine timing.",
                                "Sampling and recording cadence bound timing precision."],
                "frames": [], "contact_sheets": []}
    next_sample = [w[0] for w in windows]
    pages = [[], []]
    frame_index = -1
    while True:
        ok, frame = cap.read()
        if not ok:
            break
        frame_index += 1
        time = cap.get(cv2.CAP_PROP_POS_MSEC) / 1000
        for i, (start, end) in enumerate(windows):
            if time < next_sample[i] or time > end:
                continue
            name = f"frame-{time:07.3f}s.png"
            image = Image.fromarray(cv2.cvtColor(frame, cv2.COLOR_BGR2RGB))
            image.save(args.output / name)
            # Crop to gameplay objects for an inspectable motion contact sheet.
            thumb = image.crop((0, 380, 720, 1240))
            thumb.thumbnail((180, 215))
            pages[i].append((time, thumb))
            manifest["frames"].append({"decoder_seconds": time,
                                       "frame_index": frame_index, "file": name})
            next_sample[i] += .15
        if time > windows[-1][1]:
            break
    cap.release()
    for window, frames in enumerate(pages):
        for start in range(0, len(frames), 20):
            sheet = Image.new("RGB", (5 * 184, 4 * 240), "#eeeeee")
            draw = ImageDraw.Draw(sheet)
            for n, (time, thumb) in enumerate(frames[start:start + 20]):
                x, y = (n % 5) * 184, (n // 5) * 240
                draw.text((x + 4, y + 3), f"{time:.3f}s", fill="black")
                sheet.paste(thumb, (x + 2, y + 22))
            name = f"pour-window-{window + 1}-{start // 20 + 1}.jpg"
            sheet.save(args.output / name, quality=92)
            manifest["contact_sheets"].append(name)
    (args.output / "manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print(json.dumps({"frames": len(manifest["frames"]),
                      "contact_sheets": manifest["contact_sheets"]}))


if __name__ == "__main__":
    main()
