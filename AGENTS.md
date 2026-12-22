# Claude Usage Tray Windows — Agent Rules

이 문서는 에이전트가 프로젝트에서 작업할 때 준수해야 할 **핵심 가이드라인**을 담고 있습니다.

---

## ⚠️ 작업 전 필수 확인 사항

```powershell
# 최신 소스 동기화 및 상태 확인
git fetch origin && git pull origin master && git status
```

---

## 📋 핵심 개발 규칙

### 0. 이슈 기반 개발
- **모든 개발/수정은 반드시 `README.md`의 이슈 섹션에 먼저 등록 후 시작한다.**
- **사용자가 제기한 작업 이슈는 `README.md` 등록과 함께 GitHub Issue도 반드시 생성하여 이력을 관리한다.**
- 이슈 등록 시 분류(버그, 기능, 개선)와 목표를 명시한다.

### 1. 하드코딩 금지
- 사용자 경로는 항상 `Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)` 등을 사용하여 동적으로 생성한다.

### 2. 보안 및 무결성
- 자동 업데이트는 업데이트 서명(`ClaudeUsageTray.exe.sig`, `UpdateSignature.cs`)이 맞는 exe 만 설치한다. 검증 없이 설치하는 경로를 만들지 않는다(`docs/DECISIONS.md` D-1). 서명 개인키는 메인 체크아웃 `.keystore/update-signing.pem`(+ `update-signing.properties`)에만 있고 절대 커밋·출력하지 않는다.
- ntfy 토픽은 20자 이상, 허용 문자(`^[a-z0-9_\-@.]+$`)만 사용하도록 검증한다.

### 3. 다국어 지원 (Localization)
- 모든 새 문자열은 `LocalizationService.cs`에 4개 언어(ko, zh, ja, en)를 모두 추가한다.
- `Loc.Name` 패턴을 유지한다.

### 3-1. 화면 디자인
- 색·버튼·막대·모서리는 [`DESIGN.md`](DESIGN.md) 를 따른다. PC 는 `Views/Theme.xaml` 의 키(코드는 `Theme.Brush`), 휴대폰은 `Palette` 만 쓰고 색을 직접 적지 않는다(`ThemeRuleTests`).
- 팝업·설정 창에 공급자 섹션·게이지·안내 줄·입력 칸을 넣거나 고칠 때는 **먼저 [`docs/UI_GUIDELINES.md`](docs/UI_GUIDELINES.md) 를 읽고 그 규칙(색·막대 높이·주 게이지/목록 행·안내 줄·설정 탭 스크롤)을 따른다.** 새 패턴이 필요하면 같은 PR 에서 문서를 고친다.
- 화면을 바꾸면 `UiSnapshotTests` 로 렌더해 눈으로 확인한다(문서 7절).

### 4. 품질 및 안정성
- 사용하지 않는 변수/경고를 방치하지 않는다.
- `IDisposable` 리소스는 반드시 정리한다.
- 파일 접근 시 `FileShare.ReadWrite`를 사용하여 충돌을 방지한다.

### 5. 즉시 배포 원칙 (CD 우선)
- 주요 기능 추가나 버그 수정이 완료되어 `master` 브랜치에 푸시된 경우, **반드시 즉시 버전을 올리고(bump) 태그를 생성하여 푸시**한다.
- 이는 사용자가 수동 빌드 없이 GitHub Actions를 통해 즉시 최신 버전을 내려받을 수 있도록 하기 위함이다.
- 태그 생성 전 `csproj`의 버전과 `CHANGELOG.md`가 최신화되었는지 재확인한다.
- 릴리즈 태그/푸시 전에 가능한 경우 로컬에서 실제 실행 검증을 먼저 수행한다. 이 규칙은 CI 릴리즈 확인을 대체하지 않으며, 로컬 빌드나 실행이 환경상 불가한 경우에만 예외적으로 생략할 수 있고 그 사유를 기록한다.

### 6. 작업 완료 후 자동 릴리즈 사이클
- **모든 코드 수정(버그 수정, 기능 추가, 개선) 완료 후 다음 작업을 자동으로 수행한다:**
  1. `dotnet build`로 빌드 검증 (0 warning, 0 error 필수). 가능한 경우 실제 앱 실행으로 릴리즈 경로를 먼저 검증한다. 로컬 빌드/실행이 환경상 불가한 경우에만 이 단계는 예외적으로 건너뛸 수 있으며, 그 사유를 기록한다.
     테스트는 `pwsh tools/test-like-ci.ps1`(CI 와 같은 Release·`Category!=Network`, 러너처럼 코어 4개로 보이게 3회)로 돌린다 — 로컬 1회 통과로는 러너에서만 드러나는 경합을 못 잡는다(#213).
  2. 버전 bump (`csproj` `<Version>` 및 `<AssemblyVersion>` +1)
  3. `CHANGELOG.md` 최상단에 신규 버전 섹션 추가 (변경 내역 요약, ko/en 이중 언어)
  4. 커밋 → 태그(`v{x.y.z}`) → `git push origin master && git push origin v{x.y.z}`
  5. GitHub Release 생성 확인 (`gh release view v{x.y.z}` — `ClaudeUsageTray.exe`·`ClaudeUsageTray-Setup.exe` 자산 첨부 여부까지 검증)
  6. **업데이트 서명**: `pwsh tools/sign-release.ps1 v{x.y.z}` → `gh release view` 에 `ClaudeUsageTray.exe.sig` 가 있는지 확인. 서명이 없으면 v1.67.3 이상 앱은 그 버전을 받지 않는다(조용히 "최신").
  7. **(선택, `mobile/` 변경 및 서비스 계정 키 준비 시)** Play 스토어 업로드: `pwsh tools/publish-play.ps1 v{x.y.z}` 또는 GitHub Actions `Publish to Google Play` 워크플로 실행(`.keystore/play-service-account.json` 또는 `CUT_PLAY_SERVICE_ACCOUNT_JSON` 필요, 커밋·출력 금지).
- **사용자가 "새 버전 만들기" 같은 명시적 요청을 하지 않아도 위 사이클을 자동 실행한다.**
- 단, 사용자가 "아직 릴리즈 하지 마" 또는 "커밋만 해" 등 명시적으로 보류 의사를 밝힌 경우에는 릴리즈를 생성하지 않는다.

---

## 🧠 판단 및 의사결정 원칙

### 6. 사용자 요청에 대한 냉정한 검토
- **사용자의 제안이나 수정 요청을 무조건 수용하지 않는다.**
- 모든 요청은 **팩트(fact)**, **보편적이고 객관적인 상식**, **프로젝트 기술 부채 및 유지보수성**을 기준으로 냉정하게 검토한다.
- "~하면 좋을 것 같습니다", "~해 주세요" 등의 요청에도, 실제로 프로젝트에 도움이 되는지, 부작용은 없는지, 더 나은 대안은 없는지를 먼저 판단한다.
- 잘못되었거나 비효율적인 요청, 프로젝트 방향과 맞지 않는 요청에 대해서는 **정중하지만 단호하게 반대 의견을 제시**한다.
- "네, 맞습니다", "좋습니다" 등의 무조건적 긍정은 금지한다. 답변 전 반드시 스스로에게 "이것이 정말 맞는가?"를 묻는다.

---

## 🔄 레슨 런 (Lessons Learned — 반복 실수 방지)

### 빌드 및 배포
- **버전 번호 삼위일체 (v1.21.9 교훈)**: 배포 전 다음 세 곳의 버전 번호가 반드시 일치하는지 전수 검사한다. 하나라도 다르면 업데이트 알림 루프에 빠지거나 버전 정보가 불일치하게 된다.
    1.  `ClaudeUsageTray.csproj`: `<Version>` 및 `<AssemblyVersion>`
    2.  `CHANGELOG.md`: 최상단 신규 버전 섹션 헤더 (예: `## [1.21.9]`)
    3.  `git tag`: 실제 푸시하는 태그명 (예: `v1.21.9`)
- **버전업 = GitHub Release 확인까지가 배포 완료**: 버전 번호를 올리고 태그 push까지만 하면 절반이다. GitHub Release가 실제로 생성되고 `ClaudeUsageTray.exe` 자산이 첨부돼야 배포가 끝난 것이다. 버전업 시 반드시 아래 순서를 모두 완료한다:
  ```bash
  # 1. 버전 bump: csproj + CHANGELOG 수정 후 커밋
  # 2. 태그 생성 및 push (CI가 GitHub Release 자동 생성)
  git tag v{버전}
  git push origin master && git push origin v{버전}
  # 3. GitHub Release 생성 확인 — exe 자산 첨부 여부 필수 검증
  gh release view v{버전}
  # 4. 업데이트 서명(배포 PC 에서) — ClaudeUsageTray.exe.sig 가 붙어야 배포 완료
  pwsh tools/sign-release.ps1 v{버전}
  ```
- **릴리즈는 반드시 태그 push로**: 이 프로젝트의 CI(`release.yml`)는 브랜치 push에 반응하지 않고 **`v*` 형식의 태그 push에만 트리거**된다. 버전 bump 커밋 후 태그를 붙이지 않으면 GitHub Release가 생성되지 않는다.
- **WPF 트리밍 제한**: WPF/WinForms 앱에서 `PublishTrimmed=true` 옵션은 리소스 로딩 오류 및 빌드 실패를 유발하므로 사용하지 않는다.
- **ReadyToRun 주의**: `PublishReadyToRun=true`는 시작 속도를 개선하지만, 특정 환경(런타임 버전 미세 차이 등)에서 실행 즉시 크래시를 유발할 수 있다. 앱 실행 불가 보고 시 최우선 제거 대상이다.
- **단일 파일 배포 확인**: `PublishSingleFile=true` 설정 시, `SelfContained=false`인 경우 반드시 사용자의 PC에 해당 버전의 .NET Runtime이 설치되어 있어야 한다. (미설치 시 아무 반응 없이 종료됨)
- **태그 푸시 후 모니터링**: 릴리즈 태그(`v*`)를 푸시한 후에는 반드시 [GitHub Actions](https://github.com/jeiel85/claude-usage-tray-windows/actions)를 모니터링하여 빌드 및 릴리즈가 성공적으로 완료되는지 확인한다. 빌드 실패 시 즉시 원인을 파악하고 태그 재발행 등의 조치를 취해야 하며, 실제 릴리즈 자산이 생성될 때까지 작업을 종료하지 않는다.
- **릴리즈 자산 검증**: GitHub 릴리즈 생성 후 반드시 파일 크기(최소 수 MB 이상)와 릴리즈 노트가 정상적으로 포함되었는지 확인한다. 특히 단일 실행 파일(`ClaudeUsageTray.exe`)이 정상적으로 업로드되었는지 검증한다.

### GitHub Actions (CI/CD)
- **릴리즈 노트 추출**: `awk` 보다는 `sed`와 정규표현식을 조합하여 `CHANGELOG.md`의 특정 버전 섹션(예: `## [1.x.x]`)을 추출하는 것이 버전 형식 변화에 더 강인하다.
- **태그 재발행**: 빌드 오류로 태그를 다시 달아야 할 경우, 로컬과 원격의 태그를 모두 삭제(`git tag -d`)한 후 다시 푸시해야 한다.
- **GitHub Issue 본문 개행 보존**: `gh issue create/edit --body`에 `\n` 이스케이프 문자열을 직접 넣지 말고, PowerShell here-string(`@' ... '@`) 또는 `--body-file`을 사용해 실제 줄바꿈으로 작성한다.

### 안정성 가이드
- **최적화 옵션 최소화**: `ReadyToRun`이나 `Trimming`은 빌드 서버와 사용자 환경의 미세한 차이(런타임 패치 버전 등)로 인해 실행 불가 문제를 일으킬 확률이 높으므로, 데스크톱 WPF 앱에서는 가급적 사용을 피한다.

### 자동 업데이트
- **PowerShell 전환**: 배치 스크립트보다 PowerShell이 프로세스 종료/교체 안정성이 높다.
- **한글 경로**: 배치 스크립트 사용 시 UTF-8 BOM이 없으면 한글 경로에서 실패한다.

### 인증 및 계정
- **Atomic Write 감지**: Claude 앱은 파일 쓰기 시 임시 파일 생성 후 Rename하므로 `Renamed` 이벤트 감지가 필수다.
- **Rate Limit 상태**: 계정 전환 시 이전 계정의 `Retry-After` 상태를 반드시 초기화해야 한다.

---

## 🧩 새 코드에 늘 적용되는 규칙

버전별 구조·함정은 [`docs/IMPLEMENTATION_NOTES.md`](docs/IMPLEMENTATION_NOTES.md) 에 있다. **기능을 고치기 전에 관련 클래스·파일 이름으로 이 문서를 검색**하고, 릴리스 때 새로 생긴 규칙은 그 문서 맨 위에 적는다(여기에는 어느 작업에나 걸리는 것만 둔다).

- **설정 저장**: 일부 값만 바꿀 때는 `Load`→`Save` 대신 `SettingsService.Update(...)` 를 쓴다(다른 스레드의 저장을 덮어쓰지 않게).
- **실행하는 파일**은 `%TEMP%` 에 두지 않고 `PrivateFolder.Ensure(이름)` 아래에 둔다(D-6). 네이티브 DLL 이 든 패키지를 넣으면 `NativeLibraries` 에도 추가한다.
- **다른 PC 로 나가는 연결**은 `PeerSyncClient.CreateHandler` 로만 만든다(D-5). 로그인용 WebView2 를 새로 만들면 `WebViewHardening.Apply` 를 부른다.
- **무거운 읽기**(로그 스캔 등)는 `Task.Run` 안에서 한다 — `await` 뒤는 UI 스레드라 화면이 멈춘다.
- **팝업 막대**는 `views:GaugeAnimation.Value` 로 묶고 `views:TimelineMarker` 가 든 틀 안에 둔다.
- **테스트**: 실제 외부 API 를 부르면 `[Trait("Category", "Network")]`, `Loc` 문구를 쓰면 `[Collection("WpfTests")]`, 환경 변수가 필요하면 `[RequiresEnvironmentFact("VAR")]` 를 붙인다.
- **휴대폰**: 앱 내 업데이트 코드·권한은 `mobile/app/src/github/` 에만 둔다. `applicationId` 는 `com.jeiel85.aiusage`, Kotlin 패키지는 `io.github.jeiel85.claudeusage` 다.
