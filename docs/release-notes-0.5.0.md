Location names release: every fight and most other locations have new, more descriptive names, and the 22 extra Chapter 3 Demonic Realm room locations are gone from new seeds. See README for installation instructions.

**Update the plugin and the .apworld together.** Seeds from 0.4.x still play with this plugin (ids did not change), and saves and server records are not touched.

### New:

- **Locations are named by chapter and area, like the Chapter Select.** "Chapter 2 Area 2 Ambush II", "Chapter 4 Area 3 Inugami Martial Arts Tournament II", "Chapter 3 Area 1: Chest 2". Area N is the position of the area in the Chapter Select list, and fights use the names of the results screen. This covers fights, trials, ambushes, head chases, the tournament, chests, Senbei, hand-overs and journal entries.
- **Shop slots that are hidden at the start of the game show when they open:** "Shop: Skill Sharp Claws (post-Chapter 3)". This counts cleared chapters, in whatever order you play them, and the Climax counts as one.

### Changes:

- **Breaks yamls that name locations.** An old name in `exclude_locations`, `priority_locations` or `start_location_hints` is no longer found: use the new names. A yaml without them is not affected.
- **New seeds have 328 locations instead of 350.** The 22 room locations of the Chapter 3 Demonic Realms could not be reached. Seeds from older versions keep them, and they are checked when you clear the realm's fight. The two real fight locations stay.
- **A fight skipped by a hand-in shows as passed in the results screen** (a perfect score), as if you had played it.

### Fixes:

- **The Festival Stall Treat was never handed over in some games.** A stall whose hand-over list started empty (the game only fills it when the stall's whole inventory is empty) let the quest go on and gave nothing. The stall now gets its treat back while that location is open.
- **A stall refuses the Inugami Certificate until the tournament has taken place** (when the multiworld sent the certificate early). Buying says so and takes nothing, instead of losing the hand-over.