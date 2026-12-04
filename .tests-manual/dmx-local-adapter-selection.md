---
id: dmx-local-adapter-selection
title: DMX Local Address (Any)
scope: io-dmx
tags: [dev, essential]
added: 2026-11-11
added-in-version: 4.4
prerequisites:
  - An ArtnetOutput and SacnOutput with channel values connected and SendTrigger disabled.
  - An isolated test network with UDP receivers; do not send test values to live fixtures.
related-help:
  - ../.help/docs/operators/lib/io/dmx/ArtnetOutput.md
  - ../.help/docs/operators/lib/io/dmx/SacnOutput.md
---

Repeat for both operators.

## Step: Select 0.0.0.0

**Action:** On a new operator, check that **Local Ip Address** already shows `0.0.0.0 (Any)`; otherwise pick it, save and reopen.

**Expected:** The saved value is `0.0.0.0` and the dropdown keeps showing `Any: 0.0.0.0` above the named adapters.

## Step: Send through 0.0.0.0

**Action:** Enable **Send Trigger**. Receive unicast on UDP `6454` (Art-Net) or `5568` (sACN), then test Art-Net broadcast or sACN multicast in the isolated network.

**Expected:** Receivers get the configured universe and channel values; the OS picks the source interface.

## Step: Explicit addresses stay strict

**Action:** Pick an available adapter, then set a local IP this machine does not have and press **Reconnect**.

**Expected:** The available adapter is used as-is; the unavailable address reports that the output is not connected and no packets are sent. Disable **Send Trigger** afterward.
