"""Generates sound-effect candidates with Stable Audio Open (the model in ~/StableAudio, run locally on the Mac).

Each sound gets several candidates in MetroSort-Media/Ses/adaylar/<name>-<n>.wav: mono 44.1 kHz 16-bit, silence
trimmed, peak at -1 dBFS. The user picks one; media_import.py then copies the chosen file into the game.

Run with the separate environment that has stable-audio-tools:
    ~/StableAudio/env/.venv/bin/python Tools/audio/gen_sfx.py [name ...]
"""
import json
import os
import sys

import numpy as np
import torch
from scipy.io import wavfile
from stable_audio_tools.inference.generation import generate_diffusion_cond
from stable_audio_tools.models.factory import create_model_from_config
from stable_audio_tools.models.utils import load_ckpt_state_dict

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "MetroSort-Media", "Ses", "adaylar")
MODEL = os.path.expanduser("~/StableAudio")
STYLE = "cute toy-like casual mobile puzzle game sound effect, bright, clean, playful, no music, no voice"
CANDIDATES = 4

# name: (seconds, prompt)
SOUNDS = {
    "level-intro": (1.2, "quick airy whoosh followed by a small sparkling bell chime, level title banner drops in"),
    "hard-level": (1.4, "short dramatic taiko drum hit with a low brass stab, tense but cute, warning sting"),
    "heart-break": (1.0, "small glass heart cracking and breaking with a soft sad descending pop"),
    "undo": (0.7, "quick cartoon rewind zip, tape rewinding swoosh going backwards"),
    "shuffle": (0.9, "playful swirling shuffle, cards fluttering and swishing around in a circle"),
    "hint": (0.8, "magical sparkle twinkle with a bright ding, idea light bulb turning on"),
    "platform-add": (0.8, "wooden toy platform popping into place with a soft thunk and a sparkle"),
    "map-page": (0.7, "soft paper map page flip with a light swoosh"),
    "offer-fanfare": (1.6, "short premium celebratory fanfare with shimmering bells and a soft brass flourish, special offer reveal"),
    "purchase": (1.0, "cheerful cash register ka-ching with jingling coins and sparkles"),
}


def load():
    cfg = json.load(open(os.path.join(MODEL, "model_config.json")))
    model = create_model_from_config(cfg)
    model.load_state_dict(load_ckpt_state_dict(os.path.join(MODEL, "model.safetensors")))
    return model, cfg


def finish(audio, sr, seconds):
    """Mono, trimmed (silence under -45 dB at both ends), at most the wanted length plus a short tail, peak -1 dBFS."""
    mono = audio.mean(0)
    env = np.abs(mono)
    loud = np.nonzero(env > env.max() * 10 ** (-45 / 20))[0]
    if len(loud):
        mono = mono[max(0, loud[0] - int(0.005 * sr)): loud[-1] + int(0.02 * sr)]
    mono = mono[: int((seconds + 0.3) * sr)]
    fade = min(len(mono), int(0.03 * sr))
    mono[-fade:] *= np.linspace(1, 0, fade)
    mono = mono / max(np.abs(mono).max(), 1e-6) * 10 ** (-1 / 20)
    if sr != 44100:
        n = int(len(mono) * 44100 / sr)
        mono = np.interp(np.linspace(0, len(mono) - 1, n), np.arange(len(mono)), mono)
    return (mono * 32767).astype(np.int16)


def main():
    names = sys.argv[1:] or list(SOUNDS)
    device = "mps" if torch.backends.mps.is_available() else "cpu"
    model, cfg = load()
    model = model.to(device)
    sr = cfg["sample_rate"]
    os.makedirs(OUT, exist_ok=True)
    for name in names:
        seconds, prompt = SOUNDS[name]
        for k in range(1, CANDIDATES + 1):
            cond = [{"prompt": prompt + ", " + STYLE, "seconds_start": 0, "seconds_total": max(seconds, 1.0)}]
            # The local model is Stable Audio Open Small (a rectified-flow denoiser): 8 ping-pong steps, no CFG.
            audio = generate_diffusion_cond(model, steps=8, cfg_scale=1.0, conditioning=cond,
                                            sample_size=cfg["sample_size"], sampler_type="pingpong",
                                            device=device, seed=1000 * k + 7)
            wav = finish(audio[0].float().cpu().numpy(), sr, seconds)
            path = os.path.join(OUT, "%s-%d.wav" % (name, k))
            wavfile.write(path, 44100, wav)
            print("wrote", path, "%.2fs" % (len(wav) / 44100.0), flush=True)


main()
