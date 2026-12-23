# [<img src="https://s3.vpndetection.io/vpndetection-public/brand/mark.svg" alt="VPNDetection" height="28"/>](https://vpndetection.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) VPNDetection for uMod

[![license](https://img.shields.io/github/license/vpndetection-io/umod-plugin)](LICENSE)

The official [VPNDetection](https://vpndetection.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) plugin for uMod servers: Rust, 7 Days to Die, Hurtworld and the other games Oxide or Carbon runs. It checks each player's address as they join and keeps out the ones you choose.

## Getting Started

Copy `VPNDetection.cs` into your server's `oxide/plugins` folder (`carbon/plugins` on Carbon). The server compiles it and writes its config to `oxide/config/VPNDetection.json`.

It works without a key, checking for Tor and privacy relays, and for VPNs on only some lookups. A free key from [app.vpndetection.io](https://app.vpndetection.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin) keeps the VPN check, on your organization's quota: it goes in the config's `ApiKey`.

## Configuration

By default it kicks players on a VPN or Tor. `Kick on` turns each flag on or off, the proxy and hosting ones included, which need a paid plan. Players with the `vpndetection.bypass` permission, and the addresses in `Allowed addresses`, are never checked.

Players are kicked after they join, since the lookup only starts when a player connects. A player on a VPN is in the game until the answer is back, and the plugin waits up to 5 seconds for it. When a lookup fails, or an answer has no flag you turned on, the player gets in and the server log says why. Each address's answer is kept for `Cache minutes`.

The plugin never changes a config that's already there. If a setting is wrong, the server log names it and the plugin uses its default until you fix it and reload.

What a kicked player reads is `Kicked` in `oxide/lang/en/VPNDetection.json` (`carbon/lang/en` on Carbon), where you can reword it or add a translation.

## What it sends

The address of each player who joins, to `https://api.vpndetection.io`, with your key when you set one. Nothing else: no name, no Steam ID. Our privacy policy is at [vpndetection.io/privacy](https://vpndetection.io/privacy?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin), and questions go to support@vpndetection.io.

## Other Libraries

There are official VPNDetection client libraries available for many languages including PHP, Python, Go, Java, and Ruby. See our GitHub at https://github.com/vpndetection-io for more.

## About VPNDetection

VPN Detection API: Accurate anonymity detection identifying VPNs, residential proxies, hosting servers, Tor nodes, CDNs, relays and more.

[<picture><source media="(prefers-color-scheme: dark)" srcset="https://s3.vpndetection.io/vpndetection-public/brand/logo-dark.svg"><img src="https://s3.vpndetection.io/vpndetection-public/brand/logo.svg" alt="VPNDetection" height="40"/></picture>](https://vpndetection.io/?utm_source=readme&utm_medium=referral&utm_campaign=umod-plugin)

## License

This project is licensed under the [MIT License](LICENSE).
