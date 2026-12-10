using Godot;
using System;

public partial class Hud : CanvasLayer
{
	[Export] public PackedScene LifeIconScene { get; set; }

	public event Action ResumePressed, MusicPressed, SoundPressed, QuitPressed;
	public event Action<int> DifficultyPicked;
	public event Action<int> LevelPicked;
	public event Action BackPressed;
	public event Action EndlessPicked;
	Button endlessButton;
	public event Action<float> MusicVolumeChanged;
	public event Action<float> SoundVolumeChanged;
	public event Action VolumeDragEnded;
	HSlider musicSlider, soundSlider;

	Button[] pauseRoundButtons;

	Control levelPanel;
	Label levelDiff;
	Button[] levelButtons;

	Control gameplay, menuPanel, interludePanel, endPanel, mascot, pausePanel;
	HBoxContainer livesBox;
	ProgressBar timeBar;
	Label scoreLabel, levelLabel, targetLabel, bonusLabel, shieldLabel, hintLabel, bannerLabel;
	Label menuPrompt, interludeTitle, interludeSub, interludeScore, interludePrompt;
	Label endTitle, endSub, endScore, endPrompt;
	Label audioHint, musicRow, soundRow, diffGoals;
	Button musicButton, soundButton;
	Button[] diffButtons;
	Vector2 mascotBase;
	int lastLives = -1;
	float clock;

	static readonly string[] DiffPaths =
	{
		"Root/MenuPanel/DifficultyPanel/List/Easy",
		"Root/MenuPanel/DifficultyPanel/List/Medium",
		"Root/MenuPanel/DifficultyPanel/List/Hard"
	};

	public override void _Ready()
	{
		gameplay = GetNode<Control>("Root/Gameplay");
		menuPanel = GetNode<Control>("Root/MenuPanel");
		interludePanel = GetNode<Control>("Root/InterludePanel");
		endPanel = GetNode<Control>("Root/EndPanel");
		pausePanel = GetNode<Control>("Root/PausePanel");
		mascot = GetNode<Control>("Root/MenuPanel/Mascot");
		mascotBase = mascot.Position;
		livesBox = GetNode<HBoxContainer>("Root/Gameplay/LivesBox");
		timeBar = GetNode<ProgressBar>("Root/Gameplay/TimeBar");
		scoreLabel = GetNode<Label>("Root/Gameplay/ScoreLabel");
		levelLabel = GetNode<Label>("Root/Gameplay/LevelLabel");
		targetLabel = GetNode<Label>("Root/Gameplay/TargetLabel");
		bonusLabel = GetNode<Label>("Root/Gameplay/BonusLabel");
		shieldLabel = GetNode<Label>("Root/Gameplay/ShieldLabel");
		hintLabel = GetNode<Label>("Root/Gameplay/HintLabel");
		bannerLabel = GetNode<Label>("Root/Gameplay/BannerLabel");
		menuPrompt = GetNode<Label>("Root/MenuPanel/Prompt");
		musicRow = GetNode<Label>("Root/MenuPanel/KeysPanel/MusicRow");
		soundRow = GetNode<Label>("Root/MenuPanel/KeysPanel/SoundRow");
		diffGoals = GetNode<Label>("Root/MenuPanel/DifficultyPanel/Goals");
		interludeTitle = GetNode<Label>("Root/InterludePanel/Title");
		interludeSub = GetNode<Label>("Root/InterludePanel/Sub");
		interludeScore = GetNode<Label>("Root/InterludePanel/ScoreLabel");
		interludePrompt = GetNode<Label>("Root/InterludePanel/Prompt");
		endTitle = GetNode<Label>("Root/EndPanel/Title");
		endSub = GetNode<Label>("Root/EndPanel/Sub");
		endScore = GetNode<Label>("Root/EndPanel/FinalScore");
		endPrompt = GetNode<Label>("Root/EndPanel/Prompt");
		audioHint = GetNode<Label>("Root/AudioHint");

		GetNode<Button>("Root/PausePanel/Card/Buttons/Resume").Pressed += () => ResumePressed?.Invoke();
		musicButton = GetNode<Button>("Root/PausePanel/Card/Buttons/Music");
		musicButton.Pressed += () => MusicPressed?.Invoke();
		soundButton = GetNode<Button>("Root/PausePanel/Card/Buttons/Sound");
		soundButton.Pressed += () => SoundPressed?.Invoke();
		var quitButton = GetNode<Button>("Root/PausePanel/Card/Buttons/Quit");
		quitButton.Text = "Quit to rounds  (Q)";
		quitButton.Pressed += () => QuitPressed?.Invoke();

		diffButtons = new Button[DiffPaths.Length];
		for (int i = 0; i < DiffPaths.Length; i++)
		{
			int idx = i;
			diffButtons[i] = GetNode<Button>(DiffPaths[i]);
			diffButtons[i].Pressed += () => DifficultyPicked?.Invoke(idx);
		}

		BuildLevelSelect();
		BuildPauseRounds();
		SetAudio(true, true);
	}

	static Label MakeLabel(string text, int size, Color col, float y, float h)
	{
		var l = new Label { Text = text, Position = new Vector2(0f, y), Size = new Vector2(1280f, h), HorizontalAlignment = HorizontalAlignment.Center };
		l.AddThemeFontSizeOverride("font_size", size);
		l.AddThemeColorOverride("font_color", col);
		return l;
	}

	// Round-select screen: four cards, one per round. Built in code so no scene editing is needed.
	void BuildLevelSelect()
	{
		var root = GetNode<Control>("Root");
		levelPanel = new Control { Visible = false };
		levelPanel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		root.AddChild(levelPanel);
		var dim = new ColorRect { Color = new Color(0.08f, 0.02f, 0.12f, 0.82f) };
		dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		levelPanel.AddChild(dim);
		levelPanel.AddChild(MakeLabel("Choose your round", 56, new Color("#ffd166"), 50f, 80f));
		levelDiff = MakeLabel("", 28, new Color("#fff0f6"), 130f, 40f);
		levelPanel.AddChild(levelDiff);
		levelButtons = new Button[4];
		for (int i = 0; i < 4; i++)
		{
			int idx = i;
			var b = new Button { Position = new Vector2(55f + i * 300f, 190f), Size = new Vector2(270f, 300f), FocusMode = Control.FocusModeEnum.None };
			b.AddThemeFontSizeOverride("font_size", 30);
			b.Pressed += () => LevelPicked?.Invoke(idx);
			levelPanel.AddChild(b);
			levelButtons[i] = b;
		}
		levelPanel.AddChild(MakeLabel("Left / Right  choose     Enter  play     E  endless     Backspace  title", 26, new Color("#fff0f6"), 496f, 40f));
		endlessButton = new Button { Position = new Vector2(340f, 546f), Size = new Vector2(600f, 50f), FocusMode = Control.FocusModeEnum.None };
		endlessButton.AddThemeFontSizeOverride("font_size", 28);
		endlessButton.Pressed += () => EndlessPicked?.Invoke();
		levelPanel.AddChild(endlessButton);
		var back = new Button { Text = "Back", Position = new Vector2(540f, 612f), Size = new Vector2(200f, 56f), FocusMode = Control.FocusModeEnum.None };
		back.Pressed += () => BackPressed?.Invoke();
		levelPanel.AddChild(back);
	}

	// The pause card gets a wider layout with a row of four round buttons under the normal buttons.
	void BuildPauseRounds()
	{
		var card = GetNode<Control>("Root/PausePanel/Card");
		card.OffsetLeft = 270f;
		card.OffsetRight = 1010f;
		card.OffsetTop = 20f;
		card.OffsetBottom = 700f;
		GetNode<Control>("Root/PausePanel/Card/Title").OffsetRight = 740f;
		var divider = GetNode<Control>("Root/PausePanel/Card/Divider");
		divider.OffsetLeft = 40f;
		divider.OffsetRight = 700f;
		var buttons = GetNode<Control>("Root/PausePanel/Card/Buttons");
		buttons.OffsetLeft = 200f;
		buttons.OffsetRight = 540f;
		card.AddChild(MakeLabel("Rounds", 28, new Color("#ffd166"), 408f, 36f));
		pauseRoundButtons = new Button[4];
		for (int i = 0; i < 4; i++)
		{
			// display only: not clickable, the list just shows where the player stands
			var b = new Button { Position = new Vector2(32f + i * 172f, 452f), Size = new Vector2(160f, 90f), FocusMode = Control.FocusModeEnum.None, MouseFilter = Control.MouseFilterEnum.Ignore };
			b.AddThemeFontSizeOverride("font_size", 24);
			card.AddChild(b);
			pauseRoundButtons[i] = b;
		}
		musicSlider = AddVolumeRow(card, "Music", 568f, v => MusicVolumeChanged?.Invoke(v));
		soundSlider = AddVolumeRow(card, "Sounds", 616f, v => SoundVolumeChanged?.Invoke(v));
	}

	HSlider AddVolumeRow(Control card, string text, float y, Action<float> changed)
	{
		var l = new Label { Text = text, Position = new Vector2(110f, y), Size = new Vector2(130f, 36f) };
		l.AddThemeFontSizeOverride("font_size", 26);
		card.AddChild(l);
		var s = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = 1, Position = new Vector2(250f, y + 6f), Size = new Vector2(380f, 24f), FocusMode = Control.FocusModeEnum.None };
		s.ValueChanged += v => changed((float)v);
		s.DragEnded += c => VolumeDragEnded?.Invoke();
		card.AddChild(s);
		return s;
	}

	public void SetVolumes(float music, float sfx)
	{
		if (musicSlider == null || soundSlider == null)
			return;
		musicSlider.SetValueNoSignal(music);
		soundSlider.SetValueNoSignal(sfx);
	}

	public void SetPauseRounds(int current, int unlocked, string[] names)
	{
		for (int i = 0; i < pauseRoundButtons.Length; i++)
		{
			var b = pauseRoundButtons[i];
			bool locked = i > unlocked;
			string status = locked ? "Locked" : (i == current ? "Playing" : (i < unlocked ? "Cleared" : "Open"));
			b.Text = $"{i + 1}\n{names[i]}\n{status}";
			b.Disabled = locked;
			foreach (var key in new[] { "normal", "hover", "pressed" })
			{
				if (!locked && i == current)
					b.AddThemeStyleboxOverride(key, SelectedStyle());
				else
					b.RemoveThemeStyleboxOverride(key);
			}
			if (locked)
			{
				b.AddThemeStyleboxOverride("disabled", LockedStyle(false));
				b.AddThemeColorOverride("font_disabled_color", new Color("#cdbfe6"));
			}
			else
			{
				b.RemoveThemeStyleboxOverride("disabled");
				b.RemoveThemeColorOverride("font_disabled_color");
			}
		}
	}

	static StyleBoxFlat LockedStyle(bool selected)
	{
		var sb = new StyleBoxFlat { BgColor = new Color("#2d2140"), BorderColor = selected ? new Color("#ffd166") : new Color("#5a4a70") };
		sb.SetBorderWidthAll(4);
		sb.SetCornerRadiusAll(14);
		sb.ContentMarginLeft = 12f;
		sb.ContentMarginRight = 12f;
		return sb;
	}

	public void ShowLevelSelect(int selected, int unlocked, string[] cards, string diffText, bool endlessOpen, string endlessText)
	{
		HideAll();
		levelPanel.Visible = true;
		audioHint.Visible = false;
		levelDiff.Text = diffText;
		endlessButton.Text = endlessText;
		endlessButton.Disabled = !endlessOpen;
		if (endlessOpen)
		{
			endlessButton.RemoveThemeStyleboxOverride("disabled");
			endlessButton.RemoveThemeColorOverride("font_disabled_color");
		}
		else
		{
			endlessButton.AddThemeStyleboxOverride("disabled", LockedStyle(false));
			endlessButton.AddThemeColorOverride("font_disabled_color", new Color("#cdbfe6"));
		}
		for (int i = 0; i < levelButtons.Length; i++)
		{
			var b = levelButtons[i];
			bool locked = i > unlocked;
			b.Text = cards[i];
			b.Disabled = locked;
			foreach (var key in new[] { "normal", "hover", "pressed" })
			{
				if (!locked && i == selected)
					b.AddThemeStyleboxOverride(key, SelectedStyle());
				else
					b.RemoveThemeStyleboxOverride(key);
			}
			if (locked)
			{
				b.AddThemeStyleboxOverride("disabled", LockedStyle(i == selected));
				b.AddThemeColorOverride("font_disabled_color", new Color("#cdbfe6"));
			}
			else
			{
				b.RemoveThemeStyleboxOverride("disabled");
				b.RemoveThemeColorOverride("font_disabled_color");
			}
		}
	}

	static StyleBoxFlat SelectedStyle()
	{
		var sb = new StyleBoxFlat { BgColor = new Color("#e0568f"), BorderColor = new Color("#ffd166") };
		sb.SetBorderWidthAll(4);
		sb.SetCornerRadiusAll(14);
		sb.ContentMarginLeft = 16f;
		sb.ContentMarginRight = 16f;
		sb.ShadowColor = new Color(0.1f, 0f, 0.1f, 0.4f);
		sb.ShadowSize = 6;
		sb.ShadowOffset = new Vector2(0f, 3f);
		return sb;
	}

	public void SetDifficulty(int selected, string goals)
	{
		if (diffButtons == null)
			return;
		for (int i = 0; i < diffButtons.Length; i++)
		{
			foreach (var key in new[] { "normal", "hover", "pressed" })
			{
				if (i == selected)
					diffButtons[i].AddThemeStyleboxOverride(key, SelectedStyle());
				else
					diffButtons[i].RemoveThemeStyleboxOverride(key);
			}
		}
		diffGoals.Text = goals;
	}

	public void SetAudio(bool music, bool sfx)
	{
		string m = music ? "ON" : "OFF";
		string f = sfx ? "ON" : "OFF";
		if (audioHint != null)
			audioHint.Text = $"P  Pause     M  Music: {m}     S  Sounds: {f}";
		if (musicRow != null)
			musicRow.Text = $"M  Music: {m}";
		if (soundRow != null)
			soundRow.Text = $"S  Sounds: {f}";
		if (musicButton != null)
			musicButton.Text = $"Music: {m}  (M)";
		if (soundButton != null)
			soundButton.Text = $"Sounds: {f}  (S)";
	}

	public void ShowPause(bool on)
	{
		pausePanel.Visible = on;
	}

	public override void _Process(double delta)
	{
		clock += (float)delta;
		var pulse = new Color(1f, 1f, 1f, 0.6f + 0.4f * Mathf.Sin(clock * 4f));
		menuPrompt.Modulate = pulse;
		interludePrompt.Modulate = pulse;
		endPrompt.Modulate = pulse;
		mascot.Position = mascotBase + new Vector2(0f, Mathf.Sin(clock * 2f) * 6f);
	}

	void HideAll()
	{
		gameplay.Visible = false;
		menuPanel.Visible = false;
		interludePanel.Visible = false;
		endPanel.Visible = false;
		levelPanel.Visible = false;
	}

	public void ShowMenu()
	{
		HideAll();
		menuPanel.Visible = true;
		audioHint.Visible = false;
	}

	public void ShowPlaying()
	{
		HideAll();
		gameplay.Visible = true;
		audioHint.Visible = true;
		lastLives = -1;
	}

	public void ShowInterlude(string title, string sub, int score)
	{
		HideAll();
		gameplay.Visible = true;
		interludePanel.Visible = true;
		audioHint.Visible = true;
		interludeTitle.Text = title;
		interludeSub.Text = sub;
		interludeScore.Text = "Score: " + score;
	}

	public void ShowEnd(bool won, int score, string title = null, string sub = null)
	{
		HideAll();
		gameplay.Visible = true;
		endPanel.Visible = true;
		audioHint.Visible = true;
		endTitle.Text = title ?? (won ? "Victory!" : "Game Over");
		endSub.Text = sub ?? (won ? "The Devi is fast asleep. Khinkluka crossed the Caucasus!" : "Khinkluka ran out of steam... try again!");
		endScore.Text = "Final score: " + score;
	}

	public void UpdateStatus(int lives, int score, string levelName, float progress, string target, string bonus, string shield, string hint, float bannerAlpha)
	{
		if (lives != lastLives)
		{
			lastLives = lives;
			foreach (var child in livesBox.GetChildren())
				child.QueueFree();
			for (int i = 0; i < lives; i++)
				livesBox.AddChild(LifeIconScene.Instantiate<Control>());
		}
		scoreLabel.Text = "Score: " + score;
		levelLabel.Text = levelName;
		targetLabel.Text = target;
		bonusLabel.Text = bonus;
		shieldLabel.Text = shield;
		hintLabel.Text = hint;
		bannerLabel.Text = levelName;
		bannerLabel.Modulate = new Color(1f, 1f, 1f, bannerAlpha);
		timeBar.Value = progress;
	}
}
