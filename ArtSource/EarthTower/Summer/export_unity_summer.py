"""Canonical exporter for approved Summer block-style v2."""
import runpy
from pathlib import Path
runpy.run_path(str(Path(__file__).resolve().parent/"BlockStyle_v2/export_unity_summer_blockstyle.py"),run_name="__main__")
