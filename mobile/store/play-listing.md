# Google Play 등록 초안 (#256)

Play Console(EL Studio → "AI 사용량", `com.jeiel85.aiusage`)에 넣을 값의 원본입니다. Play 빌드(`play` flavor) 기준이며, GitHub 빌드와 달리 앱이 스스로 업데이트를 받지 않습니다(v1.67.0부터 Google Play에 새 버전이 있는지만 묻고 스토어로 보냄, #284).

> **상태: 결정 반영(2026-11-16), Play Console 입력 완료(2026-11-17), In-App Updates 재확인 뒤 A안 유지(2026-12-06, #288).** 결정: 데이터 보안 A안, 연락처 jeiel85@gmail.com, 거래자 아님, 앱 액세스는 샘플 데이터 둘러보기(#261)로 안내.

---

## 1. 기본 스토어 등록정보 (ko-KR)

| 항목 | 값 | 제한 |
|---|---|---|
| 앱 이름 | AI 사용량 | 30자 |
| 간단한 설명 | PC의 Claude·Codex 사용량과 한도 알림을 휴대폰에서 바로 확인하세요. | 80자 |
| 앱 아이콘 | `icon-512.png` (등록 완료, 임시 저장) | 512×512 |
| 그래픽 이미지 | `feature-graphic.png` | 1024×500 |
| 휴대전화 스크린샷 | `screenshots/01-accounts.png`~`04-settings.png` (1080×1920, 한국어, 샘플 데이터) | 2~8장, 9:16 |

### 자세한 설명 (4000자 이내)

```
Windows PC에서 쓰는 AI 코딩 도구의 사용량을 휴대폰에서 한눈에 봅니다.

PC 트레이 앱 "Claude Usage Tray"(무료, 오픈 소스)가 이미 모으고 있는 사용량을 QR 한 번으로 휴대폰에 연결합니다. 책상을 떠나 있어도 한도가 얼마나 남았는지, 언제 초기화되는지 바로 확인할 수 있습니다.

■ 이런 걸 보여 줍니다
• Claude: 5시간·7일 사용 한도, 모델별 한도, 초기화까지 남은 시간
• Codex: 단기·장기 사용 한도
• Antigravity·OpenCode: PC에서 확인되는 사용량
• 오늘 사용한 토큰과 세션 수 (여러 PC 합계)

■ 여러 PC를 계정 단위로
집 PC와 회사 PC가 같은 계정이면 한 카드로 묶어 보여 줍니다. 다른 계정은 절대 섞지 않습니다.

■ 알림
사용량 50·75·90·100%, 초기화 전 소진 예상, 사용 한도 도달, 한도 초기화를 휴대폰 알림으로 받습니다. 알림은 PC에서 종단 간 암호화(RFC 8291)되어 푸시 앱(ntfy 등 UnifiedPush 앱)을 거쳐 옵니다. 받은 알림은 앱 안 알림센터에 30일 동안 남습니다.

■ 개인정보
• 개발자 서버가 없습니다. 휴대폰은 내가 QR로 연결한 PC에만 직접 접속합니다(같은 Wi-Fi 또는 Tailscale).
• 광고·분석·사용 기록 수집이 없습니다.
• 계정 이메일이나 ID는 휴대폰으로 보내지 않습니다(계정 구분은 해시로).

■ 필요한 것
• Windows PC에 "Claude Usage Tray" 설치: https://github.com/jeiel85/claude-usage-tray-windows
• 알림을 받으려면 UnifiedPush 앱(예: ntfy, 무료·계정 불필요)

이 앱은 개인이 만든 오픈 소스 프로젝트이며 Anthropic, OpenAI, Google과 관련이 없습니다. Claude, Codex, Gemini 등은 각 회사의 상표입니다.
```

---

## 2. 앱 콘텐츠 (정책 선언)

### 개인정보처리방침
- URL: `https://jeiel85.github.io/claude-usage-tray-windows/privacy/` — 원본 `docs/privacy/index.html`(GitHub Pages). Play는 데이터를 수집하지 않는 앱도 방침 URL을 요구합니다.

### 앱 액세스 (로그인 세부정보)
- 선택: **일부 기능이 제한됨** — 로그인은 없지만, 실제 사용량은 PC와 페어링해야 보입니다.
- 검토자 안내 (Play Console에 영어로 입력):

```
No account or password. This app shows AI usage that a companion Windows tray app ("Claude Usage Tray", free and open source) collects on the user's own PC; the phone connects directly to paired PCs, there is no developer server.

To review without a PC: on the first screen tap "Try with sample data" (샘플 데이터로 둘러보기). It shows the real Accounts and PCs screens with three example PCs; "End" returns.

To pair a real PC: run ClaudeUsageTray.exe from https://github.com/jeiel85/claude-usage-tray-windows/releases/latest on Windows, open the tray icon > Settings > Phone app, turn it on and click "Connect phone… (show QR)", then tap "Add PC" in the app and scan the QR. Phone and PC must be on the same Wi-Fi.
```

### 광고
- 아니요, 광고 없음.

### 콘텐츠 등급 (IARC 설문)
- 카테고리: **기타 모든 앱 유형**(유틸리티·생산성)
- 폭력·성적 콘텐츠·욕설·약물·도박: 모두 아니요
- 사용자 간 상호작용/콘텐츠 공유: 아니요 (알림은 사용자 본인의 PC에서만 옴)
- 위치 공유: 아니요 / 디지털 상품 구매: 아니요 / 웹 브라우저·검색: 아니요
- 예상 등급: 전체이용가(3+)

### 타겟층
- 대상 연령: **18세 이상만** (유료 AI 구독을 쓰는 개발자용 도구)
- 아동의 관심을 끌 수 있는가: 아니요

### 데이터 보안 — A안으로 결정
Play 정의: "기기 밖으로 전송하면 수집". 사용자 본인의 PC로 보내는 경우의 예외 규정은 없습니다. 예외는 종단 간 암호화(중간자·개발자 모두 못 읽음)와 기기 안 처리뿐입니다.

이 앱(Play 빌드)이 기기 밖으로 보내는 것:

| 데이터 | 받는 곳 | 목적 | 비고 |
|---|---|---|---|
| 기기 이름·모델 | 사용자가 페어링한 PC | PC의 '연결된 휴대폰' 목록 표시 | 페어링 때 1회 |
| 푸시 구독(엔드포인트 URL·공개 키·인증 비밀값) | 사용자가 페어링한 PC | PC가 알림을 암호화해 보내기 | 재연결 때마다 |
| 받을 알림 종류 설정 | 사용자가 페어링한 PC | 끈 종류는 PC가 보내지 않음 | |

- 사용량 데이터는 PC → 휴대폰으로 **받기만** 합니다. QR 카메라 영상은 기기 안에서만 처리합니다.
- 알림 본문은 PC에서 종단 간 암호화되어 중계 서버가 읽을 수 없습니다 → 수집 예외.
- 새 버전 확인(#284, v1.67.0~)은 Play In-App Updates 라이브러리가 휴대폰의 Google Play 앱에 묻습니다. Google 문서에 따르면 이 기능을 위해 Google Play가 앱 버전·설치된 모듈·기기 메타데이터를 처리하며(업데이트 여부·크기 확인용, 제3자 공유 없음, 암호화, 일정 기간 뒤 삭제), 데이터 보안 답변의 책임은 개발자에게 있습니다. 앱 자체가 보내는 데이터는 늘지 않아 A안을 그대로 둡니다(아래 재확인에서 A 유지로 결정).

#### In-App Updates 재확인 (2026-12-06, #288) — **A 유지로 결정**

근거(공식 문서, `android docs fetch kb://android/guide/playcore/in-app-updates/index` 의 "Data safety" 절, 원문 developer.android.com/guide/playcore/in-app-updates):
- Play Core 를 쓰면 "Play 스토어가 자기 프로세스를 돌리며, 데이터는 Google Play 서비스 약관을 따른다"고 적혀 있습니다. 앱 안의 라이브러리가 서버로 보내는 구조가 아니라, 휴대폰의 Play 스토어 앱에 묻는 구조입니다.
- In-app updates 표: 사용 중 처리하는 데이터 = 기기 메타데이터·앱 버전·설치된 모듈/에셋 팩 목록, 목적 = 업데이트가 있는지와 크기 판단, 암호화됨, 제3자에게 넘기지 않음, 정해진 보존 기간 뒤 삭제.
- 같은 절 끝: 데이터 보안 양식에 어떻게 답할지는 **개발자 혼자 책임**진다는 문구. 일반 지침(`kb://android/privacy-and-security/declare-data-use`)도 "앱에 든 서드파티 SDK·라이브러리가 수집·공유하면 양식에 반영해야 한다"고 합니다.

선택지:
- **A 유지(선택)** — 추가 신고 없음. 이유: ① 전송 주체가 이 앱이 아니라 Play 스토어 앱이고 Play 약관이 다스린다고 문서가 직접 적음 ② 처리하는 항목(앱 버전·모듈 목록·기기 메타데이터)은 이 앱 사용자에 대한 정보라기보다 Play 가 이미 아는 설치 정보 ③ 이미 A안에서 "기기 또는 기타 ID: 수집" 을 보수적으로 신고하고 있어, 기기 관련 수집이 있다는 사실은 사용자에게 드러나 있음.
- **C (더 보수적)** — A안에 "앱 정보 및 성능 → 기타 앱 성능 데이터: 수집, 공유 안 함, 필수, 목적 앱 기능, 전송 중 암호화" 를 더함. 지적받을 위험은 가장 낮지만, 스토어 페이지에 이 앱이 성능 데이터를 모으는 것처럼 보입니다(실제로 앱은 보내지 않음).

결정(2026-12-06, 사용자): A 유지. Play Console 데이터 보안 답변은 2026-11-17에 넣은 A안 그대로이며 바꿀 것이 없습니다. 나중에 Play 가 이 항목을 지적하면 C안으로 바꿉니다.

**권장안 A (보수적 신고)**:
- 데이터 수집: 예 / 공유: 아니요
- 유형: **기기 또는 기타 ID** — 수집, 공유 안 함, 필수, 목적 "앱 기능"
- 전송 중 암호화: 예 (LAN은 인증서 고정 TLS, Tailscale은 WireGuard)
- 삭제 요청 방법: PC 앱의 '연결된 휴대폰'에서 연결 해제하면 그 PC의 기기 이름·모델·푸시 구독이 지워짐(앱에서 PC 삭제는 푸시 구독만 삭제 요청). 개발자는 데이터를 받지 않음.

**대안 B ("수집 안 함")**: 데이터가 개발자·제3자가 아닌 사용자 본인 PC로만 간다는 해석. 근거가 되는 명시 예외가 없어 정책 위반으로 지적될 위험이 있습니다.

### 정부 앱 / 금융 기능 / 건강
- 정부 앱 아님 / 금융 기능 없음 / 건강 기능 없음

### 판매자 상태 (EU 디지털 서비스법)
- **거래자 아님** (무료·무수익 개인 프로젝트, 사용자 결정). 거래자로 신고하면 주소·전화번호가 EU 스토어에 공개됩니다.

---

## 3. 스토어 설정

- 앱 카테고리: **도구** (대안: 생산성)
- 연락처 이메일 (스토어에 공개됨): `jeiel85@gmail.com`
- 웹사이트: `https://github.com/jeiel85/claude-usage-tray-windows`

---

## 스크린샷 다시 만들기
디버그 빌드의 `DesignPreviewActivity`(실제 앱 화면 + `domain/SampleData`)를 9:16(1080×1920)·한국어·데모 상태 표시줄로 찍습니다.

```bash
adb shell cmd locale set-app-locales com.jeiel85.aiusage --locales ko-KR
adb shell wm size 1080x1920 && adb shell wm density 420
adb shell settings put global sysui_demo_allowed 1
adb shell am broadcast -a com.android.systemui.demo -e command enter
adb shell am broadcast -a com.android.systemui.demo -e command clock -e hhmm 1200
adb shell am broadcast -a com.android.systemui.demo -e command notifications -e visible false
# screen = accounts | pcs | history | settings
adb shell am start -W -n com.jeiel85.aiusage/io.github.jeiel85.claudeusage.DesignPreviewActivity -e screen accounts
adb exec-out screencap -p > screenshots/01-accounts.png
adb shell am broadcast -a com.android.systemui.demo -e command exit
adb shell wm size reset && adb shell wm density reset
```

`01-accounts`·`02-pcs`·`03-history` 는 소개 페이지의 `docs/assets/phone-accounts.png`·`phone-pcs.png`·`phone-alerts.png` 와 같은 그림이므로 함께 바꿉니다.

API 36.1 `google_apis` 에뮬레이터(37.3.10)에서는 게스트가 화면 버퍼를 읽는 순간 시스템이 통째로 재시작합니다(`!rcEnc->featureInfo()->hasReadColorBufferDma`, #394). `screencap`·제스처 내비게이션·다른 화면으로 넘어갈 때의 작업 스냅샷이 모두 걸립니다. 이때는:

- 3버튼 내비게이션으로 두고 `adb emu screenrecord screenshot <폴더>` 로 찍습니다. 기기의 원래 크기(1080×2400)로 저장되므로 위아래 검은 여백 240px 씩을 잘라 1080×1920 으로 맞춥니다.
- 한 화면을 찍을 때마다 `adb root` 뒤 `adb shell 'stop; start'` 로 화면 서비스를 새로 띄우고, 상태 표시줄이 다 그려질 때까지 기다립니다(약 10초).
- 데모 모드는 통신 아이콘을 이상하게 그리므로 쓰지 않고, `date 122212002026.00`(12:00)·`cmd statusbar send-disable-flag notification-icons`·`dumpsys battery unplug` 로 맞춥니다.
- 화면 서비스를 새로 띄우면 시계가 왼쪽 끝(12px)에 붙어 소개 페이지의 둥근 휴대폰 틀에 잘립니다(#397). 앱을 열기 전에 `cmd overlay enable --user 0 com.android.internal.emulation.pixel_7` 과 `com.android.systemui.emulation.pixel_7` 을 켜면 실제 휴대폰 여백(79px)이 됩니다. 이때 상태 표시줄에 검은 카메라 구멍이 그려지므로 바탕색으로 메웁니다(소개 페이지의 틀이 구멍을 따로 그립니다).
- 디버그 앱은 `gradlew :app:assembleGithubDebug -Pcut.version=<최신 버전>` 으로 빌드합니다. 버전을 주지 않으면 "새 버전" 배너가 화면에 찍힙니다(#405).
- 앱 언어(`cmd locale set-app-locales`)는 화면 서비스를 다시 띄운 **뒤에** 지정합니다. 먼저 지정하면 영어로 돌아갑니다. 앱을 열고 14초쯤 기다려야 충전 표시가 사라지고 상태 표시줄 높이가 맞습니다.
- 연초에는 날짜를 1월 3일 이후로 둡니다. 샘플 알림이 작년으로 넘어가면 시각에 연도가 붙어 PC 이름이 밀려납니다.
- 바꾼 뒤에는 `docs/index.html` 을 열어 휴대폰 틀 안에서 잘리는 글자가 없는지 봅니다.

## 남은 일
- 비공개 테스트 트랙: 국가 선택, 테스터 목록(12명 이상) → 검토 전송 → 14일.
