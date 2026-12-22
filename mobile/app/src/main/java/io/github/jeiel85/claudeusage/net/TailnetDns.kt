package io.github.jeiel85.claudeusage.net

import okhttp3.Dns
import java.net.Inet4Address
import java.net.InetAddress
import java.net.UnknownHostException

/**
 * DNS for the Tailscale path: a `*.ts.net` name counts only when it resolves into 100.64.0.0/10.
 * With MagicDNS off (or answered by the Wi-Fi's own DNS) the name could point at any machine, and that
 * path carries the bearer token over plain HTTP (docs/DECISIONS.md D-5).
 */
class TailnetDns(private val system: Dns = Dns.SYSTEM) : Dns {

    override fun lookup(hostname: String): List<InetAddress> =
        system.lookup(hostname).filter { a ->
            a is Inet4Address && RouteSelector.ipv4(a.hostAddress.orEmpty())?.let(RouteSelector::isTailnet) == true
        }.ifEmpty { throw UnknownHostException("$hostname is not a Tailscale address") }
}
