---
version: alpha
name: AI-Usage-Tray
description: "작은 트레이 팝업과 휴대폰 앱에 맞춘 어두운 도구형 디자인. 화면 틀은 무채색이고, 색은 서비스 표시·게이지 막대·상태에만 쓴다. Raycast 분석(getdesign.md)을 바탕으로 줄였다."
colors:
  canvas: "#07080a"
  surface: "#0d0d0d"
  surface-input: "#101111"
  surface-card: "#121212"
  surface-hover: "#18191a"
  surface-raised: "#242728"
  hairline: "#242728"
  hairline-strong: "#434345"
  focus: "#6a6b6c"
  track: "#242728"
  ink: "#f4f4f6"
  body: "#cdcdcd"
  mute: "#9c9c9d"
  dim: "#838486"
  disabled: "#6a6b6c"
  primary: "#ffffff"
  primary-pressed: "#e8e8e8"
  on-primary: "#000000"
  success: "#59d499"
  warning: "#ffc533"
  danger: "#ff6161"
  danger-soft: "rgba(255,97,97,0.15)"
  # 표식 바탕은 서비스 색의 16%(PC `*TintBrush`, 휴대폰 alpha 0.16)
  service-claude: "#a78bfa"
  service-codex: "#59d499"
  service-opencode: "#fb923c"
  service-deepseek: "#57c1ff"
  service-antigravity: "#8fa8ff"
  on-service: "#07080a"
typography:
  title: { fontFamily: "Segoe UI, Malgun Gothic, system-ui", fontSize: 13px, fontWeight: 600 }
  body: { fontFamily: "Segoe UI, Malgun Gothic, system-ui", fontSize: 11px, fontWeight: 400 }
  value: { fontFamily: "Segoe UI, Malgun Gothic, system-ui", fontSize: 13px, fontWeight: 600 }
  caption: { fontFamily: "Segoe UI, Malgun Gothic, system-ui", fontSize: 10px, fontWeight: 400 }
  hero: { fontFamily: "Segoe UI, Malgun Gothic, system-ui", fontSize: 34px, fontWeight: 600 }
rounded:
  bar: 2px  # 큰 게이지는 두께의 절반(5px)
  tile: 3px
  xs: 4px
  sm: 6px
  md: 8px
  lg: 10px
spacing:
  xxs: 2px
  xs: 4px
  sm: 8px
  md: 12px
  lg: 16px
components:
  window: { backgroundColor: "{colors.surface}", borderColor: "{colors.hairline}", rounded: "{rounded.lg}" }
  button-primary: { backgroundColor: "{colors.primary}", textColor: "{colors.on-primary}", rounded: "{rounded.md}", padding: 7px 16px }
  button-secondary: { backgroundColor: "transparent", textColor: "{colors.ink}", borderColor: "{colors.hairline-strong}", rounded: "{rounded.md}", padding: 7px 16px }
  button-disabled: { backgroundColor: "{colors.surface-input}", textColor: "{colors.disabled}", borderColor: "{colors.hairline}" }
  text-input: { backgroundColor: "{colors.surface-input}", textColor: "{colors.ink}", borderColor: "{colors.hairline}", rounded: "{rounded.md}" }
  stat-tile: { backgroundColor: "{colors.surface-card}", textColor: "{colors.ink}", borderColor: "{colors.hairline}", rounded: "{rounded.md}", padding: 10px 12px }
  row-hover: { backgroundColor: "{colors.surface-hover}", rounded: "{rounded.sm}" }
  gauge: { backgroundColor: "{colors.track}", rounded: "{rounded.bar}", height: 4px }
  gauge-lead: { backgroundColor: "{colors.track}", rounded: 5px, height: 10px }
  service-mark: { rounded: 7px, size: 28px }
  switch: { backgroundColor: "{colors.surface-raised}", selectedColor: "{colors.primary}" }
---

# 디자인

이 앱의 색·버튼·모서리의 기준이다. 팝업과 설정 창의 배치 규칙(게이지 행, 구분선, 안내 줄)은 [`docs/UI_GUIDELINES.md`](docs/UI_GUIDELINES.md) 에 있다.

## 원칙

1. **게이지가 주인공.** 창을 여는 이유는 "얼마나 썼나, 이 속도로 써도 되나" 하나다. 그 답(큰 퍼센트 + 막대 + 페이스 한 문장)을 화면에서 가장 크게 두고 나머지는 물러난다.
2. **틀은 무채색.** 바탕·제목·버튼·링크·체크박스에 색을 쓰지 않는다.
3. **색은 뜻이 있을 때만.** 서비스 색은 아이콘 칸·게이지 막대·차트에, 상태색은 주의·오류·정상에만 쓴다. 게이지에서 노랑은 **시간보다 앞서 쓴 부분**만 뜻한다. 퍼센트와 토큰 수는 본문색이다.
4. **층은 면과 1px 선으로.** 바탕 → 입력 칸 → 카드 → hover → 선택 순으로 한 단계씩 밝아진다. 그림자는 바탕화면 위에 뜨는 창의 바깥에만 쓴다. 그라데이션은 쓰지 않는다.
5. **흰 버튼은 그 자리의 주 동작 하나.** 닫기·취소·다시 연결은 선만 있는 보조 버튼이다.
6. **작은 글자도 읽힌다.** 글자색은 바탕·입력 칸·카드·hover 어디에서나 4.5:1 이상이다. `disabled` 만 예외이고 비활성 항목에만 쓴다.

## 토큰이 있는 곳

| 이 문서 | PC `ClaudeUsageTray/Views/Theme.xaml` | 휴대폰 `ui/Theme.kt` `Palette` |
| --- | --- | --- |
| canvas | — (팝업은 surface 부터) | `Bg` |
| surface | `BgBrush` | `Card` |
| surface-input | `InputBrush` | — |
| surface-card | `CardBrush` | — |
| surface-hover | `HoverBrush` | — |
| surface-raised | `RaisedBrush` | `Raised` |
| hairline / hairline-strong | `LineBrush` / `LineStrongBrush` | `CardBorder` / `Line` |
| focus · track | `FocusBrush` · `TrackBrush` | — · `Track` |
| ink · body · mute · dim · disabled | `TextPrimary` · `TextBody` · `TextSecondary` · `TextDim` · `TextDisabled` | `Text` · — · `TextSoft` · `TextDim` · — |
| primary · primary-pressed · on-primary | `PrimaryBrush` · `PrimaryPressedBrush` · `OnPrimaryBrush` | `Primary` · — · `OnPrimary` |
| success · warning · danger | `SuccessBrush` · `WarningBrush` · `DangerBrush` | `Ok` · `Warn` · `Danger` |
| service-* | `ClaudeBrush` · `CodexBrush` · `OpenCodeBrush` · `DeepSeekBrush` · `AntigravityBrush` | `forProvider` |
| 표식 바탕(service-* 의 16%) | `ClaudeTintBrush` 등 `*TintBrush` | `Monogram` 안에서 `forProvider` 의 alpha 0.16 |

색은 `Theme.xaml`, 부품 모양은 `Controls.xaml`, 선 아이콘은 `Icons.xaml` 에 있다.

- 창(XAML)은 `{StaticResource 키}`, 코드는 `Theme.Brush("키")`(GDI+ 로 그리는 트레이 아이콘·메뉴는 `Theme.DrawingColor("키")`) 로만 색을 쓴다. 색을 직접 적거나 PC·휴대폰 값이 어긋나거나 대비가 모자라면 `ThemeRuleTests` 가 실패한다.
- 값을 바꿀 때는 이 문서, `Theme.xaml`, 휴대폰 `Theme.kt`(바탕색이면 `res/values/colors.xml` 도)를 함께 고친다.

## 컴포넌트

- **게이지**: PC 는 `GaugeTrack`(막대 하나)·`QuotaGauge`(이름·초기화·퍼센트까지)·`ProviderRow`(공급자 목록 줄), 휴대폰은 `LeadGauge`·`GaugeRow`·`UsageBar`. 막대를 창에 직접 그리지 않는다. 시간선까지는 서비스 색, 시간보다 앞선 만큼은 `warning` 으로 PC·휴대폰이 같다.
- **서비스 표식**: 두 글자(`Cl`·`Cx`·`Oc`·`Ds`·`Ag`). 한 글자로는 Claude 와 Codex 가 둘 다 C 다. PC `ServiceMark`, 휴대폰 `Monogram(providerMark(…))`.
- **버튼**: `PrimaryButton`·`SecondaryButton`, 글자만 있는 `QuietButton`, 바깥으로 나가는 `ExternalButton`, 아이콘만 있는 `IconButton`. 기본 WPF 템플릿은 hover 가 하늘색, 비활성이 흰 상자라 쓰지 않는다.
- **입력**: 켜고 끄기 `Switch`, 고르기 `SegmentButton`·`ChipToggle`·`Select`, 값 `Range`, 글자 `TextInput`·`SecretInput`.
- **아이콘**: `Icons.xaml` 의 16×16 선 그림(`Icon` 스타일). 글꼴 글리프·이모지는 PC 마다 모양이 달라 쓰지 않는다.
- **창**: `WindowShell`(그림자 자리) + `WindowFrame`(면·테두리) + `WindowTitle` + 닫기 `IconButton`.
- **새 서비스**: 색 토큰과 16% 표식 바탕 하나씩, 휴대폰 `forProvider`·`providerMark` 한 줄씩을 더한다.
- **트레이**: 아이콘은 270° 호 게이지(`TrayIconRenderer`), 우클릭 메뉴는 `TrayMenu`.
- **링크**: 본문색에 밑줄.
- **글꼴**: 시스템 글꼴을 쓴다. 굵기는 400 과 600 두 가지.

## Raycast 원본과 다른 점

| 다른 점 | 이유 |
| --- | --- |
| Inter 대신 시스템 글꼴 | 한·중·일 글자가 대부분이라 Inter 를 넣어도 차이가 작고 exe 만 커진다 |
| `dim #838486` 추가 | 원본의 ash(`#6a6b6c`)는 10pt 안내 문구에 대비가 모자란다 |
| focus 테두리를 더 밝게 | 원본 값은 키보드로 옮겨 다닐 때 어느 칸인지 구분하기 어렵다 |
| 서비스 색 다섯 개 | 게이지를 서비스별로 구분해야 한다. 초록·파랑은 원본 강조색, 나머지는 기존 색을 이었다 |
| 창 바깥 그림자 유지 | 어두운 바탕화면에서 창 경계가 묻힌다 |
| 빨간 줄무늬·큰 제목 없음 | 홈페이지용 요소다 |

트레이 아이콘만 색 규칙이 다르다: 16px 에 숫자를 넣을 수 없어 60% 부터 `warning`, 85% 부터 `danger` 로 호의 색을 바꾼다.

적용하지 않은 곳: 앱 아이콘, 소개 페이지 `docs/index.html`, 휴대폰이 읽어야 하는 QR 의 흰 바탕.

## 출처

[getdesign.md 의 Raycast 분석](https://getdesign.md/raycast/design-md)([VoltAgent/awesome-design-md](https://github.com/VoltAgent/awesome-design-md), MIT)을 참고해 이 앱에 맞게 다시 썼다. Raycast 와 관련이 없으며 상표·로고·글꼴은 쓰지 않는다.
