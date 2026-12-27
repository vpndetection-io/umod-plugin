# Changelog

What each release changed for you, newest first. Each line is a commit's summary, linked to its full description and diff.

## 0.1.4 - 2026-12-27

### Fixes

- Let a player in whose address is under `Allowed addresses` in another spelling, IPv4 written as IPv6 (`::ffff:203.0.113.7`) among them: they were looked up, and could be kicked ([`d0902f4`](https://github.com/vpndetection-io/umod-plugin/commit/d0902f456bb0dd6c76ff667c5dc5e8583da82d59))

## 0.1.3 - 2026-12-24

### Fixes

- Judge a relay as a relay alone: `is_hosting` kicked players on Cloudflare WARP though `is_relay` was off ([`2357c42`](https://github.com/vpndetection-io/umod-plugin/commit/2357c4238653ddd359d6c2bff81ab4c43ecb82c3))
- Take a flag under `Kick on` in any letter case, and name one the plugin doesn't know: a misspelled flag left the one it was meant for on, or failed every lookup ([`2357c42`](https://github.com/vpndetection-io/umod-plugin/commit/2357c4238653ddd359d6c2bff81ab4c43ecb82c3))
- Keep an answer that lacks a flag your plan doesn't answer, and log that flag once rather than for every player ([`2357c42`](https://github.com/vpndetection-io/umod-plugin/commit/2357c4238653ddd359d6c2bff81ab4c43ecb82c3))
- Name an IPv6 range in `Allowed addresses`, which allowed no one without a word ([`82ac666`](https://github.com/vpndetection-io/umod-plugin/commit/82ac666c7729a158411e76a09f8547f509100bb6))

## 0.1.2 - 2026-12-23

### Fixes

- Keep a config that has a mistake in it as it is, name the mistake in the server log, and use the default for that setting alone ([`8edab0b`](https://github.com/vpndetection-io/umod-plugin/commit/8edab0b3574989e5a75b80166373b75dcdaa850a))
- Check players when `Kick on` or `Allowed addresses` is null, instead of stopping ([`8edab0b`](https://github.com/vpndetection-io/umod-plugin/commit/8edab0b3574989e5a75b80166373b75dcdaa850a))
- Look an address up once for all the players who join from it together ([`8edab0b`](https://github.com/vpndetection-io/umod-plugin/commit/8edab0b3574989e5a75b80166373b75dcdaa850a))
- Remove expired answers, and keep at most 10,000 ([`8edab0b`](https://github.com/vpndetection-io/umod-plugin/commit/8edab0b3574989e5a75b80166373b75dcdaa850a))
- Let the player in and log it when an answer is empty or odd, instead of stopping ([`8edab0b`](https://github.com/vpndetection-io/umod-plugin/commit/8edab0b3574989e5a75b80166373b75dcdaa850a))
- Name an entry in `Allowed addresses` that is no address, and look an address up again when its answer is lost ([`3f0dde3`](https://github.com/vpndetection-io/umod-plugin/commit/3f0dde39a3768919edf5ba5d79fa35b398e31f7d))
- Log the API's own words when it refuses a lookup ([`a9ec9d9`](https://github.com/vpndetection-io/umod-plugin/commit/a9ec9d9423803911471f888c6d41ce3245df7311))

### Documentation

- Say that a player is kicked after joining, and what happens until then ([`8edab0b`](https://github.com/vpndetection-io/umod-plugin/commit/8edab0b3574989e5a75b80166373b75dcdaa850a))

## 0.1.1 - 2026-12-08

### Fixes

- Take the kick message from the lang file, so owners can reword or translate it ([`8c22b5f`](https://github.com/vpndetection-io/umod-plugin/commit/8c22b5f25369d63e52d0958585e2de3fa05e721c))

## 0.1.0 - 2026-12-08

### Features

- Check each joining player's address and keep out VPN and Tor users on Oxide and Carbon servers, with no key or with an API key ([`b6079ca`](https://github.com/vpndetection-io/umod-plugin/commit/b6079cae9cc4f723c07789e8e7441bc499344af9))
