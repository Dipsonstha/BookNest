"""Generates the neutral demo imagery the sample homepage uses.

Deliberately abstract: the CMS must not ship a previous client's photographs, and a
generic builder should not imply an industry. These are geometric SVGs built from the
same palette family the default theme uses, small enough to serve inline.
"""
import io
import os

OUT = r"D:\NewCMS\CMSEngineV2\CMSEngineV2\wwwroot\media\demo"
os.makedirs(OUT, exist_ok=True)

PALETTES = [
    ("#1f5fbf", "#0f2e5c", "#e07a1f"),
    ("#0f766e", "#134e4a", "#f0b429"),
    ("#6d28d9", "#3b0764", "#f472b6"),
    ("#b45309", "#7c2d12", "#fcd34d"),
    ("#0369a1", "#082f49", "#38bdf8"),
    ("#be123c", "#4c0519", "#fda4af"),
]


def panel(name, a, b, c, seed):
    """A wide abstract panel: layered gradient with a few geometric accents."""
    return f"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 800 600" width="800" height="600" role="img" aria-label="Abstract decorative panel">
  <defs>
    <linearGradient id="g{seed}" x1="0" y1="0" x2="1" y2="1">
      <stop offset="0%" stop-color="{a}"/>
      <stop offset="100%" stop-color="{b}"/>
    </linearGradient>
  </defs>
  <rect width="800" height="600" fill="url(#g{seed})"/>
  <circle cx="{160 + seed * 60}" cy="{140 + seed * 30}" r="{110 + seed * 12}" fill="{c}" opacity="0.16"/>
  <circle cx="{620 - seed * 40}" cy="{430 - seed * 20}" r="{150 - seed * 10}" fill="#ffffff" opacity="0.10"/>
  <rect x="{80 + seed * 25}" y="{330 - seed * 15}" width="240" height="240" rx="28"
        fill="none" stroke="#ffffff" stroke-opacity="0.22" stroke-width="2"
        transform="rotate({-12 + seed * 5} {200 + seed * 25} {450 - seed * 15})"/>
  <path d="M0 600 L800 {420 + seed * 12} L800 600 Z" fill="#ffffff" opacity="0.07"/>
</svg>
"""


files = []
for i, (a, b, c) in enumerate(PALETTES):
    name = f"panel-{i + 1}.svg"
    io.open(os.path.join(OUT, name), "w", encoding="utf-8", newline="\n").write(panel(name, a, b, c, i))
    files.append(name)

print("wrote", len(files), "assets to", OUT)
for f in files:
    print(" ", f, os.path.getsize(os.path.join(OUT, f)), "bytes")
