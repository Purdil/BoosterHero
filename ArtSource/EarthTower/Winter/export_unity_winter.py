"""Canonical exporter for the approved Winter block-style kit."""
import runpy
from pathlib import Path
runpy.run_path(str(Path(__file__).resolve().parent/"BlockStyle_v1/export_unity_winter_blockstyle.py"),run_name="__main__")
