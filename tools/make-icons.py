"""앱 아이콘 파일을 원본 SVG 에서 다시 만든다(#377).

원본: mobile/store/icon.svg (108 좌표, 전체 채움) — 휴대폰 런처 아이콘(drawable/ic_launcher_*.xml)과 같은 그림이다.
만드는 것
  - ClaudeUsageTray/icon.ico       둥근 모서리 16~256. 32px 이하는 그라데이션을 뺀 단순판(작으면 그라데이션이 뭉개진다)
  - mobile/store/icon-512.png      Play 스토어 아이콘(모서리는 Play 가 깎는다)
docs/assets/icon.svg 와 휴대폰 벡터는 손으로 같이 고친다 — 서로 다르면 AppIconSourceTests 가 실패한다.

쓰는 법(저장소 어디서든):  python tools/make-icons.py          파일을 다시 쓴다
                           python tools/make-icons.py --check  쓰지 않고, 지금 파일과 얼마나 다른지만 본다(다르면 종료 코드 1)
필요한 것: Pillow, Microsoft Edge(SVG 렌더러). 다른 위치의 Chromium 은 환경 변수 CUT_BROWSER 로 넘긴다.
"""
import argparse
import io
import os
import re
import shutil
import struct
import subprocess
import sys
import tempfile
import time
from pathlib import Path

from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "mobile/store/icon.svg"
ICO = ROOT / "ClaudeUsageTray/icon.ico"
STORE_PNG = ROOT / "mobile/store/icon-512.png"

SIZES = (16, 20, 24, 32, 40, 48, 64, 128, 256)
SIMPLE_MAX = 32
CORNER = 21.6        # icon.ico 의 둥근 모서리(108 좌표, 폭의 20%). 문서용 docs/assets/icon.svg 는 24 다
RENDER = 1024        # 크게 한 번 그려 줄인다 — 크기마다 따로 그리면 작은 크기의 가장자리가 거칠다
SIMPLE_COLORS = {"background": "#0F1117", "track": "#34364B", "usage": "#A78BFA", "amber": "#FBBF24"}
BROWSERS = (
    os.environ.get("CUT_BROWSER", ""),
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
)
# 같은 렌더러라도 버전에 따라 가장자리가 조금 달라진다. 평균 차이(0~255)가 이보다 크면 그림이 달라진 것이다.
MAX_MEAN_DIFF = 0.3


def replace_once(text: str, pattern: str, repl: str) -> str:
    out, n = re.subn(pattern, repl, text)
    if n != 1:
        sys.exit(f"{SOURCE.name}: '{pattern}' 가 {n}번 나옴 — 원본 모양이 바뀌었으면 이 스크립트도 고친다")
    return out


def rounded(svg: str) -> str:
    return replace_once(svg, r'<path fill="url\(#background\)" d="M0,0 H108 V108 H0 Z"/>',
                        f'<rect width="108" height="108" rx="{CORNER}" fill="url(#background)"/>')


def simple(svg: str) -> str:
    for name, color in SIMPLE_COLORS.items():
        svg = replace_once(svg, rf'url\(#{name}\)', color)
    return svg


def render(svg: str, size: int, work: Path) -> Image.Image:
    browser = next((b for b in BROWSERS if b and Path(b).is_file()), None)
    if browser is None:
        sys.exit("Edge 를 찾지 못함 — CUT_BROWSER 에 Chromium 계열 브라우저 경로를 넣는다")
    work = Path(tempfile.mkdtemp(dir=work))  # 앞 실행이 덜 끝났을 수 있어 프로필·결과를 매번 새 폴더에 둔다
    page, shot = work / "icon.svg", work / "icon.png"
    page.write_text(replace_once(svg, r'width="512" height="512"', f'width="{size}" height="{size}"'), encoding="utf-8")
    subprocess.run([browser, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
                    "--default-background-color=00000000", f"--user-data-dir={work / 'profile'}",
                    f"--window-size={size},{size}", f"--screenshot={shot}", page.as_uri()],
                   check=True, timeout=60, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    # Windows 의 Edge 는 실행기가 먼저 끝나고 화면은 뒤에서 저장한다 — PNG 끝표가 보일 때까지 기다린다.
    deadline = time.monotonic() + 30
    while not (shot.is_file() and shot.read_bytes().endswith(b"IEND\xaeB`\x82")):
        if time.monotonic() > deadline:
            sys.exit("Edge 가 30초 안에 그림을 저장하지 않음")
        time.sleep(0.1)
    image = Image.open(io.BytesIO(shot.read_bytes())).convert("RGBA")
    if image.size != (size, size):
        sys.exit(f"렌더 크기가 {image.size} — {size}px 이어야 한다")
    return image


def remove_tree(path: Path) -> None:
    """그림을 저장한 뒤에도 Edge 가 잠깐 프로필 파일을 잡고 있다 — 놓을 때까지 몇 번 다시 지운다."""
    for _ in range(50):
        shutil.rmtree(path, ignore_errors=True)
        if not path.exists():
            return
        time.sleep(0.2)
    print(f"임시 폴더를 지우지 못함: {path}")


def png(image: Image.Image) -> bytes:
    out = io.BytesIO()
    image.save(out, "PNG", optimize=True)
    return out.getvalue()


def write_ico(images: list) -> None:
    blobs = [png(i) for i in images]
    offset = 6 + 16 * len(blobs)
    head = struct.pack("<HHH", 0, 1, len(blobs))
    for image, blob in zip(images, blobs):
        side = image.width % 256  # 256 은 0 으로 적는다
        head += struct.pack("<BBBBHHII", side, side, 0, 0, 1, 32, len(blob), offset)
        offset += len(blob)
    ICO.write_bytes(head + b"".join(blobs))


def read_ico(path: Path) -> dict:
    data, found = path.read_bytes(), {}
    for i in range(struct.unpack_from("<H", data, 4)[0]):
        size, offset = struct.unpack_from("<II", data, 6 + 16 * i + 8)
        image = Image.open(io.BytesIO(data[offset:offset + size])).convert("RGBA")
        found[image.width] = image
    return found


def mean_diff(a: Image.Image, b: Image.Image) -> float:
    """투명한 곳의 색 차이는 눈에 안 보이므로 알파를 곱해 견준다."""
    a, b = (i.convert("RGBa") for i in (a, b))
    channels = [Image.frombytes("L", a.size, i.tobytes()[c::4]) for i in (a, b) for c in range(4)]
    total = 0
    for c in range(4):
        histogram = ImageChops.difference(channels[c], channels[4 + c]).histogram()
        total += sum(value * count for value, count in enumerate(histogram))
    return total / (a.width * a.height * 4)


def main() -> int:
    parser = argparse.ArgumentParser(description="앱 아이콘 파일을 SVG 원본에서 다시 만든다")
    parser.add_argument("--check", action="store_true", help="쓰지 않고 지금 파일과 견주기만 한다")
    check = parser.parse_args().check

    svg = SOURCE.read_text(encoding="utf-8")
    work = Path(tempfile.mkdtemp(prefix="cut-icons-"))
    try:
        store = render(svg, 512, work).convert("RGB")
        full = render(rounded(svg), RENDER, work)
        small = render(simple(rounded(svg)), RENDER, work)
    finally:
        remove_tree(work)
    images = [(small if s <= SIMPLE_MAX else full).resize((s, s), Image.Resampling.LANCZOS) for s in SIZES]

    if not check:
        write_ico(images)
        STORE_PNG.write_bytes(png(store))
        print(f"만듦: {ICO.relative_to(ROOT)}, {STORE_PNG.relative_to(ROOT)}")
        return 0

    current = read_ico(ICO)
    if tuple(sorted(current)) != SIZES:
        print(f"icon.ico 크기 목록이 다름: {sorted(current)}")
        return 1
    diffs = {f"ico {i.width}": mean_diff(current[i.width], i) for i in images}
    diffs["icon-512.png"] = mean_diff(Image.open(STORE_PNG), store)
    for name, value in diffs.items():
        print(f"{name:>14}  평균 차이 {value:.2f}{'  <- 다름' if value > MAX_MEAN_DIFF else ''}")
    return int(any(v > MAX_MEAN_DIFF for v in diffs.values()))


if __name__ == "__main__":
    sys.exit(main())
