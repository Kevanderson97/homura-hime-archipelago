"""The shape of the location table: what is left out of the randomizer, and one location per thing a reward hands
out."""

import json
import re
import unittest
from pathlib import Path

DATA = Path(__file__).resolve().parents[1] / "data"
LOCATIONS = json.loads((DATA / "locations.json").read_text(encoding="utf-8"))

# Notes that only exist in the post-game hub: they are not part of the randomizer (nor of its logic)
POST_GAME_NOTES = ("Codex_Note_FinalLevel_ObservationRecords1", "Codex_Note_FinalLevel_ObservationRecords3",
                   "Codex_Note_FinalLevel_CLIO")
# The reward screens that hand out several things
MULTI_REWARD_CATEGORIES = ("trial", "tournament", "stage_clear")


class TestLocationTable(unittest.TestCase):
    def test_post_game_notes_are_not_locations(self):
        for loc in LOCATIONS:
            for note in POST_GAME_NOTES:
                self.assertNotIn(note, loc["vanilla"] or "", loc["key"])
                self.assertNotEqual(loc["key"], "journal/" + note)
            self.assertFalse(loc.get("scene", "").startswith("HubWorld") and loc["category"] == "journal", loc["key"])

    def test_every_reward_screen_has_a_location_for_each_thing_it_pays(self):
        bundles = {}
        for loc in LOCATIONS:
            if loc["category"] in MULTI_REWARD_CATEGORIES:
                bundles.setdefault(loc["key"].partition("#")[0], []).append(loc)
        self.assertEqual(len(bundles), 10 + 1 + 8)  # ten trials, the tournament, the eight chapter boards
        for base, parts in bundles.items():
            for part in parts:
                self.assertNotIn(";", part["vanilla"], f"{part['key']} holds more than one thing")
            keys = sorted(part["key"] for part in parts)
            self.assertEqual(keys, sorted([base] + [f"{base}#{n}" for n in range(2, len(parts) + 1)]))

    def test_the_trials_pay_two_things_each(self):
        for n in range(1, 11):
            base = f"trial/FC{n:02d}"
            parts = [loc for loc in LOCATIONS if loc["key"].partition("#")[0] == base]
            self.assertEqual(len(parts), 2, base)  # the currency and the note
            self.assertTrue(parts[1]["vanilla"].startswith("Codex_Note_"), base)

    def test_the_tournament_pays_three_things_and_the_first_chapter_board_two(self):
        self.assertEqual(len([loc for loc in LOCATIONS if loc["key"].partition("#")[0] == "tournament/reward"]), 3)
        self.assertEqual(len([loc for loc in LOCATIONS if loc["key"].partition("#")[0] == "stage/Level1"]), 2)

    def test_the_dungeon_rooms_are_legacy_and_paid_by_the_fight_of_their_realm(self):
        # Most rooms of Chapter 3's Demonic Realms never run their fight, so they are no locations of a new game;
        # the plugin still pays them to seeds that have them, when the realm's own fight is cleared.
        by_key = {loc["key"]: loc for loc in LOCATIONS}
        rooms = [loc for loc in LOCATIONS if loc["category"] == "encounter" and re.search(r"/Room\d+$", loc["key"])]
        legacy = [loc for loc in LOCATIONS if loc.get("legacy")]
        self.assertEqual(len(rooms), 22)
        self.assertEqual(sorted(loc["key"] for loc in legacy), sorted(loc["key"] for loc in rooms))
        for loc in legacy:
            payer = by_key[loc["paid_with"]]
            self.assertFalse(payer.get("legacy"), loc["key"])
            self.assertEqual(payer["scene"], loc["scene"], loc["key"])
            self.assertRegex(payer["key"], r"/BI\d+$")
        self.assertEqual(
            sorted({loc["paid_with"] for loc in legacy}),
            ["encounter/Level_3_Ikai_Part1_Main/BI01", "encounter/Level_3_Ikai_Part2_Main/BI02"],
        )
        self.assertEqual(sum(loc["paid_with"].endswith("BI01") for loc in legacy), 9)   # Realm 1 has nine rooms
        self.assertEqual(sum(loc["paid_with"].endswith("BI02") for loc in legacy), 13)  # Realm 2 has thirteen

    def test_the_world_does_not_know_the_legacy_locations(self):
        from ..game_data import ALL_LOCATIONS, LOCATION_NAME_TO_ID, LOCATIONS as IN_THE_WORLD
        legacy = [loc for loc in ALL_LOCATIONS if loc.get("legacy")]
        self.assertEqual(len(legacy), 22)
        self.assertEqual(len(IN_THE_WORLD), len(ALL_LOCATIONS) - 22)
        for loc in legacy:
            self.assertNotIn(loc["name"], LOCATION_NAME_TO_ID)

    def test_names_and_ids_stay_unique(self):
        self.assertEqual(len({loc["name"] for loc in LOCATIONS}), len(LOCATIONS))
        self.assertEqual(len({loc["id"] for loc in LOCATIONS}), len(LOCATIONS))
