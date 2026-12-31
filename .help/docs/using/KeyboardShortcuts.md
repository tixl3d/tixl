
## Hotkeys

The following is a list of the **default keyboard** short-cuts. With v4.0.4 you can customize this list in the *Settings*. Entries marked *(focus)* only work while the window is focused; *(hover)* only while the mouse is over the window.

### General

| Action                   | Key                                       |
| ------------------------ | ----------------------------------------- |
| Add New Operator         | Tab (then type the operator name)         |
| Insert Before Selection  | Ctrl + Tab                                |
| Undo                     | Ctrl + Z                                  |
| Redo                     | Ctrl + Shift + Z                          |
| Save                     | Ctrl + S                                  |
| Toggle Fullscreen        | F11                                       |
| Toggle Focus Mode        | F12                                       |
| Toggle All UI Elements   | Shift + Esc                               |
| Focus Graph Window       | Esc, see below                            |
| Toggle Variations Window | Alt + V                                   |
| Toggle Console Window    | Ctrl + Shift + Alt + L                    |
| Toggle Manual Test Window| Ctrl + Shift + Alt + T                    |
| Render Animation         | Ctrl + Shift + R                          |
| Render Screenshot        | Ctrl + Alt + R                            |

### Graph

| Action                    | Key                                                  |
| ------------------------- | ---------------------------------------------------- |
| Focus Selection           | F (hover)                                            |
| Search Graph              | Ctrl + F                                             |
| Open Operator             | I or Alt + Down (focus), opens the selected operator |
| Close Operator            | U or Alt + Up (focus)                                |
| Rename Child              | Enter                                                |
| Edit Parameters           | S, see below                                         |
| Navigate Backwards        | Alt + Left                                           |
| Navigate Forward          | Alt + Right                                          |
| Select to Above / Below   | Up / Down (focus)                                    |
| Select to Left / Right    | Left / Right (focus)                                 |
| Duplicate                 | Ctrl + D (focus)                                     |
| Duplicate with Connections| Ctrl + Shift + D (focus)                             |
| Delete Selection          | Delete or Backspace (focus)                          |
| Delete and Disconnect     | Ctrl + Delete or Ctrl + Backspace (focus)            |
| Copy to Clipboard         | Ctrl + C (focus)                                     |
| Paste from Clipboard      | Ctrl + V (focus)                                     |
| Paste Values              | Ctrl + Shift + V                                     |
| Toggle Disabled           | Shift + D (focus)                                    |
| Toggle Bypassed           | Shift + B (focus)                                    |
| Disconnect                | Alt + D (focus)                                      |
| Layout Selection          | G                                                    |
| Align Selection Left      | Alt + A                                              |
| Add Section               | Shift + S, alias Shift + A (focus)                   |
| Add Comment               | Ctrl + Shift + C                                     |
| Pin to Output Window      | P (focus); hold P to only peek at the selection. With several output windows, P pins to the primary (first) one |
| Show in Graph             | Shift + P                                            |
| Display Image as Background | Ctrl + P                                           |
| Clear Background Image    | Ctrl + Shift + P (focus) or use the Clear BG button  |
| Add Route Point           | Alt + Click on a connection line, see [Routing connections](RoutingConnections.md) |
| Remove Route Point        | Alt + Click on a route point                         |

### Playback and Timeline

| Action                          | Key                  |
| ------------------------------- | -------------------- |
| Toggle Playback                 | Space                |
| Playback Forward                | L                    |
| Playback Forward at Half Speed  | Shift + L            |
| Playback Backwards              | J                    |
| Playback Stop                   | K                    |
| Previous Frame                  | Shift + Left         |
| Next Frame                      | Shift + Right        |
| Jump to Start Time              | Home                 |
| Jump to Next Keyframe           | Period               |
| Jump to Previous Keyframe       | Comma                |
| Scrub Time                      | T                    |
| Set Start Time                  | B                    |
| Set End Time                    | N                    |
| Insert Keyframe                 | C (focus)            |
| Insert Keyframe with Increment  | Shift + C (focus)    |
| Toggle Animation Pinning        | Shift + K            |
| Split Selected or Hovered Clips | Ctrl + X             |
| Select Following Clips          | Ctrl + Shift + A     |
| Tap Beat Sync                   | Z                    |
| Tap Beat Sync Measure           | X                    |

### Output Camera

| Action                | Key               |
| --------------------- | ----------------- |
| Move Left / Right     | A / D             |
| Move Forward / Back   | W / S             |
| Move Up / Down        | E / Q             |
| Center Selection / Reset View | F         |
| Focus Selection       | C                 |
| Look at Selection     | Shift + F         |
| Apply View Bookmark   | 0 ... 9           |
| Set View Bookmark     | Shift + 0 ... 9   |

**View bookmarks** work like the operator bookmarks in the graph, while the output window is focused. 1, 2 and 3 show the front, side and top until you store something else on them. A stored view includes position, target, roll, field of view and whether it is orthographic. Storing the same view on its key again removes it. All bookmarks are listed under *View* in the camera menu.

If a [Camera] is selected, a bookmark also sets its position, target and roll. Its field of view stays as it is. This can be undone.

**F** centers the selected elements of a geometry or the selected operator with a gizmo. If they are already centered or nothing is selected, it resets the view.

What the mouse does in 3D views is set with **Camera control** in *Settings → Interface*, or with *View → Camera Control* in the camera menu of the output window:

| Mouse       | Left Mouse Orbits (default)       | Left Mouse Selects                     |
| ----------- | --------------------------------- | -------------------------------------- |
| Left drag   | Orbit                             | Free for gizmos and operators          |
| Right drag  | Pan                               | Orbit, and fly with WASD               |
| Middle drag | Look around                       | Pan                                    |
| Wheel       | Zoom                              | Zoom; speed while flying               |
| Alt         | Left drag pans                    | Left drag orbits, right drag zooms     |
| Ctrl        | Left drag looks around            | Right drag looks around                |

When a geometry is shown, **Left Mouse Selects** also lets you click its points, vertices, edges, primitives or parts in the view. The buttons at the top left choose which. The button next to them opens the sidebar with their table. Ctrl+click adds or removes one, Shift+click selects a range of rows, and a click next to the geometry clears the selection.

**Look at Selection** looks straight at the faces, edges or points selected in a geometry and moves the grid onto them. View bookmarks and resetting the view move the grid back to the floor.

A right click without dragging opens a menu to reset the view or fit the image, together with the camera menu.

With **Left Mouse Selects**, the keys for moving the camera only work while the right mouse button is held. Holding the middle button as well pans until you release it.

**Orthographic Mode** under *View* in the camera menu shows the output window's own view without perspective. Moving forward and back zooms there. Looking along an axis, the grid is drawn behind everything. While a scene camera is shown, it switches to **Viewer** first, so the scene camera is not changed.

The **view cube** in the top right corner shows how the view is turned. It can be turned off with *View → View Cube* in the camera menu. Click a face, edge or corner to look from there, or drag it to orbit. Clicking the letter of the side you already look at straight on switches between perspective and orthographic. The letters are underlined while the view is orthographic. While a scene camera is shown and not selected, using the cube or a view bookmark switches the camera menu to **Viewer**, so the scene camera is not changed.

### Bookmarks and Layouts

View bookmarks (Ctrl) remember a graph view. Operator bookmarks remember an operator in the current project: Shift and a digit bookmarks the selected operator (pressing it again removes the bookmark), the digit alone selects it and brings it into view, opening its composition if needed. Bookmarked operators show their digit in the graph.

| Action          | Key                  |
| --------------- | -------------------- |
| Load Bookmark   | Ctrl + 1 … 9, 0      |
| Save Bookmark   | Ctrl + Shift + 1 … 9, 0 |
| Bookmark Operator | Shift + 1 … 9, 0 (focus) |
| Go to Bookmarked Operator | 1 … 9, 0 (focus) |
| Load Layout 0–9 | F1 … F10             |
| Save Layout 0–9 | Ctrl + F1 … F10      |

## Returning to the Graph

Shortcuts like `Delete` or `Ctrl + C` only reach the graph while the Graph Window has the keyboard focus. After working in another window, press `Esc` to give the focus back to the graph without clicking into it.

`Esc` keeps its usual meaning first: it cancels a text field, closes a popup or the parameter popover, and stops a tool in the output setup. Only the next press returns the focus. While an operator like [Sketch] owns the keyboard in the Output Window, `Esc` stays with that operator. The shortcut can be changed in *Settings → Keyboard*.

## Editing Parameters with the Keyboard

Press `S` with an operator selected to open the **parameter popover** at the bottom of the graph. This works from any window, as long as no dialog is open and no text field is active. Over the Output Window, while it has the focus and shows a camera you can move, `S` moves the camera back instead. The arrow keys also reach the graph from any window, except windows that use them themselves, such as snapshot controls.

The popover lists the operator's parameters with their values. Animated values are orange, connected ones blue, and changed values are brighter than defaults. The popover works in Focus Mode too, where the Parameter Window is hidden.

### Finding a parameter

Type letters to filter the list. They match the start of a parameter name, the start of a word in it (`count` finds LineCount), or its initials (`lc`). The order of the parameters doesn't change; the best match gets the focus. Up and Down move through the list.

### Typing a value

Press Tab to edit the focused value, then type it. The value is previewed while you type.

| You type          | Result                                                            |
| ----------------- | ----------------------------------------------------------------- |
| `10`, `-5`        | sets the number                                                   |
| `*2`, `+1`, `/4`  | continues from the current value: `100*2`, shown as `= 200`       |
| `(1+2)^2`, `pi*2` | calculates the value                                              |
| `0 1 0`           | sets all components of a vector                                   |
| `1024`            | a single number sets every component: `1024 1024` on a resolution |
| `x 1`             | sets one component                                                |
| `orange`, `#f80`  | sets a color by name or hex code; `a 0.5` sets its alpha          |
| `sim`             | picks the matching dropdown option, Up and Down show the others   |
| `marble`          | on a file or folder path, searches the assets in a list above the popover |
| `Hello world`     | on any other text, replaces it                                    |

On a path, typing only searches. Up and Down preview the matches, and you can also click one. Paths that don't exist yet can only be entered in the Parameter Window, except output paths, which take typed text.

On text, Shift+R and Shift+I type capital letters, so reset or insert before pressing Tab.

Down applies the value and moves to the next parameter, Up to the previous one. On dropdowns and paths, where Up and Down pick a match, Tab applies and moves on instead. Enter applies and closes the popover. Esc steps back: first the typed value, then the filter, then the popover.

### Adjusting a value

Left and Right adjust the focused value with the infinity slider. A short press moves one step, holding accelerates. Shift makes the steps finer, Ctrl coarser.

- On colors, Left and Right change the brightness. Type `h` (hue), `s` (saturation) or one of `r g b a` first to adjust that instead.
- On vectors, type the component first, e.g. `x`.
- Dropdowns step to the previous or next option, checkboxes toggle.

### Commands

| Action                          | Key       |
| ------------------------------- | --------- |
| Reset the parameter to default  | Shift + R |
| Insert an operator connected to the parameter | Shift + I |

### Presets when inserting operators

In the symbol browser (Tab), type a space after the operator's name, or after picking it with the arrow keys, to list its presets. Type to filter them and press Enter to insert the operator with that preset. Another space inserts it and opens the parameter popover, so you can go straight on to adjusting its values.
