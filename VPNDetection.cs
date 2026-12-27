using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oxide.Core.Libraries;
using Oxide.Core.Libraries.Covalence;

namespace Oxide.Plugins
{
    [Info("VPNDetection", "VPNDetection", "0.1.3")]
    [Description("Checks each joining player's address with VPNDetection and keeps out the ones you choose.")]
    public class VPNDetection : CovalencePlugin
    {
        private const string BypassPermission = "vpndetection.bypass";
        private const string Api = "https://api.vpndetection.io/";
        private const float TimeoutSeconds = 5f;

        private PluginConfig config;
        private readonly Answers answers = new Answers(10000);
        private readonly HashSet<string> saidMissing = new HashSet<string>();
        private readonly Waiting<IPlayer> waiting = new Waiting<IPlayer>(TimeSpan.FromSeconds(4 * TimeoutSeconds));

        private void Init()
        {
            permission.RegisterPermission(BypassPermission, this);
        }

        private void OnUserConnected(IPlayer player)
        {
            if (player.HasPermission(BypassPermission))
            {
                return;
            }
            string address = Verdict.Address(player.Address);
            if (address == null || config.Allows(address))
            {
                return;
            }
            Verdict.Result known;
            if (answers.TryGet(address, DateTime.UtcNow, out known))
            {
                Enforce(player, address, known);
                return;
            }
            if (waiting.Join(address, player, DateTime.UtcNow))
            {
                LookUp(address);
            }
        }

        // One request for each address, however many players join from it before its answer is in.
        private void LookUp(string address)
        {
            var headers = new Dictionary<string, string>
            {
                ["User-Agent"] = $"vpndetection-umod/{Version}",
                ["Accept"] = "application/json",
            };
            if (!string.IsNullOrEmpty(config.ApiKey))
            {
                headers["Authorization"] = $"Bearer {config.ApiKey}";
            }
            try
            {
                webrequest.Enqueue(Api + address, null, (code, body) => Settle(address, code, body), this,
                    RequestMethod.GET, headers, TimeoutSeconds);
            }
            catch (Exception)
            {
                waiting.Leave(address);
                throw;
            }
        }

        private void Settle(string address, int code, string body)
        {
            List<IPlayer> players = waiting.Leave(address);
            Verdict.Result result = Verdict.Decide(code, body, config.KickOn, !string.IsNullOrEmpty(config.ApiKey));
            if (result.Error != null)
            {
                PrintError($"{address} let in, not checked: {result.Error}");
            }
            else if (result.Note != null)
            {
                PrintWarning($"{address} let in, not checked: {result.Note}");
            }
            foreach (string flag in result.Missing ?? new List<string>())
            {
                if (saidMissing.Add(flag))
                {
                    PrintWarning($"{flag} is on under Kick on, but your key's answers don't have it, so it kicks no one");
                }
            }
            if (result.Cacheable)
            {
                DateTime now = DateTime.UtcNow;
                answers.Keep(address, result, now, now.AddMinutes(config.CacheMinutes));
            }
            foreach (IPlayer player in players)
            {
                try
                {
                    Enforce(player, address, result);
                }
                catch (Exception e)
                {
                    PrintError($"{address} could not be kicked: {e.Message}");
                }
            }
        }

        private void Enforce(IPlayer player, string address, Verdict.Result result)
        {
            if (!result.Kick || !player.IsConnected)
            {
                return;
            }
            Puts($"{player.Name} ({address}) kicked: {result.Flag}");
            player.Kick(lang.GetMessage("Kicked", this, player.Id));
        }

        // The players waiting on each address's one lookup, on the server's main thread alone.
        public class Waiting<T>
        {
            private class Lookup
            {
                public DateTime Since;
                public readonly List<T> Players = new List<T>();
            }

            private readonly Dictionary<string, Lookup> byAddress = new Dictionary<string, Lookup>();
            private readonly TimeSpan patience;

            public Waiting(TimeSpan patience)
            {
                this.patience = patience;
            }

            // True when the caller is to make the lookup: the first to wait, or one who joins long after an answer
            // should have come, so a lost one never leaves the address unchecked.
            public bool Join(string address, T who, DateTime now)
            {
                Lookup lookup;
                bool under = byAddress.TryGetValue(address, out lookup) && now - lookup.Since < patience;
                if (lookup == null)
                {
                    lookup = new Lookup();
                    byAddress[address] = lookup;
                }
                if (!under)
                {
                    lookup.Since = now;
                }
                lookup.Players.Add(who);
                return !under;
            }

            // Everyone who waited, and the address is free to be looked up again.
            public List<T> Leave(string address)
            {
                Lookup lookup;
                if (!byAddress.TryGetValue(address, out lookup))
                {
                    return new List<T>();
                }
                byAddress.Remove(address);
                return lookup.Players;
            }
        }

        // The answers kept for Cache minutes, never more than `most` of them.
        public class Answers
        {
            private struct Kept
            {
                public Verdict.Result Result;
                public DateTime Until;
            }

            private readonly Dictionary<string, Kept> byAddress = new Dictionary<string, Kept>();
            private readonly int most;

            public Answers(int most)
            {
                this.most = most;
            }

            public int Count
            {
                get { return byAddress.Count; }
            }

            public bool TryGet(string address, DateTime now, out Verdict.Result result)
            {
                Kept kept;
                bool fresh = byAddress.TryGetValue(address, out kept) && kept.Until > now;
                result = fresh ? kept.Result : default(Verdict.Result);
                return fresh;
            }

            // Each new answer first drops the expired ones, then, when it's still full, the one that expires soonest.
            public void Keep(string address, Verdict.Result result, DateTime now, DateTime until)
            {
                byAddress.Remove(address);
                var expired = new List<string>();
                string soonest = null;
                foreach (KeyValuePair<string, Kept> entry in byAddress)
                {
                    if (entry.Value.Until <= now)
                    {
                        expired.Add(entry.Key);
                    }
                    else if (soonest == null || entry.Value.Until < byAddress[soonest].Until)
                    {
                        soonest = entry.Key;
                    }
                }
                foreach (string old in expired)
                {
                    byAddress.Remove(old);
                }
                if (byAddress.Count >= most)
                {
                    byAddress.Remove(soonest);
                }
                byAddress[address] = new Kept { Result = result, Until = until };
            }
        }

        // Config
        public class PluginConfig
        {
            [JsonProperty("ApiKey")]
            public string ApiKey = "";

            [JsonProperty("ApiKey note")]
            public string ApiKeyNote = "Optional. Without a key some lookups answer without every flag, and"
                + " those players are let in and logged. A free key, no card, is at https://app.vpndetection.io."
                + " Terms: https://vpndetection.io/terms. Privacy: https://vpndetection.io/privacy.";

            [JsonProperty("Kick on")]
            public Dictionary<string, bool> KickOn = new Dictionary<string, bool>
            {
                ["is_vpn"] = true,
                ["is_tor"] = true,
                ["is_relay"] = false,
                ["is_resproxy"] = false,
                ["is_ispproxy"] = false,
                ["is_dcproxy"] = false,
                ["is_mobproxy"] = false,
                ["is_pubproxy"] = false,
                ["is_hosting"] = false,
            };

            [JsonProperty("Allowed addresses")]
            public List<string> AllowedAddresses = new List<string>();

            [JsonProperty("Cache minutes")]
            public int CacheMinutes = 60;

            private static readonly HashSet<string> Names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "ApiKey", "ApiKey note", "Kick on", "Allowed addresses", "Cache minutes",
            };

            public bool Allows(string address)
            {
                return AllowedAddresses.Contains(address);
            }

            // Each setting is read on its own, so a wrong one takes its default and the rest stay as written.
            public static PluginConfig Read(JObject file, List<string> problems)
            {
                var read = new PluginConfig();
                Take(file, "ApiKey", "text", problems, value =>
                {
                    if (!(value is JValue))
                    {
                        return false;
                    }
                    read.ApiKey = value.ToString().Trim();
                    return true;
                });
                Take(file, "Cache minutes", "a whole number", problems, value =>
                {
                    int minutes;
                    if (!int.TryParse(value.ToString(), out minutes))
                    {
                        return false;
                    }
                    read.CacheMinutes = minutes;
                    return true;
                });
                Take(file, "Allowed addresses", "a list of addresses", problems, value =>
                {
                    var addresses = value as JArray;
                    if (addresses == null)
                    {
                        return false;
                    }
                    foreach (JToken entry in addresses)
                    {
                        string address = Verdict.Address(entry.ToString());
                        if (Verdict.IsAddress(address))
                        {
                            read.AllowedAddresses.Add(address);
                        }
                        else
                        {
                            problems.Add($"\"{entry}\" in \"Allowed addresses\" is not an address, so it allows no one");
                        }
                    }
                    return true;
                });
                Take(file, "Kick on", "a group of flags", problems, value =>
                {
                    var flags = value as JObject;
                    if (flags == null)
                    {
                        return false;
                    }
                    foreach (JProperty flag in flags.Properties())
                    {
                        // A name matching no flag would leave the one it was meant for on, or fail every lookup.
                        string known = null;
                        foreach (string name in read.KickOn.Keys)
                        {
                            if (string.Equals(name, flag.Name, StringComparison.OrdinalIgnoreCase))
                            {
                                known = name;
                            }
                        }
                        if (known == null)
                        {
                            problems.Add($"\"{flag.Name}\" in \"Kick on\" is not a flag, so it kicks no one");
                            continue;
                        }
                        Take(flags, flag.Name, "true or false", problems, set =>
                        {
                            bool on;
                            if (!bool.TryParse(set.ToString(), out on))
                            {
                                return false;
                            }
                            read.KickOn[known] = on;
                            return true;
                        });
                    }
                    return true;
                });
                foreach (JProperty setting in file.Properties())
                {
                    if (!Names.Contains(setting.Name))
                    {
                        problems.Add($"\"{setting.Name}\" is not a setting");
                    }
                }
                return read;
            }

            // A setting the file leaves out has its default and is no mistake. One `take` refuses is.
            private static void Take(JObject from, string name, string wanted, List<string> problems,
                Func<JToken, bool> take)
            {
                JToken value = from.GetValue(name, StringComparison.OrdinalIgnoreCase);
                if (value != null && !take(value))
                {
                    problems.Add($"\"{name}\" should be {wanted}, so its default is used");
                }
            }
        }

        protected override void LoadDefaultConfig()
        {
            config = new PluginConfig();
        }

        protected override void LoadConfig()
        {
            // Oxide writes the defaults to a new file here. A file already there is only read: written back, one mistake
            // in it would cost the owner their key and their list.
            base.LoadConfig();
            var problems = new List<string>();
            try
            {
                config = PluginConfig.Read(Config.ReadObject<JObject>() ?? new JObject(), problems);
            }
            catch (Exception e)
            {
                config = new PluginConfig();
                problems.Add($"the file can't be read, so every default is used: {e.Message}");
            }
            foreach (string problem in problems)
            {
                PrintError($"config left as it is, fix it and reload the plugin: {problem}");
            }
        }

        protected override void SaveConfig()
        {
            Config.WriteObject(config);
        }

        // What players read goes through the Lang API, so an owner can reword or translate it
        protected override void LoadDefaultMessages()
        {
            lang.RegisterMessages(new Dictionary<string, string>
            {
                ["Kicked"] = "This server does not allow connections through a VPN, proxy or Tor.",
            }, this);
        }

        // What an answer means, kept free of Oxide's types so it is tested on its own
        public static class Verdict
        {
            // Many addresses of iCloud Private Relay, WARP and company gateways are on hosting networks or seen in proxy
            // pools as well, so neither counts against a relay: is_relay alone says what becomes of its players.
            private static readonly HashSet<string> NotForRelays = new HashSet<string>
            {
                "is_hosting", "is_resproxy", "is_dcproxy", "is_ispproxy", "is_mobproxy", "is_pubproxy",
            };

            public struct Result
            {
                public bool Kick;
                public string Flag;
                public string Note;
                // The flags to kick on that the key's plan doesn't answer, when the rest of the answer stands.
                public List<string> Missing;
                public string Error;
                public bool Cacheable;
            }

            public static Result Decide(int code, string body, IDictionary<string, bool> kickOn, bool keyed = true)
            {
                if (code != 200)
                {
                    return new Result { Error = Refusal(body) ?? $"HTTP {code}" };
                }
                if (string.IsNullOrWhiteSpace(body))
                {
                    return new Result { Error = "empty answer" };
                }
                JObject answer;
                try
                {
                    answer = JObject.Parse(body);
                }
                catch (JsonException e)
                {
                    return new Result { Error = $"unreadable answer: {e.Message}" };
                }
                if (IsTrue(answer["cap_reached"]))
                {
                    return new Result { Error = "the lookups with every flag are used up" };
                }
                int asked = 0;
                var missing = new List<string>();
                foreach (KeyValuePair<string, bool> flag in kickOn)
                {
                    if (!flag.Value || (IsTrue(answer["is_relay"]) && NotForRelays.Contains(flag.Key)))
                    {
                        continue;
                    }
                    asked++;
                    JToken value = answer[flag.Key];
                    if (value == null || value.Type != JTokenType.Boolean)
                    {
                        missing.Add(flag.Key);
                    }
                    else if (IsTrue(value))
                    {
                        return new Result { Kick = true, Flag = flag.Key, Cacheable = true };
                    }
                }
                // Without a key some lookups answer a flag and others don't, so the next one may.
                if (missing.Count > 0 && (!keyed || missing.Count == asked || missing.Contains("is_vpn")))
                {
                    return new Result { Note = $"the answer has no {string.Join(", ", missing)}" };
                }
                return new Result { Cacheable = true, Missing = missing };
            }

            private static bool IsTrue(JToken value)
            {
                return value != null && value.Type == JTokenType.Boolean && value.Value<bool>();
            }

            // The API's own words for a refusal: whose lookups ran out, a key's or those without one, and what helps.
            private static string Refusal(string body)
            {
                if (string.IsNullOrEmpty(body))
                {
                    return null;
                }
                try
                {
                    JToken error = JObject.Parse(body)["error"];
                    string words = error != null && error.Type == JTokenType.String ? error.Value<string>() : null;
                    return string.IsNullOrWhiteSpace(words) ? null : words;
                }
                catch (JsonException)
                {
                    return null;
                }
            }

            public static bool IsAddress(string text)
            {
                UriHostNameType kind = text == null ? UriHostNameType.Unknown : Uri.CheckHostName(text);
                // CheckHostName takes an IPv6 range for an address.
                return (kind == UriHostNameType.IPv4 || kind == UriHostNameType.IPv6) && !text.Contains("/");
            }

            // Covalence gives the address alone on most games and with its port on some. One address is always one text,
            // as the allowed list, the kept answers and the lookups under way all go by it.
            public static string Address(string raw)
            {
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return null;
                }
                raw = raw.Trim().ToLowerInvariant();
                if (raw.StartsWith("["))
                {
                    int end = raw.IndexOf(']');
                    return end > 1 ? OneSpelling(raw.Substring(1, end - 1)) : null;
                }
                int colon = raw.IndexOf(':');
                if (colon > 0 && colon == raw.LastIndexOf(':'))
                {
                    return raw.Substring(0, colon);
                }
                return OneSpelling(raw);
            }

            // IPv6 can be written many ways, and a server that takes both kinds writes IPv4 as IPv6 (::ffff:203.0.113.7).
            private static string OneSpelling(string text)
            {
                const string Mapped = "::ffff:";
                Uri uri;
                string shortest = Uri.CheckHostName(text) == UriHostNameType.IPv6 && IsAddress(text)
                    && Uri.TryCreate("http://[" + text + "]/", UriKind.Absolute, out uri) ? uri.Host.Trim('[', ']') : text;
                foreach (string spelling in new[] { shortest, text })
                {
                    if (spelling.StartsWith(Mapped) && Uri.CheckHostName(spelling.Substring(Mapped.Length)) == UriHostNameType.IPv4)
                    {
                        return spelling.Substring(Mapped.Length);
                    }
                }
                return shortest;
            }
        }
    }
}
