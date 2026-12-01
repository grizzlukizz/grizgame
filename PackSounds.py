"""Pack mono PCM16 WAV files losslessly for the Unity Resources loader."""

import argparse
import gzip
from pathlib import Path
import struct
import wave


def encode(frequency, samples):
    count = len(samples)
    values = samples
    best = None
    for order in range(1, 4):
        values = [(current - previous) % 65536 for current, previous in zip(values, (0, *values))]
        if order == 1:
            header = struct.pack("<ii", frequency, count)
            best = gzip.compress(header + struct.pack(f"<{count}H", *values), mtime=0)
        for folded in (False, True):
            words = [value * 2 if value < 32768 else 2 * (65536 - value) - 1 for value in values] if folded else values
            interleaved = struct.pack(f"<{count}H", *words)
            mode = order | (0x80 if folded else 0)
            # A negative frequency distinguishes predictive byte planes from the original delta format.
            header = struct.pack("<iiB", -frequency, count, mode)
            packed = gzip.compress(header + interleaved[::2] + interleaved[1::2], mtime=0)
            if len(packed) < len(best):
                best = packed
    return best


def pack(source, output):
    with wave.open(str(source), "rb") as wav:
        if wav.getnchannels() != 1 or wav.getsampwidth() != 2:
            raise ValueError(f"{source.name} must be a mono 16-bit PCM WAV")
        count = wav.getnframes()
        samples = struct.unpack(f"<{count}H", wav.readframes(count))
        frequency = wav.getframerate()
    (output / (source.stem + ".bytes")).write_bytes(encode(frequency, samples))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("sources", type=Path, nargs="+")
    parser.add_argument("--output", type=Path,
                        default=Path(__file__).parent / "Assets/Resources/Sounds")
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for path in args.sources:
        pack(path, args.output)
