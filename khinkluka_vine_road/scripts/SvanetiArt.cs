using Godot;
using System;

// Svaneti backdrop. Back = snowy mountain ranges behind the main ridges.
// Front = Svan towers and stone houses on the ridges, drifting mist and pines.
public partial class SvanetiArt : Node2D
{
	public bool Front;
	public Vector2[] FarRidge, NearRidge;
	float t;

	public override void _Process(double delta)
	{
		if (!Front || !IsVisibleInTree())
			return;
		t += (float)delta;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (Front)
			DrawFront();
		else
			DrawBack();
	}

	// ---------- back: snowy ranges ----------

	void Range(float[,] peaks, float baseY, Color body)
	{
		var shade = new Color(0.30f, 0.14f, 0.50f, 0.26f);
		var snow = new Color(1f, 0.95f, 1f, 0.93f);
		var snowShade = new Color(0.78f, 0.68f, 0.92f, 0.55f);
		for (int i = 0; i < peaks.GetLength(0); i++)
		{
			float x = peaks[i, 0], y = peaks[i, 1], hw = peaks[i, 2];
			DrawColoredPolygon(new[] { new Vector2(x - hw, baseY), new Vector2(x, y), new Vector2(x + hw, baseY) }, body);
			DrawColoredPolygon(new[] { new Vector2(x, y), new Vector2(x + hw, baseY), new Vector2(x + hw * 0.15f, baseY) }, shade);
			float k = 0.2f;
			float ch = (baseY - y) * k, wc = hw * k;
			var cap = new[]
			{
				new Vector2(x, y), new Vector2(x + wc, y + ch), new Vector2(x + wc * 0.5f, y + ch * 0.78f),
				new Vector2(x + wc * 0.12f, y + ch * 1.1f), new Vector2(x - wc * 0.3f, y + ch * 0.82f),
				new Vector2(x - wc * 0.62f, y + ch * 1.05f), new Vector2(x - wc, y + ch)
			};
			DrawColoredPolygon(cap, snow);
			DrawColoredPolygon(new[] { new Vector2(x, y), new Vector2(x + wc, y + ch), new Vector2(x + wc * 0.5f, y + ch * 0.78f), new Vector2(x + wc * 0.12f, y + ch * 1.1f) }, snowShade);
		}
	}

	void DrawBack()
	{
		float[,] a = { { 120, 205, 170 }, { 330, 168, 200 }, { 560, 215, 160 }, { 790, 182, 190 }, { 1010, 158, 210 }, { 1230, 200, 170 } };
		float[,] b = { { 40, 272, 150 }, { 250, 246, 170 }, { 470, 288, 150 }, { 690, 256, 170 }, { 900, 292, 160 }, { 1130, 250, 180 }, { 1290, 276, 140 } };
		Range(a, 470f, new Color("#cfa6e6"));
		Range(b, 480f, new Color("#b685d6"));
	}

	// ---------- front: towers, mist, pines ----------

	static float RidgeY(Vector2[] poly, float x)
	{
		if (poly == null)
			return 450f;
		for (int i = 0; i < poly.Length - 1; i++)
		{
			var p = poly[i];
			var q = poly[i + 1];
			if (p.Y >= 700f || q.Y >= 700f)
				continue;
			if (x >= p.X && x <= q.X)
			{
				float k = q.X > p.X ? (x - p.X) / (q.X - p.X) : 0f;
				return p.Y + (q.Y - p.Y) * k;
			}
		}
		return 450f;
	}

	void Tower(float x, float baseY, float h, float w, Color body, Color roof, Color win, float glow)
	{
		DrawColoredPolygon(new[] { new Vector2(x - w / 2f, baseY), new Vector2(x - w * 0.36f, baseY - h), new Vector2(x + w * 0.36f, baseY - h), new Vector2(x + w / 2f, baseY) }, body);
		DrawRect(new Rect2(x - w * 0.46f, baseY - h - 3f, w * 0.92f, 4f), body);
		DrawColoredPolygon(new[] { new Vector2(x - w * 0.46f, baseY - h - 3f), new Vector2(x, baseY - h - 3f - w * 0.95f), new Vector2(x + w * 0.46f, baseY - h - 3f) }, roof);
		var line = new Color(0f, 0f, 0f, 0.22f);
		for (int i = 1; i <= 4; i++)
		{
			float y = baseY - h * i / 5f;
			float half = Mathf.Lerp(w / 2f, w * 0.36f, i / 5f);
			DrawLine(new Vector2(x - half, y), new Vector2(x + half, y), line, 1.5f);
		}
		for (int i = 0; i < 3; i++)
		{
			float y = baseY - h * (0.22f + 0.26f * i);
			var c = new Color(win.R, win.G, win.B, win.A * glow);
			DrawRect(new Rect2(x - w * 0.07f, y, w * 0.14f, Mathf.Max(3f, w * 0.26f)), c);
		}
	}

	void House(float x, float baseY, float w, float h, Color body, Color roof, Color win, float glow)
	{
		DrawRect(new Rect2(x - w / 2f, baseY - h, w, h), body);
		DrawColoredPolygon(new[] { new Vector2(x - w / 2f - 3f, baseY - h), new Vector2(x, baseY - h - h * 0.65f), new Vector2(x + w / 2f + 3f, baseY - h) }, roof);
		DrawRect(new Rect2(x - w * 0.12f, baseY - h * 0.62f, w * 0.24f, h * 0.3f), new Color(win.R, win.G, win.B, win.A * glow));
	}

	void Pine(float x, float baseY, float h, Color c)
	{
		DrawRect(new Rect2(x - h * 0.04f, baseY - h * 0.12f, h * 0.08f, h * 0.12f), c);
		for (int k = 0; k < 3; k++)
		{
			float yb = baseY - h * 0.08f - k * h * 0.27f;
			float yt = yb - h * 0.5f;
			float hw = h * 0.26f * (1f - k * 0.22f);
			DrawColoredPolygon(new[] { new Vector2(x - hw, yb), new Vector2(x, yt), new Vector2(x + hw, yb) }, c);
		}
	}

	void DrawFront()
	{
		// towers on the distant ridge
		var farBody = new Color("#4e2c86");
		var farRoof = new Color("#3a2070");
		var winCol = new Color("#ffb3cf");
		float[] fx = { 300f, 600f, 1080f };
		float[] fh = { 44f, 58f, 52f };
		for (int i = 0; i < fx.Length; i++)
			Tower(fx[i], RidgeY(FarRidge, fx[i]) + 3f, fh[i], 11f, farBody, farRoof, winCol, 0.5f + 0.3f * Mathf.Sin(t * 1.7f + i));

		// big towers and houses on the near ridge
		var nBody = new Color("#2a1458");
		var nRoof = new Color("#1d0d42");
		float[] nx = { 160f, 800f, 1135f };
		float[] nh = { 92f, 104f, 86f };
		for (int i = 0; i < nx.Length; i++)
		{
			float by = RidgeY(NearRidge, nx[i]) + 4f;
			float glow = 0.75f + 0.25f * Mathf.Sin(t * 2f + i * 1.9f);
			Tower(nx[i], by, nh[i], 22f, nBody, nRoof, winCol, glow);
			float hx = nx[i] + (i == 1 ? -38f : 36f);
			House(hx, RidgeY(NearRidge, hx) + 4f, 30f, 22f, nBody, nRoof, winCol, glow);
		}

		// drifting mist
		for (int k = 0; k < 4; k++)
		{
			float x0 = (t * (5f + 3f * k) + k * 430f) % 2000f - 700f;
			float yc = 410f + k * 40f;
			float top = 26f + k * 6f;
			const int n = 16;
			var pts = new Vector2[n * 2];
			for (int i = 0; i < n; i++)
			{
				float u = i / (float)(n - 1);
				pts[i] = new Vector2(x0 + u * 700f, yc - Mathf.Sin(u * Mathf.Pi) * top);
				pts[n * 2 - 1 - i] = new Vector2(x0 + u * 700f, yc + Mathf.Sin(u * Mathf.Pi) * 10f);
			}
			DrawColoredPolygon(pts, new Color(1f, 0.82f, 0.96f, 0.15f));
		}

		// pines at the screen edges
		var pine = new Color("#1c0b38");
		float[,] pines = { { 36, 90 }, { 84, 70 }, { 130, 56 }, { 1244, 92 }, { 1196, 72 }, { 1150, 54 } };
		for (int i = 0; i < pines.GetLength(0); i++)
			Pine(pines[i, 0], 656f, pines[i, 1], pine);
	}
}
