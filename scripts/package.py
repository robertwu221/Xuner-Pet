"""Pack the two Windows releases and read back all contents. Python 3.11+."""
import argparse
import hashlib
import json
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED, ZIP_STORED

ROOT = Path(__file__).resolve().parents[1]
APP = "梵醺儿桌宠V7.exe"
NAME = "Xuner-Pet-v7.1.0"
MODEL = "本地对话/Qwen3.5-2B-Q4_K_M.gguf"
COMPONENTS = json.loads((ROOT / "scripts/components.json").read_text("utf-8"))
BASE = [APP, "README.txt", "使用说明.txt", "NOTICE.md", "LICENSE",
        "licenses/llama.cpp-LICENSE.txt", "licenses/libomp-LICENSE.txt",
        "licenses/Qwen-LICENSE.txt", "licenses/组件来源.md"]


def digest(stream):
    return hashlib.file_digest(stream, "sha256").hexdigest()


def pack(out, edition, runtime):
    final = out / (NAME + "-" + edition + "-win-x64.zip")
    if final.exists():
        raise FileExistsError(final)
    temp = final.with_suffix(".zip.partial")
    files = {name: ROOT / name for name in BASE}
    for name in COMPONENTS:
        if name.endswith(".gguf") and (edition == "Lite" or name != MODEL):
            continue
        files[name] = runtime / Path(name).relative_to("本地对话")
    if len(files) != len(BASE) + 47 + int(edition == "Standard"):
        raise ValueError("Unexpected package manifest")
    checks = {}
    with ZipFile(temp, "x") as z:
        for name, src in files.items():
            if not src.is_file() or src.is_symlink():
                raise FileNotFoundError(src)
            if name in COMPONENTS:
                if src.stat().st_size != COMPONENTS[name]["bytes"]:
                    raise ValueError(name)
                checks[name] = COMPONENTS[name]["sha256"]
            else:
                with src.open("rb") as data:
                    checks[name] = digest(data)
            mode = ZIP_STORED if src.suffix in {".exe", ".gguf"} else ZIP_DEFLATED
            z.write(src, "Xuner-Pet/" + name, compress_type=mode)
    with ZipFile(temp) as z:
        if z.namelist() != ["Xuner-Pet/" + key for key in checks]:
            raise ValueError("Archive index mismatch")
        for name, sha in checks.items():
            with z.open("Xuner-Pet/" + name) as data:
                if digest(data) != sha:
                    raise ValueError("Content mismatch: " + name)
    if temp.stat().st_size >= 2**31:
        raise ValueError("Asset must be smaller than 2 GiB")
    temp.rename(final)
    with final.open("rb") as data:
        result = digest(data) + "  " + final.name
    print(result, final.stat().st_size, flush=True)
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--runtime", type=Path, default=ROOT / "本地对话")
    parser.add_argument("--out", type=Path, default=ROOT / "dist")
    args = parser.parse_args()
    args.out.mkdir(exist_ok=True, parents=True)
    lines = [pack(args.out, edition, args.runtime) for edition in ("Lite", "Standard")]
    (args.out / "SHA256SUMS.txt").write_text("\n".join(lines) + "\n", "ascii")
