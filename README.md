# [<img src="https://s3.vpndetection.io/vpndetection-public/brand/mark.svg" alt="VPNDetection" height="28"/>](https://vpndetection.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) VPNDetection for uMod

[![license](https://img.shields.io/github/license/vpndetection-io/umod-plugin)](LICENSE)

Keep players on a VPN or Tor off your Rust server: one file for Oxide and Carbon that checks each address as its player connects. It asks [VPNDetection](https://vpndetection.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) what the player's IP address belongs to, and kicks for whatever you've turned on. The other games Oxide runs, 7 Days to Die and Hurtworld among them, take the same file.

## Getting Started

Wipe day fills the server with new names, and one of them is the cheater you got rid of last month. Getting back in takes a new Steam account and a VPN, and no more. This is the line your console prints when the VPN gives them away:

```text
[VPNDetection] Moose (103.214.20.88) kicked: is_vpn
```

To get there:

1. Download `VPNDetection.cs` from [its latest release](https://github.com/vpndetection-io/umod-plugin/releases/latest) or from [Codefling](https://codefling.com/plugins/vpndetection), and copy it into `oxide/plugins` (`carbon/plugins` on Carbon). The server compiles it as it runs, so there's nothing to restart.
2. Put a [free API key](https://app.vpndetection.io/auth/signup?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin), which takes no card, in `ApiKey` in the config it has now written: `oxide/config/VPNDetection.json` (`carbon/configs` on Carbon).
3. Load it again with `oxide.reload VPNDetection`, or `c.reload VPNDetection` on Carbon.

Then join with a VPN on. You should be out again in a moment, admin or not. (Without a key the plugin finds Tor, and only some of the VPNs.)

## What the player goes through

They do get in first. A plugin hears of a player once they have connected, and holding up the game for an answer would freeze it for everybody. So somebody on a VPN can run about until the answer is there, five seconds at the very most, and then they read this:

> This server does not allow connections through a VPN, proxy or Tor.

You can put it better, since you know what they should do next. The text is in `oxide/lang/en/VPNDetection.json` (`carbon/lang/en`), and an edit takes a reload:

```json
{
  "Kicked": "Turn your VPN off and come back. Need it on to play? Ask an admin for a pass."
}
```

For players whose game is in German, add `oxide/lang/de/VPNDetection.json`. Anyone whose language you haven't written gets the English.

## Give a regular a pass

A VPN isn't always there to hide somebody. Where a provider's own route to your server is a bad one, players use a VPN for a better ping, and some of them will be your regulars. One permission leaves a player out of the check:

```text
oxide.grant user STEAM_ID vpndetection.bypass
oxide.grant group admin vpndetection.bypass
```

On Carbon that's `c.grant`. `Allowed addresses` in the config does the same for a place, such as a LAN party where everybody shares one address. It takes whole addresses and no ranges, and an edit to the config takes a reload.

## Decide whom to kick

Under `Kick on`, each flag is `true` or `false`, and one that's on is enough:

| Flag | At first | Who that is |
| --- | --- | --- |
| `is_vpn` | on | somebody on a VPN service |
| `is_tor` | on | a Tor node. You'll rarely see one, since these games are played over UDP and Tor carries none. If you do, it may be a player who runs a node at home |
| `is_relay` | off | mostly Cloudflare WARP, which is free, and which many people leave on without a thought for your server. Turn it on once a ban is dodged that way |
| `is_dcproxy`, `is_ispproxy`, `is_pubproxy` | off | a proxy on a server, or one that anybody can use |
| `is_resproxy`, `is_mobproxy` | off | a home or a phone network whose address a proxy service also sells. Your player may live there and know nothing of it |
| `is_hosting` | off | a rented server. WARP runs on those too, but with `is_relay` off its users stay |

The last three rows take [a paid plan that answers them](https://vpndetection.io/pricing?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin). Turn one on with a free key and it kicks nobody, which the log says once.

## When everybody gets in

A player nobody could check is let in, and nothing in the game tells you. The log does:

| After `let in, not checked:` | What it means |
| --- | --- |
| `invalid API key` | copy the key again from the console |
| `this organization's quota is used` | until it resets, nobody is checked. The rest of the line says what helps sooner, such as [a paid plan](https://vpndetection.io/pricing?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) |
| `HTTP 0` | no answer came, or not within five seconds. If you see it at every join, the server can't reach `https://api.vpndetection.io` |
| `the answer has no is_vpn` | the plugin runs without a key. Put one in the config |

A line that starts with `config left as it is` names a setting you mistyped. The plugin uses the default for that one, and never writes over your file.

Each new address is one lookup on your quota, so wipe day costs the most. An answer is kept for `Cache minutes`, which is 60 at first, or until the plugin is reloaded.

## What leaves your server

The player's address, your key, and the plugin's name and version, all to `https://api.vpndetection.io`. No name goes with it, and no Steam ID ([our privacy policy](https://vpndetection.io/privacy?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin)). Questions reach us at support@vpndetection.io.

## Other Libraries

There are official VPNDetection client libraries available for many languages including PHP, Python, Go, Java, Ruby, and many popular frameworks such as Django, Rails, and Laravel. See our GitHub at https://github.com/vpndetection-io for more.

## About VPNDetection

VPN Detection API: Accurate anonymity detection identifying VPNs, residential proxies, hosting servers, Tor nodes, CDNs, relays and more.

[<picture><source media="(prefers-color-scheme: dark)" srcset="https://s3.vpndetection.io/vpndetection-public/brand/logo-dark.svg"><img src="https://s3.vpndetection.io/vpndetection-public/brand/logo.svg" alt="VPNDetection" height="40"/></picture>](https://vpndetection.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin)

## License

This project is licensed under the [MIT License](LICENSE).
