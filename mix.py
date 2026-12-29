"""Moonwatch 17.9. Mix the music, effects and dialogues at 48 kHz stereo."""
from pathlib import Path
import wave
import numpy as np

AUDIO = Path(__file__).resolve().parent / "Audio"
RATE = 48000
FRAMES = 972 * 800
TIME = np.arange(FRAMES) / RATE
# Dialogue boundaries in seconds, relative to the beginning of each dry take.
LINES = {
    "en": [(.23, 1.78), (2.54, 3.72), (4.43, 6.22)],
    "ja": [(.22, 2.03), (2.69, 4.35), (5.13, 6.81)],
    "zh": [(.24, 1.92), (2.57, 4.54), (5.17, 7.36)],
    "ko": [(.22, 1.92), (2.93, 4.87), (5.88, 7.70)],
}

def read(name, bits):
    with wave.open(str(AUDIO / (name + ".wav"))) as f:
        assert (f.getframerate(), f.getnchannels(), 8*f.getsampwidth()) == (RATE, 2, bits)
        data = f.readframes(f.getnframes())
    if bits == 16:
        return np.frombuffer(data, "<i2").reshape(-1, 2).astype(np.int32)
    b = np.frombuffer(data, np.uint8).reshape(-1, 3).astype(np.int32)
    raw = b[:, 0] + 256*b[:, 1] + 65536*b[:, 2]
    return ((raw + 8388608) % 16777216 - 8388608).reshape(-1, 2)

def effects():
    wind, stars = read("wind", 24), read("stars", 24)
    onset = 128*800 - np.max(abs(stars), axis=1).argmax()
    assert len(wind) <= FRAMES and 0 <= onset and onset + len(stars) <= FRAMES
    fx = np.zeros((FRAMES, 2), np.int32)
    fx[:len(wind)] = wind
    fx[onset:onset+len(stars)] += np.rint(stars * 10**(-11/20)).astype(np.int32)
    return fx

def ease(start, end):
    u = np.clip((TIME - start) / (end - start), 0, 1)
    return u*u*(3 - 2*u)

def db(x):
    return 10*np.log10(np.mean(np.square(x.astype(float))) + 1e-12)

def render(directory):
    directory.mkdir(exist_ok=True, parents=True)
    music = read("music", 24)
    assert music.shape == (FRAMES, 2) and not music[[0, -1]].any()
    bed = (music + effects()) / 256.
    for lang, lines in LINES.items():
        speech = read(lang, 16)
        offset = 5.15 - lines[0][0]
        first = round(offset * RATE)
        voice = np.zeros((FRAMES, 2), np.int32)
        voice[first:first+len(speech)] = speech
        # Lower the background gently around each line. Keep the voice samples intact.
        attenuation = np.zeros(FRAMES)
        for a, b in lines:
            a += offset
            b += offset
            span = slice(round(a*RATE), round(b*RATE))
            active = (abs(voice[span]).max(1) > 250).reshape(-1, 480).any(1).repeat(480)
            if not active.any():
                continue
            gap = db(voice[span][active]) - db(bed[span][active])
            depth = float(np.clip(8.7 - gap, 1.9, 4.3))
            ride = depth * ease(a-.49, a-.025) * (1 - ease(b+.08, b+.89))
            attenuation = np.maximum(attenuation, ride)
        backing = np.rint(bed * 10**(-attenuation[:, None]/20)).astype(np.int32)
        full = backing + voice
        assert abs(full).max() < 32767 and not full[[0, -1]].any()
        pcm = full.astype("<i2")
        assert np.array_equal(pcm - backing, voice)
        with wave.open(str(directory / (lang + ".wav")), "wb") as out:
            out.setparams((2, 2, RATE, FRAMES, "NONE", "NONE"))
            out.writeframes(pcm.tobytes())
        print("mix", lang, len(full), "peak dBFS", round(float(20*np.log10(abs(full).max()/32768)), 2), flush=True)
