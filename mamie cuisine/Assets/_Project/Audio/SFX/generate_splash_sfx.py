#!/usr/bin/env python3
"""
Mamie Cuisine — Splash Screen Sound Generator
Creates two world-class audio signatures:

  1. SFX_SplashStudioLogo.wav  (~2s)
     Deep warm resonance → crystalline chime bloom → soft reverb tail.
     Think: Netflix "ta-dum" meets warm African earthiness.

  2. SFX_SplashTitleReveal.wav (~3s)
     Djembe impact → kora-like ascending arpeggio → shimmering sustain
     with subtle choir pad. Evokes Côte d'Ivoire warmth + culinary magic.

100% royalty-free (synthesized from scratch with numpy).
"""

import numpy as np
import wave
import os

SAMPLE_RATE = 44100
OUTPUT_DIR = os.path.dirname(os.path.abspath(__file__))


def save_wav(filename, samples, sample_rate=SAMPLE_RATE):
    filepath = os.path.join(OUTPUT_DIR, filename)
    samples = np.clip(samples, -1.0, 1.0)
    int_samples = (samples * 32767).astype(np.int16)
    with wave.open(filepath, 'w') as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sample_rate)
        wf.writeframes(int_samples.tobytes())
    dur = len(samples) / sample_rate
    print(f"  OK: {filename} ({dur:.2f}s, {os.path.getsize(filepath) / 1024:.1f} KB)")


def t(duration):
    return np.linspace(0, duration, int(SAMPLE_RATE * duration), endpoint=False)


def normalize(samples, level=0.9):
    peak = np.max(np.abs(samples))
    if peak > 0:
        samples = samples * (level / peak)
    return samples


def lowpass(samples, cutoff, sr=SAMPLE_RATE):
    fft = np.fft.rfft(samples)
    freqs = np.fft.rfftfreq(len(samples), 1.0 / sr)
    atten = 1.0 / (1.0 + (freqs / cutoff) ** 4)
    fft *= atten
    return np.fft.irfft(fft, n=len(samples))


def highpass(samples, cutoff, sr=SAMPLE_RATE):
    fft = np.fft.rfft(samples)
    freqs = np.fft.rfftfreq(len(samples), 1.0 / sr)
    atten = 1.0 / (1.0 + (cutoff / (freqs + 1)) ** 4)
    fft *= atten
    return np.fft.irfft(fft, n=len(samples))


def bandpass(samples, low, high, sr=SAMPLE_RATE):
    fft = np.fft.rfft(samples)
    freqs = np.fft.rfftfreq(len(samples), 1.0 / sr)
    mask = (freqs >= low) & (freqs <= high)
    fft[~mask] *= 0.02
    return np.fft.irfft(fft, n=len(samples))


def reverb(samples, decay=0.4, delays_ms=(23, 37, 53, 79, 113)):
    """Simple multi-tap delay reverb."""
    out = samples.copy()
    for i, d in enumerate(delays_ms):
        delay_samples = int(d * SAMPLE_RATE / 1000)
        level = decay * (0.7 ** i)
        if delay_samples < len(samples):
            delayed = np.zeros(len(samples))
            delayed[delay_samples:] = samples[:-delay_samples] * level
            out += delayed
    return out


def soft_saturate(samples, drive=1.5):
    """Warm soft-clipping saturation."""
    return np.tanh(samples * drive) / np.tanh(drive)


# ================================================================
# 1. Studio Logo Sound — "Warm Resonance Bloom"
# ================================================================
def gen_splash_studio_logo():
    """
    Timeline (~2.0s):
      0.00s  Deep sub-bass pulse (felt, not heard loud)
      0.05s  Two-note crystalline chime (5th interval) — the signature
      0.10s  Warm harmonic bloom with subtle chorus
      0.80s  Everything decays into soft reverb tail

    Character: Warm, premium, confident. Like opening a treasure chest.
    """
    dur = 2.2
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    signal = np.zeros(n)

    # ── Sub-bass pulse: felt in the chest on headphones ──
    sub = np.sin(2 * np.pi * 55 * tt) * np.exp(-tt * 4) * 0.35
    # Shape it rounder
    sub = soft_saturate(sub, 1.3)
    signal += sub

    # ── Primary chime: two notes a perfect 5th apart ──
    # Note 1: D4 (293.66 Hz) — the root
    note1_freq = 293.66
    note1 = np.sin(2 * np.pi * note1_freq * tt) * np.exp(-tt * 2.5) * 0.45
    # Add warm even harmonics (tube-like character)
    note1 += np.sin(2 * np.pi * note1_freq * 2 * tt) * np.exp(-tt * 3.5) * 0.20
    note1 += np.sin(2 * np.pi * note1_freq * 3 * tt) * np.exp(-tt * 5.0) * 0.08
    note1 += np.sin(2 * np.pi * note1_freq * 4 * tt) * np.exp(-tt * 6.5) * 0.04
    signal += note1

    # Note 2: A4 (440 Hz) — enters 50ms later, the answering 5th
    delay2 = int(0.05 * SAMPLE_RATE)
    note2_dur = dur - 0.05
    note2_n = int(note2_dur * SAMPLE_RATE)
    note2_t = t(note2_dur)
    note2_freq = 440.0
    note2 = np.sin(2 * np.pi * note2_freq * note2_t) * np.exp(-note2_t * 2.8) * 0.40
    note2 += np.sin(2 * np.pi * note2_freq * 2 * note2_t) * np.exp(-note2_t * 4.0) * 0.15
    note2 += np.sin(2 * np.pi * note2_freq * 3 * note2_t) * np.exp(-note2_t * 5.5) * 0.06
    padded2 = np.pad(note2, (delay2, max(0, n - delay2 - len(note2))))[:n]
    signal += padded2

    # ── Crystalline shimmer layer (bell-like inharmonics) ──
    shimmer_start = int(0.03 * SAMPLE_RATE)
    shimmer_dur = 1.8
    shimmer_n = int(shimmer_dur * SAMPLE_RATE)
    shimmer_t = t(shimmer_dur)
    shimmer = np.zeros(shimmer_n)
    # Bell partials (slightly inharmonic = metallic beauty)
    bell_partials = [
        (587.33, 1.0, 3.0),   # D5
        (880.0, 0.4, 4.5),    # A5
        (1174.66, 0.2, 6.0),  # D6
        (1760.0, 0.08, 8.0),  # A6 — sparkle
    ]
    for freq, amp, decay_rate in bell_partials:
        shimmer += np.sin(2 * np.pi * freq * shimmer_t) * np.exp(-shimmer_t * decay_rate) * amp * 0.12
    padded_shimmer = np.pad(shimmer, (shimmer_start, max(0, n - shimmer_start - len(shimmer))))[:n]
    signal += padded_shimmer

    # ── Warmth layer: subtle chorus/ensemble ──
    # Slightly detuned copies for thickness
    for detune_cents in [-8, 5, -12, 7]:
        detune_ratio = 2 ** (detune_cents / 1200)
        warm = np.sin(2 * np.pi * note1_freq * detune_ratio * tt) * np.exp(-tt * 3.5) * 0.04
        warm += np.sin(2 * np.pi * note2_freq * detune_ratio * tt) * np.exp(-tt * 4.0) * 0.03
        signal += warm

    # ── Impact transient: soft "thud" that gives weight ──
    thud_n = int(0.04 * SAMPLE_RATE)
    thud_t = t(0.04)
    thud = np.sin(2 * np.pi * 120 * thud_t) * np.exp(-thud_t * 60) * 0.5
    thud += np.random.uniform(-0.15, 0.15, thud_n) * np.exp(-thud_t * 80)
    thud = lowpass(thud, 800)
    signal[:thud_n] += thud

    # ── Apply reverb for space and tail ──
    signal = reverb(signal, decay=0.35, delays_ms=(31, 47, 67, 97, 137, 179))

    # ── Final mastering ──
    signal = soft_saturate(signal, 1.2)
    # Gentle fade out for the tail
    fade_n = int(0.5 * SAMPLE_RATE)
    signal[-fade_n:] *= np.linspace(1, 0, fade_n) ** 1.5

    return normalize(signal, 0.85)


# ================================================================
# 2. Title Reveal Sound — "African Kitchen Magic"
# ================================================================
def gen_splash_title_reveal():
    """
    Timeline (~3.0s):
      0.00s  Djembe-like impact (slap + bass resonance)
      0.05s  Kora-inspired ascending arpeggio (pentatonic, 5 notes)
      0.40s  Warm pad bloom (choir-like vowel synthesis)
      0.50s  Sparkle/shimmer layer (magic cooking dust)
      0.70s  Secondary gentle djembe hit (punctuation)
      1.00s  Everything sustains and gently decays
      2.00s  Soft reverb tail to silence

    Character: Joyful, warm, magical, unmistakably African.
    Uses Bb pentatonic (Bb, C, D, F, G) — warm and uplifting.
    """
    dur = 3.2
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    signal = np.zeros(n)

    # ── Djembe slap #1: the opening impact ──
    djembe_n = int(0.25 * SAMPLE_RATE)
    djembe_t = t(0.25)
    # Bass resonance (membrane fundamental)
    djembe_bass = np.sin(2 * np.pi * 80 * djembe_t) * np.exp(-djembe_t * 12) * 0.6
    djembe_bass += np.sin(2 * np.pi * 160 * djembe_t) * np.exp(-djembe_t * 18) * 0.25
    # Slap transient (hand hitting skin)
    slap_n = int(0.008 * SAMPLE_RATE)
    slap = np.random.uniform(-1, 1, slap_n) * 0.7
    slap *= np.exp(-t(0.008) * 200)
    slap = bandpass(slap, 800, 5000)
    # Tone ring (the djembe "sing")
    ring = np.sin(2 * np.pi * 350 * djembe_t) * np.exp(-djembe_t * 20) * 0.2
    ring += np.sin(2 * np.pi * 520 * djembe_t) * np.exp(-djembe_t * 25) * 0.1
    djembe = djembe_bass + ring
    djembe[:slap_n] += slap
    djembe = soft_saturate(djembe, 1.4)
    signal[:djembe_n] += djembe

    # ── Kora-like ascending arpeggio ──
    # Bb pentatonic: Bb3, C4, D4, F4, G4, Bb4
    kora_notes = [233.08, 261.63, 293.66, 349.23, 392.00, 466.16]
    note_spacing = 0.065  # seconds between notes — quick ascending run

    for i, freq in enumerate(kora_notes):
        start = int((0.06 + i * note_spacing) * SAMPLE_RATE)
        note_dur = 1.2 - i * 0.05  # higher notes sustain slightly less
        note_n = int(note_dur * SAMPLE_RATE)
        note_t = t(note_dur)

        # Kora has a bright plucked character with fast attack and ringing sustain
        # Fundamental
        note = np.sin(2 * np.pi * freq * note_t) * np.exp(-note_t * 2.0) * 0.30
        # Bright 2nd harmonic (kora signature brightness)
        note += np.sin(2 * np.pi * freq * 2 * note_t) * np.exp(-note_t * 3.5) * 0.18
        # Crisp 3rd harmonic
        note += np.sin(2 * np.pi * freq * 3 * note_t) * np.exp(-note_t * 5.0) * 0.08
        # 4th harmonic — subtle sparkle
        note += np.sin(2 * np.pi * freq * 4 * note_t) * np.exp(-note_t * 7.0) * 0.03

        # Pluck transient — tiny noise burst at the start
        pluck_n = min(int(0.003 * SAMPLE_RATE), note_n)
        pluck = np.random.uniform(-0.1, 0.1, pluck_n) * np.exp(-t(0.003)[:pluck_n] * 300)
        note[:pluck_n] += pluck

        # Volume: crescendo through the run then the top note rings loudest
        vol = 0.6 + 0.4 * (i / (len(kora_notes) - 1))
        note *= vol

        padded = np.pad(note, (start, max(0, n - start - note_n)))[:n]
        signal += padded

    # ── Warm pad bloom (choir-like "aah" vowel) ──
    pad_start = int(0.40 * SAMPLE_RATE)
    pad_dur = 2.4
    pad_n = int(pad_dur * SAMPLE_RATE)
    pad_t = t(pad_dur)
    pad = np.zeros(pad_n)

    # Synthesize "aah" vowel using formant frequencies
    # F1=700Hz, F2=1200Hz, F3=2500Hz (open "ah")
    formants = [(700, 0.5, 200), (1200, 0.25, 150), (2500, 0.08, 100)]

    # Base sawtooth-ish source (voice-like)
    pad_fundamental = 233.08  # Bb3
    source = np.zeros(pad_n)
    for harm in range(1, 10):
        amp = 1.0 / harm  # sawtooth-ish spectrum
        source += np.sin(2 * np.pi * pad_fundamental * harm * pad_t) * amp * 0.08

    # Apply formant filtering
    for formant_freq, formant_amp, bandwidth in formants:
        formant_band = bandpass(source, formant_freq - bandwidth, formant_freq + bandwidth)
        pad += formant_band * formant_amp

    # Soft attack, long sustain, gentle fade
    pad_env = np.ones(pad_n)
    attack_n = int(0.4 * SAMPLE_RATE)
    pad_env[:attack_n] = np.linspace(0, 1, attack_n) ** 2  # quadratic attack = softer
    release_n = int(1.2 * SAMPLE_RATE)
    pad_env[-release_n:] = np.linspace(1, 0, release_n) ** 1.5
    pad *= pad_env * 0.25

    # Add slight vibrato for life
    vibrato = np.sin(2 * np.pi * 4.5 * pad_t) * 0.003  # 4.5 Hz, subtle
    pad_modulated = np.zeros(pad_n)
    for harm in range(1, 6):
        freq_mod = pad_fundamental * harm * (1 + vibrato)
        pad_modulated += np.sin(np.cumsum(2 * np.pi * freq_mod / SAMPLE_RATE)) * (0.08 / harm)
    pad += pad_modulated * pad_env * 0.08

    padded_pad = np.pad(pad, (pad_start, max(0, n - pad_start - pad_n)))[:n]
    signal += padded_pad

    # ── Sparkle/shimmer layer (cooking magic) ──
    sparkle_start = int(0.50 * SAMPLE_RATE)
    sparkle_dur = 1.5
    sparkle_n = int(sparkle_dur * SAMPLE_RATE)
    sparkle_t = t(sparkle_dur)

    np.random.seed(77)
    sparkle = np.zeros(sparkle_n)
    # Random bright micro-chimes
    for _ in range(25):
        pos = np.random.randint(0, sparkle_n - int(0.08 * SAMPLE_RATE))
        freq = np.random.uniform(2000, 7000)
        chime_dur = np.random.uniform(0.03, 0.08)
        chime_n = int(chime_dur * SAMPLE_RATE)
        chime_t = t(chime_dur)
        chime = np.sin(2 * np.pi * freq * chime_t) * np.exp(-chime_t * 30)
        # Inharmonic partial for bell quality
        chime += np.sin(2 * np.pi * freq * 1.414 * chime_t) * np.exp(-chime_t * 40) * 0.3
        chime *= np.random.uniform(0.02, 0.06)
        end = min(pos + chime_n, sparkle_n)
        sparkle[pos:end] += chime[:end - pos]
    np.random.seed(None)

    # Envelope the sparkle layer
    sparkle_env = np.ones(sparkle_n)
    sparkle_env[:int(0.1 * SAMPLE_RATE)] = np.linspace(0, 1, int(0.1 * SAMPLE_RATE))
    sparkle_env[-int(0.4 * SAMPLE_RATE):] = np.linspace(1, 0, int(0.4 * SAMPLE_RATE))
    sparkle *= sparkle_env

    padded_sparkle = np.pad(sparkle, (sparkle_start, max(0, n - sparkle_start - sparkle_n)))[:n]
    signal += padded_sparkle

    # ── Secondary djembe hit (lighter, punctuation) ──
    hit2_start = int(0.70 * SAMPLE_RATE)
    hit2_n = int(0.15 * SAMPLE_RATE)
    hit2_t = t(0.15)
    hit2 = np.sin(2 * np.pi * 100 * hit2_t) * np.exp(-hit2_t * 15) * 0.25
    hit2 += np.sin(2 * np.pi * 280 * hit2_t) * np.exp(-hit2_t * 22) * 0.12
    # Softer slap
    hit2_slap_n = int(0.005 * SAMPLE_RATE)
    hit2_slap = np.random.uniform(-0.1, 0.1, hit2_slap_n) * np.exp(-t(0.005)[:hit2_slap_n] * 250)
    hit2[:hit2_slap_n] += hit2_slap
    padded_hit2 = np.pad(hit2, (hit2_start, max(0, n - hit2_start - hit2_n)))[:n]
    signal += padded_hit2

    # ── Apply reverb (larger space than studio logo) ──
    signal = reverb(signal, decay=0.40, delays_ms=(29, 43, 61, 83, 113, 151, 197))

    # ── Final mastering ──
    signal = soft_saturate(signal, 1.15)
    # Fade tail
    fade_n = int(0.8 * SAMPLE_RATE)
    signal[-fade_n:] *= np.linspace(1, 0, fade_n) ** 1.5

    return normalize(signal, 0.88)


# ================================================================
# MAIN
# ================================================================
if __name__ == "__main__":
    print("=== Mamie Cuisine — Splash Screen SFX Generator ===\n")

    generators = [
        ("SFX_SplashStudioLogo.wav", gen_splash_studio_logo),
        ("SFX_SplashTitleReveal.wav", gen_splash_title_reveal),
    ]

    for filename, gen_func in generators:
        try:
            samples = gen_func()
            save_wav(filename, samples)
        except Exception as e:
            print(f"  FAIL: {filename} — {e}")
            import traceback
            traceback.print_exc()

    print(f"\nDone! {len(generators)} splash SFX generated.")
