# Google Play 스토어 그래픽

Play Console "기본 스토어 등록정보"에 올리는 그래픽과 문구의 원본입니다(#256). 문구·정책 선언 값과 스크린샷 만드는 법은 [`play-listing.md`](play-listing.md).

- `feature-graphic.svg` → `feature-graphic.png`: 그래픽 이미지(1024×500). 만드는 명령은 아래.
- `screenshots/`: 휴대전화 스크린샷(1080×1920).
- `icon.svg` → `icon-512.png`: 앱 아이콘(512×512). 런처 아이콘(`app/src/main/res/mipmap-anydpi-v26/ic_launcher.xml`)과 같은 그림입니다 — `ic_launcher_background`(방사형 그라데이션) 위에 `ic_launcher_foreground` 할당량 다이얼(#374), 108 단위 좌표 그대로. 모서리 둥글리기는 Play가 합니다. 같은 그림이 PC `ClaudeUsageTray/icon.ico`(둥근 모서리, 32px 이하는 그라데이션 없는 단순판)와 `docs/assets/icon.svg` 에도 쓰입니다.
- 아이콘을 바꾸면 `icon.svg`·`docs/assets/icon.svg`·휴대폰 `drawable/ic_launcher_{background,foreground,monochrome}.xml` 을 같이 고칩니다(하나라도 다르면 `AppIconSourceTests` 가 실패). 소개 페이지 로고는 `docs/assets/icon.svg` 를 그대로 불러 쓰므로 따로 고칠 것이 없고, 링크 미리보기 `docs/assets/og.png` 만 `og.svg` 에서 다시 만듭니다. 비트맵(`ClaudeUsageTray/icon.ico`, `icon-512.png`)은 스크립트로 다시 만들고 Play Console 에 PNG 를 올립니다. Pillow 와 Edge 가 필요합니다:

```powershell
python tools/make-icons.py          # icon.ico, icon-512.png 를 다시 쓴다
python tools/make-icons.py --check  # 쓰지 않고 지금 파일과 견주기만 한다
```

- `feature-graphic.png` 는 SVG 를 1:1 로 띄워 캡처합니다(SVG 의 `width`·`height` 가 창 크기와 같아야 합니다):

```powershell
& "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" --headless=new --disable-gpu --hide-scrollbars `
  --force-device-scale-factor=1 --window-size=1024,500 --screenshot="$PWD\feature-graphic.png" "file:///$PWD/feature-graphic.svg"
```
