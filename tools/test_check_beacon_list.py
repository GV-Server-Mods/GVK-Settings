"""Tests for check_beacon_list.py: python -m unittest discover -s tools"""
import tempfile
import unittest
from pathlib import Path

from check_beacon_list import DEFAULT_SCRIPT, main

CLEANUP = (
    "<Command>!cleanup delete nosubtype LargeBlockBeacon nosubtype SmallBlockBeacon "
    "nosubtype LargeBlockBeacon_Scrap nosubtype SmallBlockBeacon_Scrap</Command>"
)
SCRIPT = (
    'string[] BEACONS = { "LargeBlockBeacon", "SmallBlockBeacon" };\n'
    'string[] SCRAP_BEACONS = { "LargeBlockBeacon_Scrap", "SmallBlockBeacon_Scrap" };\n'
)


class CheckBeaconListTest(unittest.TestCase):
    def run_check(self, cleanup: str, script: str) -> int:
        with tempfile.TemporaryDirectory() as folder:
            config_path = Path(folder) / "Essentials.cfg"
            script_path = Path(folder) / "Script.cs"
            config_path.write_text(cleanup, encoding="utf-8")
            script_path.write_text(script, encoding="utf-8")
            return main(["--config", str(config_path), "--script", str(script_path)])

    def test_same_lists_pass(self) -> None:
        self.assertEqual(self.run_check(CLEANUP, SCRIPT), 0)

    def test_subtype_removed_from_the_script_fails(self) -> None:
        self.assertEqual(self.run_check(CLEANUP, SCRIPT.replace('"SmallBlockBeacon" ', "")), 1)

    def test_subtype_removed_from_the_cleanup_fails(self) -> None:
        self.assertEqual(self.run_check(CLEANUP.replace(" nosubtype SmallBlockBeacon ", " "), SCRIPT), 1)

    def test_scrap_subtype_removed_fails(self) -> None:
        self.assertEqual(self.run_check(CLEANUP, SCRIPT.replace(', "SmallBlockBeacon_Scrap"', "")), 1)

    def test_cleanup_without_a_list_fails(self) -> None:
        self.assertEqual(self.run_check("<Command>!cleanup delete ownedby nobody</Command>", SCRIPT), 1)

    def test_script_without_the_arrays_is_an_error(self) -> None:
        self.assertEqual(self.run_check(CLEANUP, "class Empty { }"), 2)

    def test_the_real_script_has_both_arrays(self) -> None:
        text = DEFAULT_SCRIPT.read_text(encoding="utf-8-sig")
        self.assertIn("string[] BEACONS", text)
        self.assertIn("string[] SCRAP_BEACONS", text)


if __name__ == "__main__":
    unittest.main()
