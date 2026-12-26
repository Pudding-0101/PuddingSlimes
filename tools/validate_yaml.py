#!/usr/bin/env python3
"""Validate mod YAML manifests, buildings and natural landmarks.

This check is intended for CI, where PyYAML is installed from
tools/requirements-ci.txt. It deliberately does not require the game.
"""

import argparse
import json
import re
import sys
import time
from pathlib import Path

import yaml


ROOT = Path(__file__).resolve().parents[1]
# Natural vents contain a geyser entity instead of a placed building.
# Use exact paths so a malformed base, interior or unrelated POI still fails.
SEA_GEYSERS = {
    "mod/templates/poi/pudding/sea_vent_chlorine_gas.yaml": "GeyserGeneric_chlorine_gas",
    "mod/templates/poi/pudding/sea_vent_hot_hydrogen.yaml": "GeyserGeneric_hot_hydrogen",
    "mod/templates/poi/pudding/sea_vent_methane.yaml": "GeyserGeneric_methane",
    "mod/templates/poi/pudding/sea_vent_steam.yaml": "GeyserGeneric_steam",
    "mod/templates/poi/pudding/sulfur_spring.yaml": "GeyserGeneric_pudding_sulfur_spring",
}
SEMVER = re.compile(r"^\d+\.\d+\.\d+(?:[.+-][0-9A-Za-z.-]+)?$")


class UniqueKeyLoader(yaml.SafeLoader):
    """SafeLoader that rejects duplicate mapping keys."""


def _construct_mapping(loader, node, deep=False):
    loader.flatten_mapping(node)
    mapping = {}
    for key_node, value_node in node.value:
        key = loader.construct_object(key_node, deep=deep)
        try:
            hash(key)
        except TypeError as exc:
            raise yaml.constructor.ConstructorError(
                "while constructing a mapping",
                node.start_mark,
                "found an unhashable key",
                key_node.start_mark,
            ) from exc
        if key in mapping:
            raise yaml.constructor.ConstructorError(
                "while constructing a mapping",
                node.start_mark,
                f"found duplicate key {key!r}",
                key_node.start_mark,
            )
        mapping[key] = loader.construct_object(value_node, deep=deep)
    return mapping


UniqueKeyLoader.add_constructor(
    yaml.resolver.BaseResolver.DEFAULT_MAPPING_TAG, _construct_mapping
)


def is_int(value):
    return isinstance(value, int) and not isinstance(value, bool)


def is_number(value):
    return isinstance(value, (int, float)) and not isinstance(value, bool)


def is_text(value):
    return isinstance(value, str) and bool(value.strip())


def require(condition, relative, message):
    if not condition:
        raise ValueError(f"{relative}: {message}")


def load_mapping(path, relative):
    try:
        text = path.read_text(encoding="utf-8")
        value = yaml.load(text, Loader=UniqueKeyLoader)
    except yaml.YAMLError as exc:
        raise ValueError(f"{relative}: invalid YAML: {exc}") from exc
    require(isinstance(value, dict), relative, "top-level value must be a mapping")
    return value


def validate_mod_yaml(value, relative):
    for key in ("title", "description", "staticID"):
        require(key in value, relative, f"missing field '{key}'")
    require(is_text(value["title"]), relative, "title must be a non-empty string")
    require(
        is_text(value["description"]),
        relative,
        "description must be a non-empty string",
    )
    require(
        value["staticID"] == "Pudding.Slimes",
        relative,
        "staticID must be 'Pudding.Slimes'",
    )


def validate_mod_info(value, relative):
    for key in ("requiredDlcIds", "minimumSupportedBuild", "version", "APIVersion"):
        require(key in value, relative, f"missing field '{key}'")
    dlc_ids = value["requiredDlcIds"]
    require(
        isinstance(dlc_ids, list) and dlc_ids and all(is_text(item) for item in dlc_ids),
        relative,
        "requiredDlcIds must be a non-empty list of strings",
    )
    require(
        "EXPANSION1_ID" in dlc_ids,
        relative,
        "requiredDlcIds must include 'EXPANSION1_ID'",
    )
    require(
        is_int(value["minimumSupportedBuild"]) and value["minimumSupportedBuild"] > 0,
        relative,
        "minimumSupportedBuild must be a positive integer",
    )
    version = value["version"]
    require(
        isinstance(version, str) and bool(SEMVER.fullmatch(version)),
        relative,
        "version must be a semantic version string (for example 0.6.1)",
    )
    require(
        is_int(value["APIVersion"]) and value["APIVersion"] > 0,
        relative,
        "APIVersion must be a positive integer",
    )


def validate_cell_row(row, relative, section, index):
    where = f"{relative}: {section}[{index}]"
    require(isinstance(row, dict), relative, f"{section}[{index}] must be a mapping")
    for key in ("element", "location_x", "location_y"):
        require(key in row, relative, f"{where} missing '{key}'")
    require(is_text(row["element"]), relative, f"{where}.element must be a non-empty string")
    require(is_int(row["location_x"]), relative, f"{where}.location_x must be an integer")
    require(is_int(row["location_y"]), relative, f"{where}.location_y must be an integer")
    # Vacuum/empty cells legitimately omit mass and temperature and use the game's defaults.
    if "temperature" in row:
        require(is_number(row["temperature"]), relative, f"{where}.temperature must be a number")
    if "mass" in row:
        require(
            is_number(row["mass"]) and row["mass"] > 0,
            relative,
            f"{where}.mass must be a positive number",
        )


def validate_template(value, relative):
    expected_geyser = SEA_GEYSERS.get(relative)
    for key in ("info", "cells", "otherEntities"):
        require(key in value, relative, f"missing top-level section '{key}'")
    info = value["info"]
    require(isinstance(info, dict), relative, "info must be a mapping")
    size = info.get("size")
    require(isinstance(size, dict), relative, "info.size must be a mapping")
    require(is_int(size.get("X")) and size["X"] > 0, relative, "info.size.X must be a positive integer")
    require(is_int(size.get("Y")) and size["Y"] > 0, relative, "info.size.Y must be a positive integer")
    require(is_int(info.get("area")) and info["area"] > 0, relative, "info.area must be a positive integer")

    cells = value["cells"]
    require(isinstance(cells, list) and cells, relative, "cells must be a non-empty list")
    for index, row in enumerate(cells):
        validate_cell_row(row, relative, "cells", index)

    buildings = value.get("buildings", [])
    require(isinstance(buildings, list), relative, "buildings must be a list")
    if expected_geyser is None:
        require(buildings, relative, "buildings must be a non-empty list")
    for index, row in enumerate(buildings):
        validate_cell_row(row, relative, "buildings", index)
        where = f"{relative}: buildings[{index}]"
        require(is_text(row.get("id")), relative, f"{where}.id must be a non-empty string")

    entities = value["otherEntities"]
    require(isinstance(entities, list), relative, "otherEntities must be a list")
    for index, row in enumerate(entities):
        validate_cell_row(row, relative, "otherEntities", index)
        where = f"{relative}: otherEntities[{index}]"
        require(is_text(row.get("id")), relative, f"{where}.id must be a non-empty string")
        if "units" in row:
            require(is_number(row["units"]), relative, f"{where}.units must be a number")
        if "type" in row:
            require(is_text(row["type"]), relative, f"{where}.type must be a non-empty string")
    if expected_geyser is not None:
        geysers = [row["id"] for row in entities if row["id"].startswith("GeyserGeneric_")]
        require(geysers == [expected_geyser], relative, f"expected exactly one {expected_geyser}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--report", help="optional JSON report path")
    args = parser.parse_args()
    started = time.perf_counter()
    report = {"passed": False, "files": [], "error": None, "elapsedSeconds": 0.0}
    try:
        mod = ROOT / "mod"
        files = [mod / "mod.yaml", mod / "mod_info.yaml"]
        for relative in SEA_GEYSERS:
            require((ROOT / relative).is_file(), relative, "missing Sulfur Sea template")
        templates = mod / "templates"
        if templates.is_dir():
            files.extend(sorted(templates.rglob("*.yaml")))
            files.extend(sorted(templates.rglob("*.yml")))
        # Preserve order but remove duplicates such as files matched by both patterns.
        files = list(dict.fromkeys(files))
        for path in files:
            relative = path.relative_to(ROOT).as_posix()
            value = load_mapping(path, relative)
            if path == mod / "mod.yaml":
                validate_mod_yaml(value, relative)
            elif path == mod / "mod_info.yaml":
                validate_mod_info(value, relative)
            elif templates in path.parents:
                validate_template(value, relative)
            report["files"].append(relative)
        report["passed"] = True
        print(f"YAML validation passed: {len(report['files'])} file(s)")
        return 0
    except Exception as exc:
        report["error"] = str(exc)
        print(f"YAML validation failed: {exc}", file=sys.stderr)
        return 1
    finally:
        report["elapsedSeconds"] = round(time.perf_counter() - started, 2)
        if args.report:
            report_path = Path(args.report)
            if not report_path.is_absolute():
                report_path = ROOT / report_path
            report_path.parent.mkdir(parents=True, exist_ok=True)
            report_path.write_text(
                json.dumps(report, ensure_ascii=False, indent=2) + "\n",
                encoding="utf-8",
            )


if __name__ == "__main__":
    sys.exit(main())
