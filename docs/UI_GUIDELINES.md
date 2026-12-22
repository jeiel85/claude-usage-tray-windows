# UI 가이드라인 — 사용량 팝업·설정 창

새 공급자·게이지·안내 줄을 넣을 때 기존 화면과 같아 보이게 하기 위한 규칙이다.
값은 `ClaudeUsageTray/Views/UsagePopup.xaml`·`SettingsWindow.xaml` 에 이미 쓰이는 것을 모은 것이고,
규칙과 XAML 이 다르면 **XAML 쪽이 틀린 것**으로 보고 고친다(규칙을 바꿀 때는 이 문서를 같은 PR 에서 고친다).

정리 계기: v1.70.1 의 DeepSeek 게이지가 막대 높이를 `Height="8"` 로 덮어써 다른 게이지보다 두 배 두꺼웠고,
이름이 `오늘 토큰…` 으로 잘렸다(#316).

## 1. 색

색·버튼·모서리는 [`DESIGN.md`](../DESIGN.md) 가 기준이고 값은 `ClaudeUsageTray/Views/Theme.xaml` 에만 있다(#392). 창에는 색을 직접 적지 않고 키를 쓴다.

| 용도 | 키 |
| --- | --- |
| 본문(이름·제목·퍼센트·값) | `TextPrimary` |
| 등급 배지·체크박스 문구 | `TextBody` |
| 섹션 제목(팝업)·보조(초기화 문구·요약·안내) | `TextSecondary` |
| 흐린 안내(출처·노트, 빈 상태) | `TextDim` |
| 경고(한도 도달·키 거절 등 사용자가 조치) | `WarningBrush` |
| 오류 | `DangerBrush` |
| 막대 바탕(track) | `TrackBrush` |
| 줄 hover 배경 | `HoverBrush` |
| 시간선 마커 | `TextPrimary` |

공급자 색은 아이콘 칸과 막대에만 쓴다. 퍼센트 글자는 모두 `TextPrimary` 다.

| 공급자 | 색 | 막대 스타일 |
| --- | --- | --- |
| Claude | `ClaudeBrush` | `UsageBarStyle` |
| Codex | `CodexBrush` | `CodexBarStyle` |
| OpenCode | `OpenCodeBrush` | `OpenCodeBarStyle` |
| DeepSeek(100milionseek) | `DeepSeekBrush` | `DeepSeekBarStyle` |
| Antigravity | `AntigravityBrush` | `AntigravityBarStyle` |

새 공급자는 `Theme.xaml` 에 색 하나를 더하고, `GaugeBar` 를 이어받은 막대 스타일에서 `Foreground` 만 정한 뒤 이 표와 `DESIGN.md` 에 한 줄씩 넣는다.

## 2. 공급자 섹션

1. **접힌 줄** — `AgentRowBtn` 버튼 안에 3열 Grid: 12×12 아이콘 칸(모서리 3, `OnServiceBrush` 글자 8pt) · 이름 11pt SemiBold · 대표 퍼센트 13pt SemiBold(둘 다 `TextPrimary`). 값이 없으면 `—`.
2. **펼친 본문** — `Margin="10,6,10,0"`, 펼침 상태(`IsXxxFocused`)일 때만 보인다. 한 번에 한 섹션만 펼친다(`FocusedProvider`).
3. 본문 순서: 등급 배지 → 게이지 행들 → 부가 줄(한도 도달·크레딧) → 안내 → 출처 노트(10pt `TextDim`). 크레딧 줄은 Style 트리거에 자기 표시 설정(`ShowClaudeExtraCredits`·`ShowConsoleCredits`·`ShowCodexCredits`·`ShowAntigravityCredits`) False → Collapsed 를 넣어 설정 `크레딧 표시` 체크박스를 따른다(#354). 새 크레딧 줄은 설정·체크박스를 하나 더하고 `CreditRows_FollowTheirOwnDisplaySetting` 에 넣는다.
4. 섹션 사이 간격은 바깥 StackPanel `Margin="0,0,0,8"`.
5. **간단히 보기** 목록(`MiniUsageContent`, 작업 표시줄 위 고정)에도 같은 공급자 줄을 넣는다 — 이름 11pt `TextPrimary` · 막대(스타일 기본 높이, 아래 시간선 틀 안) · 퍼센트 11pt. 막대의 시간선은 그 퍼센트를 낸 창의 것이다(여러 창을 묶은 값이면 `LeadRow` 처럼 값을 고른 행, #359). 마커는 null 이 될 수 있는 행에 직접 묶지 않고 `MarkerRow`(행이 없으면 시간선 없는 빈 행 `QuotaGaugeRow.NoTimeline`)에 묶는다 — null 경로는 디버그 출력에 바인딩 진단을 남긴다(#361, `PopupBindingTraceTests`).

## 3. 게이지

**막대**
- 높이는 막대 스타일의 값(4)을 그대로 쓴다. `ProgressBar` 에 `Height` 를 직접 주지 않는다.
- 막대는 높이 8 틀 안에 두고(`<Grid Height="8" Margin="0,4,0,0" ToolTip="{…PaceTip}">`), 같은 틀에 시간선 마커를 겹친다: `<views:TimelineMarker Percent="{Binding …TimePercent}" Visibility="{Binding Has…Timeline, Converter={StaticResource BoolToVisibility}}"/>` (너비 1.5 · 높이 8 · `TextPrimary` · 모서리 1 은 `Views/TimelineMarker.cs` 가 그린다, #237). 마커를 Grid 열로 손수 짜지 않는다 — `PopupGaugeBindingRuleTests` 가 막는다.
- 창 길이를 모르면 마커를 숨긴다(`HasTimeline`).
- **모든 막대에 시간선 틀을 둔다**(크레딧·간단히 보기 줄 포함, #359). 기간이 있는 값은 그 기간으로 그린다 — Console 크레딧은 지급(`granted_at`)부터 만료까지. 응답에 기간이 없는 막대(Claude 추가 사용)만 이름을 붙여 `PopupGaugeBindingRuleTests.EveryBar_SitsInATimelineFrame` 예외에 넣고, XAML 주석에 이유를 적는다.
- 값은 `Value` 가 아니라 `views:GaugeAnimation.Value="{Binding …}"` 로 묶는다 — 값이 바뀌면 막대가 차오른다(#322). 겹친 막대(페이스 오버레이)도 둘 다 이렇게 묶어야 같이 움직인다.

**행 — 두 종류만 쓴다**

| | 주 게이지 | 목록 행 |
| --- | --- | --- |
| 쓰는 곳 | 섹션의 대표 창(Claude·Codex 5시간·주간, DeepSeek 오늘), Antigravity 그룹 안 창(`5시간`·`주간`) | 여러 개가 나열되는 창(Codex 추가 한도, Claude 모델 한정 한도, 그룹 없는 레거시 행) |
| 이름 | 11.5pt(OpenCode 10.5pt), **Auto 열 — 잘리지 않는다** | 10.5pt, `*` 열, 길면 말줄임 + 전체 이름 툴팁 |
| 퍼센트 · 초기화 | 오른쪽 `DockPanel`: 퍼센트 11pt SemiBold + 초기화 10pt `TextSecondary`, 폭이 모자라면 **초기화 문구만 오른쪽 정렬 줄바꿈**(#234) | 오른쪽 가로 StackPanel: 퍼센트 11pt 굵게 + 초기화 10pt |
| 요약 | 퍼센트 전용(Claude·Codex·OpenCode·Antigravity)은 막대 아래 중복 줄을 두지 않고 라벨 툴팁에 둔다(#224). 토큰·횟수 등 추가 수치가 있는 행(DeepSeek)만 막대 아래 10pt `TextSecondary`, 줄바꿈 허용 | 막대 아래 10pt `TextSecondary`, 줄바꿈 허용 |
| 행 간격 | 행 아래 10 | 같음 |

- **Antigravity 그룹 블록**(#345, #346): 그룹 첫 행 위에 그룹 제목(`10.5pt SemiBold TextPrimary`)과 서버 포함 모델 요약(`9.5pt TextDim` 줄바꿈, 있을 때만)을 두고, 두 번째 이후 그룹 위에는 선 없이 6px 여백(`AntigravityGroupGap`)을 더한다(아래 "구분선" 규칙, #354). 그룹 안의 각 창은 Claude·Codex 주 게이지 규칙(`11.5pt` `Auto` 짧은 창 이름 + 라벨 툴팁 요약 + `*` `DockPanel`, 막대 아래 중복 요약 줄 없음)을 따르고, 아직 쓰지 않아 `resetTime` 없이 온 0% 창은 초기화 자리에 `미사용` 을 표시한다.
- 절대 시각(`(11-20 09:00)`)은 줄바꿈으로 둘로 갈리지 않게 NBSP 로 묶는다(`UsageCalculator.FormatResetLabel`).
- 퍼센트 글자는 `TextPrimary`, 막대 스타일은 그 공급자 것.

**구분선 — 게이지와 헷갈리지 않게**(#351, #354)

가로 구분선(1px `LineBrush`)은 빈 막대 바탕(4px `TrackBrush`)과 색이 같아, 게이지 근처에 오면 "0% 막대"로 읽힌다.
실제로 Antigravity 크레딧 위(0% 주간 막대 + 구분선이 두 줄로 보임), Codex `ChatGPT 이미지 생성` 아래(그 줄의 빈 막대처럼 보임),
Claude 마지막 크레딧 막대와 `7일 사용 추이` 사이에서 헷갈렸다.

1. 펼친 본문의 **게이지 영역**(게이지 행·목록 행·부가 줄·안내 줄) 안이나 바로 뒤에는 가로선을 두지 않는다.
2. 블록 사이는 **여백**으로 나눈다 — 게이지 영역 → 토큰 타일 12~14, 게이지 영역 → 제목 있는 블록(차트 등) 20, 게이지 그룹 사이 행 간격 10 + 6.
3. 가로선은 **위가 게이지가 아니고 아래가 제목 있는 블록**일 때만 쓴다. 지금은 Claude 차트 뒤 `오늘의 토큰` 앞(`ClaudeTodayTokensDivider`) 하나이고,
   차트가 숨는 모드(작업 표시줄 위 고정)에서는 선을 투명하게 해 여백만 남긴다.
4. 새 가로선이 꼭 필요하면 이 조건을 지키는 자리인지 보고 이름을 붙여 `PopupGaugeBindingRuleTests.HorizontalRules_AppearOnlyWhereTheyCannotPassForAGauge` 의 허용 목록에 넣는다.
   설정 창 구역 사이 구분선(5절)은 게이지가 없어 이 규칙과 상관없다.

## 4. 안내 줄

| 종류 | 모양 |
| --- | --- |
| 정보(잠시 못 읽음, 동기화 값 대기) | 10pt `TextSecondary` 이탤릭, 줄바꿈 |
| 조치 필요(키 거절, 한도 도달, 결제 실패) | 10pt `WarningBrush`, 줄바꿈 |
| 오류 | 10pt `DangerBrush`, 줄바꿈 |
| 출처·노트 | 10pt `TextDim` |

빈 문자열이면 자리도 차지하지 않게 `StringToVisibility` 로 접는다.

## 5. 설정 창

- 구역 제목 `SectionLabel`, 구역 사이 1px `LineBrush` 구분선.
- 구역 제목은 `TextPrimary`, 설명 11pt `TextDim` 줄바꿈, 상태 문구 11pt `TextSecondary`.
- 입력 칸은 `DarkTextBox`·`DarkPasswordBox`. 저장값을 다시 보여 주지 않는 비밀 칸은 "저장된 값 있음" 문구 + 지우기 `LinkBtn`.
- 보조 동작은 `LinkBtn`. 칸 옆의 주 동작 버튼(저장 등)은 `PrimaryButton`, 그 밖의 버튼은 `SecondaryButton` — 기본 WPF 템플릿은 비활성일 때 흰 상자로 그려지므로 쓰지 않는다.

## 6. 문구

- 모든 문구는 `LocalizationService.cs` 에 ko·zh·ja·en 네 언어로(`AGENTS.md` 3).
- 줄에 들어가는 이름은 짧게 — 서비스 이름처럼 긴 고유명사는 섹션 제목이나 출처 노트로 보낸다.
- 게이지 창 이름은 기간만 쓴다 — `5시간`·`7일`·`주간`(창 길이를 모르면 `단기 한도`·`장기 한도`). 한·중·일에 "윈도우/窗口/ウィンドウ" 를 붙이지 않는다(영어 `window` 는 유지, #359, `LocalizationServiceTests.GaugeRowLabels_DoNotSayWindow`).

## 7. 확인

- 팝업·설정 창을 이미지로 렌더해 눈으로 본다: `CUT_UI_SNAPSHOT_DIR=<폴더> CUT_UI_SNAPSHOT_LANG=ko|en dotnet test --filter UiSnapshotTests`. 새 섹션은 `UiSnapshotTests` 에 펼친 화면을 추가한다.
- 주 게이지 행은 `WindowRowLayoutTests` 처럼 네 언어·가장 긴 초기화 문구에서 이름·퍼센트·초기화가 겹치거나 잘리지 않는지 본다.
