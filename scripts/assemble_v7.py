"""Reproduce the v7.0.0 Standard asset from the tested Lite ZIP and the pinned GGUF."""
import argparse
from hashlib import file_digest
from pathlib import Path
from zipfile import ZipFile, ZipInfo

LITE = 'Xuner-Pet-v7.0.0-Lite-win-x64.zip'
STANDARD = 'Xuner-Pet-v7.0.0-Standard-win-x64.zip'
MODEL = 'Qwen3.5-2B-Q4_K_M.gguf'
EXPECTED = {
    LITE: 'b058919b4f3ed3fda4918b7b01c4027b02d7d8caed976a67ebc06b2751369944',
    MODEL: 'aaf42c8b7c3cab2bf3d69c355048d4a0ee9973d48f16c731c0520ee914699223',
    STANDARD: 'b123e70809970a28b10564fc8913d7b5c58e3dd008b83a44decd4ab1814dbf4d'
}


def verify(path, key):
    with path.open('rb') as src:
        checksum = file_digest(src, 'sha256').hexdigest()
    if checksum != EXPECTED[key]:
        raise ValueError(f'Unexpected SHA-256 for {key}: {checksum}')
    print(checksum, key, flush=True)


def assemble(lite, model, dest):
    # Keep all compressed bytes from Lite, including the tested EXE.
    # The only new entry is a stored file, inserted before the runtime DLLs.
    verify(lite, LITE)
    verify(model, MODEL)
    if dest.exists():
        raise FileExistsError(dest)
    partial = dest.with_suffix('.partial')
    with ZipFile(lite) as original, ZipFile(partial, 'x') as out:
        all_files = original.infolist()
        for i, entry in enumerate(all_files):
            if i == 9:
                weight = ZipInfo('Xuner-Pet/本地对话/' + MODEL, (2026, 12, 28, 4, 27, 4))
                weight.create_system = 0
                weight.external_attr = 2176188416
                weight.file_size = model.stat().st_size
                with model.open('rb') as inp, out.open(weight, 'w') as sink:
                    while chunk := inp.read(1024 * 1024):
                        sink.write(chunk)
            # Copy complete local records instead of recompressing with a
            # different zlib build. Both input hashes are checked above.
            original.fp.seek(entry.header_offset)
            end = all_files[i+1].header_offset if i+1<len(all_files) else original.start_dir
            raw = original.fp.read(end - entry.header_offset)
            if len(raw) != end-entry.header_offset:
                raise EOFError(entry.filename)
            entry.header_offset = out.fp.tell()
            out.fp.write(raw)
            out.filelist.append(entry)
            out.NameToInfo[entry.filename] = entry
            out.start_dir = out.fp.tell()
    verify(partial, STANDARD)
    partial.rename(dest)


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--lite', type=Path, default=Path(LITE))
    cli.add_argument('--model', type=Path, default=Path(MODEL))
    cli.add_argument('--dest', type=Path, default=Path(STANDARD))
    args = cli.parse_args()
    assemble(args.lite, args.model, args.dest)
