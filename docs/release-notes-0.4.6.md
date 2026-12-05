Client-only release: fixes for replaying chapters that are already cleared. See README for installation instructions.

**Update the plugin. The .apworld only changes its version number** (it is built with the plugin so the two match), so seeds from 0.4.x play as they are and nothing has to be regenerated. Saves and server records are not touched.

### Fixes:

- **Replaying a cleared chapter starts it fresh.** The first time you enter a chapter you have already cleared from outside it (the Chapter Select, the pause menu's travel list or a door), its saved progress is wiped, as the game does after the ending. Before, the level came up half-played and quests could not be completed. Moving between areas of the chapter you are in does not wipe again.
- **The game no longer locks up on load.** A level whose intro had already been passed could leave the player frozen, because its intro held the player lock and was then switched off. The lock is released after about a second.
