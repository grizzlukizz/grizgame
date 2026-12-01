"""Pack mono PCM16 WAV files losslessly for the Unity Resources loader."""

import argparse
import gzip
from pathlib import Path
import struct
import wave


def pack(source, output):
    with wave.open(str(source), "rb") as wav:
        if wav.getnchannels() != 1 or wav.getsampwidth() != 2:
            raise ValueError(f"{source.name} must be a mono 16-bit PCM WAV")
        count = wav.getnframes()
        samples = struct.unpack(f"<{count}H", wav.readframes(count))
        frequency = wav.getframerate()
    previous = 0
    steps = []
    for sample in samples:
        steps.append((sample - previous) % 65536)
        previous = sample
    data = struct.pack(f"<ii{count}H", frequency, count, *steps)
    (output / (source.stem + ".bytes")).write_bytes(gzip.compress(data, mtime=0))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("sources", type=Path, nargs="+")
    parser.add_argument("--output", type=Path,
                        default=Path(__file__).parent / "Assets/Resources/Sounds")
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for path in args.sources:
        pack(path, args.output)
