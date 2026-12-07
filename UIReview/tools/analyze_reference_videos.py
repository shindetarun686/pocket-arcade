from __future__ import annotations

import argparse
import hashlib
import json
import math
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(block)
    return digest.hexdigest()


def make_sheet(frames: list[tuple[float, Path]], output: Path, columns: int = 4) -> None:
    if not frames:
        return
    thumb_w, thumb_h, label_h, gap = 270, 480, 26, 8
    rows = math.ceil(len(frames) / columns)
    sheet = Image.new("RGB", (columns * (thumb_w + gap) + gap, rows * (thumb_h + label_h + gap) + gap), "#111318")
    draw = ImageDraw.Draw(sheet)
    for index, (timestamp, path) in enumerate(frames):
        image = Image.open(path).convert("RGB")
        image.thumbnail((thumb_w, thumb_h), Image.Resampling.LANCZOS)
        x = gap + (index % columns) * (thumb_w + gap)
        y = gap + (index // columns) * (thumb_h + label_h + gap)
        sheet.paste(image, (x + (thumb_w - image.width) // 2, y))
        draw.text((x + 4, y + thumb_h + 4), f"{timestamp:07.3f}s", fill="white")
    output.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(output, quality=90)


def analyze(video: Path, output_root: Path, sample_interval: float) -> dict:
    capture = cv2.VideoCapture(str(video))
    if not capture.isOpened():
        raise RuntimeError(f"Could not open {video}")

    fps = float(capture.get(cv2.CAP_PROP_FPS))
    frame_count = int(capture.get(cv2.CAP_PROP_FRAME_COUNT))
    width = int(capture.get(cv2.CAP_PROP_FRAME_WIDTH))
    height = int(capture.get(cv2.CAP_PROP_FRAME_HEIGHT))
    duration = frame_count / fps if fps else 0.0
    video_out = output_root / video.stem
    frame_out = video_out / "sampled-frames"
    frame_out.mkdir(parents=True, exist_ok=True)

    sample_step = max(1, round(fps * sample_interval))
    samples: list[tuple[float, Path]] = []
    motion: list[dict] = []
    previous_gray = None
    index = 0
    while True:
        ok, frame = capture.read()
        if not ok:
            break
        timestamp = index / fps if fps else 0.0
        gray = cv2.resize(cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY), (135, 240), interpolation=cv2.INTER_AREA)
        if previous_gray is not None:
            difference = cv2.absdiff(gray, previous_gray)
            motion.append({
                "frame": index,
                "time": round(timestamp, 4),
                "mean_abs_diff": round(float(np.mean(difference)), 4),
                "changed_fraction": round(float(np.mean(difference > 12)), 5),
            })
        previous_gray = gray
        if index % sample_step == 0 or index == frame_count - 1:
            path = frame_out / f"frame-{index:06d}-{timestamp:08.3f}s.jpg"
            cv2.imwrite(str(path), frame, [cv2.IMWRITE_JPEG_QUALITY, 92])
            samples.append((timestamp, path))
        index += 1
    capture.release()

    ranked = sorted(motion, key=lambda item: item["mean_abs_diff"], reverse=True)
    selected: list[dict] = []
    for item in ranked:
        if all(abs(item["time"] - kept["time"]) >= 0.35 for kept in selected):
            selected.append(item)
        if len(selected) == 30:
            break
    selected.sort(key=lambda item: item["time"])

    pages = []
    page_size = 20
    for start in range(0, len(samples), page_size):
        page = video_out / f"contact-sheet-{start // page_size + 1:02d}.jpg"
        make_sheet(samples[start:start + page_size], page)
        pages.append(str(page))

    manifest = {
        "source": str(video),
        "sha256": sha256(video),
        "size_bytes": video.stat().st_size,
        "width": width,
        "height": height,
        "fps": fps,
        "decoded_frames": index,
        "duration_seconds": round(duration, 4),
        "sample_interval_seconds": sample_interval,
        "sampled_frames": [{"time": round(t, 4), "path": str(p)} for t, p in samples],
        "contact_sheets": pages,
        "largest_frame_changes": selected,
        "method": "Every frame decoded sequentially; full-frame luminance deltas measured between adjacent frames; JPEG evidence sampled at a fixed interval.",
    }
    (video_out / "manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    return manifest


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--sample-interval", type=float, default=0.25)
    parser.add_argument("videos", nargs="+", type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    manifests = [analyze(video, args.output, args.sample_interval) for video in args.videos]
    summary = [{key: manifest[key] for key in ("source", "sha256", "size_bytes", "width", "height", "fps", "decoded_frames", "duration_seconds")} for manifest in manifests]
    (args.output / "index.json").write_text(json.dumps(summary, indent=2), encoding="utf-8")
    print(json.dumps(summary, indent=2))


if __name__ == "__main__":
    main()
