---
id: dmx-local-adapter-selection
title: DMX Unicast Routing
scope: dmx
tags: [dev, essential]
added: 2026-12-20
added-in-version: 4.5
prerequisites:
    - An isolated network with a UDP receiver and packet capture.
    - ArtnetOutput and SacnOutput with changing input, discovery and Send Trigger off.
---

Repeat for both outputs.

## Step: Save Any

**Action:** Check that Local IP Address starts empty. Select `Any: 0.0.0.0`, enable Send Unicast, set the receiver address, save and reopen.

**Expected:** The local address is `0.0.0.0`. Enabling Send Trigger delivers the expected universe and values.

## Step: Switch modes while sending

**Action:** Disable Send Unicast, then enable it with an empty target.

**Expected:** Both settings stop transmission and show a warning. Restoring the target resumes unicast.

## Step: Select an interface

**Action:** Set an unavailable local address, then select an available one and disable Send Unicast.

**Expected:** The unavailable address fails without fallback. The available address allows broadcast or multicast. Switching Art-Net adapters updates the subnet broadcast address.
