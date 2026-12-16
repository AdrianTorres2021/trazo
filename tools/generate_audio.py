"""Sintetiza el audio provisional de TRAZO (WAV mono de 16 bits).

Uso:  python tools/generate_audio.py <carpeta_de_salida>

Son sonidos de relleno para poder probar el juego con audio desde el primer dia:
el roce del lapiz, una instrumental discreta en bucle y los efectos de interfaz,
choque y victoria. Para sustituirlos por una grabacion propia o una pista definitiva
basta con dejar en Assets/Trazo/Resources/Audio un archivo con el mismo nombre.
Requiere numpy.
"""
import sys
import wave
from pathlib import Path

import numpy as np

SR = 44100
rng = np.random.default_rng(7)


def save(path, signal, peak):
    signal = np.asarray(signal, dtype=np.float64)
    signal = signal / max(np.max(np.abs(signal)), 1e-9) * peak
    data = (signal * 32767).astype("<i2")
    with wave.open(str(path), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(data.tobytes())
    print(f"{path.name}: {len(data) / SR:.2f} s")


def fade(signal, attack=0.005, release=0.005):
    """Fundido de entrada y salida: sin el, los bordes hacen clic."""
    out = signal.copy()
    a, r = int(SR * attack), int(SR * release)
    if a:
        out[:a] *= np.linspace(0, 1, a)
    if r:
        out[-r:] *= np.linspace(1, 0, r)
    return out


def shaped_noise(n, low, high, tilt=0.0):
    """Ruido filtrado en frecuencia. Al filtrar con FFT el resultado es periodico,
    asi que el bucle empalma sin corte."""
    spectrum = np.fft.rfft(rng.standard_normal(n))
    freqs = np.fft.rfftfreq(n, 1 / SR)
    lo = 1 / (1 + (low / np.maximum(freqs, 1e-6)) ** 4)
    hi = 1 / (1 + (freqs / high) ** 4)
    gain = lo * hi * np.maximum(freqs, 1.0) ** tilt
    return np.fft.irfft(spectrum * gain, n)


def tone(freq, seconds, decay, harmonics=((1, 1.0),), attack=0.004):
    t = np.arange(int(SR * seconds)) / SR
    out = np.zeros_like(t)
    for mult, amp in harmonics:
        out += amp * np.sin(2 * np.pi * freq * mult * t) * np.exp(-t * decay * (0.6 + 0.4 * mult))
    out *= np.minimum(t / attack, 1.0)
    return out


def place(buffer, signal, at_seconds, gain=1.0, wrap=False):
    start = int(at_seconds * SR)
    n = len(buffer)
    if wrap:
        idx = (start + np.arange(len(signal))) % n
        np.add.at(buffer, idx, signal * gain)
    else:
        end = min(n, start + len(signal))
        buffer[start:end] += signal[: end - start] * gain


def note(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


# ---------------------------------------------------------------- lapiz


def pencil_loop():
    n = int(SR * 3.0)
    scratch = shaped_noise(n, 1400, 6500, tilt=0.15)
    paper = shaped_noise(n, 350, 1200) * 0.35
    # El roce no es uniforme: una envolvente lenta y otra granulosa, ambas periodicas.
    slow = shaped_noise(n, 0.4, 3.0)
    slow = slow / np.max(np.abs(slow))
    grain = np.abs(shaped_noise(n, 12, 60))
    grain = grain / np.max(grain)
    envelope = (0.72 + 0.18 * slow) * (0.55 + 0.45 * grain)
    return (scratch + paper) * envelope


# ---------------------------------------------------------------- musica


def music_loop():
    bpm = 84.0
    beat = 60.0 / bpm
    bars = 8
    total = bars * 4 * beat
    out = np.zeros(int(SR * total))

    keys = ((1, 1.0), (2, 0.32), (3, 0.10), (4, 0.04))
    soft = ((1, 1.0), (2, 0.18))

    # Do mayor 7 - La menor 7 - Fa mayor 7 - Sol 6, dos compases cada uno.
    chords = [
        (48, [60, 64, 67, 71]),
        (45, [57, 60, 64, 67]),
        (41, [57, 60, 64, 65]),
        (43, [55, 59, 62, 64]),
    ]
    pattern = [0, 2, 1, 3, 2, 1, 3, 2]  # arpegio en corcheas

    for c, (bass, chord) in enumerate(chords):
        chord_start = c * 8 * beat
        # Colchon: el acorde entra despacio y se sostiene los dos compases.
        length = 8 * beat
        t = np.arange(int(SR * length)) / SR
        swell = np.minimum(t / 1.6, 1.0) * np.minimum((length - t) / 1.6, 1.0)
        pad = sum(np.sin(2 * np.pi * note(m - 12) * t + i) for i, m in enumerate(chord))
        place(out, pad * swell, chord_start, 0.035, wrap=True)

        for bar in range(2):
            bar_start = chord_start + bar * 4 * beat
            place(out, tone(note(bass), 2.4, 1.6, soft, attack=0.02), bar_start, 0.42, wrap=True)
            place(out, tone(note(bass), 1.2, 2.2, soft, attack=0.02), bar_start + 2.5 * beat, 0.24, wrap=True)
            for step, index in enumerate(pattern):
                when = bar_start + step * beat * 0.5
                velocity = 0.22 if step % 2 == 0 else 0.15
                place(out, tone(note(chord[index]), 1.6, 3.2, keys), when, velocity, wrap=True)

    # Melodia escasa en pentatonica de Do, para que acompane sin distraer.
    melody = [
        (0.0, 76), (1.5, 79), (3.0, 81), (6.0, 79),
        (8.0, 72), (9.5, 76), (11.0, 74), (14.0, 72),
        (16.0, 81), (17.5, 79), (19.0, 76), (22.0, 72),
        (24.0, 74), (25.5, 79), (27.0, 76), (30.0, 74),
    ]
    for when, midi in melody:
        place(out, tone(note(midi), 2.6, 2.0, ((1, 1.0), (2, 0.12), (3, 0.05)), attack=0.012),
              when * beat, 0.16, wrap=True)

    return out


# ---------------------------------------------------------------- efectos


def ui_click():
    n = int(SR * 0.05)
    t = np.arange(n) / SR
    body = np.sin(2 * np.pi * 1150 * t) * np.exp(-t * 110)
    tap = shaped_noise(n, 1800, 7000) * np.exp(-t * 160)
    return fade(body * 0.8 + tap / np.max(np.abs(tap)) * 0.5, 0.001, 0.008)


def countdown_tick():
    return fade(tone(660, 0.16, 26, ((1, 1.0), (2, 0.2))), 0.003, 0.02)


def countdown_go():
    out = np.zeros(int(SR * 0.42))
    place(out, tone(880, 0.4, 11, ((1, 1.0), (2, 0.25))), 0.0, 0.8)
    place(out, tone(1320, 0.4, 12, ((1, 1.0), (2, 0.2))), 0.02, 0.5)
    return fade(out, 0.003, 0.03)


def turn():
    n = int(SR * 0.045)
    t = np.arange(n) / SR
    tick = shaped_noise(n, 2500, 9000) * np.exp(-t * 190)
    return fade(tick, 0.001, 0.008)


def crash():
    n = int(SR * 0.5)
    t = np.arange(n) / SR
    snap = shaped_noise(n, 900, 5200) * np.exp(-t * 34)
    snap = snap / np.max(np.abs(snap))
    thud = np.sin(2 * np.pi * (150 * np.exp(-t * 9) + 58) * t) * np.exp(-t * 15)
    drop = np.sin(2 * np.pi * (520 * np.exp(-t * 7) + 150) * t) * np.exp(-t * 11) * 0.3
    return fade(snap * 0.7 + thud * 0.9 + drop, 0.001, 0.04)


def win():
    out = np.zeros(int(SR * 1.5))
    bell = ((1, 1.0), (2, 0.35), (3, 0.12), (4.2, 0.05))
    for i, midi in enumerate((72, 76, 79, 84)):
        place(out, tone(note(midi), 1.1, 4.2, bell), i * 0.11, 0.55 if i < 3 else 0.75)
    return fade(out, 0.003, 0.1)


def game_over():
    out = np.zeros(int(SR * 1.5))
    soft = ((1, 1.0), (2, 0.3), (3, 0.08))
    for i, midi in enumerate((67, 63, 60)):
        place(out, tone(note(midi), 1.1, 3.6, soft, attack=0.01), i * 0.2, 0.6)
    return fade(out, 0.003, 0.1)


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    save(out / "pencil_loop.wav", pencil_loop(), 0.55)
    save(out / "music_loop.wav", music_loop(), 0.7)
    save(out / "ui_click.wav", ui_click(), 0.6)
    save(out / "countdown_tick.wav", countdown_tick(), 0.6)
    save(out / "countdown_go.wav", countdown_go(), 0.7)
    save(out / "turn.wav", turn(), 0.45)
    save(out / "crash.wav", crash(), 0.85)
    save(out / "win.wav", win(), 0.75)
    save(out / "game_over.wav", game_over(), 0.7)


if __name__ == "__main__":
    main()
