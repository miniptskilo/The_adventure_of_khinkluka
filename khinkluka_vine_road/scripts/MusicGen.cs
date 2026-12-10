using Godot;
using System;
using System.Collections.Generic;

// Placeholder background music generated in code.
// Used only when no real file exists in assets/music/ for that level.
public static class MusicGen
{
	const int Rate = 22050;
	static readonly Dictionary<string, float[]> bufs = new();
	static readonly Dictionary<string, AudioStreamWav> wavs = new();
	static readonly object gate = new();
	static Random rng = new Random(7);

	static readonly string[] Names = { "kakheti_garekakhuri", "svaneti_shina_vorgili", "abkhazia_gandagana", "caucasus_boss" };

	// Can be run on a background thread (only touches plain arrays).
	public static void Prewarm()
	{
		foreach (var n in Names)
			Buffer(n);
	}

	static float[] Buffer(string name)
	{
		lock (gate)
		{
			if (bufs.TryGetValue(name, out var b))
				return b;
			switch (name)
			{
				case "kakheti_garekakhuri": b = Kakheti(); break;
				case "svaneti_shina_vorgili": b = Svaneti(); break;
				case "abkhazia_gandagana": b = Abkhazia(); break;
				case "caucasus_boss": b = Boss(); break;
				default: return null;
			}
			bufs[name] = b;
			return b;
		}
	}

	// Call on the main thread.
	public static AudioStreamWav Get(string name)
	{
		if (wavs.TryGetValue(name, out var w))
			return w;
		var b = Buffer(name);
		if (b == null)
			return null;
		float peak = 0.001f;
		foreach (var v in b)
			peak = Math.Max(peak, Math.Abs(v));
		float g = 0.6f / peak;
		var bytes = new byte[b.Length * 2];
		for (int i = 0; i < b.Length; i++)
		{
			short s = (short)(Mathf.Clamp(b[i] * g, -1f, 1f) * 32000f);
			bytes[i * 2] = (byte)(s & 0xff);
			bytes[i * 2 + 1] = (byte)((s >> 8) & 0xff);
		}
		w = new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			MixRate = Rate,
			Stereo = false,
			Data = bytes,
			LoopMode = AudioStreamWav.LoopModeEnum.Forward,
			LoopBegin = 0,
			LoopEnd = b.Length
		};
		wavs[name] = w;
		return w;
	}

	// ---------- synth helpers ----------

	static float Hz(float semi) => 146.83f * (float)Math.Pow(2.0, semi / 12.0); // 0 = D3

	static readonly float[] Voice = { 1f, 0.45f, 0.2f, 0.08f };
	static readonly float[] Choir = { 1f, 0.5f, 0.25f, 0.1f };
	static readonly float[] Dark = { 1f, 0.6f, 0.35f, 0.2f, 0.1f };
	static readonly float[] Reed = { 1f, 0.5f, 0.33f, 0.25f, 0.2f, 0.16f };

	// Notes wrap around the end of the buffer so the loop is seamless.
	static void Tone(float[] b, float start, float dur, float hz, float vol, float[] harm, float vib, float attack, float release)
	{
		int i0 = (int)(start * Rate);
		int n = (int)((dur + release) * Rate);
		double ph = 0;
		for (int i = 0; i < n; i++)
		{
			float t = (float)i / Rate;
			double f = hz * (1.0 + vib * Math.Sin(2.0 * Math.PI * 5.5 * t));
			ph += 2.0 * Math.PI * f / Rate;
			float s = 0f;
			for (int h = 0; h < harm.Length; h++)
				s += harm[h] * (float)Math.Sin(ph * (h + 1));
			float env = Math.Min(1f, t / attack);
			if (t > dur)
				env *= Math.Max(0f, 1f - (t - dur) / release);
			b[(i0 + i) % b.Length] += s * env * vol;
		}
	}

	static void Thump(float[] b, float start, float vol)
	{
		int i0 = (int)(start * Rate);
		int n = (int)(0.2f * Rate);
		double ph = 0;
		for (int i = 0; i < n; i++)
		{
			float t = (float)i / n;
			ph += 2.0 * Math.PI * (120f - 70f * t) / Rate;
			b[(i0 + i) % b.Length] += (float)Math.Sin(ph) * (1f - t) * (1f - t) * vol;
		}
	}

	static void Tick(float[] b, float start, float vol)
	{
		int i0 = (int)(start * Rate);
		int n = (int)(0.05f * Rate);
		for (int i = 0; i < n; i++)
		{
			float t = (float)i / n;
			float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
			b[(i0 + i) % b.Length] += noise * (1f - t) * (1f - t) * vol;
		}
	}

	// ---------- tracks ----------

	// Kakheti: cheerful, bouncy feast tune in D major with an oom-pah bass
	static float[] Kakheti()
	{
		float bt = 60f / 112f;
		var b = new float[(int)(32 * bt * Rate)];
		var mel = new (float s, float d)[]
		{
			(14,1),(16,1),(19,1),(16,1),   (14,1),(12,0.5f),(14,0.5f),(16,2),
			(17,1),(19,1),(21,1),(19,1),   (16,2),(14,2),
			(14,1),(16,1),(19,1),(21,1),   (23,1),(21,1),(19,2),
			(17,1),(16,1),(14,1),(16,1),   (14,1),(12,0.5f),(14,0.5f),(12,2)
		};
		float t = 0f;
		foreach (var (s, d) in mel)
		{
			Tone(b, t, d * bt * 0.92f, Hz(s), 0.12f, Voice, 0.004f, 0.03f, 0.15f);
			float low = s >= 23f ? s - 7f : s - 5f;
			Tone(b, t, d * bt * 0.92f, Hz(low), 0.09f, Voice, 0.004f, 0.04f, 0.15f);
			t += d * bt;
		}
		// sustained bass drone (the "bani" voice of Georgian three-part singing)
		Tone(b, 0f, 32 * bt, Hz(-12), 0.06f, Choir, 0f, 0.5f, 0.1f);
		float[] roots = { 0, 0, 5, 0, 0, 7, 5, 0 };
		for (int bar = 0; bar < 8; bar++)
		{
			for (int k = 0; k < 4; k++)
			{
				float semi = roots[bar] - 12f + (k % 2 == 0 ? 0f : 7f);
				Tone(b, (bar * 4 + k) * bt, 0.18f, Hz(semi), 0.10f, Voice, 0f, 0.005f, 0.1f);
			}
			Thump(b, bar * 4 * bt, 0.28f);
			Thump(b, (bar * 4 + 2) * bt, 0.2f);
			Tick(b, (bar * 4 + 1) * bt, 0.08f);
			Tick(b, (bar * 4 + 3) * bt, 0.08f);
		}
		return b;
	}

	// Svaneti: strong, heroic mountain-choir march (major-ish, lower register)
	static float[] Svaneti()
	{
		float bt = 60f / 116f;
		var b = new float[(int)(32 * bt * Rate)];
		var mel = new (float s, float d)[]
		{
			(7,1),(7,0.5f),(9,0.5f),(12,1),(9,1),     (7,2),(4,1),(7,1),
			(9,1),(9,0.5f),(12,0.5f),(14,1),(12,1),   (9,2),(7,2),
			(12,1),(12,0.5f),(14,0.5f),(16,1),(14,1), (12,2),(9,1),(10,1),
			(9,1),(7,1),(4,1),(7,1),                   (4,1),(2,1),(0,2)
		};
		float t = 0f;
		foreach (var (s, d) in mel)
		{
			Tone(b, t, d * bt * 0.92f, Hz(s), 0.12f, Choir, 0.004f, 0.04f, 0.15f);
			Tone(b, t, d * bt * 0.92f, Hz(s - 5f), 0.10f, Choir, 0.004f, 0.05f, 0.15f);
			t += d * bt;
		}
		Tone(b, 0f, 32 * bt, Hz(-12), 0.08f, Choir, 0.0f, 0.5f, 0.1f);
		for (int bar = 0; bar < 8; bar++)
		{
			Thump(b, bar * 4 * bt, 0.32f);
			Thump(b, (bar * 4 + 2) * bt, 0.26f);
			Tick(b, (bar * 4 + 1) * bt, 0.12f);
			Tick(b, (bar * 4 + 3) * bt, 0.12f);
		}
		return b;
	}

	// Abkhazia: fast 6/8 dance with bright reed tone and drum
	static float[] Abkhazia()
	{
		float u = 0.2f;
		var b = new float[(int)(16 * 6 * u * Rate)];
		var motifs = new (float s, float d)[][]
		{
			new (float, float)[] { (12,1),(14,1),(16,1),(14,1),(12,2) },
			new (float, float)[] { (14,1),(16,1),(17,1),(16,1),(14,2) },
			new (float, float)[] { (17,1),(16,1),(14,1),(12,1),(10,1),(12,1) },
			new (float, float)[] { (12,3),(7,1),(9,1),(10,1) }
		};
		int[] order = { 0, 1, 0, 2, 0, 1, 2, 3, 1, 2, 1, 2, 0, 1, 2, 3 };
		for (int bar = 0; bar < 16; bar++)
		{
			float t = bar * 6 * u;
			foreach (var (s, d) in motifs[order[bar]])
			{
				Tone(b, t, d * u * 0.9f, Hz(s), 0.10f, Reed, 0f, 0.01f, 0.05f);
				Tone(b, t, d * u * 0.9f, Hz(s - 4f), 0.05f, Reed, 0f, 0.01f, 0.05f);
				t += d * u;
			}
			Thump(b, bar * 6 * u, 0.4f);
			Thump(b, (bar * 6 + 3) * u, 0.3f);
			foreach (int tk in new[] { 1, 2, 4, 5 })
				Tick(b, (bar * 6 + tk) * u, 0.07f);
		}
		Tone(b, 0f, 16 * 6 * u, Hz(-12), 0.06f, Reed, 0f, 0.3f, 0.1f);
		Tone(b, 0f, 16 * 6 * u, Hz(-5), 0.04f, Reed, 0f, 0.3f, 0.1f);
		return b;
	}

	// Boss: tense minor ostinato
	static float[] Boss()
	{
		float u = 0.15f;
		var b = new float[(int)(16 * 8 * u * Rate)];
		Tone(b, 0f, 16 * 8 * u, Hz(-17), 0.05f, Dark, 0f, 0.3f, 0.1f); // deep drone under the ostinato
		float[] bass = { 0, 0, 0, 3, 0, 0, 5, 3 };
		float[] mel = { 12, 15, 14, 11, 12, 15, 17, 18, 17, 15, 14, 12, 11, 12, 14, 15 };
		for (int bar = 0; bar < 16; bar++)
		{
			for (int k = 0; k < 8; k++)
				Tone(b, (bar * 8 + k) * u, u * 0.8f, Hz(bass[k] - 12f), 0.09f, Dark, 0f, 0.01f, 0.04f);
			Tone(b, bar * 8 * u, 7f * u, Hz(mel[bar]), 0.08f, Reed, 0.006f, 0.05f, 0.15f);
			Thump(b, bar * 8 * u, 0.4f);
			Thump(b, (bar * 8 + 4) * u, 0.3f);
			Tick(b, (bar * 8 + 2) * u, 0.08f);
			Tick(b, (bar * 8 + 6) * u, 0.08f);
		}
		return b;
	}
}
