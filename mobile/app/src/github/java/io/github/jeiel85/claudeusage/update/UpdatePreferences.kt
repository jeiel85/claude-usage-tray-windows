package io.github.jeiel85.claudeusage.update

import android.annotation.SuppressLint
import android.content.Context

/**
 * 업데이트 확인이 기억하는 값들(Homebase 이식). 읽는 쪽이 코루틴 밖(컴포지션·잡 시작)이라 SharedPreferences.
 */
internal class UpdatePreferences(context: Context) {

    private val prefs = context.applicationContext.getSharedPreferences(NAME, Context.MODE_PRIVATE)

    /** 사이드로드 전용 앱이라 기본 켜짐(Homebase M-4). 알림 탭에서 끌 수 있다 — GitHub 로 나가는 요청 자체에 대한 동의다. */
    fun isEnabled(): Boolean = prefs.getBoolean(KEY_ENABLED, true)

    fun setEnabled(enabled: Boolean) = prefs.edit().putBoolean(KEY_ENABLED, enabled).apply()

    /** 마지막으로 확인에 **성공한** 시각. 실패는 기록하지 않는다 — 실패로 하루를 쓰면 잠깐 오프라인이던 사용자가 다음 날까지 못 본다. */
    fun lastCheckedAt(): Long = prefs.getLong(KEY_LAST_CHECKED_AT, 0L)

    fun setLastCheckedAt(at: Long) = prefs.edit().putLong(KEY_LAST_CHECKED_AT, at).apply()

    /** 마지막으로 받은 온전한 `update.json` 원문. 확인은 하루 1회지만 배너는 그 사이에도 떠 있어야 한다. */
    fun cachedManifest(): String? = prefs.getString(KEY_CACHED_MANIFEST, null)

    fun setCachedManifest(raw: String) = prefs.edit().putString(KEY_CACHED_MANIFEST, raw).apply()

    /** "이 버전 건너뛰기" 를 누른 versionCode, 없으면 0. */
    fun skippedVersionCode(): Int = prefs.getInt(KEY_SKIPPED_VERSION_CODE, 0)

    fun setSkippedVersionCode(versionCode: Int) = prefs.edit().putInt(KEY_SKIPPED_VERSION_CODE, versionCode).apply()

    /** 배경 확인이 Android 알림을 띄운 versionCode, 없으면 0([UpdateDecision.shouldNotify]). */
    fun notifiedVersionCode(): Int = prefs.getInt(KEY_NOTIFIED_VERSION_CODE, 0)

    fun setNotifiedVersionCode(versionCode: Int) = prefs.edit().putInt(KEY_NOTIFIED_VERSION_CODE, versionCode).apply()

    /** 배경 확인이 새 버전을 찾으면 그 자리에서 설치까지 할지(#281). 기본 켜짐 — 끄면 예전처럼 알림만. */
    fun isAutoInstallEnabled(): Boolean = prefs.getBoolean(KEY_AUTO_INSTALL, true)

    fun setAutoInstallEnabled(enabled: Boolean) = prefs.edit().putBoolean(KEY_AUTO_INSTALL, enabled).apply()

    /** 자동 설치를 시도한 versionCode, 없으면 0([UpdateDecision.shouldAutoInstall]). */
    fun autoInstallAttemptedVersionCode(): Int = prefs.getInt(KEY_AUTO_ATTEMPTED_VERSION_CODE, 0)

    fun setAutoInstallAttemptedVersionCode(versionCode: Int) =
        prefs.edit().putInt(KEY_AUTO_ATTEMPTED_VERSION_CODE, versionCode).apply()

    /**
     * 확인 없이 설치하도록 넘긴 versionCode, 없으면 0. 패키지가 교체된 새 프로세스가 이 값으로 "자동으로 업데이트했다" 를 알린다.
     * 프로세스가 곧 죽으므로 commit 으로 바로 쓴다.
     */
    fun installingVersionCode(): Int = prefs.getInt(KEY_INSTALLING_VERSION_CODE, 0)

    @SuppressLint("ApplySharedPref") // 의도적 — apply() 는 쓰기 전에 프로세스가 교체될 수 있다.
    fun setInstallingVersionCode(versionCode: Int) {
        prefs.edit().putInt(KEY_INSTALLING_VERSION_CODE, versionCode).commit()
    }

    /**
     * 앱이 화면에 있어 자동 설치를 미룬 versionCode, 없으면 0(#283). 앱이 배경으로 가면 이 값으로 한 번 다시 시도한다
     * ([UpdateDecision.shouldRetryDeferred]) — 다음 12시간 주기까지 기다리지 않게.
     */
    fun autoInstallDeferredVersionCode(): Int = prefs.getInt(KEY_AUTO_DEFERRED_VERSION_CODE, 0)

    fun setAutoInstallDeferredVersionCode(versionCode: Int) =
        prefs.edit().putInt(KEY_AUTO_DEFERRED_VERSION_CODE, versionCode).apply()

    /** 마지막 자동 설치의 결과(#283) — 설정 카드가 보여 준다. 없으면 null. */
    fun lastAutoInstall(): UpdateDecision.AutoInstallRecord? {
        val result = prefs.getString(KEY_LAST_AUTO_RESULT, null)
            ?.let { name -> UpdateDecision.AutoInstallResult.entries.firstOrNull { it.name == name } } ?: return null
        val versionName = prefs.getString(KEY_LAST_AUTO_VERSION_NAME, null) ?: return null
        return UpdateDecision.AutoInstallRecord(
            result,
            prefs.getInt(KEY_LAST_AUTO_VERSION_CODE, 0),
            versionName,
            prefs.getLong(KEY_LAST_AUTO_AT, 0L),
        )
    }

    /** 새 프로세스가 곧바로 읽는 경우(교체 직후)도 있어 commit 으로 쓴다. */
    @SuppressLint("ApplySharedPref")
    fun setLastAutoInstall(record: UpdateDecision.AutoInstallRecord) {
        prefs.edit()
            .putString(KEY_LAST_AUTO_RESULT, record.result.name)
            .putInt(KEY_LAST_AUTO_VERSION_CODE, record.versionCode)
            .putString(KEY_LAST_AUTO_VERSION_NAME, record.versionName)
            .putLong(KEY_LAST_AUTO_AT, record.atMs)
            .commit()
    }

    private companion object {
        const val NAME = "cut_update"
        const val KEY_AUTO_DEFERRED_VERSION_CODE = "auto_deferred_version_code"
        const val KEY_LAST_AUTO_RESULT = "last_auto_result"
        const val KEY_LAST_AUTO_VERSION_CODE = "last_auto_version_code"
        const val KEY_LAST_AUTO_VERSION_NAME = "last_auto_version_name"
        const val KEY_LAST_AUTO_AT = "last_auto_at"
        const val KEY_ENABLED = "enabled"
        const val KEY_LAST_CHECKED_AT = "last_checked_at"
        const val KEY_CACHED_MANIFEST = "cached_manifest"
        const val KEY_SKIPPED_VERSION_CODE = "skipped_version_code"
        const val KEY_NOTIFIED_VERSION_CODE = "notified_version_code"
        const val KEY_AUTO_INSTALL = "auto_install"
        const val KEY_AUTO_ATTEMPTED_VERSION_CODE = "auto_attempted_version_code"
        const val KEY_INSTALLING_VERSION_CODE = "installing_version_code"
    }
}
