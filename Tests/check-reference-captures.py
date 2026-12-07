"""Check actual player pixels as well as the isolated interaction-test log."""
import hashlib
import json
from pathlib import Path
from PIL import Image, ImageChops, ImageStat

PROJECT = Path(__file__).resolve().parent.parent
OUT = PROJECT / "UIReview/reference-implementation-20261121"
CAPTURES = OUT / "player-captures"


def main():
    summary = json.loads((CAPTURES / "capture-summary.json").read_text())
    assert summary["passed"]
    log = (PROJECT / "Logs/reference-player-capture.log").read_text(encoding="utf-8", errors="replace")
    checks = ["all twenty reference posters loaded", "pour remains view-only until completion",
              "tilted source stays inside the page", "liquid stream is visible mid-pour",
              "animated pour commits one model move", "undo restores exact cells and move count",
              "back cancels animation without changing model", "reduced motion commits synchronously"]
    for check in checks:
        assert "PASS: Reference capture " + check in log, check
    assert "FAIL:" not in log and "NullReferenceException" not in log
    images = {}
    evidence = []
    for name in ["launcher", "launcher-scrolled", "settings", "water-sort", "water-sort-selected",
                 "water-sort-pouring", "water-sort-after-pour", "water-sort-undo"]:
        source = CAPTURES / (name + ".png")
        picture = Image.open(source).convert("RGB")
        assert picture.size == (420, 940), (name, picture.size)
        assert max(high - low for low, high in picture.getextrema()) > 20, "Empty/black capture: " + name
        assert max(ImageStat.Stat(picture).stddev) > 12, "Missing rendered UI: " + name
        images[name] = picture
        evidence.append({"file": source.name, "sha256": hashlib.sha256(source.read_bytes()).hexdigest()})
    assert ImageChops.difference(images["water-sort"], images["water-sort-selected"]).getbbox(), "Selection must visibly lift a tube"
    assert ImageChops.difference(images["water-sort"], images["water-sort-after-pour"]).getbbox(), "Pour must change rendered contents"
    difference = ImageChops.difference(images["water-sort"], images["water-sort-undo"])
    # Exact model restoration is tested in the player; retain pixel delta too.
    undo_delta = sum(ImageStat.Stat(difference).mean) / 3
    assert undo_delta < 2, ("Unexpected undo image difference", undo_delta)
    pour = images["water-sort-pouring"]
    pixels = pour.load()
    longest = 0
    for x in range(pour.width):
        run = 0
        for y in range(pour.height):
            r, g, b = pixels[x, y]
            run = run + 1 if g > 125 and r < 65 and b < 65 else 0
            longest = max(longest, run)
    assert longest > 100, ("Expected a visible continuous green pour stream", longest)
    report = {"passed": True, "capturedUtc": summary["capturedUtc"], "checks": checks + [
        "Eight non-black 420x940 actual player frames", "Visible selected-tube movement",
        "Changed contents after pour", "Near-identical undo rendering", "Continuous liquid stream in pixels"],
        "undoMeanChannelDelta": undo_delta, "longestGreenVerticalRunPixels": longest,
        "images": evidence, "originalParityVerified": False}
    (OUT / "visual-checks.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print("PASS: actual rendered frames, visible transfer stream, selection, undo and cancellation checks.")


if __name__ == "__main__":
    main()
