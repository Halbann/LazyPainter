## 0.5.0

### Selection
- Added Shift + Alt click to select a part and all of its children.
- Added Ctrl + Shift + Alt click to add sections with the same colour to the selection. Ctrl + Alt click now replaces the selection.
- Parts that can't be recoloured now flash red when clicked.
- Clicking on stock UI no longer selects the part behind it.
- Fixed Alt click (copy colours) never enabling the third colour slot.

### UI
- Clicking a part that requires a missing recolour mod now offers a download link and its CKAN identifier.
- Added about 30 more recolour mods to the missing recolour registry, including Near Future, Tantares, Project Felota, Sierra and the OPT, Mk2, Mk3 and MKIV recolours.

- Added a contextual hotkey hint bar at the bottom of the screen.
- Added a status/tooltip bar to the bottom of the window.
- Removed the help panel.

- The selection now glows only when the mouse is over the selection itself, and fades in and out smoothly.
- Fixed selected parts glowing when the mouse was over the Lazy Painter window and the vessel at the same time.

- Added a stock KSP skin and made it the default setting.
- Parts of the window now de-activate depending on what is selected.
- UI state (e.g. colours, slots and colour mode) is now saved.
- The pause key (Esc by default) now closes Lazy Painter in the editor as well as in flight.
- Moved the settings menu.
- The flight toolbar button setting now takes effect immediately.
- Renamed the Stock button to Clear.
- Fixed the red of an invalid hex code spilling onto the rest of the window.

### Flight
- Added a difficulty setting to disable painting in flight.
- Fixed physics glitches when closing Lazy Painter in flight.

### Other
- Painting and clearing large selections is now much faster.
- Textures Unlimited 1.6.4 or newer is now required.
- Fixed the UI being stuck on loading and a part setup error on KSP Retooled 1.13.
