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


def rainfall():
    rate, duration = 16000, 4
    rng = random.Random(5743)
    noise = [rng.uniform(-1, 1) for _ in range(rate * duration)]
    for i, current in enumerate(noise):
        phase = i * math.tau / len(noise)
        air = (current + noise[i-1] + noise[i-2] + noise[i-3]) * .25
        ripple = abs(noise[i-5]) ** 7 * (current - noise[i-1])
        yield (.24 * air + .094 * ripple) * (.78 + .14 * math.sin(phase * 2) + .08 * math.cos(phase * 5))


def pulse_gear():
    rate = 16000
    for i in range(round(rate * .54)):
        t = i / rate
        phase = math.tau * (59 * t + 6.5 * (1 - math.exp(-17 * t)))
        echo = math.sin(phase * 1.48 + .45 * math.sin(t * 76))
        yield (.42 * math.sin(phase) + .20 * echo) * min(1, t * 170, (.54 - t) * 55) * math.exp(-t * 6.3)


def leap_warning():
    rate, duration = 16000, .37
    rng = random.Random(487)
    pressure = 0
    for i in range(round(rate * duration)):
        t = i / rate
        phase = math.tau * (122 * t + 370 * t * t)
        pressure += (rng.uniform(-1, 1) - pressure) * .23
        rough = .40 * math.sin(phase + .36 * math.sin(phase * 2.24)) + .16 * pressure
        yield rough * min(1, t * 38, (duration - t) * 29) * math.exp(-t * 2.6)


if __name__ == "__main__":
    export("district", 11025, district())
    export("impact", 22050, impact())
    export("relay", 16000, cue((439, 585, 732), .43, .28))
    export("warden", 16000, cue((79, 91, 67), .75, .40))
    export("success", 16000, cue((294, 440, 523, 587), .94, .24))
    export("arc", 22050, arc())
    export("step_a", 16000, step(916, 91))
    export("step_b", 16000, step(389, 104))
    export("rainfall", 16000, rainfall())
    export("gear_pulse", 16000, pulse_gear())
    export("gear_med", 16000, cue((371, 554, 661, 831), .55, .25))
    export("gear_decoy", 16000, cue((1300, 770, 1150), .21, .24))
    export("leap_warning", 16000, leap_warning())
