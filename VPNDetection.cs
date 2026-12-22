using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oxide.Core.Libraries;
using Oxide.Core.Libraries.Covalence;

namespace Oxide.Plugins
{
    [Info("VPNDetection", "VPNDetection", "0.1.1")]
    [Description("Checks each joining player's address with VPNDetection and keeps out the ones you choose.")]
    public class VPNDetection : CovalencePlugin
    {
        private const string BypassPermission = "vpndetection.bypass";
        private const string Api = "https://api.vpndetection.io/";
        private const float TimeoutSeconds = 5f;

        private PluginConfig config;
        private readonly Dictionary<string, Cached> cache = new Dictionary<string, Cached>();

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
            if (address == null || config.AllowedAddresses.Contains(address))
            {
                return;
            }
            Cached hit;
            if (cache.TryGetValue(address, out hit) && hit.Until > DateTime.UtcNow)
            {
                Enforce(player, address, hit.Result);
                return;
            }
            var headers = new Dictionary<string, string>
            {
                ["User-Agent"] = $"vpndetection-umod/{Version}",
                ["Accept"] = "application/json",
            };
            if (!string.IsNullOrEmpty(config.ApiKey))
            {
                headers["Authorization"] = $"Bearer {config.ApiKey}";
            }
            webrequest.Enqueue(Api + address, null, (code, body) =>
            {
                Verdict.Result result = Verdict.Decide(code, body, config.KickOn);
                if (result.Cacheable)
                {
                    cache[address] = new Cached
                    {
                        Result = result,
                        Until = DateTime.UtcNow.AddMinutes(config.CacheMinutes),
                    };
                }
                Enforce(player, address, result);
            }, this, RequestMethod.GET, headers, TimeoutSeconds);
        }

        private void Enforce(IPlayer player, string address, Verdict.Result result)
        {
            if (result.Error != null)
            {
                PrintError($"{address} let in, not checked: {result.Error}");
            }
            else if (result.Note != null)
            {
                PrintWarning($"{address} let in, not checked: {result.Note}");
            }
            if (!result.Kick)
            {
                return;
            }
            Puts($"{player.Name} ({address}) kicked: {result.Flag}");
            if (player.IsConnected)
            {
                player.Kick(lang.GetMessage("Kicked", this, player.Id));
            }
        }

        private class Cached
        {
            public Verdict.Result Result;
            public DateTime Until;
        }

        // Config
        private class PluginConfig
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
        }

        protected override void LoadDefaultConfig()
        {
            config = new PluginConfig();
        }

        protected override void LoadConfig()
        {
            base.LoadConfig();
            try
            {
                config = Config.ReadObject<PluginConfig>();
            }
            catch (Exception e)
            {
                PrintError($"config unreadable, so defaults are used: {e.Message}");
            }
            if (config == null)
            {
                config = new PluginConfig();
            }
            SaveConfig();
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
            public struct Result
            {
                public bool Kick;
                public string Flag;
                public string Note;
                public string Error;
                public bool Cacheable;
            }

            public static Result Decide(int code, string body, IDictionary<string, bool> kickOn)
            {
                if (code != 200)
                {
                    return new Result { Error = Refusal(body) ?? $"HTTP {code}" };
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
                if (answer.Value<bool?>("cap_reached") == true)
                {
                    return new Result { Error = "the lookups with every flag are used up" };
                }
                var missing = new List<string>();
                foreach (KeyValuePair<string, bool> flag in kickOn)
                {
                    if (!flag.Value)
                    {
                        continue;
                    }
                    JToken value = answer[flag.Key];
                    if (value == null || value.Type != JTokenType.Boolean)
                    {
                        missing.Add(flag.Key);
                    }
                    else if (value.Value<bool>())
                    {
                        return new Result { Kick = true, Flag = flag.Key, Cacheable = true };
                    }
                }
                if (missing.Count > 0)
                {
                    return new Result { Note = $"the answer has no {string.Join(", ", missing)}" };
                }
                return new Result { Cacheable = true };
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

            // Covalence gives the address alone on most games and with its port on some.
            public static string Address(string raw)
            {
                if (string.IsNullOrEmpty(raw))
                {
                    return null;
                }
                if (raw.StartsWith("["))
                {
                    int end = raw.IndexOf(']');
                    return end > 1 ? raw.Substring(1, end - 1) : null;
                }
                int colon = raw.IndexOf(':');
                if (colon > 0 && colon == raw.LastIndexOf(':'))
                {
                    return raw.Substring(0, colon);
                }
                return raw;
            }
        }
    }
}
