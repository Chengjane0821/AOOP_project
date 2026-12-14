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
