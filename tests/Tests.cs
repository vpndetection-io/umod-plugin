using System;
using System.Collections.Generic;
using Verdict = Oxide.Plugins.VPNDetection.Verdict;

internal static class Tests
{
    private static int failed;

    private static readonly Dictionary<string, bool> VpnAndTor = new Dictionary<string, bool>
    {
        ["is_vpn"] = true,
        ["is_tor"] = true,
        ["is_hosting"] = false,
    };

    private static int Main()
    {
        Check("a VPN is kicked", Verdict.Decide(200, "{\"is_vpn\":true,\"is_tor\":false}", VpnAndTor),
            kick: true, flag: "is_vpn", cacheable: true);
        Check("Tor is kicked", Verdict.Decide(200, "{\"is_vpn\":false,\"is_tor\":true}", VpnAndTor),
            kick: true, flag: "is_tor", cacheable: true);
        Check("a clean answer lets in", Verdict.Decide(200, "{\"is_vpn\":false,\"is_tor\":false}", VpnAndTor),
            kick: false, cacheable: true);
        Check("a flag turned off never kicks",
            Verdict.Decide(200, "{\"is_vpn\":false,\"is_tor\":false,\"is_hosting\":true}", VpnAndTor),
            kick: false, cacheable: true);
        Check("a missing is_vpn lets in, noted and not cached", Verdict.Decide(200, "{\"is_tor\":false}", VpnAndTor),
            kick: false, cacheable: false, note: true);
        Check("a missing is_vpn still kicks Tor", Verdict.Decide(200, "{\"is_tor\":true}", VpnAndTor),
            kick: true, flag: "is_tor", cacheable: true);
        Check("a spent key's 429 lets in", Verdict.Decide(429, "", VpnAndTor),
            kick: false, cacheable: false, error: true);
        Same("a refusal is logged in the API's words",
            Verdict.Decide(429, "{\"error\":\"lookups without an API key are used up\"}", VpnAndTor).Error,
            "lookups without an API key are used up");
        Same("a refusal with no words is its status", Verdict.Decide(429, "", VpnAndTor).Error, "HTTP 429");
        Same("a refusal with blank words is its status", Verdict.Decide(502, "{\"error\":\"\"}", VpnAndTor).Error,
            "HTTP 502");
        Check("a capped answer lets in", Verdict.Decide(200, "{\"cap_reached\":true,\"is_tor\":false}", VpnAndTor),
            kick: false, cacheable: false, error: true);
        Check("a server error lets in", Verdict.Decide(500, "oops", VpnAndTor),
            kick: false, cacheable: false, error: true);
        Check("a timeout lets in", Verdict.Decide(0, null, VpnAndTor),
            kick: false, cacheable: false, error: true);
        Check("an unreadable answer lets in", Verdict.Decide(200, "<html>", VpnAndTor),
            kick: false, cacheable: false, error: true);
        Same("an address alone", Verdict.Address("203.0.113.7"), "203.0.113.7");
        Same("an address with its port", Verdict.Address("203.0.113.7:28015"), "203.0.113.7");
        Same("IPv6 alone", Verdict.Address("2001:db8::1"), "2001:db8::1");
        Same("IPv6 with its port", Verdict.Address("[2001:db8::1]:28015"), "2001:db8::1");
        Same("no address", Verdict.Address(""), null);
        Console.WriteLine(failed == 0 ? "ok: verdict tests" : $"{failed} verdict test(s) failed");
        return failed == 0 ? 0 : 1;
    }

    private static void Check(string name, Verdict.Result got, bool kick, bool cacheable, string flag = null,
        bool note = false, bool error = false)
    {
        bool ok = got.Kick == kick && got.Cacheable == cacheable && got.Flag == flag
            && (got.Note != null) == note && (got.Error != null) == error;
        Report(name, ok, $"kick={got.Kick} flag={got.Flag} cacheable={got.Cacheable} note={got.Note} error={got.Error}");
    }

    private static void Same(string name, string got, string want)
    {
        Report(name, got == want, $"got {got ?? "null"}, want {want ?? "null"}");
    }

    private static void Report(string name, bool ok, string detail)
    {
        if (!ok)
        {
            failed++;
            Console.WriteLine($"FAIL {name}: {detail}");
        }
    }
}
