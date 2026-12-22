package io.github.jeiel85.claudeusage.net

import io.github.jeiel85.claudeusage.data.PcEntry
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.runBlocking
import kotlinx.coroutines.withTimeout
import okhttp3.Response
import okhttp3.WebSocket
import okhttp3.WebSocketListener
import okhttp3.mockwebserver.Dispatcher
import okhttp3.mockwebserver.MockResponse
import okhttp3.mockwebserver.MockWebServer
import okhttp3.mockwebserver.RecordedRequest
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test

/**
 * The phone takes the PC's current paths on every connection (#381). That is how a PC that turned Tailscale on after pairing
 * (or lost the Cloudflare Tunnel path, #379) becomes reachable from outside without pairing again.
 */
class EndpointRefreshTest {

    private lateinit var server: MockWebServer
    private var endpointsBody = ""
    private var endpointsStatus = 200

    @Before
    fun start() {
        server = MockWebServer()
        server.dispatcher = object : Dispatcher() {
            override fun dispatch(request: RecordedRequest): MockResponse = when (request.path) {
                "/api/v1/live" -> MockResponse().withWebSocketUpgrade(object : WebSocketListener() {
                    override fun onOpen(webSocket: WebSocket, response: Response) {
                        webSocket.send("""{"schema":1,"pcId":"pc-1","pcName":"HOME-PC","providers":[]}""")
                    }

                    override fun onClosing(webSocket: WebSocket, code: Int, reason: String) {
                        webSocket.close(1000, null) // answer the phone's close, or the server cannot shut down
                    }
                })
                "/api/v1/endpoints" -> MockResponse().setResponseCode(endpointsStatus).setBody(endpointsBody)
                else -> MockResponse().setResponseCode(404)
            }
        }
        server.start()
    }

    @After
    fun stop() {
        server.shutdown()
    }

    private val here get() = Endpoint(Endpoint.LOOPBACK, "127.0.0.1", server.port, tls = false)

    /** Connects, waits for the first live frame, and returns every endpoint list handed on for storing. */
    private fun connect(): List<List<Endpoint>> = runBlocking {
        val stored = mutableListOf<List<Endpoint>>()
        withTimeout(10_000) {
            UsageApi().live(PcEntry("pc-1", "HOME-PC", listOf(here), "dev-1", "secret-token"), onGoodEndpoint = {}, onEndpoints = { stored += it })
                .first { it is LiveState.Live }
        }
        stored
    }

    @Test
    fun paths_added_after_pairing_are_stored_on_the_next_connection() {
        val tailscale = Endpoint(Endpoint.TAILSCALE, "100.64.0.1", 47830, tls = false)
        // An old PC may still list the removed tunnel: that row is skipped, the rest is kept.
        endpointsBody = """{"schema":1,"endpoints":[${here.toJson()},{"transport":"cloudflare","host":"a.trycloudflare.com","port":443,"tls":true},${tailscale.toJson()}]}"""

        assertEquals(listOf(listOf(here, tailscale)), connect())

        val requests = List(server.requestCount) { server.takeRequest() }
        val refresh = requests.single { it.path == "/api/v1/endpoints" }
        assertEquals("Bearer secret-token", refresh.getHeader("Authorization"))
    }

    @Test
    fun a_failed_or_empty_answer_keeps_the_stored_paths() {
        endpointsBody = """{"schema":1,"endpoints":[]}"""
        assertTrue(connect().isEmpty())
        endpointsStatus = 500
        assertTrue(connect().isEmpty())
    }
}
