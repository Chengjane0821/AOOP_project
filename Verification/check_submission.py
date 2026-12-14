"""Run with python Verification/check_submission.py from any directory."""
from pathlib import Path
import json
import re
import subprocess

ROOT = Path(__file__).resolve().parents[1]


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def read(path):
    return (ROOT / path).read_text(encoding="utf-8-sig")


version = read("ProjectSettings/ProjectVersion.txt").splitlines()[0].split()[-1]
require(version in read("README.md"), "Update the documented Unity version")

manifest = json.loads(read("Packages/manifest.json"))
locked = json.loads(read("Packages/packages-lock.json"))
missing = set(manifest["dependencies"]) - set(locked["dependencies"])
require(not missing, f"Missing from Unity package lock: {missing}")

settings = read("ProjectSettings/EditorBuildSettings.asset")
scenes = re.findall(
    r"^  - enabled: ([01])\n    path: (.+)\n    guid: ([a-f0-9]{32})$",
    settings, re.MULTILINE,
)
require(scenes and len(scenes) == settings.count("- enabled:"), "Check build scene format")

enabled = [path for flag, path, guid in scenes if flag == "1"]
require(enabled and enabled[0] == "Assets/Scenes/rpgpp_lt_scene_1.0.unity",
        "Expected the village as the startup scene")

houses = {"EldersHouse", "AlchemistsHouse", "CarpentersHouse",
          "TechniciansHouse", "ClockmakersHouse", "AbandonedHouse"}
missing = houses - {Path(scene).stem for scene in enabled}
require(not missing, f"Disabled or missing destinations: {missing}")

names = [Path(path).stem.casefold() for path in enabled]
require(len(names) == len(set(names)), "Ambiguous scene names in build")

for _, path, guid in scenes:
    require((ROOT / path).is_file(), f"Scene does not exist: {path}")
    require(f"guid: {guid}" in read(path + ".meta").splitlines(),
            f"Incorrect GUID for {path}")

tracked = set(subprocess.check_output(
    ["git", "ls-files", "-z"], cwd=ROOT
).decode("utf-8").split("\0"))
for _, path, _ in scenes:
    require({path, path + ".meta"} <= tracked, f"Untracked scene or metadata: {path}")

for path in tracked:
    require(path != "raspberry_pi/.env" and not path.startswith("raspberry_pi/evidence/"),
            f"Local Pi file tracked: {path}")
    if path.startswith("raspberry_pi/models/"):
        require(not path.endswith((".pt", ".onnx")), f"Model weight tracked: {path}")
    require(Path(path).name not in {".DS_Store", "Thumbs.db"}
            and not Path(path).name.startswith("~$")
            and "/.mayaSwatches/" not in path, f"Local artifact tracked: {path}")
    if path.startswith("Verification/"):
        require(not path.endswith(("-progress.txt", ".status", ".bak"))
                and "test-save.json" not in path, f"Test state tracked: {path}")

for guide in ("README.md", "Verification/README.md"):
    for link in re.findall(r"\]\(([^)]+)\)", read(guide)):
        if "://" in link or link.startswith("#"):
            continue
        target = Path(guide).parent / link.split("#")[0]
        require((ROOT / target).exists(), f"{guide}: missing {link}")
        prefix = (ROOT / target).resolve().relative_to(ROOT).as_posix()
        require(prefix in tracked or any(p.startswith(prefix + "/") for p in tracked),
                f"{guide}: untracked link {link}")

for path in tracked:
    if path.startswith("raspberry_pi/") and path.endswith((".sh", ".service")):
        require(b"\r" not in (ROOT / path).read_bytes(), f"Expected LF in {path}")

print(f"Submission checks passed for Unity {version}, {len(enabled)} enabled scenes.")
