#!/usr/bin/env python3
"""Render an HTML page headless, catch JavaScript errors, and screenshot it.

WHY THIS EXISTS: I shipped an interactive artifact three times without ever
looking at it render. The fourth version was completely blank — a patch script's
anchor was indented six spaces where the file had four, `str.replace` matched
nothing, returned the string unchanged, and wrote it back happily. The resulting
null reference threw during boot and killed canvas sizing, every render call and
the controls bar. A single screenshot would have caught it instantly.

Uses the Chromium that ships with this environment. No npm, no Playwright.

    python3 tools/render_check.py page.html
    python3 tools/render_check.py page.html --click '.tab' --out shots/
"""
from __future__ import annotations

import argparse
import glob
import os
import subprocess
import sys
import tempfile

CHROME_CANDIDATES = [
    "/opt/pw-browsers/chromium-1194/chrome-linux/chrome",
    "/opt/pw-browsers/chromium/chrome-linux/chrome",
    "/usr/bin/chromium",
    "/usr/bin/google-chrome",
]

PROBE = """<script>
window.__errs = [];
window.addEventListener('error', e =>
  window.__errs.push(e.message + ' @line ' + e.lineno + ':' + e.colno));
window.addEventListener('unhandledrejection', e =>
  window.__errs.push('unhandled promise: ' + e.reason));
window.addEventListener('load', () => setTimeout(() => {
  %(click)s
  setTimeout(() => {
    const canvases = [...document.querySelectorAll('canvas')]
      .map(c => c.id + ':' + c.clientWidth + 'x' + c.clientHeight +
                (c.width && c.height ? '' : ' [ZERO BACKING STORE]'));
    document.title = (window.__errs.length ? 'FAIL :: ' + window.__errs.join(' || ')
                                           : 'PASS') +
      ' :: canvases[' + canvases.join(', ') + ']';
  }, 250);
}, 250));
</script>
"""


def find_chrome():
    for p in CHROME_CANDIDATES:
        if os.path.exists(p):
            return p
    hits = glob.glob("/opt/pw-browsers/**/chrome", recursive=True)
    if hits:
        return hits[0]
    sys.exit("No Chromium found. Looked in /opt/pw-browsers and the usual paths.")


def run(chrome, html_path, shot_path, width, height):
    """Returns (title, ok). Title carries the error report from PROBE."""
    args = [
        chrome, "--headless=new", "--disable-gpu", "--no-sandbox",
        "--hide-scrollbars", "--force-device-scale-factor=1",
        "--virtual-time-budget=2500",
        f"--window-size={width},{height}",
    ]
    dom = subprocess.run(args + ["--dump-dom", f"file://{html_path}"],
                         capture_output=True, text=True, timeout=120).stdout
    title = ""
    if "<title>" in dom:
        title = dom.split("<title>", 1)[1].split("</title>", 1)[0]

    if shot_path:
        subprocess.run(args + [f"--screenshot={shot_path}", f"file://{html_path}"],
                       capture_output=True, timeout=120)
    return title, title.startswith("PASS")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("html")
    ap.add_argument("--click", default=None,
                    help="CSS selector of elements to click one at a time, "
                         "screenshotting each (e.g. '.tab' for a tab strip)")
    ap.add_argument("--out", default="shots")
    ap.add_argument("--width", type=int, default=1280)
    ap.add_argument("--height", type=int, default=1000)
    args = ap.parse_args()

    chrome = find_chrome()
    src = open(args.html, encoding="utf-8").read()
    os.makedirs(args.out, exist_ok=True)

    # How many clickable variants are there?
    count = 1
    if args.click:
        count = src.count('class="tab"') or 1

    failures = []
    for i in range(count):
        click = ""
        label = "default"
        if args.click:
            click = (f"const els=document.querySelectorAll({args.click!r});"
                     f"if(els[{i}]) els[{i}].click();")
            label = f"tab{i}"

        with tempfile.NamedTemporaryFile("w", suffix=".html", delete=False,
                                         dir=os.path.dirname(os.path.abspath(args.html)),
                                         encoding="utf-8") as fh:
            fh.write(PROBE % {"click": click} + src)
            tmp = fh.name
        try:
            shot = os.path.abspath(os.path.join(args.out, f"{label}.png"))
            title, ok = run(chrome, tmp, shot, args.width, args.height)
            status = "PASS" if ok else "FAIL"
            print(f"  {status}  {label:<8} {title[:150]}")
            if not ok:
                failures.append((label, title))
        finally:
            os.unlink(tmp)

    print()
    if failures:
        print(f"{len(failures)} of {count} render(s) FAILED")
        return 1
    print(f"all {count} render(s) clean — screenshots in {args.out}/")
    return 0


if __name__ == "__main__":
    sys.exit(main())
