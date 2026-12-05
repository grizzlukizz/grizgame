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


def cue(pitches, duration, volume):
    rate = 16000
    tones = len(pitches)
    for i in range(round(rate * duration)):
        t = i / rate
        value = 0
        for j, frequency in enumerate(pitches):
            local = t - j * duration / (tones + 2)
            if local < 0:
                continue
            envelope = min(1, local * 130) * math.exp(-local * 9)
            phase = math.tau * frequency * local
            value += envelope * (.72 * math.sin(phase) + .21 * math.sin(phase * 2.006))
        yield value * min(1, max(0, (duration - t) * 90)) * volume


def arc():
    rate = 22050
    rng = random.Random(52048)
    last = 0
    for i in range(round(rate * .21)):
        t = i / rate
        raw = rng.uniform(-1, 1)
        last += (raw - last) * .53
        phase = math.tau * (160 * t + 5.3 * (1 - math.exp(-47 * t)))
        phase_high = math.tau * (820 * t + 7 * (1 - math.exp(-28 * t)))
        shape = min(1, t * 190) * math.exp(-17 * t) * min(1, (.21 - t) * 85)
        yield (.48 * last + .23 * math.sin(phase) + .11 * math.sin(phase_high)) * shape


def step(seed, frequency):
    rate = 16000
    rng = random.Random(seed)
    pressure = 0
    duration = .14
    for i in range(round(rate * duration)):
        t = i / rate
        raw = rng.uniform(-1, 1)
        pressure += (raw - pressure) * .19
        sole = .58 * pressure + .25 * math.sin(math.tau * frequency * t)
        envelope = min(1, t * 160) * math.exp(-t * 27) * min(1, (duration - t) * 55)
        yield sole * envelope


if __name__ == "__main__":
    export("district", 11025, district())
    export("impact", 22050, impact())
    export("relay", 16000, cue((439, 585, 732), .43, .28))
    export("warden", 16000, cue((79, 91, 67), .75, .40))
    export("success", 16000, cue((294, 440, 523, 587), .94, .24))
    export("arc", 22050, arc())
    export("step_a", 16000, step(916, 91))
    export("step_b", 16000, step(389, 104))
