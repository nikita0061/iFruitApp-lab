import argparse
from pathlib import Path
import subprocess
from zipfile import ZIP_DEFLATED, ZipFile


ROOT = Path(__file__).resolve().parent


def main():
    parser = argparse.ArgumentParser(description="Build iFruitApp-lab for GTA V Story Mode.")
    parser.add_argument("--shvdn-dir", required=True, type=Path,
                        help="Directory containing ScriptHookVDotNet3.dll.")
    parser.add_argument("--jailbreak-dir", required=True, type=Path,
                        help="Directory containing the original iFruit Jailbreak.dll.")
    args = parser.parse_args()
    shvdn = args.shvdn_dir.resolve()
    jailbreak = args.jailbreak_dir.resolve()
    if not (shvdn / "ScriptHookVDotNet3.dll").is_file():
        parser.error(f"ScriptHookVDotNet3.dll was not found in {shvdn}.")
    if not (jailbreak / "iFruit Jailbreak.dll").is_file():
        parser.error(f"iFruit Jailbreak.dll was not found in {jailbreak}.")

    subprocess.run(["dotnet", "build", ROOT / "src" / "iFruitAppLab.csproj", "-c", "Release",
                    f"-p:ScriptHookVDotNetDir={shvdn}", f"-p:JailbreakDir={jailbreak}"],
                   cwd=ROOT, check=True)

    output = ROOT / "artifacts"
    output.mkdir(exist_ok=True)
    files = {
        "scripts/iFruitAppLab.dll": ROOT / "src/bin/Release/net48/iFruitAppLab.dll",
        "scripts/iFruitAppLab.ini": ROOT / "iFruitAppLab.ini",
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
