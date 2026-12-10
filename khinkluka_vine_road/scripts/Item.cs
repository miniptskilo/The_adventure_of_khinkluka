using Godot;

public partial class Item : Area2D
{
	public enum Kind { VineLeaf, Grapes, Qvevri, Supra, Fork, GiantFork }

	[Export] public Kind ItemKind { get; set; }
	[Export] public int Points { get; set; }
	[Export] public float FallSpeed { get; set; } = 200f;
	[Export] public float SpinSpeed { get; set; }

	public override void _Process(double delta)
	{
		float d = (float)delta;
		Position += new Vector2(0f, FallSpeed * d);
		Rotation += SpinSpeed * d;
		if (Position.Y > 900f)
			QueueFree();
	}
}
