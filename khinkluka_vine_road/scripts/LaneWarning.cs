using Godot;

public partial class LaneWarning : Node2D
{
	[Signal]
	public delegate void ExpiredEventHandler(float x);

	[Export] public float Duration { get; set; } = 1.2f;

	Polygon2D lane;
	float life;
	float clock;

	public override void _Ready()
	{
		lane = GetNode<Polygon2D>("Lane");
		life = Duration;
	}

	public override void _Process(double delta)
	{
		float d = (float)delta;
		clock += d;
		life -= d;
		lane.Color = new Color(1f, 0.2f, 0.45f, 0.15f + 0.1f * Mathf.Sin(clock * 14f));
		if (life <= 0f)
		{
			EmitSignal(SignalName.Expired, Position.X);
			QueueFree();
		}
	}
}
