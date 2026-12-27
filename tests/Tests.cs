using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Answers = Oxide.Plugins.VPNDetection.Answers;
using PluginConfig = Oxide.Plugins.VPNDetection.PluginConfig;
using Verdict = Oxide.Plugins.VPNDetection.Verdict;

internal static partial class Tests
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
        var hosting = new Dictionary<string, bool>
        {
            ["is_vpn"] = true, ["is_tor"] = true, ["is_hosting"] = true, ["is_resproxy"] = true,
        };
        Verdict.Result partial = Verdict.Decide(200, "{\"is_vpn\":false,\"is_tor\":false}", hosting);
        Check("an answer with some of the flags is kept", partial, kick: false, cacheable: true);
        Same("the flags it lacks are named", string.Join(" ", partial.Missing), "is_hosting is_resproxy");
        Check("without a key it isn't, since the next lookup may have them",
            Verdict.Decide(200, "{\"is_vpn\":false,\"is_tor\":false}", hosting, false), kick: false, cacheable: false, note: true);
        const string relay = "{\"is_vpn\":false,\"is_tor\":false,\"is_relay\":true,\"is_hosting\":true,\"is_resproxy\":true}";
        Check("a relay is no hosting and no proxy", Verdict.Decide(200, relay, hosting), kick: false, cacheable: true);
        hosting["is_relay"] = true;
        Check("a relay is kicked once relays are", Verdict.Decide(200, relay, hosting),
            kick: true, flag: "is_relay", cacheable: true);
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
        Check("a cap_reached that is no flag leaves the verdict to the flags",
            Verdict.Decide(200, "{\"cap_reached\":\"soon\",\"is_vpn\":true,\"is_tor\":false}", VpnAndTor),
            kick: true, flag: "is_vpn", cacheable: true);
        Check("a cap_reached that is a group leaves it too",
            Verdict.Decide(200, "{\"cap_reached\":{},\"is_vpn\":false,\"is_tor\":false}", VpnAndTor),
            kick: false, cacheable: true);
        foreach (string empty in new[] { null, "", " " })
        {
            Check("an empty answer lets in", Verdict.Decide(200, empty, VpnAndTor),
                kick: false, cacheable: false, error: true);
        }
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
        Same("IPv6 written out", Verdict.Address("2001:0db8:0:0:0:0:0:1"), "2001:db8::1");
        Same("IPv6 written out, with its port", Verdict.Address("[2001:0DB8:0:0:0:0:0:1]:28015"), "2001:db8::1");
        Same("IPv4 written as IPv6", Verdict.Address("::ffff:203.0.113.7"), "203.0.113.7");
        Same("IPv4 written as IPv6, in hex", Verdict.Address("::ffff:cb00:7107"), "203.0.113.7");
        Same("IPv4 written as IPv6, written out", Verdict.Address("0:0:0:0:0:FFFF:203.0.113.7"), "203.0.113.7");
        Same("a range stays one, to be refused", Verdict.Address("2001:db8::/32"), "2001:db8::/32");
        Same("no address", Verdict.Address(""), null);
        True("a range is no address", !Verdict.IsAddress("203.0.113.0/24") && !Verdict.IsAddress("2001:db8::/32"));
        Same("IPv6 in capitals", Verdict.Address(" 2001:DB8::1 "), "2001:db8::1");
        Settings();
        ConfigFile();
        OneLookup();
        KeptAnswers();
        Console.WriteLine(failed == 0 ? "ok: verdict tests" : $"{failed} verdict test(s) failed");
        return failed == 0 ? 0 : 1;
    }

    private static void Settings()
    {
        var problems = new List<string>();
        PluginConfig nulls = PluginConfig.Read(
            JObject.Parse("{\"ApiKey\":\"k\",\"Kick on\":null,\"Allowed addresses\":null}"), problems);
        True("a null Kick on is the default", nulls.KickOn["is_vpn"] && nulls.KickOn["is_tor"] && !nulls.KickOn["is_relay"]);
        True("a null allowed list allows no one", !nulls.Allows("203.0.113.7"));
        True("both nulls are named", problems.Count == 2 && string.Join(" ", problems).Contains("\"Kick on\"")
            && string.Join(" ", problems).Contains("\"Allowed addresses\""));

        problems.Clear();
        PluginConfig one = PluginConfig.Read(JObject.Parse("{\"ApiKey\":\"k\",\"Cache minutes\":\"an hour\","
            + "\"Allowed addresses\":[\"2001:DB8::1\"],\"Kick on\":{\"is_vpn\":false,\"is_tor\":\"yes\"}}"), problems);
        Same("a wrong setting keeps the key", one.ApiKey, "k");
        True("and the allowed list, in any spelling", one.Allows("2001:db8::1")
            && one.Allows(Verdict.Address("2001:0db8:0:0:0:0:0:1")));
        True("and the flags that are right", !one.KickOn["is_vpn"] && one.KickOn["is_tor"]);
        True("and takes its own default", one.CacheMinutes == 60);
        True("each wrong one is named", problems.Count == 2 && string.Join(" ", problems).Contains("\"Cache minutes\"")
            && string.Join(" ", problems).Contains("\"is_tor\""));

        problems.Clear();
        PluginConfig cased = PluginConfig.Read(
            JObject.Parse("{\"apikey\":\"k\",\"allowed Addresses\":[\"203.0.113.7\"],\"ApiKey note\":\"n\"}"), problems);
        True("a setting's letter case doesn't matter", cased.ApiKey == "k" && cased.Allows("203.0.113.7")
            && problems.Count == 0);

        PluginConfig odd = PluginConfig.Read(
            JObject.Parse("{\"Allowed addresses\":[\"203.0.113.0/24\",null,\"203.0.113.7\"],\"Alowed\":[]}"), problems);
        True("an entry that is no address is named, and the rest count", odd.Allows("203.0.113.7")
            && problems.Count == 3 && string.Join(" ", problems).Contains("\"203.0.113.0/24\""));
        True("a setting it doesn't know is named", string.Join(" ", problems).Contains("\"Alowed\""));

        problems.Clear();
        PluginConfig flags = PluginConfig.Read(
            JObject.Parse("{\"Kick on\":{\"Is_VPN\":false,\"is_vpnn\":true}}"), problems);
        True("a flag's letter case doesn't matter", !flags.KickOn["is_vpn"]);
        True("a flag it doesn't know is named, and never looked for", problems.Count == 1
            && problems[0].Contains("\"is_vpnn\"") && !flags.KickOn.ContainsKey("is_vpnn"));

        problems.Clear();
        PluginConfig quoted = PluginConfig.Read(
            JObject.Parse("{\"Kick on\":{\"is_vpn\":\"false\"},\"Cache minutes\":\"5\"}"), problems);
        True("a flag and a number in quotes still count", !quoted.KickOn["is_vpn"] && quoted.CacheMinutes == 5
            && problems.Count == 0);

        PluginConfig.Read(JObject.Parse("{}"), problems);
        True("a setting that isn't there is no mistake", problems.Count == 0);
    }

    // Tests its own LoadConfig, where Oxide's assemblies are the ones compiled against.
    static partial void ConfigFile();

    private static void OneLookup()
    {
        var now = new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);
        var waiting = new Oxide.Plugins.VPNDetection.Waiting<string>(TimeSpan.FromSeconds(20));
        True("the first player from an address looks it up", waiting.Join("203.0.113.7", "a", now));
        True("the next one waits on that lookup", !waiting.Join("203.0.113.7", "b", now.AddSeconds(19)));
        True("another address has its own", waiting.Join("203.0.113.8", "c", now));
        Same("everyone who waited gets the answer", string.Join(",", waiting.Leave("203.0.113.7")), "a,b");
        True("no one waits twice", waiting.Leave("203.0.113.7").Count == 0);
        True("the address is looked up again after", waiting.Join("203.0.113.7", "d", now));
        True("a lookup whose answer was lost is made again", waiting.Join("203.0.113.7", "e", now.AddSeconds(20)));
        True("and only once", !waiting.Join("203.0.113.7", "f", now.AddSeconds(21)));
        Same("its answer is for everyone still waiting", string.Join(",", waiting.Leave("203.0.113.7")), "d,e,f");
    }

    private static void KeptAnswers()
    {
        var now = new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);
        var answers = new Answers(3);
        Verdict.Result got;
        answers.Keep("a", new Verdict.Result { Kick = true }, now, now.AddMinutes(1));
        True("an answer is kept", answers.TryGet("a", now, out got) && got.Kick);
        True("until it expires", !answers.TryGet("a", now.AddMinutes(1), out got) && !got.Kick);
        answers.Keep("b", got, now.AddMinutes(2), now.AddMinutes(10));
        True("an expired one is removed", answers.Count == 1);
        answers.Keep("c", got, now.AddMinutes(2), now.AddMinutes(9));
        answers.Keep("d", got, now.AddMinutes(2), now.AddMinutes(11));
        answers.Keep("e", got, now.AddMinutes(2), now.AddMinutes(12));
        True("a full store drops the one expiring soonest", answers.Count == 3
            && !answers.TryGet("c", now.AddMinutes(3), out got) && answers.TryGet("b", now.AddMinutes(3), out got));
        answers.Keep("e", got, now.AddMinutes(3), now.AddMinutes(13));
        True("the same address again takes no more room", answers.Count == 3);
    }

    private static void True(string name, bool ok)
    {
        Report(name, ok, "it isn't so");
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
