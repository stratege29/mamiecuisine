#!/usr/bin/env python3
"""
Mamie Cuisine - Music Generator
Synthesizes all game music tracks programmatically.
Afrobeat-inspired rhythms, pentatonic melodies, layered percussion.
100% royalty-free (synthesized from scratch).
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
    print(f"  OK: {filename} ({dur:.1f}s, {os.path.getsize(filepath)/1024:.0f}K)")

# ============================================================
# INSTRUMENT SYNTHESIS
# ============================================================

def kick(sr=SAMPLE_RATE):
    """Kick drum - punchy low thump."""
    dur = 0.25
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    # Pitch drops from 150Hz to 40Hz
    freq = 150 * np.exp(-tt * 20) + 40
    phase = np.cumsum(2 * np.pi * freq / sr)
    sig = np.sin(phase) * np.exp(-tt * 12)
    # Transient click
    click = np.random.uniform(-1, 1, int(0.003 * sr))
    click_env = np.exp(-np.linspace(0, 1, len(click)) * 50)
    sig[:len(click)] += click * click_env * 0.4
    return sig * 0.8

def snare(sr=SAMPLE_RATE):
    """Snare hit - mid punch + noise."""
    dur = 0.2
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    # Body tone
    body = np.sin(2 * np.pi * 200 * tt) * np.exp(-tt * 25) * 0.5
    # Noise rattle
    ns = np.random.uniform(-1, 1, n)
    fft = np.fft.rfft(ns)
    freqs = np.fft.rfftfreq(n, 1.0/sr)
    fft *= 1.0 / (1.0 + (freqs / 4000) ** 4)  # lowpass
    fft *= 1.0 / (1.0 + (800 / (freqs + 1)) ** 2)  # highpass
    ns = np.fft.irfft(fft, n=n)
    ns *= np.exp(-tt * 18) * 0.5
    return (body + ns) * 0.7

def hihat_closed(sr=SAMPLE_RATE):
    """Closed hihat - short metallic tick."""
    dur = 0.06
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    ns = np.random.uniform(-1, 1, n)
    # Highpass
    fft = np.fft.rfft(ns)
    freqs = np.fft.rfftfreq(n, 1.0/sr)
    fft *= 1.0 / (1.0 + (5000 / (freqs + 1)) ** 4)
    ns = np.fft.irfft(fft, n=n)
    ns *= np.exp(-tt * 60)
    return ns * 0.35

def hihat_open(sr=SAMPLE_RATE):
    """Open hihat - longer sizzle."""
    dur = 0.2
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    ns = np.random.uniform(-1, 1, n)
    fft = np.fft.rfft(ns)
    freqs = np.fft.rfftfreq(n, 1.0/sr)
    fft *= 1.0 / (1.0 + (4000 / (freqs + 1)) ** 4)
    ns = np.fft.irfft(fft, n=n)
    ns *= np.exp(-tt * 12)
    return ns * 0.3

def shaker(sr=SAMPLE_RATE):
    """Shaker - very short noise burst."""
    dur = 0.04
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    ns = np.random.uniform(-1, 1, n)
    fft = np.fft.rfft(ns)
    freqs = np.fft.rfftfreq(n, 1.0/sr)
    fft *= 1.0 / (1.0 + (3000 / (freqs + 1)) ** 4)
    ns = np.fft.irfft(fft, n=n)
    ns *= np.exp(-tt * 80)
    return ns * 0.2

def conga_high(sr=SAMPLE_RATE):
    """High conga slap."""
    dur = 0.15
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    freq = 350 * np.exp(-tt * 8) + 250
    phase = np.cumsum(2 * np.pi * freq / sr)
    sig = np.sin(phase) * np.exp(-tt * 18)
    # Slap transient
    slap = np.random.uniform(-1, 1, int(0.004 * sr)) * 0.3
    sig[:len(slap)] += slap * np.exp(-np.linspace(0, 1, len(slap)) * 40)
    return sig * 0.5

def conga_low(sr=SAMPLE_RATE):
    """Low conga tone."""
    dur = 0.2
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    freq = 200 * np.exp(-tt * 5) + 120
    phase = np.cumsum(2 * np.pi * freq / sr)
    sig = np.sin(phase) * np.exp(-tt * 10)
    return sig * 0.5

def bell_agogo(sr=SAMPLE_RATE):
    """Agogo bell - metallic African bell."""
    dur = 0.3
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    f1 = 1200
    sig = np.sin(2 * np.pi * f1 * tt) * np.exp(-tt * 12)
    sig += np.sin(2 * np.pi * f1 * 1.5 * tt) * np.exp(-tt * 15) * 0.3
    sig += np.sin(2 * np.pi * f1 * 2.8 * tt) * np.exp(-tt * 20) * 0.15
    return sig * 0.35

def djembe(sr=SAMPLE_RATE):
    """Djembe hit - warm African drum."""
    dur = 0.25
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    freq = 250 * np.exp(-tt * 12) + 80
    phase = np.cumsum(2 * np.pi * freq / sr)
    sig = np.sin(phase) * np.exp(-tt * 8)
    # Warmth: add overtone
    sig += np.sin(phase * 2.3) * np.exp(-tt * 15) * 0.2
    # Slap
    slap_n = int(0.005 * sr)
    slap = np.random.uniform(-1, 1, slap_n) * 0.4
    sig[:slap_n] += slap * np.exp(-np.linspace(0, 1, slap_n) * 30)
    return sig * 0.6

def bass_note(freq, dur, sr=SAMPLE_RATE):
    """Synth bass note - warm sub."""
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    sig = np.sin(2 * np.pi * freq * tt) * 0.5
    # Add slight saturation/warmth
    sig += np.sin(2 * np.pi * freq * 2 * tt) * 0.15
    sig += np.sin(2 * np.pi * freq * 3 * tt) * 0.05
    # Envelope
    att = int(0.01 * sr)
    rel = int(0.05 * sr)
    env = np.ones(n)
    env[:att] = np.linspace(0, 1, att)
    if rel < n:
        env[-rel:] = np.linspace(1, 0, rel)
    sig *= env
    return sig * 0.45

def melody_note(freq, dur, brightness=0.3, sr=SAMPLE_RATE):
    """Melodic synth note - soft marimba-like."""
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    sig = np.sin(2 * np.pi * freq * tt)
    sig += np.sin(2 * np.pi * freq * 2 * tt) * brightness * np.exp(-tt * 6)
    sig += np.sin(2 * np.pi * freq * 4 * tt) * brightness * 0.3 * np.exp(-tt * 10)
    # Marimba-like decay
    env = np.exp(-tt * 3.5)
    att = int(0.005 * sr)
    env[:att] = np.linspace(0, 1, att) * env[:att]
    sig *= env
    return sig * 0.3

def pad_note(freq, dur, sr=SAMPLE_RATE):
    """Soft pad/organ note for atmosphere."""
    n = int(sr * dur)
    tt = np.linspace(0, dur, n, endpoint=False)
    sig = np.sin(2 * np.pi * freq * tt) * 0.3
    sig += np.sin(2 * np.pi * freq * 2 * tt) * 0.1
    # Slow LFO vibrato
    vib = np.sin(2 * np.pi * 4.5 * tt) * 0.003
    sig += np.sin(2 * np.pi * freq * (1 + vib) * tt) * 0.15
    # Soft attack/release
    att = int(0.15 * sr)
    rel = int(0.3 * sr)
    env = np.ones(n)
    if att < n:
        env[:att] = np.linspace(0, 1, att)
    if rel < n:
        env[-rel:] = np.linspace(1, 0, rel)
    sig *= env
    return sig * 0.25

# ============================================================
# RHYTHM PATTERNS
# ============================================================

def place_sound(output, sound, position_samples):
    """Place a sound at a position in the output array."""
    start = int(position_samples)
    end = min(start + len(sound), len(output))
    if start < len(output) and start >= 0:
        length = end - start
        output[start:end] += sound[:length]

def beat_to_samples(beat, bpm, sr=SAMPLE_RATE):
    """Convert beat number to sample position."""
    return int(beat * 60.0 / bpm * sr)

def make_drum_pattern(total_samples, bpm, pattern_beats, sound_func, sr=SAMPLE_RATE, velocity=1.0):
    """Generate a drum track from a pattern of beat positions."""
    output = np.zeros(total_samples)
    beats_per_bar = 4
    bar_duration = beats_per_bar * 60.0 / bpm
    bar_samples = int(bar_duration * sr)
    num_bars = int(np.ceil(total_samples / bar_samples))

    for bar in range(num_bars):
        for beat in pattern_beats:
            pos = bar * bar_samples + beat_to_samples(beat, bpm, sr)
            if pos < total_samples:
                snd = sound_func(sr) * velocity
                # Small velocity variation for human feel
                snd *= np.random.uniform(0.85, 1.0)
                place_sound(output, snd, pos)
    return output

def make_bassline(total_samples, bpm, note_pattern, sr=SAMPLE_RATE):
    """Generate bass from pattern of (beat, freq, duration_beats)."""
    output = np.zeros(total_samples)
    beats_per_bar = 4
    bar_duration = beats_per_bar * 60.0 / bpm
    bar_samples = int(bar_duration * sr)
    num_bars = int(np.ceil(total_samples / bar_samples))
    beat_dur = 60.0 / bpm

    for bar in range(num_bars):
        for beat, freq, dur_beats in note_pattern:
            pos = bar * bar_samples + beat_to_samples(beat, bpm, sr)
            if pos < total_samples:
                dur = dur_beats * beat_dur
                note = bass_note(freq, dur, sr)
                place_sound(output, note, pos)
    return output

def make_melody(total_samples, bpm, melody_bars, sr=SAMPLE_RATE, brightness=0.3):
    """Generate melody. melody_bars = list of bars, each bar = list of (beat, freq, dur_beats)."""
    output = np.zeros(total_samples)
    beats_per_bar = 4
    bar_duration = beats_per_bar * 60.0 / bpm
    bar_samples = int(bar_duration * sr)
    beat_dur = 60.0 / bpm
    num_bars = int(np.ceil(total_samples / bar_samples))

    for bar in range(num_bars):
        bar_pattern = melody_bars[bar % len(melody_bars)]
        for beat, freq, dur_beats in bar_pattern:
            pos = bar * bar_samples + beat_to_samples(beat, bpm, sr)
            if pos < total_samples:
                dur = dur_beats * beat_dur
                note = melody_note(freq, dur, brightness, sr)
                place_sound(output, note, pos)
    return output

def make_pad(total_samples, bpm, chord_bars, sr=SAMPLE_RATE):
    """Generate pad chords. chord_bars = list of (bar_index_mod, [freqs], dur_bars)."""
    output = np.zeros(total_samples)
    beats_per_bar = 4
    bar_duration = beats_per_bar * 60.0 / bpm
    bar_samples = int(bar_duration * sr)
    beat_dur = 60.0 / bpm
    num_bars = int(np.ceil(total_samples / bar_samples))

    for bar in range(num_bars):
        for bar_mod, freqs, dur_bars in chord_bars:
            cycle_len = max(c[0] for c in chord_bars) + max(c[2] for c in chord_bars)
            if bar % cycle_len == bar_mod:
                for f in freqs:
                    dur = dur_bars * bar_duration
                    pos = bar * bar_samples
                    if pos < total_samples:
                        note = pad_note(f, dur, sr)
                        place_sound(output, note, pos)
    return output

def crossfade_loop(samples, xfade_sec=2.0, sr=SAMPLE_RATE):
    """Apply crossfade at boundaries for seamless looping."""
    xf = int(xfade_sec * sr)
    if xf * 2 > len(samples):
        xf = len(samples) // 4
    fade_in = np.linspace(0, 1, xf)
    fade_out = np.linspace(1, 0, xf)
    # Blend end into start
    samples[:xf] = samples[:xf] * fade_in + samples[-xf:] * fade_out
    # Copy blended start to end for perfect loop
    samples[-xf:] = samples[:xf]
    return samples

def normalize(samples, level=0.85):
    peak = np.max(np.abs(samples))
    if peak > 0:
        samples = samples * (level / peak)
    return samples

# ============================================================
# SCALES (African pentatonic)
# ============================================================
# C minor pentatonic: C, Eb, F, G, Bb
def pent_minor(octave=4):
    base = 261.63 * (2 ** (octave - 4))
    ratios = [1, 1.1892, 1.3348, 1.4983, 1.7818]  # C Eb F G Bb
    return [base * r for r in ratios]

# C major pentatonic: C, D, E, G, A
def pent_major(octave=4):
    base = 261.63 * (2 ** (octave - 4))
    ratios = [1, 1.1225, 1.2599, 1.4983, 1.6818]  # C D E G A
    return [base * r for r in ratios]

# Note frequencies
C3, D3, Eb3, E3, F3, G3, Ab3, A3, Bb3, B3 = 130.81, 146.83, 155.56, 164.81, 174.61, 196.00, 207.65, 220.00, 233.08, 246.94
C4, D4, Eb4, E4, F4, G4, Ab4, A4, Bb4, B4 = 261.63, 293.66, 311.13, 329.63, 349.23, 392.00, 415.30, 440.00, 466.16, 493.88
C5, D5, Eb5, E5, F5, G5, Ab5, A5, Bb5 = 523.25, 587.33, 622.25, 659.25, 698.46, 783.99, 830.61, 880.00, 932.33

# ============================================================
# 1. MUSIC_MENU - Calm afrobeat, 90s, ~95 BPM
# ============================================================
def gen_music_menu():
    print("  Generating Music_Menu.wav...")
    bpm = 95
    dur = 90.0
    n = int(SAMPLE_RATE * dur)

    # Gentle kick pattern (1 and 3)
    kicks = make_drum_pattern(n, bpm, [0, 2], kick, velocity=0.5)

    # Soft shaker on 8ths
    shakers = make_drum_pattern(n, bpm, [0, 0.5, 1, 1.5, 2, 2.5, 3, 3.5], shaker, velocity=0.6)

    # Light hihat on offbeats
    hihats = make_drum_pattern(n, bpm, [0.5, 1.5, 2.5, 3.5], hihat_closed, velocity=0.35)

    # Gentle conga pattern
    conga_h = make_drum_pattern(n, bpm, [1, 2.5, 3.75], conga_high, velocity=0.35)
    conga_l = make_drum_pattern(n, bpm, [0, 2], conga_low, velocity=0.3)

    # Warm bass - simple root movement (C minor)
    bass_pattern = [
        (0, C3, 1.5), (1.5, G3, 0.5), (2, Eb3, 1), (3, F3, 0.75),
    ]
    bass = make_bassline(n, bpm, bass_pattern) * 0.7

    # Soft pad chords (Cm - Eb - Fm - G)
    pad_track = np.zeros(n)
    bar_dur = 4 * 60.0 / bpm
    bar_n = int(bar_dur * SAMPLE_RATE)
    chords = [
        [C4, Eb4, G4],      # Cm
        [Eb4, G4, Bb4],     # Eb
        [F4, Ab4, C5],      # Fm
        [G4, Bb4, D5],      # Gm -> G
    ]
    for bar in range(int(dur / bar_dur) + 1):
        chord = chords[bar % len(chords)]
        pos = bar * bar_n
        for f in chord:
            note = pad_note(f, bar_dur * 0.9)
            place_sound(pad_track, note, pos)
    pad_track *= 0.5

    # Simple pentatonic melody (C minor pent)
    melody_patterns = [
        [(0, Eb5, 0.75), (1, G5, 0.5), (1.5, F5, 0.75), (2.5, Eb5, 0.5), (3, C5, 1)],
        [(0.5, Bb4, 0.5), (1, C5, 1), (2, Eb5, 0.75), (3, G4, 1)],
        [(0, F5, 0.5), (0.5, Eb5, 0.5), (1, C5, 1), (2.5, Bb4, 0.75), (3.5, C5, 0.5)],
        [(0, G5, 1), (1.5, F5, 0.5), (2, Eb5, 1.5), (3.5, D5, 0.5)],
    ]
    mel = make_melody(n, bpm, melody_patterns, brightness=0.2) * 0.5

    # Soft bell (agogo) on specific beats
    bells = make_drum_pattern(n, bpm, [0, 1.5, 3], bell_agogo, velocity=0.2)

    mix = kicks + shakers + hihats + conga_h + conga_l + bass + pad_track + mel + bells
    mix = crossfade_loop(normalize(mix))
    return mix

# ============================================================
# 2. MUSIC_MARKET - Joyful, medium tempo, 110 BPM
# ============================================================
def gen_music_market():
    print("  Generating Music_Market.wav...")
    bpm = 110
    dur = 90.0
    n = int(SAMPLE_RATE * dur)

    # Kick: 4-on-floor with ghost
    kicks = make_drum_pattern(n, bpm, [0, 1, 2, 3], kick, velocity=0.65)
    kick_ghost = make_drum_pattern(n, bpm, [0.75, 2.75], kick, velocity=0.3)

    # Snare on 2 and 4
    snares = make_drum_pattern(n, bpm, [1, 3], snare, velocity=0.55)

    # Hihat 16ths with accents
    hh_pattern = [i * 0.25 for i in range(16)]
    hihats = make_drum_pattern(n, bpm, hh_pattern, hihat_closed, velocity=0.25)
    hh_open = make_drum_pattern(n, bpm, [0.5, 2.5], hihat_open, velocity=0.25)

    # Afrobeat bell pattern (standard 12/8 feel in 4/4)
    bell_pattern = [0, 0.75, 1.5, 2, 3, 3.5]
    bells = make_drum_pattern(n, bpm, bell_pattern, bell_agogo, velocity=0.3)

    # Congas - afrobeat groove
    conga_h_track = make_drum_pattern(n, bpm, [0.5, 1.25, 2.5, 3.25, 3.75], conga_high, velocity=0.4)
    conga_l_track = make_drum_pattern(n, bpm, [0, 1.5, 2, 3.5], conga_low, velocity=0.35)

    # Djembe accents
    djembes = make_drum_pattern(n, bpm, [0, 1.5, 2.75, 3.5], djembe, velocity=0.3)

    # Bass - bouncy major (C major)
    bass_pattern = [
        (0, C3, 0.75), (0.75, C3, 0.25), (1, E3, 0.5), (1.5, G3, 0.5),
        (2, A3, 0.75), (2.75, G3, 0.25), (3, E3, 0.5), (3.5, C3, 0.5),
    ]
    bass = make_bassline(n, bpm, bass_pattern) * 0.65

    # Melody - joyful C major pentatonic
    melody_patterns = [
        [(0, E5, 0.5), (0.5, G5, 0.5), (1, A5, 0.75), (2, G5, 0.5), (2.5, E5, 0.5), (3, D5, 0.75), (3.75, C5, 0.25)],
        [(0, C5, 0.5), (0.5, D5, 0.5), (1, E5, 1), (2, G5, 0.5), (2.5, A5, 0.5), (3, G5, 1)],
        [(0, A5, 0.75), (1, G5, 0.5), (1.5, E5, 0.5), (2, D5, 1), (3, C5, 0.5), (3.5, D5, 0.5)],
        [(0, E5, 1), (1, G5, 0.5), (1.5, E5, 0.5), (2, C5, 1.5), (3.5, D5, 0.5)],
    ]
    mel = make_melody(n, bpm, melody_patterns, brightness=0.4) * 0.45

    # Pad - major chords
    pad_track = np.zeros(n)
    bar_dur = 4 * 60.0 / bpm
    bar_n = int(bar_dur * SAMPLE_RATE)
    chords = [
        [C4, E4, G4],       # C
        [A3, C4, E4],       # Am
        [F3, A3, C4],       # F
        [G3, B3, D4],       # G
    ]
    for bar in range(int(dur / bar_dur) + 1):
        chord = chords[bar % len(chords)]
        pos = bar * bar_n
        for f in chord:
            note = pad_note(f, bar_dur * 0.9)
            place_sound(pad_track, note, pos)
    pad_track *= 0.3

    mix = kicks + kick_ghost + snares + hihats + hh_open + bells + conga_h_track + conga_l_track + djembes + bass + mel + pad_track
    mix = crossfade_loop(normalize(mix))
    return mix

# ============================================================
# 3-6. KITCHEN LAYERS - All 45s, 120 BPM, designed to overlay
# ============================================================
KITCHEN_BPM = 120
KITCHEN_DUR = 45.0

def gen_kitchen_layer0():
    """Layer 0: Minimal percussion base."""
    print("  Generating Music_KitchenLayer0.wav...")
    n = int(SAMPLE_RATE * KITCHEN_DUR)
    bpm = KITCHEN_BPM

    # Very light kick on 1 and 3
    kicks = make_drum_pattern(n, bpm, [0, 2], kick, velocity=0.4)

    # Soft shaker 8ths
    shakers = make_drum_pattern(n, bpm, [i * 0.5 for i in range(8)], shaker, velocity=0.5)

    # Minimal hihat
    hihats = make_drum_pattern(n, bpm, [0.5, 1.5, 2.5, 3.5], hihat_closed, velocity=0.2)

    # Very subtle low drone for warmth
    tt = np.linspace(0, KITCHEN_DUR, n, endpoint=False)
    drone = np.sin(2 * np.pi * C3 * tt) * 0.05
    drone += np.sin(2 * np.pi * G3 * 0.5 * tt) * 0.03

    mix = kicks + shakers + hihats + drone
    mix = crossfade_loop(normalize(mix, 0.6))
    return mix

def gen_kitchen_layer1():
    """Layer 1: +percussion (zone Ok)."""
    print("  Generating Music_KitchenLayer1.wav...")
    n = int(SAMPLE_RATE * KITCHEN_DUR)
    bpm = KITCHEN_BPM

    # Added congas
    conga_h_track = make_drum_pattern(n, bpm, [0.5, 1.25, 2.5, 3.25], conga_high, velocity=0.4)
    conga_l_track = make_drum_pattern(n, bpm, [0, 2, 3.5], conga_low, velocity=0.35)

    # Djembe groove
    djembes = make_drum_pattern(n, bpm, [0, 1, 2.5, 3.75], djembe, velocity=0.35)

    # Snare on 2 and 4
    snares = make_drum_pattern(n, bpm, [1, 3], snare, velocity=0.35)

    # Bell pattern
    bells = make_drum_pattern(n, bpm, [0, 0.75, 1.5, 2, 3, 3.5], bell_agogo, velocity=0.25)

    mix = conga_h_track + conga_l_track + djembes + snares + bells
    mix = crossfade_loop(normalize(mix, 0.55))
    return mix

def gen_kitchen_layer2():
    """Layer 2: +melody (zone Good)."""
    print("  Generating Music_KitchenLayer2.wav...")
    n = int(SAMPLE_RATE * KITCHEN_DUR)
    bpm = KITCHEN_BPM

    # Bass line (C minor)
    bass_pattern = [
        (0, C3, 0.75), (0.75, Eb3, 0.25), (1, G3, 0.5), (1.5, F3, 0.5),
        (2, Eb3, 0.75), (2.75, C3, 0.25), (3, G3, 0.5), (3.5, Bb3, 0.5),
    ]
    bass = make_bassline(n, bpm, bass_pattern) * 0.6

    # Melody - energetic C minor pentatonic
    melody_patterns = [
        [(0, C5, 0.5), (0.5, Eb5, 0.5), (1, G5, 0.75), (2, F5, 0.5), (2.5, Eb5, 0.5), (3, C5, 0.5), (3.5, Bb4, 0.5)],
        [(0, G4, 0.75), (1, Bb4, 0.5), (1.5, C5, 0.5), (2, Eb5, 1), (3, G5, 0.5), (3.5, F5, 0.5)],
        [(0, Eb5, 0.5), (0.5, C5, 0.5), (1, Bb4, 0.75), (2, C5, 0.5), (2.5, Eb5, 0.5), (3, G5, 1)],
        [(0, F5, 0.75), (1, Eb5, 0.5), (1.5, C5, 0.75), (2.5, Bb4, 0.5), (3, C5, 1)],
    ]
    mel = make_melody(n, bpm, melody_patterns, brightness=0.35) * 0.45

    # Light pad chords
    pad_track = np.zeros(n)
    bar_dur = 4 * 60.0 / bpm
    bar_n = int(bar_dur * SAMPLE_RATE)
    chords = [[C4, Eb4, G4], [Eb4, G4, Bb4], [F4, Ab4, C5], [G4, Bb4, D5]]
    for bar in range(int(KITCHEN_DUR / bar_dur) + 1):
        chord = chords[bar % len(chords)]
        pos = bar * bar_n
        for f in chord:
            note = pad_note(f, bar_dur * 0.85)
            place_sound(pad_track, note, pos)
    pad_track *= 0.3

    mix = bass + mel + pad_track
    mix = crossfade_loop(normalize(mix, 0.6))
    return mix

def gen_kitchen_layer3():
    """Layer 3: Full intensity (zone Hot)."""
    print("  Generating Music_KitchenLayer3.wav...")
    n = int(SAMPLE_RATE * KITCHEN_DUR)
    bpm = KITCHEN_BPM
    tt = np.linspace(0, KITCHEN_DUR, n, endpoint=False)

    # Extra kick pattern (more energetic)
    kicks_extra = make_drum_pattern(n, bpm, [0.75, 2.75], kick, velocity=0.35)

    # 16th hihat drive
    hh16 = make_drum_pattern(n, bpm, [i * 0.25 for i in range(16)], hihat_closed, velocity=0.3)
    hh_open_track = make_drum_pattern(n, bpm, [1.5, 3.5], hihat_open, velocity=0.3)

    # Extra snare ghost notes
    snare_ghosts = make_drum_pattern(n, bpm, [0.5, 1.75, 2.5, 3.75], snare, velocity=0.2)

    # High energy melody (octave up, faster)
    melody_hot = [
        [(0, G5, 0.25), (0.25, Bb5, 0.25), (0.5, C5*2, 0.5), (1, Bb5, 0.25), (1.25, G5, 0.5), (2, F5, 0.25), (2.25, Eb5, 0.5), (3, G5, 0.5), (3.5, Bb5, 0.5)],
        [(0, C5*2, 0.5), (0.5, Bb5, 0.25), (0.75, G5, 0.25), (1, F5, 0.5), (1.5, Eb5, 0.5), (2, G5, 0.75), (3, Bb5, 0.5), (3.5, C5*2, 0.5)],
    ]
    mel_hot = make_melody(n, bpm, melody_hot, brightness=0.45) * 0.35

    # Extra bass energy
    bass_pattern = [
        (0, C3, 0.25), (0.25, C3, 0.25), (0.5, Eb3, 0.5), (1, G3, 0.25), (1.25, G3, 0.25), (1.5, F3, 0.5),
        (2, Eb3, 0.25), (2.25, Eb3, 0.25), (2.5, C3, 0.5), (3, Bb3*0.5, 0.5), (3.5, G3, 0.5),
    ]
    bass = make_bassline(n, bpm, bass_pattern) * 0.5

    # Rising intensity pad
    pad_track = np.zeros(n)
    bar_dur = 4 * 60.0 / bpm
    bar_n = int(bar_dur * SAMPLE_RATE)
    for bar in range(int(KITCHEN_DUR / bar_dur) + 1):
        pos = bar * bar_n
        for f in [C4, Eb4, G4, Bb4]:
            note = pad_note(f, bar_dur * 0.9)
            place_sound(pad_track, note, pos)
    pad_track *= 0.2

    mix = kicks_extra + hh16 + hh_open_track + snare_ghosts + mel_hot + bass + pad_track
    mix = crossfade_loop(normalize(mix, 0.65))
    return mix

# ============================================================
# 7. MUSIC_MAMIE_CHALLENGE - Tense, fast, 140 BPM
# ============================================================
def gen_mamie_challenge():
    print("  Generating Music_MamieChallenge.wav...")
    bpm = 140
    dur = 75.0
    n = int(SAMPLE_RATE * dur)

    # Driving kick
    kicks = make_drum_pattern(n, bpm, [0, 1, 2, 3], kick, velocity=0.7)
    kick_ghosts = make_drum_pattern(n, bpm, [0.5, 1.5, 2.5, 3.5], kick, velocity=0.3)

    # Snare on 2 and 4 + ghost
    snares = make_drum_pattern(n, bpm, [1, 3], snare, velocity=0.6)
    snare_ghosts = make_drum_pattern(n, bpm, [0.75, 2.75], snare, velocity=0.25)

    # Fast hihats
    hh16 = make_drum_pattern(n, bpm, [i * 0.25 for i in range(16)], hihat_closed, velocity=0.3)
    hh_open_track = make_drum_pattern(n, bpm, [1.5, 3.5], hihat_open, velocity=0.3)

    # Intense bell pattern
    bells = make_drum_pattern(n, bpm, [0, 0.5, 1.5, 2, 3, 3.5], bell_agogo, velocity=0.3)

    # Djembe drive
    djembes = make_drum_pattern(n, bpm, [0, 0.75, 1.5, 2, 2.75, 3.5], djembe, velocity=0.4)

    # Tense bass (C minor, driving)
    bass_pattern = [
        (0, C3, 0.25), (0.25, C3, 0.25), (0.5, Eb3, 0.5),
        (1, G3, 0.25), (1.25, F3, 0.25), (1.5, Eb3, 0.5),
        (2, C3, 0.25), (2.25, C3, 0.25), (2.5, Bb3*0.5, 0.5),
        (3, Ab3, 0.25), (3.25, G3, 0.25), (3.5, F3, 0.5),
    ]
    bass = make_bassline(n, bpm, bass_pattern) * 0.6

    # Urgent melody (minor, chromatic tension)
    melody_patterns = [
        [(0, C5, 0.25), (0.25, Eb5, 0.25), (0.5, F5, 0.5), (1, G5, 0.25), (1.25, Ab5, 0.5), (2, G5, 0.5), (2.5, F5, 0.25), (2.75, Eb5, 0.25), (3, C5, 0.5), (3.5, Bb4, 0.5)],
        [(0, Ab5, 0.5), (0.5, G5, 0.25), (0.75, F5, 0.25), (1, Eb5, 0.5), (1.5, F5, 0.5), (2, G5, 1), (3, Ab5, 0.5), (3.5, G5, 0.5)],
        [(0, Eb5, 0.5), (0.5, F5, 0.5), (1, G5, 0.25), (1.25, Ab5, 0.25), (1.5, Bb5, 0.5), (2, Ab5, 0.5), (2.5, G5, 0.5), (3, F5, 0.5), (3.5, Eb5, 0.5)],
        [(0, C5, 0.5), (0.5, Eb5, 0.5), (1, G5, 1), (2, F5, 0.5), (2.5, Eb5, 0.5), (3, C5, 1)],
    ]
    mel = make_melody(n, bpm, melody_patterns, brightness=0.4) * 0.4

    # Tense pad
    pad_track = np.zeros(n)
    bar_dur = 4 * 60.0 / bpm
    bar_n = int(bar_dur * SAMPLE_RATE)
    chords = [
        [C4, Eb4, G4],     # Cm
        [Ab3, C4, Eb4],    # Ab
        [Bb3, D4, F4],     # Bb
        [G3, Bb3, D4],     # Gm
    ]
    for bar in range(int(dur / bar_dur) + 1):
        chord = chords[bar % len(chords)]
        pos = bar * bar_n
        for f in chord:
            note = pad_note(f, bar_dur * 0.9)
            place_sound(pad_track, note, pos)
    pad_track *= 0.25

    mix = kicks + kick_ghosts + snares + snare_ghosts + hh16 + hh_open_track + bells + djembes + bass + mel + pad_track
    mix = crossfade_loop(normalize(mix))
    return mix

# ============================================================
# 8. VICTORY STINGER - 4s, celebratory
# ============================================================
def gen_victory_stinger():
    print("  Generating Music_VictoryStinger.wav...")
    dur = 4.0
    n = int(SAMPLE_RATE * dur)
    signal = np.zeros(n)
    bpm = 130

    # Kick hits
    for beat_pos in [0, 0.5, 1]:
        pos = beat_to_samples(beat_pos, bpm)
        place_sound(signal, kick() * 0.6, pos)

    # Snare flourish
    place_sound(signal, snare() * 0.5, beat_to_samples(1, bpm))
    place_sound(signal, snare() * 0.6, beat_to_samples(1.5, bpm))

    # Ascending fanfare (C major -> octave C)
    fanfare_notes = [
        (0, C5, 0.3), (0.3, E5, 0.3), (0.6, G5, 0.4),
        (1.0, C5*2, 0.8),
    ]
    tt_full = np.linspace(0, dur, n, endpoint=False)
    for start_s, freq, note_dur in fanfare_notes:
        start = int(start_s * SAMPLE_RATE)
        nn = int(note_dur * SAMPLE_RATE)
        note_t = np.linspace(0, note_dur, nn, endpoint=False)
        note = np.sin(2 * np.pi * freq * note_t) * 0.4
        note += np.sin(2 * np.pi * freq * 2 * note_t) * 0.15
        note += np.sin(2 * np.pi * freq * 3 * note_t) * 0.05
        env = np.exp(-note_t * 2)
        att = int(0.01 * SAMPLE_RATE)
        env[:att] = np.linspace(0, 1, att) * env[:att]
        note *= env
        place_sound(signal, note, start)

    # Final sustained major chord
    chord_start = int(1.2 * SAMPLE_RATE)
    chord_dur = 2.5
    chord_n = int(chord_dur * SAMPLE_RATE)
    chord_t = np.linspace(0, chord_dur, chord_n, endpoint=False)
    chord = np.zeros(chord_n)
    for f in [C5, E5, G5, C5*2]:
        chord += np.sin(2 * np.pi * f * chord_t) * 0.2
        chord += np.sin(2 * np.pi * f * 2 * chord_t) * 0.05
    chord *= np.exp(-chord_t * 1.2)
    # Shimmer
    shimmer = np.random.uniform(-1, 1, chord_n)
    fft = np.fft.rfft(shimmer)
    freqs = np.fft.rfftfreq(chord_n, 1.0/SAMPLE_RATE)
    mask = (freqs >= 4000) & (freqs <= 12000)
    fft[~mask] *= 0.01
    shimmer = np.fft.irfft(fft, n=chord_n) * 0.08 * np.exp(-chord_t * 2)
    chord += shimmer
    place_sound(signal, chord, chord_start)

    # Fade out last 0.5s
    fade_n = int(0.5 * SAMPLE_RATE)
    signal[-fade_n:] *= np.linspace(1, 0, fade_n)

    return normalize(signal)

# ============================================================
# 9. DEFEAT STINGER - 4s, gentle disappointment
# ============================================================
def gen_defeat_stinger():
    print("  Generating Music_DefeatStinger.wav...")
    dur = 4.0
    n = int(SAMPLE_RATE * dur)
    signal = np.zeros(n)

    # Descending minor notes
    defeat_notes = [
        (0, G4, 0.6), (0.5, F4, 0.6), (1.0, Eb4, 0.8), (1.8, C4, 1.5),
    ]
    for start_s, freq, note_dur in defeat_notes:
        start = int(start_s * SAMPLE_RATE)
        nn = int(note_dur * SAMPLE_RATE)
        note_t = np.linspace(0, note_dur, nn, endpoint=False)
        note = np.sin(2 * np.pi * freq * note_t) * 0.35
        note += np.sin(2 * np.pi * freq * 2 * note_t) * 0.1
        # Sad: slow attack, gentle decay
        env = np.ones(nn)
        att = int(0.05 * SAMPLE_RATE)
        env[:att] = np.linspace(0, 1, att)
        env *= np.exp(-note_t * 1.5)
        note *= env
        place_sound(signal, note, start)

    # Minor chord sustain
    chord_start = int(2.0 * SAMPLE_RATE)
    chord_dur = 1.8
    chord_n = int(chord_dur * SAMPLE_RATE)
    chord_t = np.linspace(0, chord_dur, chord_n, endpoint=False)
    chord = np.zeros(chord_n)
    for f in [C4, Eb4, G4]:  # Cm
        chord += np.sin(2 * np.pi * f * chord_t) * 0.2
    att = int(0.1 * SAMPLE_RATE)
    chord_env = np.ones(chord_n)
    chord_env[:att] = np.linspace(0, 1, att)
    chord_env *= np.exp(-chord_t * 1.0)
    chord *= chord_env
    place_sound(signal, chord, chord_start)

    # Soft bass drop
    bass_start = int(1.0 * SAMPLE_RATE)
    bass_dur = 2.0
    bass_n = int(bass_dur * SAMPLE_RATE)
    bass_t = np.linspace(0, bass_dur, bass_n, endpoint=False)
    bass_sig = np.sin(2 * np.pi * C3 * bass_t) * 0.2 * np.exp(-bass_t * 1.5)
    place_sound(signal, bass_sig, bass_start)

    # Fade out
    fade_n = int(0.8 * SAMPLE_RATE)
    signal[-fade_n:] *= np.linspace(1, 0, fade_n)

    return normalize(signal, 0.75)

# ============================================================
# MAIN
# ============================================================
if __name__ == "__main__":
    print("=== Mamie Cuisine Music Generator ===\n")

    generators = [
        ("Music_Menu.wav", gen_music_menu),
        ("Music_Market.wav", gen_music_market),
        ("Music_KitchenLayer0.wav", gen_kitchen_layer0),
        ("Music_KitchenLayer1.wav", gen_kitchen_layer1),
        ("Music_KitchenLayer2.wav", gen_kitchen_layer2),
        ("Music_KitchenLayer3.wav", gen_kitchen_layer3),
        ("Music_MamieChallenge.wav", gen_mamie_challenge),
        ("Music_VictoryStinger.wav", gen_victory_stinger),
        ("Music_DefeatStinger.wav", gen_defeat_stinger),
    ]

    for filename, gen_func in generators:
        try:
            samples = gen_func()
            save_wav(filename, samples)
        except Exception as e:
            import traceback
            print(f"  FAIL: {filename}")
            traceback.print_exc()

    print(f"\nDone! {len(generators)} music files generated in {OUTPUT_DIR}")
