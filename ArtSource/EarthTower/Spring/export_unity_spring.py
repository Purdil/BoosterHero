"""Canonical exporter for approved sakura-platform v5."""
import runpy
from pathlib import Path
runpy.run_path(str(Path(__file__).resolve().parent/"BlockStyle_v5/export_unity_spring_blockstyle.py"),run_name="__main__")
