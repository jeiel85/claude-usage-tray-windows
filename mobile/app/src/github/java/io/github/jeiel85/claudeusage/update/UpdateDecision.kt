package io.github.jeiel85.claudeusage.update

import android.content.pm.PackageInstaller
import java.util.concurrent.TimeUnit

/**
 * "확인할 때인가" 와 "알릴 만한가" 판단(Homebase 이식). 순수 함수만 두는 이유: 이 판단이 틀리면 가장 거슬린다 —
 * 너무 자주 확인하면 배경 트래픽이 되고, 느슨하면 이미 최신인 사용자에게 배너를 띄운다. 네트워크·저장소를 섞지 않아야
 * 그 규칙을 테스트로 고정할 수 있다. 상태(마지막 확인 시각, 건너뛴 버전)는 인자로 받고 저장은 호출부의 몫이다.
 */
internal object UpdateDecision {

    val CHECK_INTERVAL_MILLIS: Long = TimeUnit.DAYS.toMillis(1)

    /**
     * Input : 마지막으로 확인에 성공한 시각, 지금(epoch ms), 간격
     * Output: 지금 네트워크 확인을 해도 되는가
     * 핵심 로직: 확인한 적이 없으면(0) 한다. 미래 시각이면 한다 — 기기 시계가 앞당겨졌다 돌아오면 `now - last` 가
     *           음수가 되어 영원히 확인하지 않는 상태에 갇힐 수 있다. 조용히 죽어 있는 것보다 한 번 더 확인하는 편이 낫다.
     */
    fun shouldCheckNow(lastCheckedAt: Long, now: Long, interval: Long = CHECK_INTERVAL_MILLIS): Boolean {
        if (lastCheckedAt <= 0L) return true
        if (lastCheckedAt > now) return true
        return now - lastCheckedAt >= interval
    }

    /**
     * Input : 받은 manifest, 설치된 versionCode, 건너뛴 versionCode(없으면 0), 기기 SDK
     * Output: 배너를 띄울 새 버전인가
     * 핵심 로직: versionCode **정수 비교**만 쓴다(문자열 비교는 1.9.0 을 1.10.0 보다 크게 만든다). 같거나 낮으면 멈춘다 —
     *           로컬에서 올린 개발 빌드에 "구버전으로 업데이트" 를 띄우지 않는다. minSdk 가 기기보다 높으면 설치가 실패할 것을
     *           미리 아는 경우라 거른다.
     */
    fun shouldOffer(manifest: UpdateManifest, installedVersionCode: Int, skippedVersionCode: Int, deviceSdk: Int): Boolean {
        if (manifest.versionCode <= installedVersionCode) return false
        if (manifest.versionCode == skippedVersionCode) return false
        if (deviceSdk < manifest.minSdk) return false
        return true
    }

    /**
     * Input : 알릴 만한 versionCode, 이미 알림을 띄운 versionCode(없으면 0)
     * Output: 지금 Android 알림을 띄울까
     * 핵심 로직: **한 버전에 알림은 한 번.** 배경 확인은 하루에도 여러 번 돌고 캐시로 같은 판정을 반복하므로, 이 규칙이 없으면
     *           같은 새 버전을 매번 다시 알린다. 사용자가 알림을 지웠다면 그것도 답이다 — 앱 안 배너는 남는다.
     */
    fun shouldNotify(offeredVersionCode: Int, notifiedVersionCode: Int): Boolean = offeredVersionCode != notifiedVersionCode

    /**
     * Input : 자동 설치 설정, 알릴 versionCode, 이미 자동 설치를 시도한 versionCode(없으면 0)
     * Output: 이번 배경 확인에서 자동 설치를 시도할까(#281)
     * 핵심 로직: **한 버전에 자동 시도는 한 번.** 받기·확인·설치가 실패한 버전을 12시간마다 다시 받지 않는다 — 그 버전은 평소처럼
     *           알림과 수동 설치로 넘어간다. 앱이 화면에 있어 미룬 경우는 시도로 치지 않는다(호출부가 기록하지 않는다).
     */
    fun shouldAutoInstall(autoInstallEnabled: Boolean, offeredVersionCode: Int, attemptedVersionCode: Int): Boolean =
        autoInstallEnabled && offeredVersionCode != attemptedVersionCode

    /**
     * Input : 업데이트 확인·자동 설치 설정, 화면 때문에 미룬 versionCode(없으면 0), 이미 시도한 versionCode(없으면 0)
     * Output: 앱이 배경으로 간 지금 한 번 더 시도하도록 예약할까(#283)
     * 핵심 로직: 앱을 자주 여는 사람은 12시간 주기 잡이 매번 화면에 걸려 미뤄진다. 그래서 미룬 버전이 있으면 앱을 떠날 때 짧은 1회
     *           잡을 건다. 그사이 시도했거나(다른 잡이 먼저 돌았다) 설정을 껐으면 걸지 않는다.
     */
    fun shouldRetryDeferred(
        updatesEnabled: Boolean,
        autoInstallEnabled: Boolean,
        deferredVersionCode: Int,
        attemptedVersionCode: Int,
    ): Boolean = updatesEnabled && autoInstallEnabled && deferredVersionCode != 0 && deferredVersionCode != attemptedVersionCode

    /** 설정 카드가 보여 주는 마지막 자동 설치의 결과(#283). */
    enum class AutoInstallResult {
        /** 확인 없이 새 버전으로 바뀌었다. */
        INSTALLED,

        /** 시스템이 확인을 원해 알림으로 넘겼다. */
        NEEDS_CONFIRM,

        /** 받기·확인·설치 중 실패 — 평소 알림과 수동 설치로 넘어갔다. */
        FAILED,
    }

    data class AutoInstallRecord(val result: AutoInstallResult, val versionCode: Int, val versionName: String, val atMs: Long)

    /**
     * Input : 기록된 마지막 자동 설치 결과, 설치된 versionCode
     * Output: 설정 카드에 보일 기록, 보일 것이 없으면 null
     * 핵심 로직: 설치됨은 그대로 보인다(언제 바뀌었는지가 이 줄의 쓸모). 확인 대기·실패는 그 버전이 아직 설치되지 않았을 때만 —
     *           알림을 눌러 마쳤거나 직접 설치한 뒤에도 "확인을 기다림" 이 남으면 틀린 말이다.
     */
    fun lastAutoInstallToShow(record: AutoInstallRecord?, installedVersionCode: Int): AutoInstallRecord? = when {
        record == null -> null
        record.result == AutoInstallResult.INSTALLED -> record
        record.versionCode > installedVersionCode -> record
        else -> null
    }

    /**
     * Input : 설치 세션 결과(`PackageInstaller.EXTRA_STATUS`)
     * Output: 기록할 [AutoInstallResult], 기록하지 않으면 null
     * 핵심 로직: 성공은 아직 끝이 아니다 — 교체된 새 프로세스가 [AutoInstallResult.INSTALLED] 를 남긴다. ABORTED 는 우리가 옛 세션을
     *           버릴 때도 오므로 결과로 치지 않는다(진행 중 설치의 기록을 덮어쓰면 안 된다).
     */
    fun resultOfSessionStatus(status: Int): AutoInstallResult? = when (status) {
        PackageInstaller.STATUS_SUCCESS, PackageInstaller.STATUS_FAILURE_ABORTED -> null
        PackageInstaller.STATUS_PENDING_USER_ACTION -> AutoInstallResult.NEEDS_CONFIRM
        else -> AutoInstallResult.FAILED
    }

    /** What the settings card does with a "Check now" answer ([afterManualCheck]). */
    sealed interface ManualCheckAction {
        /** Offer this version: the card's install row and the dialog. */
        data class Offer(val manifest: UpdateManifest) : ManualCheckAction

        /** "You have the latest version" under the button. */
        data object ShowLatest : ManualCheckAction

        /** "Couldn't check, try again later" under the button. */
        data object ShowFailed : ManualCheckAction

        /** Say and change nothing. */
        data object Nothing : ManualCheckAction
    }

    /**
     * Input : "지금 확인" 의 결과, 결과가 돌아온 **지금** 업데이트 확인이 켜져 있는가
     * Output: [ManualCheckAction]
     * 핵심 로직: 확인하는 동안 업데이트를 껐으면 늦게 온 결과로 권할 버전을 되살리지 않는다(Codex 리뷰, #250) — 끄기가 이미 비운
     *           상태를 덮어 홈 배너와 창이 꺼진 설정을 거스르게 된다. 컴포저블 밖의 순수 함수라 이 경합을 테스트로 고정한다.
     */
    fun afterManualCheck(result: UpdateRefresh.ManualResult, enabledNow: Boolean): ManualCheckAction =
        if (!enabledNow) {
            ManualCheckAction.Nothing
        } else {
            when (result) {
                is UpdateRefresh.ManualResult.Offer -> ManualCheckAction.Offer(result.manifest)
                UpdateRefresh.ManualResult.UpToDate -> ManualCheckAction.ShowLatest
                UpdateRefresh.ManualResult.Failed -> ManualCheckAction.ShowFailed
                UpdateRefresh.ManualResult.Disabled -> ManualCheckAction.Nothing // the check never ran
            }
        }
}
