"""Create six original electronic drum sounds from oscillators and seeded noise.

No source recordings, third-party presets or sample packs are read.
Requires numpy/scipy/soundfile; writes stereo PCM16 at 48 kHz.
"""
import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt

RATE = 48000


def filtered_noise(rng, count, cutoff, kind):
    noise = rng.standard_normal(count)
    return sosfilt(butter(2, cutoff, kind, fs=RATE, output="sos"), noise)


def drum(name, seconds, seed):
    rng = np.random.default_rng(seed)
    t = np.arange(round(seconds * RATE)) / RATE
    if name == "e_kick":
        # Fast pitch fall, longer sine body, a short original noise attack.
        freq = 48 + 112 * np.exp(-t / .015) + 14 * np.exp(-t / .065)
        phase = 2 * np.pi * np.cumsum(freq) / RATE
        body = np.sin(phase) * np.exp(-t / .085)
        x = np.tanh(1.5 * body) + .10 * filtered_noise(rng, len(t), 2500, "highpass") * np.exp(-t / .003)
    elif name == "e_snare":
        body = (.50 * np.sin(2*np.pi*182*t) + .24 * np.sin(2*np.pi*331*t)) * np.exp(-t/.037)
        wire = filtered_noise(rng, len(t), [1200, 10500], "bandpass")
        x = body + .72 * wire * np.exp(-t/.047)
    elif name in ("e_hat", "e_open"):
        decay = .020 if name == "e_hat" else .110
        metal = sum(np.sign(np.sin(2*np.pi*f*t)) for f in (347, 521, 787, 1129, 1643, 2381)) / 6
        metal = sosfilt(butter(2, 6500, "highpass", fs=RATE, output="sos"), metal)
        noise = filtered_noise(rng, len(t), [5500, 15000], "bandpass")
        x = (.68*noise + .32*metal) * np.exp(-t/decay)
    elif name == "e_perc":
        # Two inharmonic resonances form a short rim-like pulse.
        x = (.7*np.sin(2*np.pi*790*t) + .4*np.sin(2*np.pi*1231*t)) * np.exp(-t/.018)
        x += .15*filtered_noise(rng, len(t), 1700, "highpass") * np.exp(-t/.006)
    elif name == "e_lowperc":
        noise = filtered_noise(rng, len(t), [800, 8500], "bandpass")
        envelope = np.zeros_like(t)
        for onset, level in ((0, 1), (.008, .8), (.016, .65)):
            envelope += np.where(t >= onset, level*np.exp(-np.maximum(t-onset, 0)/.006), 0)
        envelope += .35*np.exp(-t/.050)
        x = noise*envelope
    else:
        raise ValueError(name)
    # Sub-millisecond onset smoothing and a silent tail prevent file-edge clicks.
    x *= np.minimum(t/.00015, 1)
    fade = min(len(x), round(.010*RATE))
    x[-fade:] *= np.linspace(1, 0, fade)
    return x


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    specs = [("e_kick", .5, .78), ("e_snare", .38, .62),
             ("e_hat", .13, .27), ("e_open", .7, .30),
             ("e_perc", .16, .40), ("e_lowperc", .38, .42)]
    generator_hash = hashlib.sha256(Path(__file__).read_bytes()).hexdigest()
    records = []
    for index, (name, seconds, peak) in enumerate(specs):
        seed = 10600 + index
        x = drum(name, seconds, seed)
        x *= peak / np.max(np.abs(x))
        path = args.output / (name + ".wav")
        sf.write(path, np.column_stack((x, x)), RATE, subtype="PCM_16")
        records.append(dict(id=name, source_kind="original_synthesis",
                            source="tools/synthesize_electronic.py", seed=seed,
                            generator_sha256=generator_hash, retained_seconds=seconds,
                            peak=peak, asset_sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
    (args.output / "electronic_sources.json").write_text(json.dumps(records, indent=2)+"\n", encoding="utf-8")
    print(json.dumps({"created": len(records), "output": str(args.output), "third_party_recordings": 0}))


if __name__ == "__main__":
    main()
