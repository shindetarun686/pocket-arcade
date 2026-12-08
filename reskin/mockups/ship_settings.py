"""Settings icons (white, tinted in code) and header art, from the paths in settings_rich.py."""
import math
import sys

sys.dont_write_bytecode = True
import ship

scratch = sys.argv[1]
S = 'stroke="#FFF" stroke-width="%s" fill="none" stroke-linecap="round" stroke-linejoin="round"'


def p(d, w=0):
    return '<path d="%s" %s/>' % (d, S % w if w else 'fill="#FFF"')


def octagon(x, y, r):
    return " ".join("%.1f,%.1f" % (x + r * math.cos(math.pi / 8 + i * math.pi / 4), y + r * math.sin(math.pi / 8 + i * math.pi / 4))
                    for i in range(8))


def holed(body, holes):
    return '<mask id="m"><rect width="48" height="48" fill="#fff"/>%s</mask><g mask="url(#m)">%s</g>' % (holes, body)


gear = "".join('<circle cx="%.1f" cy="%.1f" r="6" fill="#FFF"/>' % (24 + 18 * math.cos(i * math.pi / 4), 24 + 18 * math.sin(i * math.pi / 4))
               for i in range(8)) + '<circle cx="24" cy="24" r="17" fill="#FFF"/>'
ICONS = {
    "speaker": p("M6 18h8l12-10v32l-12-10H6z") + p("M32 16q7 8 0 16M38 9q13 15 0 30", 4),
    "mute": p("M6 18h8l12-10v32l-12-10H6z") + p("M32 18l12 12M44 18l-12 12", 4),
    "note": p("M18 36V10l24-5v26", 5) + p("M12 30a7 6 0 1 0 .1 0zM36 25a7 6 0 1 0 .1 0z"),
    "vibe": p("M15 7h18v34H15zM8 15v18M2 20v8M40 15v18M46 20v8", 4),
    "gear": holed(gear, '<circle cx="24" cy="24" r="7" fill="#000"/>'),
    "palette": holed(p("M24 5C11 5 4 14 4 24s9 19 20 19c6 0 3-7 7-9s13 2 13-10S36 5 24 5z"),
                     "".join('<circle cx="%d" cy="%d" r="3.8" fill="#000"/>' % (24 + x, 24 + y) for x, y in ((-10, -4), (-2, -11), (9, -8)))),
    "screen": p("M5 9h38v26H5zM16 43h16M24 35v8", 4),
    "globe": p("M24 5a19 19 0 1 0 .1 0zM5 24h38M24 5q-18 19 0 38q18-19 0-38", 3.5),
    "ads": p("M6 18h10l22-10v32L16 30H6zM14 31v11", 4),
    "more": holed('<polygon points="%s" fill="#FFF"/>' % octagon(24, 24, 22), '<circle cx="24" cy="24" r="8" fill="#000"/>'),
    "sun": '<circle cx="24" cy="24" r="10" %s/>' % (S % 4) + p("".join(
        "M%.1f %.1fL%.1f %.1f" % (24 + 16 * math.cos(i * math.pi / 4), 24 + 16 * math.sin(i * math.pi / 4),
                                  24 + 22 * math.cos(i * math.pi / 4), 24 + 22 * math.sin(i * math.pi / 4)) for i in range(8)), 4),
    "moon": p("M28 5A20 20 0 1 0 43 33A16 16 0 0 1 28 5z"),
    "check": p("M10 25l10 10 19-21", 7),
    "chevron": p("M18 8l16 16-16 16", 6),
    "back": p("M31 7l-17 17 17 17", 7),
}
for name, body in ICONS.items():
    ship.svg("Settings", name, 96, 96, '<g transform="scale(2)">%s</g>' % body, scratch)

# header band: gradient, two waves and a light behind the gear (1080 x 460 in the drawing)
for mode, base in (("light", "#7F55D9"), ("dark", "#3A1F78")):
    body = ('<defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3A1590"/>'
            '<stop offset="1" stop-color="%s"/></linearGradient><radialGradient id="r"><stop offset="0" stop-color="#B58CFF" '
            'stop-opacity=".9"/><stop offset="1" stop-color="#B58CFF" stop-opacity="0"/></radialGradient>'
            '<linearGradient id="f" x1="0" y1="0" x2="0" y2="1"><stop offset=".6" stop-color="#fff"/>'
            '<stop offset="1" stop-color="#000"/></linearGradient><mask id="m"><rect width="1080" height="460" fill="url(#f)"/></mask></defs>'
            '<g mask="url(#m)"><rect width="1080" height="460" fill="url(#g)"/>'
            '<path d="M0 190C260 90 520 300 780 170S1010 60 1080 90V0H0Z" fill="#5B2BC4" opacity=".55"/>'
            '<path d="M330 250C600 300 760 90 1080 200V120C820 60 640 250 330 250Z" fill="#A878FF" opacity=".4"/></g>' % base)
    ship.svg("Settings", "header_" + mode, 1080, 460, body, scratch)
print("ok")
