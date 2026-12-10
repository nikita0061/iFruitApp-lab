import argparse
from pathlib import Path
import subprocess
from zipfile import ZIP_DEFLATED, ZipFile


ROOT = Path(__file__).resolve().parent
FORK = "https://github.com/nikita0061/iFruitJailbreak.git"
REVISION = "8cf72f486d6a39d39d80c32b5158031cd73c60a1"
CHECKOUT = ROOT / ".deps" / "iFruitJailbreak"
PATCH = ROOT / "patches" / "jailbreak-contact-shortcuts.patch"


def prepare_jailbreak():
    if not CHECKOUT.exists():
        CHECKOUT.parent.mkdir(exist_ok=True)
        subprocess.run(["git", "clone", "--config", "core.autocrlf=false",
                        "--no-checkout", FORK, CHECKOUT], check=True)
        subprocess.run(["git", "-C", CHECKOUT, "checkout", "--detach", REVISION], check=True)

    git = ["git", "-C", CHECKOUT]
    head = subprocess.check_output(git + ["rev-parse", "HEAD"], text=True).strip()
    if head != REVISION:
        raise SystemExit(f"Expected {REVISION} in {CHECKOUT}, found {head}.")

    applied = subprocess.run(git + ["apply", "--reverse", "--check", PATCH], capture_output=True)
    if applied.returncode != 0:
        subprocess.run(git + ["apply", "--check", PATCH], check=True)
        subprocess.run(git + ["apply", PATCH], check=True)


def main():
    parser = argparse.ArgumentParser(description="Build iFruitApp-lab for GTA V Story Mode.")
    parser.add_argument("--shvdn-dir", required=True, type=Path,
                        help="Directory containing ScriptHookVDotNet3.dll.")
    args = parser.parse_args()
    shvdn = args.shvdn_dir.resolve()
    if not (shvdn / "ScriptHookVDotNet3.dll").is_file():
        parser.error(f"ScriptHookVDotNet3.dll was not found in {shvdn}.")

    prepare_jailbreak()
    shim = CHECKOUT / "iFruitAddon2.Compat"
    for project in (ROOT / "src" / "iFruitAppLab.csproj", shim / "iFruitAddon2.Compat.csproj"):
        subprocess.run(["dotnet", "build", project, "-c", "Release",
                        f"-p:ScriptHookVDotNetDir={shvdn}"], cwd=ROOT, check=True)

    output = ROOT / "artifacts"
    output.mkdir(exist_ok=True)
    files = {
        "scripts/iFruitAppLab.dll": ROOT / "src/bin/Release/net48/iFruitAppLab.dll",
        "scripts/iFruitAppLab.ini": ROOT / "iFruitAppLab.ini",
        "scripts/iFruit Jailbreak.dll": CHECKOUT / "iFruit Jailbreak/bin/Release/iFruit Jailbreak.dll",
        "scripts/iFruitAddon2.dll": shim / "bin/Release/iFruitAddon2.dll",
        "scripts/iFruitAddon2/LICENSE-iFruitAddon2.txt": shim / "LICENSE-iFruitAddon2.txt",
        "README.md": ROOT / "README.md",
    }

    temporary_archive = output / "iFruitApp-lab.tmp.zip"
    with ZipFile(temporary_archive, "w", ZIP_DEFLATED) as archive:
        for destination, source in files.items():
            archive.write(source, destination)
    archive_path = output / "iFruitApp-lab.zip"
    temporary_archive.replace(archive_path)
    print(archive_path)


if __name__ == "__main__":
    main()
