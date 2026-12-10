using Godot;

public class LevelData
{
	public string Name;
	public string MusicName;
	public float Duration;
	public int Target;
	public float Interval;
	public float Speed;
	public float ForkChance;
	public float Wind;
	public bool Dbl;
	public float Avalanche;
	public Color Top, Bottom, Sun, Far, Near, GroundColor;
	public Color Mid;      // optional middle sky colour (alpha 0 = unused)
	public float MidPos;
	public float Stars;    // 0..1 star density in the sky
	public Vector2 SunPos;
	public float SunSize;

	public static readonly string[] DifficultyNames = { "Easy", "Medium", "Hard" };

	// Points needed per level (Kakheti, Svaneti, Abkhazia) and the Devi's health in the final boss fight.
	public static readonly int[][] DifficultyTargets =
	{
		new[] { 35, 60, 100, 70 },    // Easy
		new[] { 60, 100, 170, 120 },  // Medium
		new[] { 80, 130, 220, 150 }   // Hard
	};

	public static readonly LevelData[] All =
	{
		new LevelData
		{
			Name = "Kakheti", MusicName = "kakheti_garekakhuri", Duration = 80f, Target = 60, Interval = 0.9f, Speed = 170f,
			ForkChance = 0.22f, Wind = 0f, Dbl = false, Avalanche = 0f,
			Top = new Color("#5a4aa0"), Bottom = new Color("#ffe0b0"), Sun = new Color("#fff1c4"),
			SunPos = new Vector2(0.74f, 0.5f), SunSize = 0.075f, Stars = 0.3f,
			Far = new Color("#7fb08f"), Near = new Color("#4a8a58"), GroundColor = new Color("#2f4a2a")
		},
		new LevelData
		{
			Name = "Svaneti", MusicName = "svaneti_shina_vorgili", Duration = 100f, Target = 100, Interval = 0.7f, Speed = 220f,
			ForkChance = 0.3f, Wind = 0f, Dbl = false, Avalanche = 28f,
			Top = new Color("#3e2275"), Bottom = new Color("#e58bd0"), Sun = new Color("#ffd6f0"),
			SunPos = new Vector2(0.25f, 0.5f), SunSize = 0.07f, Stars = 0.8f,
			Far = new Color("#8a5cc2"), Near = new Color("#5b3a96"), GroundColor = new Color("#2e1450")
		},
		new LevelData
		{
			Name = "Abkhazia", MusicName = "abkhazia_gandagana", Duration = 180f, Target = 170, Interval = 0.6f, Speed = 250f,
			ForkChance = 0.32f, Wind = 140f, Dbl = true, Avalanche = 0f,
			Top = new Color("#221a66"), Mid = new Color("#e0487e"), MidPos = 0.4f, Bottom = new Color("#ffc857"), Sun = new Color("#fff3b0"),
			SunPos = new Vector2(0.5f, 0.6f), SunSize = 0.095f, Stars = 0.6f,
			Far = new Color("#6a2a76"), Near = new Color("#4b1d63"), GroundColor = new Color("#3a1456")
		},
		new LevelData
		{
			Name = "Caucasus", MusicName = "caucasus_boss", Duration = 120f, Target = 120, Interval = 0.8f, Speed = 200f,
			ForkChance = 0.14f, Wind = 0f, Dbl = false, Avalanche = 14f,
			Top = new Color("#12061f"), Bottom = new Color("#7a2a66"), Sun = new Color("#fff0f6"),
			SunPos = new Vector2(0.2f, 0.22f), SunSize = 0.05f, Stars = 1f,
			Far = new Color("#40204f"), Near = new Color("#2a1038"), GroundColor = new Color("#160822")
		}
	};
}
