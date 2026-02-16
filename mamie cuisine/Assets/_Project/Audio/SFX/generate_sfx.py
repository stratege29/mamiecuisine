#!/usr/bin/env python3
"""
Mamie Cuisine - SFX Generator
Generates all game sound effects programmatically using numpy.
100% royalty-free (synthesized from scratch).
"""

import numpy as np
import wave
import struct
import os

SAMPLE_RATE = 44100
OUTPUT_DIR = os.path.dirname(os.path.abspath(__file__))

def save_wav(filename, samples, sample_rate=SAMPLE_RATE):
    """Save numpy array as 16-bit WAV file."""
    filepath = os.path.join(OUTPUT_DIR, filename)
    samples = np.clip(samples, -1.0, 1.0)
    int_samples = (samples * 32767).astype(np.int16)
    with wave.open(filepath, 'w') as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sample_rate)
        wf.writeframes(int_samples.tobytes())
    dur = len(samples) / sample_rate
    print(f"  OK: {filename} ({dur:.2f}s)")

def t(duration):
    """Generate time array."""
    return np.linspace(0, duration, int(SAMPLE_RATE * duration), endpoint=False)

def envelope(n, attack=0.01, decay=0.05, sustain_level=0.7, release=0.1):
    """ADSR envelope."""
    total = n
    att = int(attack * SAMPLE_RATE)
    dec = int(decay * SAMPLE_RATE)
    rel = int(release * SAMPLE_RATE)
    sus = total - att - dec - rel
    if sus < 0:
        sus = 0
        rel = total - att - dec
        if rel < 0:
            rel = 0
            dec = total - att
    env = np.zeros(total)
    # Attack
    env[:att] = np.linspace(0, 1, att)
    # Decay
    env[att:att+dec] = np.linspace(1, sustain_level, dec)
    # Sustain
    env[att+dec:att+dec+sus] = sustain_level
    # Release
    env[att+dec+sus:att+dec+sus+rel] = np.linspace(sustain_level, 0, rel)
    return env[:total]

def fade_out(samples, fade_duration=0.05):
    """Apply fade out."""
    n = int(fade_duration * SAMPLE_RATE)
    if n > len(samples):
        n = len(samples)
    samples[-n:] *= np.linspace(1, 0, n)
    return samples

def fade_in(samples, fade_duration=0.02):
    """Apply fade in."""
    n = int(fade_duration * SAMPLE_RATE)
    if n > len(samples):
        n = len(samples)
    samples[:n] *= np.linspace(0, 1, n)
    return samples

def noise(n):
    """White noise."""
    return np.random.uniform(-1, 1, n)

def pink_noise(n):
    """Approximate pink noise."""
    white = np.random.randn(n)
    # Simple pink noise approximation using cumulative filter
    b = [0.049922035, -0.095993537, 0.050612699, -0.004709510]
    a = [1, -2.494956002, 2.017265875, -0.522189400]
    from scipy.signal import lfilter
    try:
        pink = lfilter(b, a, white)
    except:
        # Fallback: simple low-pass filtered noise
        pink = np.convolve(white, np.ones(8)/8, mode='same')
    pink = pink / (np.max(np.abs(pink)) + 1e-10)
    return pink

def bandpass_simple(samples, low_freq, high_freq, sr=SAMPLE_RATE):
    """Simple bandpass using FFT."""
    fft = np.fft.rfft(samples)
    freqs = np.fft.rfftfreq(len(samples), 1.0/sr)
    mask = (freqs >= low_freq) & (freqs <= high_freq)
    fft[~mask] *= 0.05  # Don't fully zero out
    result = np.fft.irfft(fft, n=len(samples))
    return result

def lowpass_simple(samples, cutoff, sr=SAMPLE_RATE):
    """Simple lowpass using FFT."""
    fft = np.fft.rfft(samples)
    freqs = np.fft.rfftfreq(len(samples), 1.0/sr)
    # Smooth rolloff
    atten = 1.0 / (1.0 + (freqs / cutoff) ** 4)
    fft *= atten
    return np.fft.irfft(fft, n=len(samples))

def highpass_simple(samples, cutoff, sr=SAMPLE_RATE):
    """Simple highpass using FFT."""
    fft = np.fft.rfft(samples)
    freqs = np.fft.rfftfreq(len(samples), 1.0/sr)
    atten = 1.0 / (1.0 + (cutoff / (freqs + 1)) ** 4)
    fft *= atten
    return np.fft.irfft(fft, n=len(samples))

def normalize(samples, level=0.9):
    """Normalize to peak level."""
    peak = np.max(np.abs(samples))
    if peak > 0:
        samples = samples * (level / peak)
    return samples

# ============================================================
# 1. SFX_Swap.wav - Quick whoosh/swipe (0.2s)
# ============================================================
def gen_swap():
    dur = 0.2
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # Filtered noise sweep
    raw = noise(n)
    # Frequency sweep from 800 to 2500 Hz
    freq_sweep = np.linspace(800, 2500, n)
    # Use time-varying bandpass via modulated noise
    signal = np.zeros(n)
    for i in range(n):
        phase = 2 * np.pi * freq_sweep[i] * tt[i]
        signal[i] = raw[i] * np.sin(phase)
    # Shape with quick envelope
    env = envelope(n, attack=0.005, decay=0.02, sustain_level=0.5, release=0.1)
    signal *= env
    signal = bandpass_simple(signal, 600, 4000)
    return normalize(fade_out(signal, 0.03))

# ============================================================
# 2. SFX_MatchFiller.wav - Light pop/click (0.3s)
# ============================================================
def gen_match_filler():
    dur = 0.3
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # Soft pop: short sine burst + noise click
    click = noise(int(0.005 * SAMPLE_RATE)) * 0.4
    click = np.pad(click, (0, n - len(click)))
    # Sine pop at ~600Hz decaying fast
    tone = np.sin(2 * np.pi * 600 * tt) * np.exp(-tt * 25)
    # Higher harmonic
    tone2 = np.sin(2 * np.pi * 1200 * tt) * np.exp(-tt * 35) * 0.3
    signal = click + tone * 0.7 + tone2
    return normalize(fade_out(signal, 0.05))

# ============================================================
# 3. SFX_MatchRecipe.wav - Satisfying chime (0.5s)
# ============================================================
def gen_match_recipe():
    dur = 0.5
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # Major chord arpeggio: C5, E5, G5
    freqs = [523.25, 659.25, 783.99]
    signal = np.zeros(n)
    for i, f in enumerate(freqs):
        delay = int(i * 0.04 * SAMPLE_RATE)
        note_dur = dur - i * 0.04
        note_n = int(note_dur * SAMPLE_RATE)
        note_t = t(note_dur)
        note = np.sin(2 * np.pi * f * note_t) * np.exp(-note_t * 6)
        # Add sparkle harmonic
        note += np.sin(2 * np.pi * f * 2 * note_t) * np.exp(-note_t * 10) * 0.2
        padded = np.pad(note, (delay, max(0, n - delay - len(note))))[:n]
        signal += padded * 0.4
    # Add shimmer
    shimmer = noise(n) * np.exp(-tt * 12) * 0.05
    shimmer = bandpass_simple(shimmer, 3000, 8000)
    signal += shimmer
    return normalize(fade_out(signal, 0.08))

# ============================================================
# 4. SFX_Match4Elan.wav - Rising tone for Elan creation (0.4s)
# ============================================================
def gen_match4_elan():
    dur = 0.4
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # Rising pitch sweep
    freq = np.linspace(400, 1200, n)
    phase = np.cumsum(2 * np.pi * freq / SAMPLE_RATE)
    signal = np.sin(phase) * 0.6
    # Add harmonics
    signal += np.sin(phase * 2) * 0.2 * np.exp(-tt * 5)
    # Whoosh component
    whoosh = bandpass_simple(noise(n), 1000, 5000) * 0.15 * np.exp(-tt * 3)
    signal += whoosh
    env = envelope(n, attack=0.01, decay=0.05, sustain_level=0.8, release=0.15)
    signal *= env
    return normalize(signal)

# ============================================================
# 5. SFX_Match5Tornade.wav - Powerful rising sweep (0.5s)
# ============================================================
def gen_match5_tornade():
    dur = 0.5
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # More dramatic rising sweep
    freq = np.linspace(300, 1800, n)
    phase = np.cumsum(2 * np.pi * freq / SAMPLE_RATE)
    signal = np.sin(phase) * 0.5
    signal += np.sin(phase * 1.5) * 0.2  # Dissonant harmonic
    signal += np.sin(phase * 3) * 0.1 * np.exp(-tt * 4)
    # Wind component
    wind = bandpass_simple(noise(n), 500, 6000) * 0.2
    wind *= np.linspace(0.1, 1, n)
    signal += wind
    env = envelope(n, attack=0.02, decay=0.05, sustain_level=0.85, release=0.15)
    signal *= env
    return normalize(signal)

# ============================================================
# 6. SFX_ActivationElan.wav - Directional whoosh (0.6s)
# ============================================================
def gen_activation_elan():
    dur = 0.6
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # Fast whoosh sound - swept noise
    center_freq = np.linspace(300, 3000, n)
    raw = noise(n)
    # Modulate noise with sweeping frequency
    signal = np.zeros(n)
    phase = np.cumsum(2 * np.pi * center_freq / SAMPLE_RATE)
    signal = raw * np.sin(phase) * 0.5
    signal += raw * np.cos(phase * 0.5) * 0.3
    signal = bandpass_simple(signal, 200, 5000)
    # Envelope: quick attack, sustained, fade
    env = envelope(n, attack=0.02, decay=0.1, sustain_level=0.6, release=0.25)
    signal *= env
    # Add a slight tonal element
    tone = np.sin(2 * np.pi * np.linspace(500, 1500, n) * tt) * 0.15
    tone *= np.exp(-tt * 4)
    signal += tone
    return normalize(signal)

# ============================================================
# 7. SFX_ActivationExplosion.wav - Boom (0.7s)
# ============================================================
def gen_activation_explosion():
    dur = 0.7
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # Low frequency boom
    freq = np.linspace(200, 40, n)  # Descending
    phase = np.cumsum(2 * np.pi * freq / SAMPLE_RATE)
    boom = np.sin(phase) * 0.7
    # Add sub-bass
    boom += np.sin(phase * 0.5) * 0.4 * np.exp(-tt * 3)
    # Noise burst
    burst = noise(n) * np.exp(-tt * 8) * 0.5
    burst = lowpass_simple(burst, 3000)
    # Impact transient
    transient = noise(int(0.02 * SAMPLE_RATE)) * 0.8
    transient = np.pad(transient, (0, n - len(transient)))
    transient *= np.exp(-t(dur) * 50)
    signal = boom * np.exp(-tt * 4) + burst + transient
    return normalize(fade_out(signal, 0.1))

# ============================================================
# 8. SFX_ActivationTornade.wav - Swirling tornado (0.8s)
# ============================================================
def gen_activation_tornade():
    dur = 0.8
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # Swirling effect: modulated noise
    mod_freq = np.linspace(3, 12, n)  # Accelerating modulation
    mod = np.sin(np.cumsum(2 * np.pi * mod_freq / SAMPLE_RATE))
    # Noise base
    raw = noise(n)
    raw = bandpass_simple(raw, 300, 4000)
    # Apply amplitude modulation for swirl
    signal = raw * (0.5 + 0.5 * mod)
    # Add tonal whorl
    whorl_freq = 400 + 300 * np.sin(np.cumsum(2 * np.pi * mod_freq / SAMPLE_RATE))
    whorl = np.sin(np.cumsum(2 * np.pi * whorl_freq / SAMPLE_RATE)) * 0.3
    signal += whorl
    # Rising intensity
    signal *= np.linspace(0.3, 1, n)
    env = envelope(n, attack=0.05, decay=0.1, sustain_level=0.8, release=0.2)
    signal *= env
    return normalize(signal)

# ============================================================
# 9. SFX_TornadeMega.wav - Big mega combo (1.2s)
# ============================================================
def gen_tornado_mega():
    dur = 1.2
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # Start with impact
    impact_freq = np.linspace(150, 30, n)
    phase = np.cumsum(2 * np.pi * impact_freq / SAMPLE_RATE)
    impact = np.sin(phase) * np.exp(-tt * 2) * 0.6
    # Swirl component
    mod = np.sin(np.cumsum(2 * np.pi * np.linspace(2, 15, n) / SAMPLE_RATE))
    swirl = bandpass_simple(noise(n), 200, 5000) * (0.5 + 0.5 * mod) * 0.4
    # Rising then falling intensity
    intensity = np.concatenate([
        np.linspace(0.3, 1, n//2),
        np.linspace(1, 0.2, n - n//2)
    ])
    swirl *= intensity
    # Power chords
    chord = np.zeros(n)
    for f in [100, 150, 200, 300]:
        chord += np.sin(2 * np.pi * f * tt) * np.exp(-tt * 1.5) * 0.15
    # Transient hit
    hit = noise(int(0.03 * SAMPLE_RATE)) * 0.9
    hit = np.pad(hit, (0, n - len(hit)))
    hit *= np.exp(-t(dur) * 40)
    signal = impact + swirl + chord + hit
    env = envelope(n, attack=0.01, decay=0.2, sustain_level=0.7, release=0.4)
    signal *= env
    return normalize(signal)

# ============================================================
# 10. SFX_CascadeX3.wav - Quick ascending cascade (0.5s)
# ============================================================
def gen_cascade_x3():
    dur = 0.5
    n = int(SAMPLE_RATE * dur)
    signal = np.zeros(n)
    # 3 quick ascending notes
    notes = [523.25, 659.25, 783.99]  # C5, E5, G5
    note_dur = 0.12
    for i, freq in enumerate(notes):
        start = int(i * 0.12 * SAMPLE_RATE)
        nn = int(note_dur * SAMPLE_RATE)
        note_t = t(note_dur)
        note = np.sin(2 * np.pi * freq * note_t) * np.exp(-note_t * 12)
        note += np.sin(2 * np.pi * freq * 2 * note_t) * np.exp(-note_t * 18) * 0.2
        end = min(start + nn, n)
        signal[start:end] += note[:end-start] * 0.5
    # Add sparkle
    sparkle = bandpass_simple(noise(n), 4000, 10000) * np.exp(-t(dur) * 8) * 0.08
    signal += sparkle
    return normalize(fade_out(signal, 0.05))

# ============================================================
# 11. SFX_CascadeX5Djakouadjo.wav - Mega cascade effect (1.5s)
# ============================================================
def gen_cascade_x5():
    dur = 1.5
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    signal = np.zeros(n)
    # 5 ascending notes (pentatonic scale)
    notes = [523.25, 587.33, 659.25, 783.99, 880.0]
    note_dur = 0.15
    for i, freq in enumerate(notes):
        start = int(i * 0.1 * SAMPLE_RATE)
        nn = int(note_dur * SAMPLE_RATE)
        note_t = t(note_dur)
        note = np.sin(2 * np.pi * freq * note_t) * np.exp(-note_t * 8)
        note += np.sin(2 * np.pi * freq * 2 * note_t) * np.exp(-note_t * 12) * 0.3
        end = min(start + nn, n)
        signal[start:end] += note[:end-start] * 0.4
    # Big climax chord at 0.5s
    climax_start = int(0.5 * SAMPLE_RATE)
    climax_dur = 1.0
    climax_n = int(climax_dur * SAMPLE_RATE)
    climax_t = t(climax_dur)
    climax = np.zeros(climax_n)
    for f in [440, 554.37, 659.25, 880]:
        climax += np.sin(2 * np.pi * f * climax_t) * np.exp(-climax_t * 2) * 0.2
    # Add bright shimmer
    climax += bandpass_simple(noise(climax_n), 3000, 10000) * np.exp(-climax_t * 3) * 0.1
    end = min(climax_start + climax_n, n)
    signal[climax_start:end] += climax[:end-climax_start]
    # Low power bass hit
    bass_start = int(0.45 * SAMPLE_RATE)
    bass_n = int(0.8 * SAMPLE_RATE)
    bass_t = t(0.8)
    bass = np.sin(2 * np.pi * 80 * bass_t) * np.exp(-bass_t * 3) * 0.3
    end = min(bass_start + bass_n, n)
    signal[bass_start:end] += bass[:end-bass_start]
    return normalize(fade_out(signal, 0.2))

# ============================================================
# 12. SFX_CaurisCoins.wav - Shell/coin tinkling (0.4s)
# ============================================================
def gen_cauris_coins():
    dur = 0.4
    n = int(SAMPLE_RATE * dur)
    signal = np.zeros(n)
    # Multiple small metallic/shell pings
    np.random.seed(42)
    for i in range(6):
        start = int(i * 0.05 * SAMPLE_RATE + np.random.randint(0, int(0.02*SAMPLE_RATE)))
        freq = np.random.uniform(2000, 5000)
        ping_dur = 0.08
        ping_n = int(ping_dur * SAMPLE_RATE)
        ping_t = t(ping_dur)
        # Metallic ping: fundamental + inharmonic partials
        ping = np.sin(2 * np.pi * freq * ping_t) * np.exp(-ping_t * 40)
        ping += np.sin(2 * np.pi * freq * 1.414 * ping_t) * np.exp(-ping_t * 50) * 0.3
        ping += np.sin(2 * np.pi * freq * 2.236 * ping_t) * np.exp(-ping_t * 60) * 0.15
        end = min(start + ping_n, n)
        if start < n:
            signal[start:end] += ping[:end-start] * 0.4
    np.random.seed(None)
    return normalize(fade_out(signal, 0.05))

# ============================================================
# 13. SFX_StarWon.wav - Bright rewarding sparkle (0.6s)
# ============================================================
def gen_star_won():
    dur = 0.6
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    signal = np.zeros(n)
    # Ascending major arpeggio with shimmer
    notes = [659.25, 783.99, 987.77, 1318.5]  # E5, G5, B5, E6
    for i, freq in enumerate(notes):
        start = int(i * 0.06 * SAMPLE_RATE)
        note_dur = dur - i * 0.06
        note_n = int(note_dur * SAMPLE_RATE)
        note_t = t(note_dur)
        note = np.sin(2 * np.pi * freq * note_t) * np.exp(-note_t * 5)
        # Add bright harmonic
        note += np.sin(2 * np.pi * freq * 2 * note_t) * np.exp(-note_t * 8) * 0.25
        note += np.sin(2 * np.pi * freq * 3 * note_t) * np.exp(-note_t * 12) * 0.1
        end = min(start + note_n, n)
        signal[start:end] += note[:end-start] * 0.35
    # Sparkle/shimmer overlay
    shimmer = bandpass_simple(noise(n), 5000, 12000) * np.exp(-tt * 5) * 0.1
    signal += shimmer
    return normalize(fade_out(signal, 0.1))

# ============================================================
# 14. SFX_FireLow.wav - Soft warning (0.5s)
# ============================================================
def gen_fire_low():
    dur = 0.5
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # Two soft warning tones (descending minor 3rd)
    tone1_dur = 0.2
    tone1_n = int(tone1_dur * SAMPLE_RATE)
    tone1_t = t(tone1_dur)
    tone1 = np.sin(2 * np.pi * 440 * tone1_t) * envelope(tone1_n, 0.01, 0.03, 0.6, 0.08) * 0.5
    tone2_start = int(0.22 * SAMPLE_RATE)
    tone2_dur = 0.25
    tone2_n = int(tone2_dur * SAMPLE_RATE)
    tone2_t = t(tone2_dur)
    tone2 = np.sin(2 * np.pi * 370 * tone2_t) * envelope(tone2_n, 0.01, 0.03, 0.5, 0.1) * 0.5
    signal = np.zeros(n)
    signal[:tone1_n] += tone1
    end = min(tone2_start + tone2_n, n)
    signal[tone2_start:end] += tone2[:end-tone2_start]
    # Subtle low crackle
    crackle = lowpass_simple(noise(n), 1000) * 0.05 * np.exp(-tt * 4)
    signal += crackle
    return normalize(signal)

# ============================================================
# 15. SFX_FireOut.wav - Urgent alert (0.8s)
# ============================================================
def gen_fire_out():
    dur = 0.8
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    # Urgent pulsing alarm
    signal = np.zeros(n)
    # 3 rapid descending beeps
    for i in range(3):
        start = int(i * 0.2 * SAMPLE_RATE)
        beep_dur = 0.15
        beep_n = int(beep_dur * SAMPLE_RATE)
        beep_t = t(beep_dur)
        freq = 600 - i * 80  # Descending
        beep = np.sin(2 * np.pi * freq * beep_t) * 0.5
        beep += np.sin(2 * np.pi * freq * 2 * beep_t) * 0.2
        beep *= envelope(beep_n, 0.005, 0.02, 0.8, 0.05)
        end = min(start + beep_n, n)
        signal[start:end] += beep[:end-start]
    # Low rumble
    rumble = np.sin(2 * np.pi * 60 * tt) * 0.15 * np.exp(-tt * 2)
    signal += rumble
    # Hiss (steam/extinguish)
    hiss_start = int(0.5 * SAMPLE_RATE)
    hiss_n = n - hiss_start
    hiss = highpass_simple(noise(hiss_n), 3000) * 0.15
    hiss *= np.exp(-t(hiss_n / SAMPLE_RATE) * 5)
    signal[hiss_start:] += hiss
    return normalize(fade_out(signal, 0.1))

# ============================================================
# 16. SFX_MarketAmbiance.wav - African market loop (20s)
# ============================================================
def gen_market_ambiance():
    dur = 20.0
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    signal = np.zeros(n)

    # Base crowd murmur: filtered pink-ish noise
    crowd = lowpass_simple(noise(n), 800) * 0.15
    # Add slow amplitude variation for natural feel
    crowd *= 0.7 + 0.3 * np.sin(2 * np.pi * 0.15 * tt)
    signal += crowd

    # Occasional voice-like bursts (formant-filtered noise)
    np.random.seed(123)
    for _ in range(30):
        start = np.random.randint(0, n - int(0.5 * SAMPLE_RATE))
        voice_dur = np.random.uniform(0.1, 0.4)
        voice_n = int(voice_dur * SAMPLE_RATE)
        voice = noise(voice_n)
        # Formant filtering (voice-like)
        formant_f = np.random.choice([300, 500, 700, 1000, 1500])
        voice = bandpass_simple(voice, formant_f - 100, formant_f + 200)
        voice *= envelope(voice_n, 0.01, 0.03, 0.5, 0.05) * np.random.uniform(0.05, 0.15)
        end = min(start + voice_n, n)
        signal[start:end] += voice[:end-start]

    # Metallic clangs (pots, pans) - sparse
    for _ in range(12):
        start = np.random.randint(0, n - int(0.3 * SAMPLE_RATE))
        freq = np.random.uniform(800, 2500)
        clang_dur = 0.15
        clang_n = int(clang_dur * SAMPLE_RATE)
        clang_t = t(clang_dur)
        clang = np.sin(2 * np.pi * freq * clang_t) * np.exp(-clang_t * 25)
        clang += np.sin(2 * np.pi * freq * 1.6 * clang_t) * np.exp(-clang_t * 30) * 0.3
        clang *= np.random.uniform(0.03, 0.08)
        end = min(start + clang_n, n)
        signal[start:end] += clang[:end-start]

    # Ambient hum / distant traffic
    hum = np.sin(2 * np.pi * 100 * tt) * 0.03
    hum += np.sin(2 * np.pi * 150 * tt) * 0.02
    signal += hum

    np.random.seed(None)

    # Crossfade for looping (1s at each end)
    xfade = int(1.0 * SAMPLE_RATE)
    fade_curve = np.linspace(0, 1, xfade)
    signal[:xfade] = signal[:xfade] * fade_curve + signal[-xfade:] * (1 - fade_curve)
    signal[-xfade:] = signal[:xfade]  # Match start for loop

    return normalize(signal, 0.7)

# ============================================================
# 17. SFX_KitchenAmbiance.wav - Kitchen sounds loop (20s)
# ============================================================
def gen_kitchen_ambiance():
    dur = 20.0
    n = int(SAMPLE_RATE * dur)
    tt = t(dur)
    signal = np.zeros(n)

    # Base: gentle fire crackling
    crackle = noise(n)
    crackle = bandpass_simple(crackle, 500, 3000) * 0.08
    # Random amplitude bursts for crackle feel
    burst_env = np.ones(n)
    np.random.seed(456)
    for _ in range(100):
        pos = np.random.randint(0, n)
        width = np.random.randint(int(0.005 * SAMPLE_RATE), int(0.03 * SAMPLE_RATE))
        end = min(pos + width, n)
        burst_env[pos:end] *= np.random.uniform(2, 5)
    crackle *= burst_env
    crackle = np.clip(crackle, -0.15, 0.15)
    signal += crackle

    # Bubbling (boiling pot)
    for _ in range(60):
        start = np.random.randint(0, n - int(0.15 * SAMPLE_RATE))
        bubble_dur = np.random.uniform(0.03, 0.1)
        bubble_n = int(bubble_dur * SAMPLE_RATE)
        bubble_t = t(bubble_dur)
        freq = np.random.uniform(200, 600)
        bubble = np.sin(2 * np.pi * freq * bubble_t) * np.exp(-bubble_t * 30)
        # Pop at end
        pop_pos = max(0, bubble_n - int(0.005 * SAMPLE_RATE))
        if pop_pos < bubble_n:
            bubble[pop_pos:] += noise(bubble_n - pop_pos) * 0.3 * np.exp(-t((bubble_n-pop_pos)/SAMPLE_RATE) * 100)
        bubble *= np.random.uniform(0.02, 0.06)
        end = min(start + bubble_n, n)
        signal[start:end] += bubble[:end-start]

    # Sizzle (low continuous hiss)
    sizzle = highpass_simple(noise(n), 4000) * 0.03
    sizzle *= 0.7 + 0.3 * np.sin(2 * np.pi * 0.2 * tt)
    signal += sizzle

    # Occasional metal utensil clink
    for _ in range(8):
        start = np.random.randint(0, n - int(0.2 * SAMPLE_RATE))
        freq = np.random.uniform(2000, 5000)
        clink_dur = 0.1
        clink_n = int(clink_dur * SAMPLE_RATE)
        clink_t = t(clink_dur)
        clink = np.sin(2 * np.pi * freq * clink_t) * np.exp(-clink_t * 35)
        clink += np.sin(2 * np.pi * freq * 2.2 * clink_t) * np.exp(-clink_t * 45) * 0.2
        clink *= np.random.uniform(0.02, 0.05)
        end = min(start + clink_n, n)
        signal[start:end] += clink[:end-start]

    # Low warm rumble (oven/stove)
    rumble = lowpass_simple(noise(n), 150) * 0.04
    signal += rumble

    np.random.seed(None)

    # Crossfade for looping
    xfade = int(1.0 * SAMPLE_RATE)
    fade_curve = np.linspace(0, 1, xfade)
    signal[:xfade] = signal[:xfade] * fade_curve + signal[-xfade:] * (1 - fade_curve)
    signal[-xfade:] = signal[:xfade]

    return normalize(signal, 0.7)

# ============================================================
# MAIN
# ============================================================
if __name__ == "__main__":
    print("=== Mamie Cuisine SFX Generator ===\n")

    generators = [
        ("SFX_Swap.wav", gen_swap),
        ("SFX_MatchFiller.wav", gen_match_filler),
        ("SFX_MatchRecipe.wav", gen_match_recipe),
        ("SFX_Match4Elan.wav", gen_match4_elan),
        ("SFX_Match5Tornade.wav", gen_match5_tornade),
        ("SFX_ActivationElan.wav", gen_activation_elan),
        ("SFX_ActivationExplosion.wav", gen_activation_explosion),
        ("SFX_ActivationTornade.wav", gen_activation_tornade),
        ("SFX_TornadeMega.wav", gen_tornado_mega),
        ("SFX_CascadeX3.wav", gen_cascade_x3),
        ("SFX_CascadeX5Djakouadjo.wav", gen_cascade_x5),
        ("SFX_CaurisCoins.wav", gen_cauris_coins),
        ("SFX_StarWon.wav", gen_star_won),
        ("SFX_FireLow.wav", gen_fire_low),
        ("SFX_FireOut.wav", gen_fire_out),
        ("SFX_MarketAmbiance.wav", gen_market_ambiance),
        ("SFX_KitchenAmbiance.wav", gen_kitchen_ambiance),
    ]

    for filename, gen_func in generators:
        try:
            samples = gen_func()
            save_wav(filename, samples)
        except Exception as e:
            print(f"  FAIL: {filename} - {e}")

    print(f"\nDone! {len(generators)} files generated in {OUTPUT_DIR}")
