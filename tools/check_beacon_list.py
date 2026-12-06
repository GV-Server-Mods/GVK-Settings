"""Fails when GVK_BeaconWarning.cs lists different beacon subtypes than the server's cleanup.

The cleanup is the `!cleanup delete nosubtype ...` command in gvk-server-config's Instance/Essentials.cfg. The script
keeps the same subtypes in two arrays, BEACONS and SCRAP_BEACONS (the two Scrap beacons, which get their own message).

Run from anywhere:  python tools/check_beacon_list.py [--config <Essentials.cfg>] [--script <GVK_BeaconWarning.cs>]
The config defaults to $GVK_SERVER_CONFIG/Instance/Essentials.cfg, else ~/source/repos/gvk-server-config.
"""
import argparse
import os
import re
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parent.parent
DEFAULT_SCRIPT = REPO_ROOT / "ModScripts" / "GVK_BeaconWarning.cs"
SCRIPT_ARRAYS = ("BEACONS", "SCRAP_BEACONS")


def default_config() -> Path:
    root = os.environ.get("GVK_SERVER_CONFIG") or str(Path.home() / "source" / "repos" / "gvk-server-config")
    return Path(root) / "Instance" / "Essentials.cfg"


def cleanup_subtypes(cfg_text: str) -> set[str]:
    """Every subtype after a `nosubtype` in a `!cleanup delete` command of the config."""
    subtypes: set[str] = set()
    for command in re.findall(r"<Command>\s*(!cleanup delete[^<]*)</Command>", cfg_text):
        subtypes.update(re.findall(r"\bnosubtype\s+(\S+)", command))
    return subtypes


def script_array(script_text: str, name: str) -> set[str]:
    """The string literals of `string[] <name> = { ... };` in the script."""
    found = re.search(r"string\[\]\s+" + name + r"\s*=\s*\{(.*?)\}", script_text, re.DOTALL)
    if found is None:
        raise ValueError(f"the script has no string[] {name}")
    return set(re.findall(r'"([^"]+)"', found.group(1)))


def script_subtypes(script_text: str) -> set[str]:
    subtypes: set[str] = set()
    for name in SCRIPT_ARRAYS:
        subtypes.update(script_array(script_text, name))
    return subtypes


def differences(script_list: set[str], cleanup_list: set[str]) -> list[str]:
    problems = [f"in the cleanup, not in the script: {name}" for name in sorted(cleanup_list - script_list)]
    problems += [f"in the script, not in the cleanup: {name}" for name in sorted(script_list - cleanup_list)]
    return problems


def check(script_path: Path, config_path: Path) -> list[str]:
    cleanup_list = cleanup_subtypes(config_path.read_text(encoding="utf-8-sig"))
    if not cleanup_list:
        return [f"no `!cleanup delete ... nosubtype` command found in {config_path}"]
    script_list = script_subtypes(script_path.read_text(encoding="utf-8-sig"))
    return differences(script_list, cleanup_list)


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--config", type=Path, default=default_config())
    parser.add_argument("--script", type=Path, default=DEFAULT_SCRIPT)
    args = parser.parse_args(argv)
    for path in (args.config, args.script):
        if not path.is_file():
            print(f"not found: {path}")
            return 2
    try:
        problems = check(args.script, args.config)
    except ValueError as error:
        print(error)
        return 2
    for problem in problems:
        print(problem)
    if problems:
        return 1
    print(f"beacon list matches the cleanup ({args.config.name})")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
