Gameplay release: handing a quest item over early now finishes the quest properly (the Elevator Lever, Nurikabe's Shoe and Hat, etc.), a player who got stuck at the Level 2 Area 1 elevator is freed, the Climax no longer freezes the game when its results screen closes, and the Elevator Lever can be left to the story when Chapter 2 comes first. See README for installation instructions.

APWorld release: the Skip Early Macguffin checks option now covers the elevator lever handoff in chapter 2 if chapter 2 is randomized to be your first mission.

**Update the plugin and the .apworld together.** Seeds from 0.4.x still play with this plugin (the new Elevator Lever rule only applies to seeds generated with this world; an older seed keeps the Lever as an item), and saves and server records are not touched.

### New:

**Quest items handed over early finish the quest:**

- The multiworld can send you a quest item long before the story asks for it. Handing it over before the quest has got that far used to lose the hand-over: the NPC took the item, but the quest waited for ever (the Level 2 Area 1 elevator never worked). The quest now goes on to its hand-in step, the steps it skips are settled, and the quest finishes on the spot. This covers the Elevator Lever (Level 2 Area 1), Nurikabe's Shoe (Level 2 Area 4) and Nurikabe's Hat (Level 3 Area 5), and any other NPC that is built the same way.
- The locations of the fights that you skip this way are checked at the hand-in: the Shoe's and the Hat's own fights (B04 and B05), with the hand-over itself.
- **If you were stuck at the elevator** (the guard took the Lever, but the elevator did nothing): talk to the guard again and the quest goes on.

**Tournament counter in Level 4 Area 4:**

- Handing the Inugami Certificate to a stall no longer necessarily skips the tournament. The tournament is played first while its three Tournament Reward locations are open, and the hand-over is kept until the quest reaches it.
- If a quest has already gone past the tournament without it being played (an early hand-over on an older version), talking to the service counter puts it back: a message says the tournament is open again, and the next talk is the sign-up.

**Skip Early Macguffin Checks now covers the Elevator Lever too:**

- When Chapter 2 is the first world you play, the Elevator Lever is left to the story: it is not an item, its hand-over is not a location, and the logic counts on the elevator from the start of the chapter. (With Chapter 1 first, the Pretty Little Flower is left to the story, as in 0.4.4.)

### Fixes:

- **The game no longer freezes after the Climax's results screen.** When the Climax is cleared before Chapter 5, the hub's clear-reward step waited for a reward panel that the Climax never has, and the player could not move. The step is now skipped for worlds without a reward (the Climax and the Finale).
- **The festival stalls of Level 4 Area 4 checked the wrong NPC's items.** All four stalls looked up the item list of Ann instead of their own. Each one now uses its own.
- An NPC's item check can no longer leave a dialog half-way and lock the player's input if it fails; the game's own answer is used.

### Changes:

- The option's description, the world's guide and the sample YAML describe the Lever rule.
- New tests for the hand-in events, the mission rules, the tournament rule, the reward rule and the Lever's world option (with Chapter 2 first, and with another world first).

### Known issues:

- A key item that a quest uses up (the Pretty Little Flower is taken by the house NPC) is given back by the repair after the next reload or batch of items. It does no harm, but is not vanilla behavior.
- After the quest is put back on the tournament, the first talk to the service counter only brings the sign-up counter back; talk to her a second time to sign up.
