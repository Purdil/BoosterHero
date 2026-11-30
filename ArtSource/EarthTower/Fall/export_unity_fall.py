"""Canonical exporter for the approved Fall block-style kit."""
import runpy
from pathlib import Path
runpy.run_path(str(Path(__file__).resolve().parent/"BlockStyle_v1/export_unity_fall_blockstyle.py"),run_name="__main__")
