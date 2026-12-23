**External service required:** this plugin checks players with VPNDetection's API (`api.vpndetection.io`) and sends it each joining player's IP address. It works without an account, and a free key adds the VPN check on every join.

**Keep VPN and Tor users off your server.** VPNDetection checks each player's address as they join and kicks the ones who come through a VPN or Tor, so a banned player can't slip back in behind one.

## 🎯 What it stops

- Banned players coming back through a VPN or Tor
- Players hiding where they really connect from
- With a paid plan, proxies and hosting networks too: residential, ISP, datacenter, mobile and public proxies

## ⏱️ When the kick happens

Players are kicked after they join: the lookup starts when a player connects and never holds up the server. A player on a VPN can move and play until the answer is back, and then they're kicked. The plugin waits up to 5 seconds for an answer. If it already has one for that address, it kicks as soon as they connect.

## ⚡ Drop it in, no restart

1. Copy `VPNDetection.cs` into `oxide/plugins` (`carbon/plugins` on Carbon)
2. It starts checking each player who joins, with no account
3. For the VPN check on every join, put a free key from https://app.vpndetection.io (no card) in the config's `ApiKey`

## 🔧 You decide what happens

- Turn each check on or off: VPN, Tor, privacy relays, hosting networks and each kind of proxy
- Players with the `vpndetection.bypass` permission are never checked
- Addresses you trust go in `Allowed addresses`
- Reword or translate the kick message in the lang file

## 🎁 Free to start

- Free key, no card: VPN, Tor and privacy relay checks, on your organization's quota
- A paid plan: proxies and hosting networks too, at the volume you need: https://vpndetection.io/pricing

## 🚀 Stays out of the way

- The lookup runs in the background, so nobody waits to join
- Players who join together from one address cost one lookup
- If a lookup fails or your quota is spent, the player gets in and the server log says why
- Each answer is kept for `Cache minutes`, so a player who rejoins costs no second lookup
- One file for Rust and the other games Oxide or Carbon runs, like 7 Days to Die and Hurtworld

## 🔒 What it sends

To check a player, the plugin sends their address to `api.vpndetection.io` and nothing else about them: no name, no Steam ID. Requests name the plugin and its version. Privacy policy: https://vpndetection.io/privacy

## 🔑 Permissions and commands

- `vpndetection.bypass`: the player is never checked. Grant it to a player or a group, as `oxide.grant group admin vpndetection.bypass` (`c.grant` on Carbon)
- There are no commands

## 📄 Configuration

`oxide/config/VPNDetection.json` (`carbon/configs` on Carbon), as the plugin first writes it:

```json
{
  "ApiKey": "",
  "ApiKey note": "Optional. Without a key some lookups answer without every flag, and those players are let in and logged. A free key, no card, is at https://app.vpndetection.io. Terms: https://vpndetection.io/terms. Privacy: https://vpndetection.io/privacy.",
  "Kick on": {
    "is_vpn": true,
    "is_tor": true,
    "is_relay": false,
    "is_resproxy": false,
    "is_ispproxy": false,
    "is_dcproxy": false,
    "is_mobproxy": false,
    "is_pubproxy": false,
    "is_hosting": false
  },
  "Allowed addresses": [],
  "Cache minutes": 60
}
```

- `ApiKey`: your key, optional
- `Kick on`: each flag the player is kicked for. The proxy and hosting flags take a paid plan
- `Allowed addresses`: exact addresses that are never checked
- `Cache minutes`: how long each address's answer is kept

The plugin writes this file once and never changes it after that. If a setting is wrong, the server log names it and the plugin uses that setting's default until you fix it and reload. To start over, delete the file and reload the plugin.

## 🌐 Localization

`oxide/lang/en/VPNDetection.json` (`carbon/lang/en` on Carbon):

```json
{
  "Kicked": "This server does not allow connections through a VPN, proxy or Tor."
}
```

## 💬 Help

The source: https://github.com/vpndetection-io/umod-plugin. Docs: https://docs.vpndetection.io/integrations/umod. Questions: support@vpndetection.io
