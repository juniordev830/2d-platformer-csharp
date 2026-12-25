"""Assemble a reproducible local-validation package without a bundled runtime."""
import argparse
import hashlib
import io
from pathlib import Path
import zipfile

ROOT = Path(__file__).resolve().parents[1]
RUNTIME = ("PlatformerGame.dll", "PlatformerGame.deps.json",
           "PlatformerGame.runtimeconfig.json")
SOURCE = (
    "README.md", "CHANGELOG.md", "GameSimulation.cs", "Player.cs", "Program.cs",
    "Rect.cs", "Vector2D.cs", "PlatformerGame.csproj", "VSCODE_SETUP.md",
    "docs/AUDITORIA_TECNICA.md", "docs/ENGENHARIA_REVERSA.md",
    "docs/GUIA_DE_VALIDACAO.md", "docs/specs/apoio-ao-mover.md",
    "docs/specs/quadros-de-simulacao.md",
    "tests/PlatformerGame.Tests/PlatformerGame.Tests.csproj",
    "tests/PlatformerGame.Tests/ConsoleFramesTests.cs",
    "tests/PlatformerGame.Tests/JumpBufferTests.cs",
    "tests/PlatformerGame.Tests/PhysicsTests.cs",
    "tests/PlatformerGame.Tests/StackedPlatformTests.cs",
    "tools/package_release.py", "tools/test_package.py",
    ".github/workflows/ci.yml", ".github/workflows/seguranca-workflows.yml",
)


def build(publish: Path, output: Path):
    files = {}
    for folder, names, prefix in ((ROOT, SOURCE, ""), (publish, RUNTIME, "app/")):
        for name in names:
            path = folder / name
            if path.is_symlink() or not path.is_file():
                raise ValueError(f"Missing or linked file: {name}")
            files[prefix + name] = path.read_bytes()
    files["SHA256SUMS"] = "".join(
        f"{hashlib.sha256(data).hexdigest()}  {name}\n" for name, data in sorted(files.items())
    ).encode()
    buffer = io.BytesIO()
    with zipfile.ZipFile(buffer, "w", compression=zipfile.ZIP_STORED) as archive:
        for name, data in sorted(files.items()):
            info = zipfile.ZipInfo(name, (1980, 1, 1, 0, 0, 0))
            info.create_system = 3
            info.external_attr = 0o100644 << 16
            archive.writestr(info, data)
    with output.open("xb") as stream:
        stream.write(buffer.getbuffer())


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("publish", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    build(args.publish, args.output)
