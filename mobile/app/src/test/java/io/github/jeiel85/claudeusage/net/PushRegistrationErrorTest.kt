package io.github.jeiel85.claudeusage.net

import io.github.jeiel85.claudeusage.data.PcEntry
import io.github.jeiel85.claudeusage.push.PushSubscription
import kotlinx.coroutines.runBlocking
import okhttp3.mockwebserver.MockResponse
import okhttp3.mockwebserver.MockWebServer
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Assert.fail
import org.junit.Before
import org.junit.Test
import java.io.IOException

/**
 * A PC refuses a push endpoint on a private network (#344). The phone must tell that apart from any other failure so
 * the notification settings can say why, for current PCs (`push_host_not_allowed`) and v1.72.13–v1.77.0 PCs
 * (`invalid_subscription` + the fixed message).
 */
class PushRegistrationErrorTest {

    private lateinit var server: MockWebServer
    private val api = UsageApi()

    @Before
    fun start() {
        server = MockWebServer().apply { start() }
    }

    @After
    fun stop() {
        server.shutdown()
    }

    private val pc get() = PcEntry("pc-1", "HOME-PC", listOf(Endpoint(Endpoint.LOOPBACK, "127.0.0.1", server.port, tls = false)), "dev-1", "t")
    private val subscription = PushSubscription("https://ntfy.home.lan/upAbc?up=1", "p", "a")

    private fun error(code: String, message: String) =
        MockResponse().setResponseCode(400).setBody("""{"schema":1,"error":"$code","message":"$message"}""")

    @Test
    fun current_pc_private_host_code() {
        server.enqueue(error("push_host_not_allowed", "Endpoint host is not allowed."))
        try {
            runBlocking { api.registerPush(pc, subscription) }
            fail("expected PushHostNotAllowedException")
        } catch (_: PushHostNotAllowedException) {
        }
    }

    @Test
    fun older_pc_message_is_recognized_too() {
        server.enqueue(error("invalid_subscription", "Endpoint host is not allowed."))
        try {
            runBlocking { api.registerPush(pc, subscription) }
            fail("expected PushHostNotAllowedException")
        } catch (_: PushHostNotAllowedException) {
        }
    }

    @Test
    fun other_rejections_stay_generic() {
        server.enqueue(error("invalid_subscription", "Subscription keys are invalid."))
        try {
            runBlocking { api.registerPush(pc, subscription) }
            fail("expected IOException")
        } catch (e: IOException) {
            assertTrue(e.message!!.contains("HTTP 400"))
        }
    }

    @Test
    fun rejection_parsing() {
        assertTrue(isPushHostRejection("""{"schema":1,"error":"push_host_not_allowed","message":"x"}"""))
        assertFalse(isPushHostRejection("""{"schema":1,"error":"invalid_subscription","message":"Endpoint must be an https URL."}"""))
        assertFalse(isPushHostRejection("not json"))
        assertFalse(isPushHostRejection(null))
    }

    @Test
    fun success_still_parses() = runBlocking {
        server.enqueue(MockResponse().setBody("""{"schema":1,"deviceId":"dev-1","registered":true}"""))
        assertEquals("dev-1", api.registerPush(pc, subscription).deviceId)
    }
}
