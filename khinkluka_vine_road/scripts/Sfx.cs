using Godot;
using System;
using System.Collections.Generic;

// Small procedurally generated sound effects (no audio files needed).
public static class Sfx
{
	const int Rate = 22050;
	static readonly Dictionary<string, AudioStreamWav> cache = new();

	public static AudioStreamWav Get(string name)
	{
		if (cache.TryGetValue(name, out var s))
			return s;
		s = Build(name);
		cache[name] = s;
		return s;
	}

	static AudioStreamWav Build(string name)
	{
		switch (name)
		{
			case "vineleaf": return Make(Note(560f, 880f, 0.09f, 0.5f));
			case "grapes":      return Make(Note(700f, 700f, 0.07f, 0.45f), Note(960f, 960f, 0.1f, 0.45f));
			case "qvevri":      return Make(Note(520f, 520f, 0.09f, 0.5f), Note(660f, 660f, 0.09f, 0.5f), Note(880f, 880f, 0.18f, 0.5f));
			case "supra":       return Make(Note(440f, 1100f, 0.25f, 0.45f), Note(1320f, 1320f, 0.15f, 0.35f));
			case "hurt":        return Make(Note(330f, 80f, 0.32f, 0.55f, square: true));
			case "block":       return Make(Note(1300f, 700f, 0.07f, 0.4f, square: true));
			case "start":       return Make(Note(523f, 523f, 0.09f, 0.45f), Note(784f, 784f, 0.16f, 0.45f));
			case "complete":    return Make(Note(523f, 523f, 0.11f, 0.5f), Note(659f, 659f, 0.11f, 0.5f), Note(784f, 784f, 0.11f, 0.5f), Note(1047f, 1047f, 0.3f, 0.5f));
			case "fail":        return Make(Note(392f, 392f, 0.16f, 0.5f), Note(330f, 330f, 0.16f, 0.5f), Note(262f, 262f, 0.3f, 0.5f));
			case "gameover":    return Make(Note(392f, 392f, 0.2f, 0.5f), Note(330f, 330f, 0.2f, 0.5f), Note(262f, 262f, 0.2f, 0.5f), Note(196f, 196f, 0.45f, 0.5f));
			case "win":         return Make(Note(523f, 523f, 0.12f, 0.5f), Note(659f, 659f, 0.12f, 0.5f), Note(784f, 784f, 0.12f, 0.5f), Note(1047f, 1047f, 0.12f, 0.5f), Note(784f, 784f, 0.1f, 0.5f), Note(1047f, 1047f, 0.5f, 0.5f));
			case "warning":     return Make(Note(880f, 880f, 0.08f, 0.35f, square: true), Note(0f, 0f, 0.04f, 0f), Note(880f, 880f, 0.08f, 0.35f, square: true));
			case "roar":        return Make(Note(180f, 60f, 0.5f, 0.5f, square: true));
			case "bosshit":     return Make(Note(300f, 90f, 0.12f, 0.55f, square: true));
			case "bossdown":    return Make(Note(500f, 300f, 0.15f, 0.45f), Note(380f, 200f, 0.15f, 0.45f), Note(260f, 100f, 0.45f, 0.45f));
			case "storm":       return Make(Note(200f, 120f, 0.35f, 0.4f, square: true));
			default:            return Make(Note(600f, 600f, 0.05f, 0.3f));
		}
	}

	static float[] Note(float f0, float f1, float dur, float vol, bool square = false)
	{
		int n = (int)(dur * Rate);
		var data = new float[n];
		double phase = 0;
		for (int i = 0; i < n; i++)
		{
			float t = (float)i / n;
			float f = Mathf.Lerp(f0, f1, t);
			phase += 2.0 * Math.PI * f / Rate;
			float w = (float)Math.Sin(phase);
			if (square)
				w = Math.Sign(w) * 0.6f + w * 0.4f;
			float attack = Mathf.Min(1f, i / (Rate * 0.004f));
			float env = attack * (1f - t) * (1f - t * 0.3f);
			data[i] = f <= 0f ? 0f : w * env * vol;
		}
		return data;
	}

	static AudioStreamWav Make(params float[][] parts)
	{
		var all = new List<float>();
		foreach (var p in parts)
			all.AddRange(p);
		var bytes = new byte[all.Count * 2];
		for (int i = 0; i < all.Count; i++)
		{
			short v = (short)(Mathf.Clamp(all[i], -1f, 1f) * 32000f);
			bytes[i * 2] = (byte)(v & 0xff);
			bytes[i * 2 + 1] = (byte)((v >> 8) & 0xff);
		}
		return new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			MixRate = Rate,
			Stereo = false,
			Data = bytes
		};
	}
}
