using Godot;

public partial class Player : Area2D
{
	[Signal]
	public delegate void ItemTouchedEventHandler(Item item);

	[Export] public float Speed { get; set; } = 520f;
	[Export] public Texture2D IdleTexture { get; set; }
	[Export] public Texture2D HappyTexture { get; set; }
	[Export] public Texture2D HurtTexture { get; set; }
	[Export] public Texture2D ShieldTexture { get; set; }
	[Export] public Texture2D DoubleTexture { get; set; }

	public float Wind { get; set; }
	public bool Active { get; set; }
	public bool Blinking { get; set; }

	Node2D visual;
	Sprite2D sprite;
	CpuParticles2D steam;
	Line2D shieldRing;
	Line2D doubleRing;
	float vel;
	float clock;
	float flash;
	float happy;

	public override void _Ready()
	{
		visual = GetNode<Node2D>("Visual");
		sprite = GetNode<Sprite2D>("Visual/Sprite");
		steam = GetNode<CpuParticles2D>("Steam");
		shieldRing = GetNode<Line2D>("ShieldRing");
		doubleRing = GetNode<Line2D>("DoubleRing");
		AreaEntered += OnAreaEntered;

		// soft contact shadow so Khinkluka sits on the ground
		var pts = new Vector2[24];
		for (int i = 0; i < pts.Length; i++)
			pts[i] = new Vector2(Mathf.Cos(i * Mathf.Tau / 24f) * 30f, Mathf.Sin(i * Mathf.Tau / 24f) * 5f);
		AddChild(new Polygon2D
		{
			Polygon = pts,
			Color = new Color(0f, 0f, 0f, 0.3f),
			Position = new Vector2(0f, 27f),
			ShowBehindParent = true
		});
	}

	void OnAreaEntered(Area2D area)
	{
		if (area is Item item)
			EmitSignal(SignalName.ItemTouched, item);
	}

	public override void _Process(double delta)
	{
		float d = (float)delta;
		clock += d;
		float dir = 0f;
		if (Active)
		{
			if (Input.IsKeyPressed(Key.Left) || Input.IsKeyPressed(Key.A))
				dir -= 1f;
			if (Input.IsKeyPressed(Key.Right) || Input.IsKeyPressed(Key.D))
				dir += 1f;
		}
		vel = Mathf.Lerp(vel, dir * Speed, Mathf.Min(1f, d * 14f));
		if (Active)
			Position = new Vector2(Mathf.Clamp(Position.X + (vel + Wind) * d, 40f, 1240f), Position.Y);
		flash = Mathf.Max(0f, flash - d);
		happy = Mathf.Max(0f, happy - d);
		float norm = vel / Speed;
		float squash = Mathf.Sin(clock * 5f) * 0.03f;
		visual.Scale = new Vector2(1f + squash, 1f - squash);
		visual.Rotation = norm * 0.15f + Mathf.Sin(clock * 6f) * 0.04f * Mathf.Abs(norm);
		visual.Position = new Vector2(Mathf.Sin(clock * 60f) * 4f * flash, 0f);
		visual.Modulate = Colors.White.Lerp(new Color(1f, 0.3f, 0.4f), Mathf.Clamp(flash / 0.6f, 0f, 1f));
		visual.Visible = !(Blinking && (int)(clock * 20f) % 2 == 0);
		if (flash > 0f)
			sprite.Texture = HurtTexture;
		else if (happy > 0f)
			sprite.Texture = HappyTexture;
		else if (shieldRing.Visible)
			sprite.Texture = ShieldTexture;
		else if (doubleRing.Visible)
			sprite.Texture = DoubleTexture;
		else
			sprite.Texture = IdleTexture;
		if (shieldRing.Visible)
			shieldRing.Modulate = new Color(1f, 1f, 1f, 0.6f + 0.4f * Mathf.Sin(clock * 10f));
	}

	public void Flash()
	{
		flash = 0.6f;
	}

	public void PlaySteam()
	{
		happy = 0.45f;
		steam.Restart();
	}

	public void SetShield(bool on)
	{
		shieldRing.Visible = on;
	}

	public void SetDouble(bool on)
	{
		doubleRing.Visible = on;
	}

	public void ResetPlayer()
	{
		Position = new Vector2(640f, Position.Y);
		vel = 0f;
		flash = 0f;
		happy = 0f;
		Blinking = false;
		SetShield(false);
		SetDouble(false);
	}
}
