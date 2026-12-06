# Backlog

완료된 작업을 다시 열지 않고 뒤로 미룬 개선점입니다. 항목마다 무엇을·왜·영향 범위를 적습니다.
진행할 때는 README 이슈 섹션과 GitHub Issue 로 옮깁니다.

## 크레딧의 관측 시각을 할당량과 따로 두기 (PR #368 Codex 리뷰, 2026-12-06)

- **무엇을**: 할당량 없이 크레딧만 새로 읽힌 스냅샷을 직전 할당량에 이어 붙일 때(`UsageSyncQuotaSnapshot.WithCreditsFrom`:
  공유 폴더 `PreservePreviousQuotaIfNeeded`, PC 동기화 `PeerSyncHub.Upsert`, 휴대폰 피드 `MobileUsageFeed.Publish`),
  크레딧은 직전 할당량의 `ObservedAtUtc` 를 그대로 물려받는다. 크레딧 전용 관측 시각(예: `CreditsObservedAtUtc`, 선택 필드)을 두고
  `MainViewModel.SelectCodexCredits`·콘솔 크레딧 선택과 휴대폰 `AccountAggregator.freshest` 가 그 시각으로 고르게 한다.
- **왜**: PC A 가 10:00 에 할당량, 12:00 에 크레딧만 읽고 PC B 가 11:00 에 크레딧을 보냈으면, A 의 12:00 크레딧이 10:00 값처럼 보여
  B 의 더 오래된 잔액이 뽑힌다. A 의 할당량이 다시 성공하면 풀린다. v1.78.0 이전에는 이 경우 A 의 크레딧이 아예 사라졌으므로
  지금도 그보다는 낫다.
- **영향 범위**: 동기화 스냅샷·휴대폰 피드 프로토콜(선택 필드 추가, `docs/MOBILE_PROTOCOL.md`·픽스처), PC 선택 함수, 휴대폰 집계.
  데이터 손실·보안 문제는 아니고, 여러 PC 가 같은 계정의 크레딧을 읽을 때 잔액이 한 번 갱신만큼 늦게 보일 수 있다.
