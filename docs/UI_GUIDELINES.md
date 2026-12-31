# UI 가이드라인 — 사용량 팝업·설정 창

새 공급자·게이지·안내 줄을 넣을 때 기존 화면과 같아 보이게 하기 위한 규칙이다.
모양은 `ClaudeUsageTray/Views/Controls.xaml` 의 공용 부품에 있고 창은 그 부품만 쓴다.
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

공급자 색은 표식과 막대에만 쓴다. 퍼센트 글자는 모두 `TextPrimary` 다.

| 공급자 | 색 | 표식 | 표식 바탕 |
| --- | --- | --- | --- |
| Claude | `ClaudeBrush` | Cl | `ClaudeTintBrush` |
| Codex | `CodexBrush` | Cx | `CodexTintBrush` |
| OpenCode | `OpenCodeBrush` | Oc | `OpenCodeTintBrush` |
| DeepSeek(100milionseek) | `DeepSeekBrush` | Ds | `DeepSeekTintBrush` |
| Antigravity | `AntigravityBrush` | Ag | `AntigravityTintBrush` |

새 공급자는 `Theme.xaml` 에 색과 표식 바탕을 하나씩 더하고, 이 표와 `DESIGN.md`, 휴대폰 `forProvider`·`providerMark` 에 한 줄씩 넣는다.

## 2. 팝업의 짜임

1. 위에서 아래로 **제목 줄 → 고른 공급자의 펼친 화면 → 공급자 목록**. 펼친 화면은 하나뿐이다(`FocusedProvider`).
2. **공급자 목록** 은 `ProviderRow` 로 그린다 — 표식 · 이름 · 짧은 초기화 문구 · 막대 · 퍼센트. 한도를 모르면 `HasGauge=False` 로 막대를 빼고 그 자리에 상태 문구를 둔다(빈 막대는 0% 로 읽힌다). 퍼센트 대신 보일 글자(`—` 등)는 `PercentText` 로 준다.
3. **작업 표시줄 위 고정**(`MiniUsageContent`)도 같은 `ProviderRow` 를 쓴다. 막대의 시간선은 그 퍼센트를 낸 창의 것이다(여러 창을 묶은 값이면 `LeadRow` 처럼 값을 고른 행, #359). 마커는 null 이 될 수 있는 행에 직접 묶지 않고 `MarkerRow`(없으면 `QuotaGaugeRow.NoTimeline`)에 묶는다 — null 경로는 디버그 출력에 바인딩 진단을 남긴다(#361, `PopupBindingTraceTests`).
4. **펼친 화면 순서**: 이름·등급 배지 → 큰 게이지 → 나머지 게이지 → 부가 줄(한도 도달·크레딧) → 안내 → 토큰 타일·추이 → 출처 노트. 크레딧 줄은 자기 표시 설정(`ShowClaudeExtraCredits`·`ShowConsoleCredits`·`ShowCodexCredits`·`ShowAntigravityCredits`)이 꺼지면 접힌다(#354). 새 크레딧 줄은 설정·스위치를 하나 더하고 `CreditRows_FollowTheirOwnDisplaySetting` 에 넣는다.

## 3. 게이지

모양은 `Views/Controls.xaml` 한 곳에 있다. 창에는 `QuotaGauge`(이름까지)나 `GaugeTrack`(막대만)을 놓고 값만 묶는다. `ProgressBar`·`TimelineMarker` 를 창에 직접 쓰지 않는다 — `PopupGaugeBindingRuleTests` 가 막는다.

| | 큰 게이지 `IsLead` | 줄(기본) | 목록 줄 `TrimLabel` |
| --- | --- | --- | --- |
| 쓰는 곳 | 펼친 화면 맨 위 **하나** | 그 공급자의 다른 창 | 이름이 긴 한도(모델 한정·추가 한도) |
| 막대 두께 | 10 | 4 | 4 |
| 퍼센트 | 34pt SemiBold | 12pt SemiBold | 12pt SemiBold |
| 이름 | 13pt `TextBody`, 퍼센트 바로 옆 | 12pt, **잘리지 않는다** | 12pt, 말줄임 + 전체 이름 툴팁 |
| 초기화 | 11.5pt, 폭이 모자라면 오른쪽 정렬 줄바꿈(#234) | 11pt, 같음 | 11pt, 한 줄 |
| 페이스 문장 | 늘 | 시간을 앞섰을 때만 | 시간을 앞섰을 때만 |

- **페이스**: 문장·툴팁·막대 색은 `GaugePace.From` 하나에서 나온다. 차이 0.5%p 이하는 "적정 페이스", 창 초반은 "페이스 측정 중", 창 길이를 모르면 문장이 없다. 시간을 앞섰으면 시간선까지는 서비스 색, 넘은 만큼은 `WarningBrush` 다. 휴대폰은 `domain/Pace.kt` 가 같은 규칙이다 — 한쪽을 고치면 다른 쪽도 고친다.
- **조기 소진 경고**(`Warning`)가 있으면 페이스 문장 대신 그것만 보인다.
- **시간선**: 기간을 아는 막대에는 늘 준다(`TimePercent`·`HasTimeline`). Console 크레딧은 지급(`granted_at`)부터 만료까지다. 기간이 없는 막대(Claude 추가 사용)만 뺀다(#359).
- **차오름**: 값은 `GaugeTrack` 안에서 `GaugeAnimation` 으로 묶인다(#322). 목록(`ItemsControl`) 안의 막대는 `GaugeKey` 로 이름을 준다(`'<목록>:{0}'`).
- **요약**: 사용/잔량 문구는 이름 툴팁(`LabelTip`)에 둔다(#224). 토큰·횟수처럼 퍼센트에 없는 값만 `Note` 로 막대 아래에 둔다.
- **Antigravity 그룹 블록**(#345): 그룹 제목과 포함 모델 요약 아래에 창을 둔다. 아직 쓰지 않아 초기화 시각이 없는 0% 창은 초기화 자리에 `미사용` 을 적는다.
- 절대 시각(`(11-20 09:00)`)은 NBSP 로 묶어 둘로 갈리지 않게 한다(`UsageCalculator.FormatResetLabel`).

**가로선을 쓰지 않는다**(#351, #354). 1px 선은 빈 막대와 같아 보여 "0% 막대"로 읽힌다. 팝업의 블록은 여백과 제목으로만 나눈다(`HorizontalRules_AppearOnlyWhereTheyCannotPassForAGauge`, 허용 목록은 비어 있다).

**7일 추이**는 `UsageBars` 로 그린다. 외부 차트 부품을 쓰지 않는다.

## 4. 안내 줄

| 종류 | 스타일 |
| --- | --- |
| 정보(잠시 못 읽음, 동기화 값 대기) | `NoticeInfo` |
| 조치 필요(키 거절, 한도 도달, 결제 실패) | `NoticeAction` |
| 오류 | `NoticeError` |
| 출처·노트 | `NoticeSource` |

모두 줄바꿈한다. 빈 문자열이면 자리도 차지하지 않게 `StringToVisibility` 로 접는다.

## 5. 설정 창과 대화상자

- 설정 창은 740×624 고정이고 **왼쪽 메뉴 + 오른쪽 페이지**다. 메뉴를 바꿔도 창이 움직이지 않는다. 작업 영역이 낮으면 `AnchorToTrayCorner` 가 높이를 줄이고, 넘치는 내용은 페이지마다 스크롤한다. `TabItem` 의 내용이 곧 그 페이지의 `ScrollViewer`(`TabPage`)다.
- 페이지는 **묶음**(`GroupTitle` + `GroupCard`)으로 나누고, 카드 안은 **줄**(`RowFirst`, 다음부터 `Row`)로 채운다. 줄은 왼쪽에 이름(`RowLabel`)과 설명(`RowHint`), 오른쪽에 조작 하나.
- 켜고 끄기는 `Switch`. 스위치에 딸린 값은 꺼져 있으면 비활성으로 둔다.
- 저장값을 다시 보여 주지 않는 비밀 칸(`SecretInput`)은 "저장된 값 있음" 문구(`RowStatus`)와 지우기 버튼을 둔다.
- 칸 옆의 주 동작(저장 등)은 `PrimaryButton`, 그 밖은 `RowButton`, 웹으로 나가는 것은 `ExternalButton`.
- 대화상자(업데이트·확인·비용·휴대폰 연결)는 `WindowShell`·`WindowFrame`·`WindowTitle`·닫기 `IconButton` 으로 짠다. 창마다 제목 줄을 따로 그리지 않는다.

## 6. 문구

- 모든 문구는 `LocalizationService.cs` 에 ko·zh·ja·en 네 언어로(`AGENTS.md` 3).
- 줄에 들어가는 이름은 짧게 — 서비스 이름처럼 긴 고유명사는 섹션 제목이나 출처 노트로 보낸다.
- 게이지 창 이름은 기간만 쓴다 — `5시간`·`7일`·`주간`(창 길이를 모르면 `단기 한도`·`장기 한도`). 한·중·일에 "윈도우/窗口/ウィンドウ" 를 붙이지 않는다(영어 `window` 는 유지, #359, `LocalizationServiceTests.GaugeRowLabels_DoNotSayWindow`).

## 7. 확인

- 팝업·설정 창을 이미지로 렌더해 눈으로 본다: `CUT_UI_SNAPSHOT_DIR=<폴더> CUT_UI_SNAPSHOT_LANG=ko|en dotnet test --filter UiSnapshotTests`. 새 섹션은 `UiSnapshotTests` 에 펼친 화면을 추가한다.
- 트레이 우클릭 메뉴는 같은 테스트가 `tray-menu.png` 로, 아이콘은 `TrayIconAndMenuTests.RenderTrayIcons` 가 남긴다.
- 게이지 줄은 `WindowRowLayoutTests` 처럼 네 언어·가장 긴 초기화 문구에서 이름·퍼센트·초기화가 겹치거나 잘리지 않는지 본다.
