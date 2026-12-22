package io.github.jeiel85.claudeusage.net

import okhttp3.Dns
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertThrows
import org.junit.Test
import java.net.InetAddress
import java.net.Proxy
import java.net.UnknownHostException

/** A *.ts.net name answered by the Wi-Fi's own DNS must not send the token to that machine. */
class TailnetDnsTest {

    private fun dns(vararg answers: String) = TailnetDns(object : Dns {
        override fun lookup(hostname: String): List<InetAddress> = answers.map(InetAddress::getByName)
    })

    @Test
    fun keeps_only_tailnet_addresses() {
        val found = dns("192.168.0.9", "100.101.102.103", "fd7a:115c:a1e0::1").lookup("home-pc.tail1234.ts.net")
        assertEquals(listOf(InetAddress.getByName("100.101.102.103")), found)
    }

    @Test
    fun refuses_a_name_that_points_elsewhere() {
        assertThrows(UnknownHostException::class.java) { dns("203.0.113.7", "100.128.0.1").lookup("home-pc.tail1234.ts.net") }
    }

    @Test
    fun the_client_ignores_network_proxies_and_redirects() {
        assertEquals(Proxy.NO_PROXY, UsageApi.defaultClient.proxy)
        assertFalse(UsageApi.defaultClient.followRedirects)
    }
}
