"""Generate the original district ambience loop and short cover impact cue."""

import math
from pathlib import Path
import random

from PackSounds import encode


OUTPUT = Path(__file__).parent / "Assets/Resources/Sounds"


def export(name, rate, samples):
    words = [round(max(-1, min(1, sample)) * 32767) & 65535 for sample in samples]
    (OUTPUT / (name + ".bytes")).write_bytes(encode(rate, words))


def district():
    rate, duration = 11025, 5
    rng = random.Random(4200)
    wind = [(frequency, rng.uniform(-.003, .003), rng.uniform(0, math.tau))
            for frequency in range(37, 241, 11)]
    for i in range(rate * duration):
        phase = i * math.tau / (rate * duration)
        gust = .60 + .24 * math.sin(phase * 2) + .13 * math.cos(phase * 3)
        texture = sum(level * math.sin(phase * frequency + offset) for frequency, level, offset in wind)
        yield gust * (texture + .037 * math.sin(phase * 203) + .024 * math.sin(phase * 287))


def impact():
    rate = 22050
    rng = random.Random(481)
    previous = 0
    for i in range(int(rate * .10)):
        time = i / rate
        noise = rng.uniform(-1, 1)
        previous += (noise - previous) * .31
        struck = previous * .65 + .22 * math.sin(math.tau * 780 * time) + .13 * math.sin(math.tau * 1950 * time)
        yield struck * min(1, i / 6) * math.exp(-time * 58)


if __name__ == "__main__":
    export("district", 11025, district())
    export("impact", 22050, impact())
