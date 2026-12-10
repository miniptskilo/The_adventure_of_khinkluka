using Godot;
using System;

// Static Kakheti backdrop: rolling green hills, cypresses, a small stone house and rows of trellised vines
// (posts and wires, leafy canopy, hanging grape clusters), drawn once and cached.
[Tool]
public partial class KakhetiArt : Node2D
{
	const float W = 1280f;
	const float H = 720f;

	RandomNumberGenerator rng;
	float Rf(float a, float b) => rng.RandfRange(a, b);

	static float HillTop(float x) => 478f + 16f * Mathf.Sin(x * 0.0065f + 0.6f) + 8f * Mathf.Sin(x * 0.017f + 2.0f);

	static float RowY(float x, int r) => HillTop(x) + 30f + r * 17f + 3f * Mathf.Sin(x * 0.03f + r);

	static Color Shade(Color c, float k) => new Color(Mathf.Clamp(c.R * k, 0f, 1f), Mathf.Clamp(c.G * k, 0f, 1f), Mathf.Clamp(c.B * k, 0f, 1f), c.A);

	public override void _Draw()
	{
		rng = new RandomNumberGenerator { Seed = 20240611 };

		// front hill with soft light and shade bands
		var hill = new Vector2[(int)(W / 16f) + 1 + 2];
		int n = 0;
		for (float x = 0f; x <= W; x += 16f)
			hill[n++] = new Vector2(x, HillTop(x));
		hill[n++] = new Vector2(W, H);
		hill[n++] = new Vector2(0f, H);
		DrawColoredPolygon(hill, new Color("#3d7347"));
		for (int b = 0; b < 4; b++)
		{
			var band = new Vector2[(int)(W / 16f) + 1 + 2];
			int m = 0;
			for (float x = 0f; x <= W; x += 16f)
				band[m++] = new Vector2(x, HillTop(x) + 6f + b * 26f);
			band[m++] = new Vector2(W, H);
			band[m++] = new Vector2(0f, H);
			DrawColoredPolygon(band, new Color(0.1f, 0.25f, 0.12f, 0.1f));
		}
		// distant field patches on the upper slope
		for (int i = 0; i < 16; i++)
		{
			float x = Rf(0f, W), y = HillTop(x) + Rf(4f, 22f);
			DrawColoredPolygon(Blob(x, y, Rf(30f, 80f), Rf(3f, 6f), 10), new Color(Rf(0.3f, 0.5f), Rf(0.5f, 0.65f), 0.3f, 0.35f));
		}

		// cypresses
		float[,] trees = { { 70, 110, 12 }, { 98, 86, 10 }, { 1190, 118, 13 }, { 1214, 90, 10 }, { 380, 84, 9 }, { 860, 92, 10 } };
		for (int i = 0; i < trees.GetLength(0); i++)
			Cypress(trees[i, 0], trees[i, 1], trees[i, 2]);

		// stone house with tiled roof
		House(980f, HillTop(980f) + 4f);

		// vine rows, far to near
		for (int r = 0; r < 8; r++)
			VineRow(r);
	}

	static Vector2[] Blob(float cx, float cy, float rx, float ry, int pts)
	{
		var p = new Vector2[pts];
		for (int i = 0; i < pts; i++)
		{
			float a = i / (float)pts * Mathf.Tau;
			p[i] = new Vector2(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
		}
		return p;
	}

	void House(float hx, float hy)
	{
		DrawColoredPolygon(Blob(hx, hy + 2f, 46f, 5f, 12), new Color(0f, 0f, 0f, 0.18f));
		DrawRect(new Rect2(hx - 30f, hy - 38f, 60f, 38f), new Color("#e6cfae"));
		DrawRect(new Rect2(hx + 8f, hy - 38f, 22f, 38f), new Color(0.45f, 0.3f, 0.2f, 0.22f));
		// stone courses
		for (int i = 1; i < 4; i++)
			DrawLine(new Vector2(hx - 30f, hy - i * 9.5f), new Vector2(hx + 30f, hy - i * 9.5f), new Color(0.5f, 0.38f, 0.28f, 0.3f), 1f);
		// roof
		DrawColoredPolygon(new[] { new Vector2(hx - 38f, hy - 38f), new Vector2(hx, hy - 66f), new Vector2(hx + 38f, hy - 38f) }, new Color("#b24a3a"));
		DrawColoredPolygon(new[] { new Vector2(hx, hy - 66f), new Vector2(hx + 38f, hy - 38f), new Vector2(hx + 4f, hy - 38f) }, new Color(0.45f, 0.14f, 0.12f, 0.45f));
		for (int i = 1; i < 4; i++)
		{
			float yy = hy - 38f - i * 6.5f;
			float hw = 38f * (1f - i * 0.23f);
			DrawLine(new Vector2(hx - hw, yy + 6.5f), new Vector2(hx + hw, yy + 6.5f), new Color(0.35f, 0.1f, 0.08f, 0.5f), 1f);
		}
		DrawRect(new Rect2(hx + 14f, hy - 66f, 6f, 16f), new Color("#7c4a3a"));        // chimney
		DrawRect(new Rect2(hx - 6f, hy - 22f, 12f, 22f), new Color("#5b3a22"));        // door
		DrawRect(new Rect2(hx + 12f, hy - 30f, 10f, 10f), new Color("#3e2b1c"));        // window frame
		DrawRect(new Rect2(hx + 13.5f, hy - 28.5f, 7f, 7f), new Color("#ffd98a"));      // lit pane
		DrawRect(new Rect2(hx - 24f, hy - 30f, 10f, 10f), new Color("#3e2b1c"));
		DrawRect(new Rect2(hx - 22.5f, hy - 28.5f, 7f, 7f), new Color("#ffd98a"));
	}

	void Cypress(float x, float h, float w)
	{
		float y = HillTop(x) + 6f;
		var body = new[]
		{
			new Vector2(x, y - h), new Vector2(x + w * 0.6f, y - h * 0.65f), new Vector2(x + w, y - h * 0.3f),
			new Vector2(x + w * 0.8f, y), new Vector2(x - w * 0.8f, y), new Vector2(x - w, y - h * 0.3f),
			new Vector2(x - w * 0.6f, y - h * 0.65f)
		};
		DrawColoredPolygon(body, new Color("#1f4a2c"));
		// shaded right side and a few foliage flecks
		DrawColoredPolygon(new[] { new Vector2(x, y - h), new Vector2(x + w * 0.6f, y - h * 0.65f), new Vector2(x + w, y - h * 0.3f), new Vector2(x + w * 0.8f, y), new Vector2(x + w * 0.1f, y) }, new Color(0.05f, 0.15f, 0.08f, 0.5f));
		for (int i = 0; i < (int)(h / 4f); i++)
		{
			float yy = y - Rf(0.1f, 0.92f) * h;
			float span = w * (1f - Mathf.Abs((y - yy) / h - 0.35f) * 0.9f) * 0.8f;
			DrawCircle(new Vector2(x + Rf(-span, span * 0.6f), yy), Rf(1.2f, 2.2f), new Color(0.3f, 0.55f, 0.33f, 0.55f));
		}
	}

	// one 5-lobed-ish leaf
	void Leaf(Vector2 c, float s, Color col)
	{
		float rot = Rf(0f, Mathf.Tau);
		var p = new Vector2[10];
		for (int i = 0; i < 10; i++)
		{
			float a = rot + i / 10f * Mathf.Tau;
			float k = (i % 2 == 0 ? 1f : 0.6f) * (0.85f + Rf(0f, 0.3f));
			p[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * k;
		}
		DrawColoredPolygon(p, col);
	}

	void Cluster(Vector2 top, float s, bool light)
	{
		// stem
		DrawLine(top + new Vector2(0f, -s * 0.8f), top, new Color(0.3f, 0.4f, 0.2f), 1.2f);
		int rows = 5;
		for (int r = 0; r < rows; r++)
		{
			int cnt = rows - r;
			for (int k = 0; k < cnt; k++)
			{
				float x = (k - (cnt - 1) * 0.5f) * s * 1.7f + Rf(-0.3f, 0.3f) * s;
				float y = r * s * 1.45f + Rf(-0.2f, 0.2f) * s;
				var c = light
					? new Color(0.78f + Rf(-0.05f, 0.05f), 0.82f, 0.36f)
					: new Color(0.24f + Rf(0f, 0.08f), 0.1f, 0.38f + Rf(0f, 0.1f));
				var pos = top + new Vector2(x, y);
				DrawCircle(pos, s, c);
				DrawCircle(pos + new Vector2(-s * 0.3f, -s * 0.3f), s * 0.35f, new Color(1f, 1f, 1f, light ? 0.45f : 0.35f));
			}
		}
	}

	void VineRow(int r)
	{
		float k = r / 7f;                  // 0 far, 1 near
		float sc = 0.62f + 0.55f * k;     // perspective scale
		float haze = 1f - 0.22f * (1f - k);
		var leafDark = new Color(0.1f * haze, 0.3f * haze, 0.13f * haze);
		var leafMid = new Color(0.2f * haze, 0.45f * haze, 0.18f * haze);
		var leafLight = new Color(0.4f * haze, 0.64f * haze, 0.26f * haze);
		var post = new Color(0.34f, 0.22f, 0.13f);
		float canopyH = 16f * sc;

		// grass / soil strip below the row
		var poly = new Vector2[((int)(W / 16f) + 1) * 2];
		int pi = 0;
		for (float x = 0f; x <= W; x += 16f)
			poly[pi++] = new Vector2(x, RowY(x, r) + 2f);
		for (float x = W; x >= 0f; x -= 16f)
			poly[pi++] = new Vector2(x, RowY(x, r) + 17f);
		DrawColoredPolygon(poly, r % 2 == 0 ? new Color(0.25f, 0.48f, 0.22f, 0.7f) : new Color(0.38f, 0.34f, 0.2f, 0.55f));

		// posts and two trellis wires
		float postStep = 56f + r * 5f;
		var wire = new Color(0.8f, 0.8f, 0.75f, 0.55f);
		var wTop = new Vector2[(int)(W / 16f) + 1];
		var wMid = new Vector2[wTop.Length];
		int wi = 0;
		for (float x = 0f; x <= W; x += 16f)
		{
			float y = RowY(x, r);
			wTop[wi] = new Vector2(x, y - canopyH * 0.95f);
			wMid[wi] = new Vector2(x, y - canopyH * 0.45f);
			wi++;
		}
		for (float x = 20f + (r * 17f) % postStep; x < W; x += postStep)
		{
			float y = RowY(x, r);
			DrawLine(new Vector2(x, y + 3f), new Vector2(x, y - canopyH * 1.1f), post, Mathf.Max(1.6f, 2.4f * sc));
		}
		DrawPolyline(wTop, wire, 1f);
		DrawPolyline(wMid, wire, 1f);

		// shadow under the canopy
		var shadow = new Vector2[wTop.Length];
		for (int i = 0; i < shadow.Length; i++)
			shadow[i] = new Vector2(wTop[i].X, RowY(wTop[i].X, r) + 3f);
		DrawPolyline(shadow, new Color(0.04f, 0.1f, 0.05f, 0.4f), 5f * sc);

		// leafy canopy: dark base layer, then mid and light leaves with the light ones on top
		for (int layer = 0; layer < 3; layer++)
		{
			float step = (5f - layer) * sc * 1.3f;
			for (float x = Rf(0f, 4f); x < W; x += step)
			{
				float y = RowY(x, r);
				float ly = y - Rf(0.05f, 1f) * canopyH;
				float up = 1f - (y - ly) / canopyH;       // 0 at top, 1 at base
				if (layer == 2 && up > 0.6f)
					continue;                             // light leaves only near the top
				var c = layer == 0 ? leafDark : layer == 1 ? leafMid : leafLight;
				Leaf(new Vector2(x + Rf(-2f, 2f), ly), Rf(3.2f, 5.6f) * sc, c);
			}
		}

		// grape clusters hang below the leaves
		float cstep = 24f * sc + 10f;
		for (float x = Rf(6f, 24f); x < W; x += cstep + Rf(-4f, 10f))
		{
			float y = RowY(x, r) - canopyH * 0.2f;
			Cluster(new Vector2(x, y), (1.5f + 0.9f * k) * 0.95f, Rf(0f, 1f) < 0.22f);
		}

		// a few leaves hanging over the clusters to blend them into the canopy
		for (float x = Rf(0f, 6f); x < W; x += 9f * sc + 5f)
		{
			float y = RowY(x, r) - canopyH * Rf(0.15f, 0.55f);
			Leaf(new Vector2(x, y), Rf(3f, 5f) * sc, Rf(0f, 1f) < 0.5f ? leafMid : leafLight);
		}
	}
}
