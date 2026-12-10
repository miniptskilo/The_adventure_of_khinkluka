using Godot;
using System;

// Always-active input node: handles pause and audio hotkeys even while the game tree is paused.
public partial class PauseInput : Node
{
	public Func<bool> IsPaused;
	public Action TogglePause, ToggleMusic, ToggleSound, Resume, Quit;

	public override void _Input(InputEvent @event)
	{
		if (@event is not InputEventKey ke || !ke.Pressed || ke.Echo)
			return;
		bool handled = true;
		switch (ke.Keycode)
		{
			case Key.P:
			case Key.Escape:
				TogglePause?.Invoke();
				break;
			case Key.M:
				ToggleMusic?.Invoke();
				break;
			case Key.S:
				ToggleSound?.Invoke();
				break;
			case Key.Q:
				if (IsPaused != null && IsPaused())
					Quit?.Invoke();
				else
					handled = false;
				break;
			case Key.Space:
			case Key.Enter:
			case Key.KpEnter:
				if (IsPaused != null && IsPaused())
					Resume?.Invoke();
				else
					handled = false;
				break;
			default:
				handled = false;
				break;
		}
		if (handled)
			GetViewport().SetInputAsHandled();
	}
}
