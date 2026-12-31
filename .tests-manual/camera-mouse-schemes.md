---
id: camera-mouse-schemes
title: Mouse Schemes in 3D Views
scope: output-window
tags: [user]
added: 2026-12-28
added-in-version: 4.5
prerequisites:
  - A project with a 3D scene without a selected camera, shown in the Output Window.
related-help:
  - ../.help/docs/using/KeyboardShortcuts.md
---

Checks the two mouse schemes for the camera of 3D views. Use a mouse with a wheel.

## Step: Orbit works as before

**Action:**
Open the camera menu in the toolbar of the Output Window and choose View, Camera Control, "Left Mouse Orbits". Drag with the left, right and middle button, use the wheel, and press WASD.

**Expected:**
- Left drag orbits, right drag pans, middle drag looks around, and the wheel zooms.
- WASD moves the camera without a mouse button held.

## Step: Select leaves the left button free

**Action:**
Choose "Left Mouse Selects" and drag with the left button over an empty part of the view. Then select a [Transform] operator and drag its gizmo.

**Expected:**
- The empty drag doesn't move the camera.
- The gizmo moves as usual.
- Alt+left drag starting on the gizmo orbits and doesn't move it.

## Step: Flying with Select

**Action:**
Click into the graph and select an operator. Hold the right button over the 3D view, move the mouse and press WASD, then turn the wheel. Release the button and press W and S again.

**Expected:**
- While the button is held, the mouse orbits and WASD flies, starting right away without a drag.
- The wheel changes the camera speed.
- No graph shortcut is triggered while flying, such as the parameter popover on S.
- After releasing, the keys no longer move the camera.

## Step: Orbit, pan and zoom with Select

**Action:**
Drag with the right button, Alt+left drag, drag with the middle button, Alt+right drag, Ctrl+right drag, and turn the wheel. Release Alt or Ctrl during one of the drags, and move the cursor out of the view during another.

**Expected:**
- Right drag and Alt+left drag orbit, the middle button pans, and Alt+right drag and the wheel zoom. Alt+right drag to the right or up moves closer.
- Ctrl+right drag looks around from where the camera is.
- Each drag continues until its button is released.
- With the right and middle button held together, dragging pans, no matter which was pressed first. After releasing the middle button, it orbits again.

## Step: The context menu

**Action:**
With each scheme, right-click into the view without moving. Close the menu with a click outside. Then right drag, and with "Left Mouse Selects" hold the right button, press W and release both. Do the same over an image.

**Expected:**
- The click opens a menu with "Reset View" ("Fit View" over an image) and the camera menu.
- No menu opens after dragging, flying or turning the wheel.
- Tooltips open beside the menu and don't cover its items.

## Step: The choice is kept

**Action:**
Open Settings, Interface, and look at "Camera control". Then restart TiXL.

**Expected:**
- The setting shows "Left Mouse Selects" and still does after the restart.
