"""Render the original synchronized stems for the Night Watch score."""

import math
import random

from ArtAudio import export

RATE = 16000
BEAT = .5
BAR = 4
BEATS = BAR * 8
SAMPLES = round(RATE * BEAT * BEATS)
CHORDS = [(50, 57, 60, 65), (46, 53, 57, 62), (43, 55, 58, 65), (45, 52, 57, 62),
          (50, 57, 60, 64), (46, 53, 57, 65), (43, 55, 58, 62), (45, 52, 56, 64)]
MOTIF = [(0, 69), (1.5, 65), (2.5, 64), (3.25, 62), (5, 65), (7, 62), (8, 67),
         (9.5, 65), (11.5, 62), (12, 64), (14, 69), (15.25, 68), (16, 69), (17.5, 72),
         (19, 65), (20.75, 69), (22.5, 65), (24, 67), (26, 70), (27, 65), (28, 64), (30.5, 68)]


def note(stem, beat, length, pitch, volume, instrument):
    start = round(beat * BEAT * RATE)
    hold = length * BEAT
    release = .43 if instrument == 'pad' else .23
    attack = .29 if instrument == 'pad' else .016
    frequency = 440 * 2 ** ((pitch - 69) / 12)
    angular = math.tau * frequency
    for i in range(round((hold + release) * RATE)):
        t = i / RATE
        phase = angular * t
        fade = min(1, t / attack, max(0, (hold + release - t) / release))
        if instrument == 'pad':
            value = .55 * math.sin(phase) + .27 * math.sin(phase * 1.003) + .18 * math.sin(phase * 2)
        elif instrument == 'bass':
            value = math.sin(phase) * .78 + math.sin(phase * 2) * .22
            fade *= math.exp(-t * 1.45)
        else:
            value = .60 * math.sin(phase) + .26 * math.sin(phase * 2) + .10 * math.sin(phase * 3)
            fade *= math.exp(-t * 3.2)
        stem[(start + i) % SAMPLES] += value * fade * volume


def drum(stem, beat, kind, volume, rng):
    start = round(beat * BEAT * RATE)
    length = {'kick': .28, 'snare': .17, 'hat': .075}[kind]
    last = 0
    for i in range(round(length * RATE)):
        t = i / RATE
        noise = rng.uniform(-1, 1)
        if kind == 'kick':
            phase = math.tau * (50 * t + 3.4 * (1 - math.exp(-34 * t)))
            value = (.93 * math.sin(phase) + .07 * noise) * math.exp(-17 * t)
        elif kind == 'snare':
            value = (.35 * math.sin(math.tau * t * 168) + .65 * (noise - last * .55)) * math.exp(-30 * t)
        else:
            value = (noise - last * .78) * math.exp(-58 * t)
        stem[(start + i) % SAMPLES] += volume * value * min(1, i / 12, (length - t) / .012)
        last = noise


def render():
    base, action, peak = ([0.0] * SAMPLES for _ in range(3))
    rng = random.Random(9764)
    for measure, chord in enumerate(CHORDS):
        start = measure * BAR
        for pitch in chord:
            note(base, start, 3.8, pitch, .046, 'pad')
        note(base, start, 1.65, chord[0] - 12, .15, 'bass')
        note(base, start + 2.5, .82, chord[0] - 12, .098, 'bass')
        for step in (0, 1.75, 2.5):
            drum(action, start + step, 'kick', .24, rng)
        for step in (1, 3):
            drum(action, start + step, 'snare', .14, rng)
        for step in (.5, 1.5, 2.25, 3.25, 3.75):
            drum(action, start + step, 'hat', .092, rng)
        for step, index in enumerate((0, 1, 2, 1, 0, 1, 3, 2)):
            note(action, start + step * .5, .39, chord[index], .067, 'pluck')
        note(peak, start, 3.6, chord[0] - 12, .087, 'pad')
        if measure in (2, 3, 6, 7):
            drum(peak, start + 3.5, 'kick', .19, rng)
            drum(peak, start + 3.75, 'snare', .10, rng)
    for beat, pitch in MOTIF:
        note(base, beat, .75, pitch, .095, 'pluck')
        note(peak, beat+.25, .65, pitch+12, .103, 'pluck')
        note(peak, beat+1, .41, pitch+12, .034, 'pluck')
    return base, action, peak


def render_rain_score():
    rain = [0.0] * SAMPLES
    for measure, chord in enumerate(CHORDS):
        start = measure * BAR
        note(rain, start, 3.78, chord[0] - 12, .13, 'pad')
        for pitch in chord[1:]:
            note(rain, start + .16, 3.59, pitch, .052, 'pad')
        note(rain, start + .69, 1.03, chord[2] + 12, .077, 'pluck')
        note(rain, start + 2.71, .86, chord[1] + 12, .084, 'pluck')
    for beat, pitch in MOTIF[::3]:
        note(rain, beat + .31, .75, pitch, .102, 'pluck')
    return rain


if __name__ == '__main__':
    for name, stem in zip(('music_base', 'music_action', 'music_peak'), render()):
        export(name, RATE, stem)
    export('music_rain', RATE, render_rain_score())
