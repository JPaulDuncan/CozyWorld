"""Loads the game's shipped JSON content.

This module deliberately reads the SAME files Unity ships in StreamingAssets.
The whole point of the simulator is that it tests the real numbers, not a
restatement of them. If you find yourself hardcoding a tunable here, stop.
"""
from __future__ import annotations

import json
import os
from functools import lru_cache

DATA_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "unity", "Slowglass", "Assets", "StreamingAssets", "Data",
)

_FILES = ("constants", "species", "goods", "recipes", "basins", "charms", "world",
          "tutorial")


@lru_cache(maxsize=1)
def load() -> "Content":
    raw = {}
    for name in _FILES:
        path = os.path.join(DATA_DIR, name + ".json")
        with open(path, "r", encoding="utf-8") as fh:
            raw[name] = json.load(fh)
    return Content(raw)


class Content:
    """Indexed view over the shipped data files."""

    def __init__(self, raw: dict):
        self.raw = raw
        self.constants = raw["constants"]
        self.species = {s["id"]: s for s in raw["species"]["species"]}
        self.goods = {g["id"]: g for g in raw["goods"]["goods"]}
        self.recipes = {r["id"]: r for r in raw["recipes"]["recipes"]}
        self.firing = raw["recipes"]["firing"]
        self.basins = {b["id"]: b for b in raw["basins"]["basins"]}
        self.circulation = raw["basins"]["circulation"]
        self.charms = {c["id"]: c for c in raw["charms"]["charms"]}
        self.weather = {w["id"]: w for w in raw["world"]["weather"]}
        self.ladles = {l["id"]: l for l in raw["world"]["ladles"]}
        self.regulators = {r["id"]: r for r in raw["world"]["regulators"]}
        self.npcs = {n["id"]: n for n in raw["world"]["npcs"]}
        self.correspondence = raw["world"]["osha_correspondence"]
        self.tutorial = raw["tutorial"]
        self.concepts = {c["id"]: c for c in raw["tutorial"]["concepts"]}
        self.beats = {b["id"]: b for b in raw["tutorial"]["beats"]}

        # good_id -> species that produces it (raw goods only)
        self.good_source_species = {
            s["good"]: s for s in self.species.values()
            if s.get("growable") and s.get("good")
        }
        # good_id -> recipe that produces it
        self.good_source_recipe = {
            r["output"]["good"]: r for r in self.recipes.values()
        }

    # --- convenience accessors, so the model never digs into raw dicts ---

    @property
    def growable(self):
        return [s for s in self.species.values() if s.get("growable")]

    @property
    def fauna(self):
        return [s for s in self.species.values() if not s.get("growable")]

    def species_in_basin(self, basin_id: str):
        return [s for s in self.species.values() if s["basin"] == basin_id]

    def growable_in_basin(self, basin_id: str):
        return [s for s in self.growable if s["basin"] == basin_id]

    def const(self, *path, default=None):
        node = self.constants
        for key in path:
            if not isinstance(node, dict) or key not in node:
                return default
            node = node[key]
        return node
