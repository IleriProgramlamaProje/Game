"""Sinematik seslerini 12 kHz mono WAV olarak üretir."""
import math
import random
import struct
import wave
from pathlib import Path

DESTINATION = Path(__file__).parents[2] / "game/Assets/hikaye/acilis"
RATE = 12_000


def tone(time, hz):
    return math.sin(time * math.tau * hz)


def write(name, duration, loop, sample):
    rng = random.Random(27)
    noise = 0
    count = int(duration * RATE)
    frames = bytearray()
    for index in range(count):
        noise += ((2 * rng.random() - 1) - noise) * .15
        value = sample(index / RATE, noise)
        if loop:
            value *= min(1, min(index, count - index - 1) / (RATE * .08))
        frames.extend(struct.pack("<h", int(max(-1, min(1, value)) * 32767)))
    with wave.open(str(DESTINATION / f"{name}.wav"), "wb") as audio:
        audio.setparams((1, 2, RATE, count, "NONE", "not compressed"))
        audio.writeframes(frames)


if __name__ == "__main__":
    write("ruzgar", 6, True, lambda t, n: n * (.34 + .17 * tone(t, .39)) + .035 * tone(t, 72 + 4 * t))
    write("yagmur", 5, True, lambda t, n: n * .58 + .05 * tone(t, 53))
    write("nefes", .46, False, lambda t, n: n * .6 * math.sin(t / .46 * math.pi))
    write("nal", .17, False, lambda t, n: (n + .5 * tone(t, 72)) * .55 * math.exp(-t * 33))
    write("kapi", .25, False, lambda t, n: (n + .65 * tone(t, 101) + .24 * tone(t, 213)) * math.exp(-t * 27))
    write("metal", .38, False, lambda t, n: (.21 * tone(t, 820) + .13 * tone(t, 1349) + n * .27) * math.exp(-t * 13))
    write("kisneme", .95, False, lambda t, n: (.23 * tone(t, 390 - 210 * t + 15 * tone(t, 6)) + n * .27)
          * math.sin(t / .95 * math.pi))
    write("yazi", .043, False, lambda t, n: (.46 * tone(t, 465 - 640 * t) + .17 * tone(t, 915) + .08 * n)
          * min(1, t / .003) * math.exp(-t * 115))
    write("kopuz", .58, False, lambda t, n: (.44 * tone(t, 196) + .19 * tone(t, 392)
          + .09 * tone(t, 587) + .09 * n) * min(1, t / .004) * math.exp(-t * 9))
    write("tas", .13, False, lambda t, n: (.25 * tone(t, 302) + .32 * n)
          * min(1, t / .002) * math.exp(-t * 40))
    write("kagit", .61, False, lambda t, n: n * .72 * (1 + .34 * tone(t, 35))
          * math.sin(t / .61 * math.pi) * math.exp(-t * 2.5))
    write("ayak", .28, False, lambda t, n: (.34 * tone(t, 66) + .32 * n)
          * min(1, t / .008) * math.exp(-t * 18))
