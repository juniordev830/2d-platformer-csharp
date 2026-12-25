"""Exercise the extracted framework-dependent package, not just source build."""
import argparse
import csv
import hashlib
import io
import json
from pathlib import Path
import subprocess
import tempfile
import zipfile
from package_release import RUNTIME, SOURCE

def verify(archive, dotnet):
    with tempfile.TemporaryDirectory() as folder:
        root = Path(folder)
        with zipfile.ZipFile(archive) as data:
            assert data.testzip() is None
            assert set(data.namelist()) == set(SOURCE) | {"app/" + x for x in RUNTIME} | {"SHA256SUMS"}
            data.extractall(root)
        for line in (root / "SHA256SUMS").read_text().splitlines():
            digest, name = line.split("  ", 1)
            assert hashlib.sha256((root / name).read_bytes()).hexdigest() == digest
        def run(*options, code=0):
            result = subprocess.run([dotnet, str(root / "app/PlatformerGame.dll"), *options],
                                    cwd=root, capture_output=True, text=True, timeout=10)
            assert result.returncode == code, result.stderr
            return result.stdout
        assert "Usage:" in run("--help")
        assert run("--frames", "601", code=2) == ""
        for jump in ("0", "3", "4", "600"):
            options = ("--frames", "600", "--jump-frame", jump)
            rows = list(csv.DictReader(io.StringIO(run(*options, "--csv"))))
            summary = json.loads(run(*options, "--summary"))
            assert len(rows) == summary["frames"] == 600
            assert summary["contactFrames"] == sum(r["landed"] == "true" for r in rows)
            assert abs(summary["y"] - float(rows[-1]["y"])) <= 0.006
            assert abs(summary["verticalVelocity"] - float(rows[-1]["vertical_velocity"])) <= 0.006
            assert summary["grounded"] == (rows[-1]["grounded"] == "true")
        print("Extracted package: integrity, parameter bounds and 4 CSV/JSON trajectories (600 frames) passed")

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("--dotnet", default="dotnet")
    args = parser.parse_args()
    verify(args.archive, args.dotnet)
