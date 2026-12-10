using Godot;
using System;

// Decoration for the walking strip at the bottom of the screen (y 650..720), one look per level:
// 0 Kakheti = meadow with flowers, 1 Svaneti = rocky rubble and mounds, 2 Abkhazia = beach with a foam wash,
// 3 Caucasus = dark rock with glowing cracks. Drawn in front of the plain ground colour, behind items and the player.
public partial class GroundArt : Node2D
{
	const float W = 1280f;
	const float Top = 650f;
	const float H = 720f;

	public int Level;
	float t;

	public override void _Process(double delta)
	{
		if (!IsVisibleInTree())
			return;
		t += (float)delta;
		QueueRedraw();
	}

	// deterministic pseudo random 0..1
	static float R(int i, int salt)
	{
		float v = Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f;
		return v - Mathf.Floor(v);
	}

	static Color Shade(Color c, float k) => new Color(Mathf.Clamp(c.R * k, 0f, 1f), Mathf.Clamp(c.G * k, 0f, 1f), Mathf.Clamp(c.B * k, 0f, 1f), c.A);

	public override void _Draw()
	{
		switch (Level)
		{
			case 0: DrawKakheti(); break;
			case 1: DrawSvaneti(); break;
			case 2: DrawAbkhazia(); break;
			default: DrawCaucasus(); break;
		}
	}

	// ---------- shared pieces ----------

	void Stone(float x, float y, float w, float h, Color c)
	{
		var pts = new Vector2[8];
		for (int i = 0; i < 8; i++)
		{
			float a = i / 8f * Mathf.Tau;
			float k = 0.85f + 0.15f * R((int)(x * 3f + y), i);
			pts[i] = new Vector2(x + Mathf.Cos(a) * w * 0.5f * k, y + Mathf.Sin(a) * h * 0.5f * k);
		}
		DrawColoredPolygon(pts, c);
		// lit top facet and dark underside
		DrawColoredPolygon(new[] { new Vector2(x - w * 0.32f, y - h * 0.05f), new Vector2(x - w * 0.12f, y - h * 0.42f), new Vector2(x + w * 0.22f, y - h * 0.40f), new Vector2(x + w * 0.30f, y - h * 0.08f) }, Shade(c, 1.22f));
		DrawLine(new Vector2(x - w * 0.42f, y + h * 0.36f), new Vector2(x + w * 0.42f, y + h * 0.36f), Shade(c, 0.6f), Mathf.Max(1.5f, h * 0.12f));
	}

	void Tuft(float x, float y, float h, Color c, float sway)
	{
		for (int i = -2; i <= 2; i++)
		{
			float lean = i * h * 0.16f + sway * h * 0.25f;
			float hh = h * (1f - Mathf.Abs(i) * 0.18f);
			DrawLine(new Vector2(x + i * 1.6f, y), new Vector2(x + i * 1.6f + lean, y - hh), c, 1.6f);
		}
	}

	void Flower(float x, float y, float r, Color petal)
	{
		DrawLine(new Vector2(x, y), new Vector2(x, y + r * 2.6f), new Color(0.2f, 0.4f, 0.2f, 0.9f), 1.2f);
		for (int i = 0; i < 5; i++)
		{
			float a = i / 5f * Mathf.Tau;
			DrawCircle(new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r), r * 0.7f, petal);
		}
		DrawCircle(new Vector2(x, y), r * 0.55f, new Color("#ffd24a"));
	}

	// ---------- Kakheti: meadow ----------

	void DrawKakheti()
	{
		// mottled turf: darker and lighter patches
		for (int i = 0; i < 26; i++)
		{
			float x = R(i, 1) * W, y = Top + 6f + R(i, 2) * 58f;
			var c = i % 2 == 0 ? new Color(0.25f, 0.42f, 0.2f, 0.55f) : new Color(0.14f, 0.26f, 0.12f, 0.5f);
			DrawColoredPolygon(Ellipse(x, y, 40f + R(i, 3) * 70f, 5f + R(i, 4) * 7f), c);
		}
		// pebbles and fallen leaves
		for (int i = 0; i < 22; i++)
		{
			float x = R(i, 5) * W, y = Top + 12f + R(i, 6) * 52f;
			Stone(x, y, 7f + R(i, 7) * 8f, 4f + R(i, 8) * 3f, new Color(0.56f, 0.53f, 0.46f));
		}
		for (int i = 0; i < 14; i++)
		{
			float x = R(i, 9) * W, y = Top + 10f + R(i, 10) * 56f;
			DrawColoredPolygon(Ellipse(x, y, 4.5f, 2f), i % 2 == 0 ? new Color(0.78f, 0.5f, 0.15f, 0.85f) : new Color(0.62f, 0.28f, 0.14f, 0.85f));
		}
		// swaying grass
		for (int i = 0; i < 120; i++)
		{
			float x = R(i, 11) * W, y = Top + 4f + R(i, 12) * 64f;
			float depth = (y - Top) / 70f;
			float sway = Mathf.Sin(t * 1.6f + x * 0.02f + i) * 0.5f;
			var g = new Color(0.22f + 0.22f * R(i, 13), 0.46f + 0.2f * R(i, 14), 0.2f, 0.95f);
			Tuft(x, y, 7f + depth * 9f, g, sway);
		}
		// wild flowers
		var petals = new[] { new Color("#fff4f4"), new Color("#ffe066"), new Color("#ff8fa3"), new Color("#c9a0ff") };
		for (int i = 0; i < 30; i++)
		{
			float x = R(i, 15) * W, y = Top + 8f + R(i, 16) * 54f;
			Flower(x, y, 2.2f + (y - Top) / 70f * 1.6f, petals[i % petals.Length]);
		}
		// young vine sprouts on little posts
		for (int i = 0; i < 6; i++)
		{
			float x = 90f + i * 215f + R(i, 17) * 60f, y = Top + 22f + R(i, 18) * 34f;
			DrawLine(new Vector2(x, y), new Vector2(x, y - 22f), new Color("#6b4a2e"), 3f);
			for (int j = 0; j < 3; j++)
				DrawColoredPolygon(Ellipse(x + (j - 1) * 5f, y - 12f - j * 3f, 5f, 3f), new Color(0.4f, 0.7f, 0.3f));
		}
	}

	// ---------- Svaneti: rubble and mounds ----------

	void DrawSvaneti()
	{
		var baseC = new Color("#3b1f66");
		// rolling mounds rising above the strip
		for (int layer = 0; layer < 2; layer++)
		{
			var pts = new Vector2[(int)(W / 16f) + 3];
			int n = 0;
			for (float x = 0f; x <= W + 16f; x += 16f)
			{
				float h = layer == 0
					? 16f + 9f * Mathf.Sin(x * 0.011f + 1.1f) + 6f * Mathf.Sin(x * 0.037f + 0.4f)
					: 8f + 6f * Mathf.Sin(x * 0.016f + 3.2f) + 4f * Mathf.Sin(x * 0.05f);
				pts[n++] = new Vector2(x, Top + 6f - h + (layer == 1 ? 12f : 0f));
			}
			var poly = new Vector2[n + 2];
			Array.Copy(pts, poly, n);
			poly[n] = new Vector2(W + 16f, H);
			poly[n + 1] = new Vector2(0f, H);
			DrawColoredPolygon(poly, layer == 0 ? Shade(baseC, 0.85f) : Shade(baseC, 1.12f));
			// lit rim
			var rim = new Vector2[n];
			Array.Copy(pts, rim, n);
			DrawPolyline(rim, new Color(0.78f, 0.62f, 0.95f, layer == 0 ? 0.22f : 0.3f), 2f);
		}
		// scattered stones, bigger towards the bottom
		for (int i = 0; i < 46; i++)
		{
			float y = Top + 4f + R(i, 21) * 64f;
			float d = (y - Top) / 70f;
			float w = 9f + d * 20f + R(i, 22) * 10f;
			float x = R(i, 23) * W;
			float tone = 0.8f + R(i, 24) * 0.45f;
			Stone(x, y, w, w * 0.62f, Shade(new Color("#7d6aa6"), tone));
		}
		// gravel
		for (int i = 0; i < 220; i++)
		{
			float x = R(i, 25) * W, y = Top + 3f + R(i, 26) * 67f;
			DrawCircle(new Vector2(x, y), 0.9f + R(i, 27) * 1.6f, new Color(0.7f, 0.62f, 0.85f, 0.35f + 0.4f * R(i, 28)));
		}
		// snow patches and dry tufts
		for (int i = 0; i < 7; i++)
		{
			float x = R(i, 29) * W, y = Top + 14f + R(i, 30) * 48f;
			DrawColoredPolygon(Ellipse(x, y, 20f + R(i, 31) * 22f, 4f + R(i, 32) * 3f), new Color(0.96f, 0.92f, 1f, 0.85f));
		}
		for (int i = 0; i < 26; i++)
		{
			float x = R(i, 33) * W, y = Top + 6f + R(i, 34) * 60f;
			Tuft(x, y, 6f + R(i, 35) * 6f, new Color(0.62f, 0.55f, 0.4f, 0.9f), Mathf.Sin(t + i) * 0.1f);
		}
	}

	// ---------- Abkhazia: beach ----------

	void DrawAbkhazia()
	{
		// sand with a wavy top edge
		const float Step = 16f;
		int n = (int)(W / Step) + 2;
		var edge = new Vector2[n];
		for (int i = 0; i < n; i++)
		{
			float x = i * Step;
			edge[i] = new Vector2(x, Top - 1f + 3f * Mathf.Sin(x * 0.02f + 1f));
		}
		var poly = new Vector2[n + 2];
		Array.Copy(edge, poly, n);
		poly[n] = new Vector2(W + Step, H);
		poly[n + 1] = new Vector2(0f, H);
		DrawColoredPolygon(poly, new Color("#a9627a"));
		// wet sand band
		var wet = new Vector2[n + 2];
		for (int i = 0; i < n; i++)
			wet[i] = edge[i];
		wet[n] = new Vector2(W + Step, Top + 16f);
		wet[n + 1] = new Vector2(0f, Top + 16f);
		DrawColoredPolygon(wet, new Color(0.45f, 0.2f, 0.45f, 0.6f));
		// ripples in the sand
		for (int r = 0; r < 4; r++)
		{
			var line = new Vector2[n];
			for (int i = 0; i < n; i++)
				line[i] = new Vector2(i * Step, Top + 26f + r * 11f + 2.5f * Mathf.Sin(i * Step * 0.03f + r * 1.7f));
			DrawPolyline(line, new Color(0.35f, 0.12f, 0.35f, 0.25f), 1.5f);
		}
		// foam wash rolling in and out
		float wash = 0.5f + 0.5f * Mathf.Sin(t * 0.9f);
		for (int layer = 0; layer < 3; layer++)
		{
			var pts = new Vector2[n];
			for (int i = 0; i < n; i++)
			{
				float x = i * Step;
				float y = Top + 2f + wash * (7f + layer * 3f) + 3f * Mathf.Sin(x * 0.045f + t * 1.4f + layer * 2f) + layer * 2f;
				pts[i] = new Vector2(x, y);
			}
			DrawPolyline(pts, new Color(1f, 0.93f, 0.92f, 0.75f - layer * 0.2f), 3.5f - layer);
			if (layer == 0)
			{
				var sheet = new Vector2[n + 2];
				Array.Copy(pts, sheet, n);
				sheet[n] = new Vector2(W + Step, Top - 4f);
				sheet[n + 1] = new Vector2(0f, Top - 4f);
				DrawColoredPolygon(sheet, new Color(1f, 0.85f, 0.9f, 0.18f));
			}
		}
		// pebbles, shells, starfish, driftwood
		for (int i = 0; i < 26; i++)
		{
			float x = R(i, 41) * W, y = Top + 20f + R(i, 42) * 46f;
			Stone(x, y, 6f + R(i, 43) * 9f, 4f + R(i, 44) * 4f, Shade(new Color("#8f7ba8"), 0.8f + R(i, 45) * 0.5f));
		}
		for (int i = 0; i < 12; i++)
		{
			float x = R(i, 46) * W, y = Top + 24f + R(i, 47) * 40f;
			DrawColoredPolygon(Ellipse(x, y, 7f, 4.5f), new Color(1f, 0.88f, 0.85f));
			for (int k = -2; k <= 2; k++)
				DrawLine(new Vector2(x + k * 1.3f, y + 3.5f), new Vector2(x + k * 2.2f, y - 3f), new Color(0.8f, 0.55f, 0.6f), 1f);
		}
		for (int i = 0; i < 3; i++)
		{
			float x = 180f + i * 430f + R(i, 48) * 80f, y = Top + 34f + R(i, 49) * 22f;
			var c = new Color("#ff9a6a");
			for (int k = 0; k < 5; k++)
			{
				float a = k / 5f * Mathf.Tau - Mathf.Pi / 2f;
				DrawLine(new Vector2(x, y), new Vector2(x + Mathf.Cos(a) * 8f, y + Mathf.Sin(a) * 8f), c, 3f);
			}
		}
		for (int i = 0; i < 2; i++)
		{
			float x = 330f + i * 640f, y = Top + 52f + i * 6f;
			DrawLine(new Vector2(x - 34f, y), new Vector2(x + 34f, y - 5f), new Color("#4a2a38"), 6f);
			DrawLine(new Vector2(x - 10f, y - 2f), new Vector2(x + 2f, y - 13f), new Color("#4a2a38"), 3f);
		}
		// sea-grass tufts at the dune edge
		for (int i = 0; i < 18; i++)
		{
			float x = R(i, 50) * W, y = Top + 62f + R(i, 51) * 8f;
			Tuft(x, y, 9f + R(i, 52) * 6f, new Color(0.5f, 0.6f, 0.3f), Mathf.Sin(t * 1.3f + i) * 0.4f);
		}
	}

	// ---------- Caucasus: dark rock with glowing cracks ----------

	void DrawCaucasus()
	{
		for (int i = 0; i < 22; i++)
		{
			float x = R(i, 61) * W, y = Top + 8f + R(i, 62) * 56f;
			DrawColoredPolygon(Ellipse(x, y, 40f + R(i, 63) * 60f, 5f + R(i, 64) * 6f), i % 2 == 0 ? new Color(0.35f, 0.12f, 0.35f, 0.4f) : new Color(0.05f, 0.02f, 0.1f, 0.5f));
		}
		// glowing cracks
		float pulse = 0.6f + 0.4f * Mathf.Sin(t * 1.8f);
		for (int i = 0; i < 9; i++)
		{
			float x = 40f + i * 150f + R(i, 65) * 70f, y = Top + 12f + R(i, 66) * 40f;
			var pts = new Vector2[6];
			for (int k = 0; k < 6; k++)
				pts[k] = new Vector2(x + k * 14f + (R(i, 67 + k) - 0.5f) * 10f, y + (R(i, 80 + k) - 0.5f) * 16f);
			DrawPolyline(pts, new Color(1f, 0.25f, 0.6f, 0.25f * pulse), 6f);
			DrawPolyline(pts, new Color(1f, 0.55f, 0.8f, 0.85f * pulse), 2f);
		}
		for (int i = 0; i < 34; i++)
		{
			float y = Top + 4f + R(i, 90) * 64f;
			float d = (y - Top) / 70f;
			float w = 8f + d * 16f + R(i, 91) * 8f;
			Stone(R(i, 92) * W, y, w, w * 0.6f, Shade(new Color("#4a2a62"), 0.7f + R(i, 93) * 0.6f));
		}
		for (int i = 0; i < 40; i++)
		{
			float x = R(i, 94) * W, y = Top + 6f + R(i, 95) * 62f;
			Tuft(x, y, 6f + R(i, 96) * 8f, new Color(0.35f, 0.2f, 0.45f), Mathf.Sin(t * 1.1f + i) * 0.2f);
		}
		// small glowing mushrooms
		for (int i = 0; i < 12; i++)
		{
			float x = R(i, 97) * W, y = Top + 16f + R(i, 98) * 48f;
			float g = 0.6f + 0.4f * Mathf.Sin(t * 2f + i * 1.7f);
			DrawLine(new Vector2(x, y), new Vector2(x, y - 5f), new Color(0.9f, 0.7f, 0.95f, 0.8f), 2f);
			DrawColoredPolygon(Ellipse(x, y - 6f, 5f, 3f), new Color(1f, 0.4f, 0.75f, 0.9f * g));
		}
	}

	static Vector2[] Ellipse(float cx, float cy, float rx, float ry)
	{
		var p = new Vector2[14];
		for (int i = 0; i < 14; i++)
		{
			float a = i / 14f * Mathf.Tau;
			p[i] = new Vector2(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
		}
		return p;
	}
}
