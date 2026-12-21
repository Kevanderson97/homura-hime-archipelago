"""Readable names for the fights ("encounter" locations), in the words of the game's chapter select and results screen.

A fight is named "Chapter <n> <place> <fight>": the place is "Area <n>" (the position of the area in the chapter select
list of that chapter, not the number in the game's own scene names), "Demonic Realm" or "Boss"; the fight is its name on the
results screen (HUD_RankAndResult table). Fights that share one results entry get a "(Phase 1)" style suffix.
"""
import re

CHAPTER_OF_REGION = {"LevelFinalP0": "Climax", "LevelFinalP1": "Chapter 6", "LevelFinalP2": "Chapter 7",
                     "LevelFinalP3": "Chapter 8", "LevelFinalP4": "Finale"}

# Position of an area in its chapter's chapter select list (see data/chapter_select.md). Chapter 1 lists a single
# entry for all its areas.
SELECT_POSITION = {
    "Level1_Area_1_Entrance": 1, "Level1_Area_2_Entrance": 1, "Level1_Area_3_Entrance": 1,
    "Level2_Area_1_Entrance": 1, "Level2_Area_3_Entrance": 2, "Level2_Area_5_Entrance": 3, "Level2_Area_6_Entrance": 4,
    "Level3_Area_1_Entrance": 1, "Level3_Area_3_Entrance": 2, "Level3_Area_5_Entrance": 3,
    "Level4_Area_1_Entrance": 1, "Level4_Area_3_Entrance": 2, "Level4_Area_4_Entrance": 3,
    "Level5_Area_1_Entrance": 1, "Level5_Area_4_Entrance": 2, "Level5_Area_5_Entrance": 3,
    "LevelFinalP1_L2_A5_Entrance": 2,
    "LevelFinalP2_L3_A5_Entrance": 1, "LevelFinalP2_L4_A2_Entrance": 3,
    "LevelFinalP3_L5_A2_Entrance": 2, "LevelFinalP3_L5_A5_Entrance": 3,
}

# The game's display text of every fight, by results id.
TEXT = {
    "L0B01": "Encounter",
    "L1B01": "Encounter I", "L1B02": "Encounter II", "L1B03": "Encounter III", "L1B04": "Encounter IV", "L1C01": "Ambush",
    "L1Boss": "Exorcism: The Skeleton Girl",
    "L2B01": "Encounter I", "L2B02": "Encounter II", "L2B03": "Encounter III", "L2B04": "Encounter IV", "L2B05": "Encounter V",
    "L2B06": "Encounter VI", "L2B07": "Encounter: Demonic Realm", "L2BI01": "Ambush IV", "L2C01": "Ambush I", "L2C02": "Ambush II",
    "L2C03": "Ambush III", "L2C04": "Encounter VII", "L2Boss": "Exorcism: The Flower and Corpse Princess",
    "L2MidBoss": "Assault: The Flower Demon",
    "L3B01": "Encounter I", "L3B02": "Encounter II", "L3B03": "Encounter III", "L3B05": "Encounter IV", "L3B06": "Encounter V",
    "L3B07": "Encounter VI", "L3BI01": "Encounter: Demonic Realm", "L3BI02": "Encounter: Demonic Realm",
    "L3Boss": "Exorcism: The Holy Maiden of the Full Moon Order", "L3C01": "Ambush", "L3FC01": "Trial I",
    "L4ArenaB01": "Inugami Martial Arts Tournament I", "L4ArenaB02": "Inugami Martial Arts Tournament II",
    "L4ArenaB03": "Inugami Martial Arts Tournament III", "L4ArenaB04": "Inugami Martial Arts Tournament IV",
    "L4B01": "Encounter I", "L4B02": "Encounter II", "L4B03": "Encounter III", "L4B04": "Encounter IV", "L4B05": "Encounter V",
    "L4B06": "Encounter VI", "L4B07": "Encounter VII", "L4B08": "Assault: Shiba The Patrol Captain",
    "L4B09": "Endurance: Shiba Sisters", "L4BI01": "Encounter: Demonic Realm", "L4Boss": "Exorcism: The Twin Watchdogs",
    "L4C01": "Ambush I", "L4FC02": "Trial II",
    "L5B01": "Encounter I", "L5B02": "Encounter II", "L5B03": "Encounter III", "L5BI01": "Encounter: Demonic Realm",
    "L5Boss": "Exorcism: The Fallen Samurai", "L5C01": "Ambush", "L5FC03": "Trial III",
    "P0B01": "Assault: ???",
    "P1B01": "Encounter I", "P1B02": "Encounter II", "P1B03": "Assault: ???", "P1C01": "Trial IV", "P1L2Boss": "Reunion: Ling Ling",
    "P2B04": "Encounter III", "P2B05": "Encounter IV", "P2B06": "Encounter V", "P2B07": "Assault: Dark Homura Hime?",
    "P2C02": "Trial V", "P2C03": "Trial VI", "P2C04": "Trial VII", "P2L3Boss": "Reunion: Nozomi",
    "P2L4Boss1": "Reunion: Yumiko & Kumiko", "P2L4Boss2": "First Meeting: Mimiko",
    "P3B08": "Encounter VI", "P3B09": "Encounter VII", "P3C05": "Trial VIII", "P3C06": "Trial IX", "P3C07": "Trial X",
    "P3L1Boss": "Reunion: Agasa", "P3L5Boss": "Reunion: Mamiya",
    "Final": "Finale: Desire",
}

# Fights whose results id does not follow from the scene and label.
RESULT_ID = {
    "encounter/Level_0_Main/main": "L0B01",
    "encounter/Level1Boss_Main/main": "L1Boss", "encounter/Level_1_BossPass2/main": "L1Boss",
    "encounter/Level_1_Area_1_Main/main": "L1B02",
    "encounter/Level2Boss_Main/main": "L2Boss", "encounter/Level_2_MidBoss_Main/main": "L2MidBoss",
    "encounter/Level3Boss_Main/main": "L3Boss", "encounter/Level_3_Area_1_Main/main": "L3B01",
    "encounter/Level_4_Boss/main": "L4Boss", "encounter/Level_4_BossPhase2/main": "L4Boss",
    "encounter/Level_5_Boss/main": "L5Boss",
    "encounter/Level_FinalP0_Jinguu_Main/main": "P0B01",
    "encounter/Level_FinalP1_L2Boss_Main/main": "P1L2Boss",
    "encounter/Level_FinalP1_L2_A5_Main/main": "P1B03",
    "encounter/Level_FinalP2_L3Boss_Main/main": "P2L3Boss",
    "encounter/Level_FinalP2_L4Boss_Phase1_Main/main": "P2L4Boss1", "encounter/Level_FinalP2_L4Boss_Phase2_Main/main": "P2L4Boss2",
    "encounter/Level_FinalP3_L5_A2_Main/main": "P3L1Boss", "encounter/Level_FinalP3_L5_A2_Phase2_Main/main": "P3L1Boss",
    "encounter/Level_FinalP3_L5Boss_Main/main": "P3L5Boss",
    "encounter/Level_FinalP4_Jinguu_Phase1_Main/main": "Final", "encounter/Level_FinalP4_Jinguu_Phase2_Main/main": "Final",
    "encounter/Level_FinalP2_L4_Ikai_Main/W1": "P2B07", "encounter/Level_FinalP2_L4_Ikai_Main/W2": "P2B07",
}
FINAL_TRIAL = {"FC04": "P1C01", "FC05": "P2C02", "FC06": "P2C03", "FC07": "P2C04", "FC08": "P3C05", "FC09": "P3C06", "FC10": "P3C07"}

# Fights that share one results entry, in the order they are played.
SUFFIX = {
    "encounter/Level1Boss_Main/main": " (Pass 1)", "encounter/Level_1_BossPass2/main": " (Pass 2)",
    "encounter/Level_4_Boss/main": " (Phase 1)", "encounter/Level_4_BossPhase2/main": " (Phase 2)",
    "encounter/Level_FinalP3_L5_A2_Main/main": " (Phase 1)", "encounter/Level_FinalP3_L5_A2_Phase2_Main/main": " (Phase 2)",
    "encounter/Level_FinalP4_Jinguu_Phase1_Main/main": " (Phase 1)", "encounter/Level_FinalP4_Jinguu_Phase2_Main/main": " (Phase 2)",
    "encounter/Level_FinalP1_L2_A5_Main/B03": " (Part 1)", "encounter/Level_FinalP1_L2_A5_Main/main": " (Part 2)",
    "encounter/Level_FinalP2_L4_Ikai_Main/W1": " (Part 1)", "encounter/Level_FinalP2_L4_Ikai_Main/W2": " (Part 2)",
}

# Fights the results screen does not list: a plain description.
UNLISTED = {
    "encounter/Level_1_Ikai_Part_1_Main/B01": "Encounter",
    "encounter/Level3_SecretZone_Main/main": "Fight",
}


def result_id(key, region):
    if key in RESULT_ID:
        return RESULT_ID[key]
    label = key.rpartition("/")[2]
    chapter = region.partition("_")[0]
    if label.startswith("Round"):
        return "L4ArenaB0" + label[5:]
    if label in FINAL_TRIAL:
        return FINAL_TRIAL[label]
    if chapter.startswith("LevelFinalP"):
        return "P" + chapter[-1] + label
    return "L" + chapter[5:] + label


def place_of(region, scene_place):
    """"Area 2", "Demonic Realm 1" or "Boss": where the fight is, in the chapter select's terms."""
    if "Secret Zone" in scene_place:
        return "Secret Zone"
    if scene_place.endswith(" Boss") or " Boss " in scene_place:
        return "Boss"  # e.g. "Chapter 6 (Level 1) Boss", "Level 4 Boss (Phase 2)"
    if "Ikai" in region or "Demonic Realm" in scene_place:
        m = re.search(r"Demonic Realm( \d)?", scene_place)
        return m.group(0) if m else "Demonic Realm"
    if "Boss" in region:
        return "Boss"
    if region.partition("_")[0] in ("LevelFinalP0", "LevelFinalP4"):
        return ""
    return f"Area {SELECT_POSITION[region]}"


def chapter_of(region):
    chapter_id = region.partition("_")[0]
    return CHAPTER_OF_REGION.get(chapter_id, "Chapter " + chapter_id[5:])


def reward_name(rec, scene_place):
    """
    The name of a reward that belongs to a fight or a challenge, in the same words: the glitched spirit helper trials
    ("trial/FC02#2"), the ambush chests and rewards ("ambush/L2C01"), the Kushinada head chases ("head/Level2") and the
    tournament rewards ("tournament/reward#2").
    """
    category, region = rec["category"], rec["region"]
    tail, _, part = rec["key"].partition("/")[2].partition("#")
    where = " ".join(p for p in (chapter_of(region), place_of(region, scene_place)) if p)
    if category == "trial":
        return f"{where} Glitched Spirit Helper {TEXT[result_id('trial/' + tail, region)]} Reward {part or 1}"
    if category == "ambush_chest":
        return f"{where} {TEXT[tail]} Chest"
    if category == "ambush_reward":
        return f"{where} {TEXT[tail]} Reward"
    if category == "head_chase":
        return f"{where} Kushinada Head Chase"
    if category == "tournament":
        return f"{chapter_of(region)} Inugami Martial Arts Tournament Reward {part or 1}"
    raise ValueError("no fight reward name for " + rec["key"])


def encounter_name(rec, scene_place):
    """The name of one fight record, or None for a fight that keeps its old name (the legacy dungeon rooms)."""
    if rec.get("legacy"):
        return None
    key, region = rec["key"], rec["region"]
    if region == "Hub":
        return "Tutorial Encounter"
    chapter = chapter_of(region)
    if key in UNLISTED:
        text = UNLISTED[key]
    else:
        text = TEXT[result_id(key, region)]
    return " ".join(p for p in (chapter, place_of(region, scene_place), text) if p) + SUFFIX.get(key, "")
