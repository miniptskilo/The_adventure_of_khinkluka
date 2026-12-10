using Godot;
using System;

// Animated Abkhazia backdrop: sunset sea with rolling waves and foam crests, sun glitter, a sailing boat,
// coastal hills and swaying palms.
public partial class AbkhaziaArt : Node2D
{
	const float W = 1280f;
	const float H = 720f;
	const float Horizon = 466f;
	float t;

	public override void _Process(double delta)
	{
		if (!IsVisibleInTree())
			return;
		t += (float)delta;
		QueueRedraw();
	}

	static Color Mix(Color a, Color b, float k) => new Color(a.R + (b.R - a.R) * k, a.G + (b.G - a.G) * k, a.B + (b.B - a.B) * k, 1f);

	public override void _Draw()
	{
		// coastal hills
		var far = new Color("#6a2a76");
		var near = new Color("#4b1d63");
		DrawColoredPolygon(new[] { new Vector2(0, 300), new Vector2(120, 330), new Vector2(230, 380), new Vector2(330, 430), new Vector2(430, 480), new Vector2(0, 480) }, far);
		DrawColoredPolygon(new[] { new Vector2(0, 350), new Vector2(90, 360), new Vector2(180, 395), new Vector2(270, 440), new Vector2(350, 480), new Vector2(0, 480) }, near);
		DrawColoredPolygon(new[] { new Vector2(1280, 340), new Vector2(1170, 362), new Vector2(1080, 404), new Vector2(1000, 448), new Vector2(930, 480), new Vector2(1280, 480) }, far);
		DrawColoredPolygon(new[] { new Vector2(1280, 380), new Vector2(1190, 396), new Vector2(1120, 428), new Vector2(1060, 466), new Vector2(1010, 480), new Vector2(1280, 480) }, near);

		// sailing boat on the horizon
		float bx = (t * 8f) % 1500f - 100f;
		float by = Horizon + 14f + Mathf.Sin(t * 1.5f) * 2f;
		var dark = new Color("#3a1450");
		var sail = new Color("#ffd9c0");
		DrawColoredPolygon(new[] { new Vector2(bx - 22, by), new Vector2(bx + 22, by), new Vector2(bx + 15, by + 9), new Vector2(bx - 15, by + 9) }, dark);
		DrawLine(new Vector2(bx, by), new Vector2(bx, by - 36), dark, 2f);
		DrawColoredPolygon(new[] { new Vector2(bx + 2, by - 2), new Vector2(bx + 2, by - 34), new Vector2(bx + 18, by - 4) }, sail);
		DrawColoredPolygon(new[] { new Vector2(bx - 3, by - 4), new Vector2(bx - 3, by - 26), new Vector2(bx - 14, by - 4) }, sail);

		// layered rolling waves: every band swells up and down, crests carry moving foam
		var farCol = new Color(0.93f, 0.40f, 0.55f);
		var nearCol = new Color(0.30f, 0.10f, 0.45f);
		const float Step = 12f;
		int count = (int)(W / Step) + 3;
		for (int k = 0; k < 7; k++)
		{
			float kk = k / 6f;
			float baseY = Horizon + k * 30f - 2f;
			float a = 3f + k * 2.4f;                 // amplitude grows towards the viewer
			float len = 120f + k * 44f;               // wave length grows towards the viewer
			float speed = (k % 2 == 0 ? 1f : -1f) * (18f + k * 9f);
			float ph = t * speed;
			float bob = Mathf.Sin(t * (0.9f + k * 0.17f) + k * 1.3f) * (1.5f + k * 0.9f);   // whole band rises and falls
			var pts = new Vector2[count];
			var crest = new float[count];
			for (int i = 0; i < count; i++)
			{
				float x = i * Step;
				float w1 = Mathf.Sin((x + ph) / len * Mathf.Tau);
				float w2 = Mathf.Sin((x * 1.7f - ph * 1.3f) / len * Mathf.Tau + k);
				float y = baseY + bob + a * w1 + a * 0.45f * w2;
				pts[i] = new Vector2(x, y);
				crest[i] = 0.5f + 0.5f * (w1 * 0.75f + w2 * 0.25f);   // 1 = top of a wave
			}
			var poly = new Vector2[count + 2];
			Array.Copy(pts, poly, count);
			poly[count] = new Vector2(W + Step * 2f, H);
			poly[count + 1] = new Vector2(0f, H);
			var body = Mix(farCol, nearCol, kk);
			DrawColoredPolygon(poly, body);
			// soft lighter band just under the crest line gives the swell some volume
			var under = new Vector2[count];
			for (int i = 0; i < count; i++)
				under[i] = pts[i] + new Vector2(0f, 4f + k * 1.4f);
			DrawPolyline(under, new Color(1f, 0.7f, 0.75f, 0.16f), 5f + k * 1.5f);
			if (k >= 1)
				DrawPolyline(pts, new Color(1f, 0.85f, 0.8f, 0.35f), 2f);
			// foam on the crests
			for (int i = 0; i < count - 1; i++)
			{
				float c = (crest[i] + crest[i + 1]) * 0.5f;
				if (c <= 0.78f)
					continue;
				float al = Mathf.Clamp((c - 0.78f) / 0.22f, 0f, 1f);
				DrawLine(pts[i], pts[i + 1], new Color(1f, 0.96f, 0.92f, 0.85f * al), 2f + k * 0.7f);
				if (k >= 2)
					DrawLine(pts[i] + new Vector2(0f, 3.5f + k * 0.5f), pts[i + 1] + new Vector2(0f, 3.5f + k * 0.5f), new Color(1f, 0.9f, 0.9f, 0.32f * al), 1.5f + k * 0.4f);
			}
		}

		// drifting whitecaps: little foam dashes that slide across the sea and fade in and out
		for (int j = 0; j < 46; j++)
		{
			float hx = (j * 0.61803f) % 1f;
			float hy = (j * 0.37321f + 0.13f) % 1f;
			float depth = hy * hy;
			float y = Horizon + 14f + depth * 190f;
			float sp = (j % 2 == 0 ? 1f : -1f) * (12f + depth * 40f);
			float x = ((hx * W + t * sp) % W + W) % W;
			float len = 8f + depth * 34f;
			float al = 0.55f * (0.5f + 0.5f * Mathf.Sin(t * (1.4f + hx * 1.5f) + j * 2.3f));
			DrawLine(new Vector2(x, y), new Vector2(x + len, y + Mathf.Sin(t * 2f + j) * 1.5f), new Color(1f, 0.95f, 0.9f, al), 1.5f + depth * 2.5f);
		}

		// sun glitter on the water
		for (int i = 0; i < 21; i++)
		{
			float y = Horizon + 4f + i * 8.5f;
			float hw = 18f + i * 3.2f + 4f * Mathf.Sin(t * 2f + i);
			float al = 0.5f * (1f - i / 22f) * (0.5f + 0.5f * Mathf.Sin(t * 3f + i * 1.7f));
			DrawRect(new Rect2(640f - hw, y, hw * 2f, 3.5f), new Color(1f, 0.86f, 0.55f, al));
		}

		// palms
		Palm(110f, 1f, 200f, 1.0f);
		Palm(1180f, -1f, 170f, 0.85f);
		Palm(60f, 1f, 120f, 0.7f);
	}

	void Palm(float x0, float dir, float h, float sc)
	{
		var col = new Color("#25093a");
		var trunk = new[]
		{
			new Vector2(x0, 650f),
			new Vector2(x0 + dir * 10f * sc, 650f - h * 0.4f),
			new Vector2(x0 + dir * 30f * sc, 650f - h * 0.75f),
			new Vector2(x0 + dir * 56f * sc, 650f - h)
		};
		DrawPolyline(trunk, col, 9f * sc);
		var top = trunk[3];
		for (int i = 0; i < 7; i++)
		{
			float th = Mathf.DegToRad(-165f + i * 25f + 4f * Mathf.Sin(t * 1.3f + i));
			float len = 70f * sc;
			var fr = new Vector2[9];
			for (int j = 0; j < 9; j++)
			{
				float s = j / 8f;
				fr[j] = new Vector2(top.X + Mathf.Cos(th) * len * s, top.Y + Mathf.Sin(th) * len * s + len * 0.55f * s * s);
			}
			DrawPolyline(fr, col, 6f * sc);
		}
	}
}
