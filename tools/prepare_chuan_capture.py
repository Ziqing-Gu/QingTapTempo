"""Prepare CHUAN's rendered stereo preset output, never individual microphones.

Input is a host-rendered WAV plus capture-plan.json. Only trim silence, apply
one stereo-linked gain, and fade the last 20 ms; preserve the preset mic mix.
"""
import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
import soundfile as sf


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    p = argparse.ArgumentParser()
    p.add_argument("capture", type=Path)
    p.add_argument("plan", type=Path)
    p.add_argument("output", type=Path)
    args = p.parse_args()
    record = json.loads(args.plan.read_text(encoding="utf-8"))
    audio, rate = sf.read(args.capture, always_2d=True)
    assert rate == 48000 and audio.shape[1] == 2
    assert np.max(np.abs(audio)) < .98, "Capture clipped before preparation"
    args.output.mkdir(parents=True, exist_ok=True)
    sources = []
    for spec in record["plan"]:
        begin = round((spec["start_seconds"] - .05) * rate)
        end = min(len(audio), round((spec["start_seconds"] + 5.8) * rate))
        x = audio[begin:end].copy()
        peak = np.max(np.abs(x))
        assert peak > .0001, "Silent or missing preset output"
        activity = np.flatnonzero(np.max(np.abs(x), axis=1) > peak * .0002)
        first = max(0, activity[0] - round(.001 * rate))
        last = min(len(x), activity[-1] + round(.08 * rate))
        x = x[first:last]
        x *= spec["peak"] / np.max(np.abs(x))
        count = min(len(x), round(.02 * rate))
        x[-count:] *= np.linspace(1, 0, count)[:, None]
        file = args.output / (spec["id"] + ".wav")
        sf.write(file, x, rate, subtype="PCM_16")
        sources.append(dict(id=spec["id"], source_kind="user_owned_kontakt_preset_render",
            source=record["preset"], source_sha256=record["preset_sha256"],
            rights_basis="User states CHUAN drum recordings were made by their studio",
            host=record["host"], preset_controls_changed=False,
            capture_sha256=digest(args.capture), note=spec["pitch"], velocity=spec["velocity"],
            onset_offset_ms=round((first/rate-.05)*1000,3),
            retained_seconds=len(x)/rate, peak=spec["peak"],
            processing="Silence trim, stereo-linked gain and 20 ms end fade only",
            asset_sha256=digest(file)))
    (args.output / "acoustic_sources.json").write_text(json.dumps(sources,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    print(json.dumps([dict(id=s["id"],seconds=round(s["retained_seconds"],3)) for s in sources]))


if __name__ == "__main__":
    main()
