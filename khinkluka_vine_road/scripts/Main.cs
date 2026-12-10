using Godot;
using System;
using System.Collections.Generic;

public partial class Main : Node2D
{
	const float W = 1280f;
	const int Lanes = 6;

	enum GameState { Menu, LevelSelect, Playing, Interlude, End }

	[Export] public PackedScene VineLeafScene { get; set; }
	[Export] public PackedScene GrapesScene { get; set; }
	[Export] public PackedScene QvevriScene { get; set; }
	[Export] public PackedScene SupraScene { get; set; }
	[Export] public PackedScene ForkScene { get; set; }
	[Export] public PackedScene GiantForkScene { get; set; }
	[Export] public PackedScene LaneWarningScene { get; set; }

	GameState state = GameState.Menu;
	int levelIdx;
	bool endless;                       // endless mode: Kakheti scenery, no goal, speed keeps rising until all lives are lost
	bool endlessOpen;                   // opens after the Devi is defeated (not saved)
	int[] endlessBest = new int[3];     // best endless score per difficulty
	const float EndlessLen = 3600f;
	int selectedLevel;   // card highlighted on the round-select screen
	int unlocked;        // highest round index the player may start (0..3), saved in settings.cfg
	int lives = 3;
	int score;
	int levelScore;
	int supraIdx;
	float clock;
	bool retry;

	Player player;
	Hud hud;
	Node2D items;
	Node2D warnings;
	Node2D effects;
	Label speech;      // Khinkluka's speech bubble
	float speechLeft;
	bool forkWarned;
	Timer spawnTimer, waveTimer, bossTimer, levelTimer, doubleTimer, shieldTimer, hitTimer;
	AudioStreamPlayer music;
	AudioStreamPlayer[] sfxPool;
	int sfxIdx;
	bool paused;
	int difficulty = 1; // 0 easy, 1 medium, 2 hard
	int MaxLives => difficulty == 0 ? 5 : 3; // easy mode gives extra lives
	bool musicOn = true;
	bool sfxOn = true;
	float musicBaseDb;
	float musicVol = 1f, sfxVol = 1f;   // 0..1 sliders in the pause menu
	// Final boss (the Devi)
	const float BossBarW = 220f;
	Node2D boss;
	Sprite2D bossSprite;
	ColorRect bossBarFill;
	Texture2D[] bossTex;
	int bossHp;
	int bossPhase;
	bool bossDown;
	float bossX;
	Vector2 bossShake;
	KakhetiArt kakhetiArt;
	AbkhaziaArt abkhaziaArt;
	GroundArt groundArt;
	SvanetiArt svanetiBack, svanetiFront;
	ShaderMaterial skyMat;
	Polygon2D farRidge, nearRidge, ground;
	Node2D vineyard, towers, sea;
	CpuParticles2D stars;

	static float Rf(float a, float b) => (float)GD.RandRange(a, b);

	public override void _Ready()
	{
		GD.Randomize();
		// Make sure the master bus is audible (never muted / silenced by a bus layout or leftover state)
		AudioServer.SetBusMute(0, false);
		AudioServer.SetBusVolumeDb(0, 0f);
		GD.Print($"Audio driver: {AudioServer.GetOutputDeviceList().Length} output device(s), mix rate {AudioServer.GetMixRate()}");
		System.Threading.Tasks.Task.Run(() =>
		{
			try { MusicGen.Prewarm(); }
			catch (Exception e) { GD.PrintErr("MusicGen.Prewarm failed: " + e); }
		});
		player = GetNode<Player>("Player");
		hud = GetNode<Hud>("Hud");
		items = GetNode<Node2D>("Items");
		warnings = GetNode<Node2D>("Warnings");
		effects = GetNode<Node2D>("Effects");
		speech = new Label { Visible = false, ZIndex = 50, HorizontalAlignment = HorizontalAlignment.Center };
		speech.AddThemeFontSizeOverride("font_size", 26);
		speech.AddThemeColorOverride("font_color", new Color("#2a1038"));
		speech.AddThemeStyleboxOverride("normal", new StyleBoxFlat
		{
			BgColor = new Color(1f, 0.97f, 0.88f, 0.95f),
			CornerRadiusTopLeft = 16, CornerRadiusTopRight = 16, CornerRadiusBottomLeft = 16, CornerRadiusBottomRight = 16,
			ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 6, ContentMarginBottom = 8
		});
		AddChild(speech);
		spawnTimer = GetNode<Timer>("SpawnTimer");
		waveTimer = GetNode<Timer>("WaveTimer");
		bossTimer = GetNode<Timer>("BossTimer");
		levelTimer = GetNode<Timer>("LevelTimer");
		doubleTimer = GetNode<Timer>("DoubleTimer");
		shieldTimer = GetNode<Timer>("ShieldTimer");
		hitTimer = GetNode<Timer>("HitTimer");
		music = GetNode<AudioStreamPlayer>("Music");
		music.Finished += OnMusicFinished;
		sfxPool = new AudioStreamPlayer[8];
		for (int i = 0; i < sfxPool.Length; i++)
		{
			sfxPool[i] = new AudioStreamPlayer { VolumeDb = -1f };
			AddChild(sfxPool[i]);
		}
		skyMat = (ShaderMaterial)GetNode<ColorRect>("SkyLayer/Sky").Material;
		farRidge = GetNode<Polygon2D>("Mountains/FarRidge");
		nearRidge = GetNode<Polygon2D>("Mountains/NearRidge");
		stars = GetNode<CpuParticles2D>("Mountains/Stars");
		ground = GetNode<Polygon2D>("Ground");
		vineyard = GetNode<Node2D>("Scenery/Vineyard");
		towers = GetNode<Node2D>("Scenery/Towers");
		sea = GetNode<Node2D>("Scenery/Sea");

		player.ItemTouched += OnItemTouched;
		spawnTimer.Timeout += OnSpawnTimeout;
		waveTimer.Timeout += OnWaveTimeout;
		bossTimer.Timeout += OnBossTimeout;
		levelTimer.Timeout += FinishLevel;
		doubleTimer.Timeout += () => player.SetDouble(false);
		shieldTimer.Timeout += () => player.SetShield(false);
		hitTimer.Timeout += () => player.Blinking = false;

		svanetiBack = new SvanetiArt();
		svanetiFront = new SvanetiArt { Front = true, FarRidge = farRidge.Polygon, NearRidge = nearRidge.Polygon };
		AddChild(svanetiBack);
		AddChild(svanetiFront);
		MoveChild(svanetiBack, GetNode<Node2D>("Mountains").GetIndex()); // behind the main ridges
		kakhetiArt = GetNode<KakhetiArt>("KakhetiArt");
		abkhaziaArt = new AbkhaziaArt();
		AddChild(abkhaziaArt);
		MoveChild(kakhetiArt, ground.GetIndex()); // drawn in front of the ridges, behind the ground strip
		MoveChild(abkhaziaArt, ground.GetIndex());
		MoveChild(svanetiFront, ground.GetIndex());
		groundArt = new GroundArt();
		AddChild(groundArt);
		MoveChild(groundArt, ground.GetIndex() + 1); // decorates the walking strip, right above the plain ground colour
		BuildBoss();
		SetupPauseAndAudio();
		GoToMenu();
	}

	// true = always use the built-in generated music (ignores files in assets/music).
	// false = use files from assets/music when they exist, otherwise the generated music.
	const bool UseGeneratedMusicOnly = true;

	static AudioStream LoadMusic(string name)
	{
		if (string.IsNullOrEmpty(name))
			return null;
		string trackPath = $"res://assets/music/{name}.mp3";
		if (ResourceLoader.Exists(trackPath))
		{
			var track = GD.Load<AudioStream>(trackPath);
			if (track is AudioStreamMP3 mp3)
				mp3.Loop = true;
			return track;
		}
		if (UseGeneratedMusicOnly)
		{
			var generated = MusicGen.Get(name);
			if (generated != null)
				return generated;
		}
		foreach (var ext in new[] { ".ogg", ".mp3", ".wav" })
		{
			var path = $"res://assets/music/{name}{ext}";
			if (ResourceLoader.Exists(path))
				return GD.Load<AudioStream>(path);
		}
		GD.Print($"Music file not found: assets/music/{name}.(ogg|mp3|wav) - using generated placeholder music");
		return MusicGen.Get(name);
	}

	const string MenuMusic = "menu_khalkhuri";
	string currentMusic;

	void PlayMenuMusic()
	{
		if (currentMusic == MenuMusic && music.Playing)
			return;
		PlayMusic(MenuMusic);
	}

	void PlayMusic(string name)
	{
		currentMusic = name;
		music.Stop();
		music.Stream = LoadMusic(name);
		if (music.Stream != null)
			music.Play();
		else
			GD.PrintErr($"No music stream for '{name}'");
	}

	static float VolDb(float v) => v <= 0.01f ? -80f : Mathf.LinearToDb(v);

	void PlaySfx(string name)
	{
		if (!sfxOn)
			return;
		var p = sfxPool[sfxIdx];
		sfxIdx = (sfxIdx + 1) % sfxPool.Length;
		p.VolumeDb = -1f + VolDb(sfxVol);
		p.Stream = Sfx.Get(name);
		p.Play();
	}

	void OnMusicFinished()
	{
		if (state == GameState.Playing || currentMusic == MenuMusic)
			music.Play();
	}

	void ClearChildren(Node n)
	{
		foreach (var child in n.GetChildren())
			child.QueueFree();
	}

	void StopAll()
	{
		speech.Visible = false;
		speechLeft = 0f;
		spawnTimer.Stop();
		waveTimer.Stop();
		bossTimer.Stop();
		levelTimer.Stop();
		doubleTimer.Stop();
		shieldTimer.Stop();
		hitTimer.Stop();
		if (currentMusic != MenuMusic)
			music.Stop();
		ClearChildren(items);
		ClearChildren(warnings);
		player.Active = false;
		if (boss != null)
			boss.Visible = false;
	}

	void ApplyLevelVisuals(int i)
	{
		var c = LevelData.All[i];
		skyMat.SetShaderParameter("top_color", c.Top);
		skyMat.SetShaderParameter("bottom_color", c.Bottom);
		skyMat.SetShaderParameter("sun_color", c.Sun);
		skyMat.SetShaderParameter("sun_pos", c.SunPos);
		skyMat.SetShaderParameter("sun_size", c.SunSize);
		bool hasMid = c.Mid.A > 0f;
		skyMat.SetShaderParameter("mid_color", hasMid ? c.Mid : c.Top.Lerp(c.Bottom, 0.5f));
		skyMat.SetShaderParameter("mid_pos", hasMid ? c.MidPos : 0.5f);
		skyMat.SetShaderParameter("star_amount", c.Stars);
		farRidge.Color = c.Far;
		nearRidge.Color = c.Near;
		ground.Color = c.GroundColor;
		vineyard.Visible = false;   // replaced by KakhetiArt
		sea.Visible = false;        // replaced by AbkhaziaArt
		towers.Visible = false;     // replaced by SvanetiArt
		svanetiBack.Visible = i == 1;
		svanetiFront.Visible = i == 1;
		if (i == 1)
			svanetiBack.QueueRedraw();
		farRidge.Visible = i != 2;
		nearRidge.Visible = i != 2;
		kakhetiArt.Visible = i == 0;
		abkhaziaArt.Visible = i == 2;
		if (i == 0)
			kakhetiArt.QueueRedraw();
		groundArt.Level = i;
		groundArt.QueueRedraw();
		stars.Visible = i == 3;
		stars.Emitting = i == 3;
	}

	void GoToMenu()
	{
		if (paused)
			SetPaused(false);
		state = GameState.Menu;
		endless = false;
		StopAll();
		PlayMenuMusic();
		player.Visible = false;
		ApplyLevelVisuals(0);
		hud.ShowMenu();
	}

	void GoToLevelSelect()
	{
		if (paused)
			SetPaused(false);
		state = GameState.LevelSelect;
		endless = false;
		StopAll();
		PlayMenuMusic();
		player.Visible = false;
		selectedLevel = Mathf.Clamp(selectedLevel, 0, unlocked);
		RefreshLevelSelect();
	}

	void RefreshLevelSelect()
	{
		var cards = new string[4];
		for (int i = 0; i < 4; i++)
		{
			var c = LevelData.All[i];
			string goal = i < 3 ? $"Goal: {TargetFor(i)} points" : $"Devi: {TargetFor(i)} points";
			string status = i > unlocked ? $"LOCKED\nFinish round {i}\nfirst" : (i < unlocked ? goal + "\nCleared" : goal);
			cards[i] = $"{i + 1}\n{c.Name}\n\n{status}";
		}
		string endlessText = endlessOpen
			? "Endless mode  (E)" + (endlessBest[difficulty] > 0 ? $"     Best: {endlessBest[difficulty]}" : "")
			: "Endless mode  (defeat the Devi to unlock)";
		hud.ShowLevelSelect(selectedLevel, unlocked, cards, $"Difficulty: {LevelData.DifficultyNames[difficulty]}     Lives: {MaxLives}", endlessOpen, endlessText);
		ApplyLevelVisuals(selectedLevel);
	}

	void OnLevelPicked(int i)
	{
		if (state != GameState.LevelSelect)
			return;
		selectedLevel = Mathf.Clamp(i, 0, 3);
		StartSelected();
	}

	void StartSelected()
	{
		if (selectedLevel > unlocked)
		{
			PlaySfx("fail");
			return;
		}
		endless = false;
		lives = MaxLives;
		score = 0;
		levelIdx = selectedLevel;
		StartLevel();
	}

	void StartEndless()
	{
		if (state != GameState.LevelSelect)
			return;
		if (!endlessOpen)
		{
			PlaySfx("fail");
			return;
		}
		endless = true;
		lives = MaxLives;
		score = 0;
		levelIdx = 2;   // Abkhazia-level speed and hazards (scenery and music are Kakheti)
		StartLevel();
	}

	void EndEndless()
	{
		float t = LevelTime();   // read before StopAll() stops the timers
		int s = levelScore;
		bool isBest = s > endlessBest[difficulty];
		if (isBest)
		{
			endlessBest[difficulty] = s;
			SaveSettings();
		}
		StopAll();
		PlaySfx("gameover");
		state = GameState.End;
		hud.ShowEnd(false, s, "Endless run over", $"You lasted {(int)t} s" + (isBest ? "   New best!" : $"   Best: {endlessBest[difficulty]}"));
	}

	void StartLevel()
	{
		var c = LevelData.All[levelIdx];
		StopAll();
		state = GameState.Playing;
		selectedLevel = levelIdx;
		levelScore = 0;
		supraIdx = 0;
		player.Visible = true;
		player.ResetPlayer();
		player.Active = true;
		ApplyLevelVisuals(endless ? 0 : levelIdx);   // endless mode: Kakheti scenery and music
		hud.ShowPlaying();
		PlayMusic(endless ? LevelData.All[0].MusicName : c.MusicName);
		PlaySfx("start");
		forkWarned = false;
		string[] intro = { "Kakheti! Smells like wine!", "Svaneti! Brr, so high!", "Abkhazia! Sea breeze!", "The Devi! Let's toast him to sleep!" };
		Say(endless ? "Endless run! How long can I last?" : intro[Mathf.Clamp(levelIdx, 0, 3)], 2.6f);
		levelTimer.Start(endless ? EndlessLen : c.Duration);
		spawnTimer.Start(1.0);
		if ((c.Avalanche > 0f || endless) && levelIdx != 3)
			waveTimer.Start(endless ? 30.0 : 20.0);
		if (levelIdx == 3)
		{
			bossTimer.Start(3.0);
			StartBossFight();
		}
	}

	// ---------- Pause and audio settings ----------

	void SetupPauseAndAudio()
	{
		musicBaseDb = music.VolumeDb;
		LoadSettings();
		hud.ProcessMode = ProcessModeEnum.Always;
		var input = new PauseInput { ProcessMode = ProcessModeEnum.Always };
		input.IsPaused = () => paused;
		input.TogglePause = TogglePause;
		input.ToggleMusic = ToggleMusic;
		input.ToggleSound = ToggleSound;
		input.Resume = () => SetPaused(false);
		input.Quit = QuitToMenu;
		AddChild(input);
		hud.ResumePressed += () => SetPaused(false);
		hud.MusicPressed += ToggleMusic;
		hud.SoundPressed += ToggleSound;
		hud.QuitPressed += QuitToMenu;
		hud.DifficultyPicked += SetDifficulty;
		hud.LevelPicked += OnLevelPicked;
		hud.EndlessPicked += StartEndless;
		hud.MusicVolumeChanged += v => { musicVol = v; ApplyAudio(); };
		hud.SoundVolumeChanged += v => { sfxVol = v; ApplyAudio(); };
		hud.VolumeDragEnded += SaveSettings;
		hud.BackPressed += GoToMenu;
		hud.SetDifficulty(difficulty, GoalsText());
		ApplyAudio();
	}

	int TargetFor(int level) => LevelData.DifficultyTargets[difficulty][level];

	string GoalsText()
	{
		var t = LevelData.DifficultyTargets[difficulty];
		return $"Goals: {t[0]} / {t[1]} / {t[2]}\nDevi: {t[3]} points\nLives: {MaxLives}";
	}

	void SetDifficulty(int d)
	{
		if (state != GameState.Menu)
			return;
		difficulty = Mathf.Clamp(d, 0, 2);
		hud.SetDifficulty(difficulty, GoalsText());
		SaveSettings();
	}

	void LoadSettings()
	{
		var cf = new ConfigFile();
		if (cf.Load("user://settings.cfg") != Error.Ok)
			return;
		// Audio mute is NOT restored: an old settings.cfg with M/S pressed once used to start the game silent.
		difficulty = Mathf.Clamp(cf.GetValue("game", "difficulty", 1).AsInt32(), 0, 2);
		// unlocked rounds are NOT restored: every launch starts with only round 1 open
		musicVol = Mathf.Clamp(cf.GetValue("audio", "music_vol", 1.0).AsSingle(), 0f, 1f);
		sfxVol = Mathf.Clamp(cf.GetValue("audio", "sfx_vol", 1.0).AsSingle(), 0f, 1f);
		for (int i = 0; i < endlessBest.Length; i++)
			endlessBest[i] = cf.GetValue("endless", i.ToString(), 0).AsInt32();
	}

	void SaveSettings()
	{
		var cf = new ConfigFile();
		cf.SetValue("game", "difficulty", difficulty);
		cf.SetValue("audio", "music_vol", musicVol);
		cf.SetValue("audio", "sfx_vol", sfxVol);
		for (int i = 0; i < endlessBest.Length; i++)
			if (endlessBest[i] > 0)
				cf.SetValue("endless", i.ToString(), endlessBest[i]);
		cf.Save("user://settings.cfg");
	}

	void ApplyAudio()
	{
		music.VolumeDb = musicOn ? musicBaseDb + VolDb(musicVol) : -80f;
		hud.SetAudio(musicOn, sfxOn);
		hud.SetVolumes(musicVol, sfxVol);
	}

	void ToggleMusic()
	{
		musicOn = !musicOn;
		ApplyAudio();
		SaveSettings();
	}

	void ToggleSound()
	{
		sfxOn = !sfxOn;
		ApplyAudio();
		SaveSettings();
	}

	void TogglePause()
	{
		if (!paused && state != GameState.Playing)
			return;
		SetPaused(!paused);
	}

	void SetPaused(bool on)
	{
		if (paused == on)
			return;
		paused = on;
		GetTree().Paused = on;
		if (on)
		{
			var names = new string[4];
			for (int i = 0; i < 4; i++)
				names[i] = LevelData.All[i].Name;
			hud.SetPauseRounds(endless ? -1 : levelIdx, unlocked, names);
		}
		hud.ShowPause(on);
	}

	void QuitToMenu()
	{
		SetPaused(false);
		GoToLevelSelect();
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is not InputEventKey ke || !ke.Pressed || ke.Echo)
			return;
		var k = ke.Keycode;
		if (k == Key.F11)
		{
			bool full = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
			DisplayServer.WindowSetMode(full ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
			return;
		}
		if (state == GameState.Menu)
		{
			if (k == Key.Left || k == Key.A) { SetDifficulty(difficulty - 1); return; }
			if (k == Key.Right || k == Key.D) { SetDifficulty(difficulty + 1); return; }
			if (k == Key.Key1 || k == Key.Kp1) { SetDifficulty(0); return; }
			if (k == Key.Key2 || k == Key.Kp2) { SetDifficulty(1); return; }
			if (k == Key.Key3 || k == Key.Kp3) { SetDifficulty(2); return; }
		}
		if (state == GameState.LevelSelect)
		{
			int n = selectedLevel;
			if (k == Key.Left || k == Key.A)
				n--;
			else if (k == Key.Right || k == Key.D)
				n++;
			else if (k >= Key.Key1 && k <= Key.Key4)
				n = (int)k - (int)Key.Key1;
			else if (k == Key.E)
			{
				StartEndless();
				return;
			}
			else if (k == Key.Backspace)
			{
				GoToMenu();
				return;
			}
			n = Mathf.Clamp(n, 0, 3);
			if (n != selectedLevel)
			{
				selectedLevel = n;
				RefreshLevelSelect();
				return;
			}
		}
		if (state == GameState.Interlude && k == Key.Backspace)
		{
			GoToLevelSelect();
			return;
		}
		if (!(k == Key.Space || k == Key.Enter || k == Key.KpEnter))
			return;
		if (state == GameState.Menu)
		{
			GoToLevelSelect();
		}
		else if (state == GameState.LevelSelect)
		{
			StartSelected();
		}
		else if (state == GameState.Interlude)
		{
			if (!retry)
				levelIdx++;
			StartLevel();
		}
		else if (state == GameState.End)
		{
			GoToLevelSelect();
		}
	}

	public override void _Process(double delta)
	{
		float d = (float)delta;
		clock += d;
		if (speechLeft > 0f)
		{
			speechLeft -= d;
			if (speechLeft <= 0f)
				speech.Visible = false;
			else
				speech.Position = new Vector2(Mathf.Clamp(player.Position.X - speech.Size.X / 2f, 10f, W - speech.Size.X - 10f), player.Position.Y - 135f);
		}
		sea.Position = new Vector2(0f, Mathf.Sin(clock * 1.5f) * 4f);
		if (state == GameState.Playing)
			UpdateGame();
	}

	float LevelTime() => (endless ? EndlessLen : LevelData.All[levelIdx].Duration) - (float)levelTimer.TimeLeft;

	void UpdateGame()
	{
		if (levelIdx == 3 && bossDown)
			return;
		var c = LevelData.All[levelIdx];
		float t = LevelTime();
		if (levelIdx == 3)
			MoveBoss();
		player.Wind = (c.Wind > 0f && !endless) ? Mathf.Sin(t * 0.6f) * c.Wind : 0f;   // no wind in endless mode

		float supraAt = endless ? 25f + 45f * supraIdx : c.Duration * (supraIdx == 0 ? 0.33f : 0.66f);
		if ((endless || supraIdx < 2) && t >= supraAt)
		{
			supraIdx++;
			Spawn(SupraScene, Rf(80f, W - 80f), 200f);
		}

		string target = endless ? $"Endless  best: {endlessBest[difficulty]}" : (levelIdx < 3 ? $"Goal: {levelScore} / {TargetFor(levelIdx)}" : "Toast the Devi to sleep!");
		string bonus = doubleTimer.IsStopped() ? "" : $"x2  {doubleTimer.TimeLeft:0.0} s";
		string shield = shieldTimer.IsStopped() ? "" : $"Shielded  {shieldTimer.TimeLeft:0.0} s";
		string hint = "";
		if (levelIdx == 0 && t >= 3f && t < 9f)
			hint = "Move: Arrow keys or A / D";
		else if (levelIdx == 0 && t >= 9f && t < 15f)
			hint = "Leaf = 1 point, grapes = 3 points";
		else if (levelIdx == 0 && t >= 15f && t < 21f)
			hint = "Qvevri = shield, supra = double points. Avoid forks!";
		if (levelIdx == 3 && t >= 3f && t < 8f)
			hint = "Catch the harvest to toast the Devi to sleep!";
		else if (levelIdx == 3 && t >= 8f && t < 13f)
			hint = "Avoid the lanes marked in red!";
		float banner = t < 3f ? Mathf.Clamp(3f - t, 0f, 1f) : 0f;
		hud.UpdateStatus(lives, score, (endless ? "Endless" : c.Name) + " - " + LevelData.DifficultyNames[difficulty], endless ? 0f : t / c.Duration, target, bonus, shield, hint, banner);
	}

	Item Spawn(PackedScene scene, float x, float speed)
	{
		var it = scene.Instantiate<Item>();
		float y = it.ItemKind == Item.Kind.GiantFork ? -270f : it.ItemKind == Item.Kind.Fork ? -80f : -60f;
		it.Position = new Vector2(x, y);
		it.FallSpeed = speed;
		items.AddChild(it);
		return it;
	}

	Item SpawnFork(float x, float speed)
	{
		if (!forkWarned)
		{
			forkWarned = true;
			Say("Oh no! Forks!");
		}
		var it = Spawn(ForkScene, x, speed);
		it.Scale = Vector2.One * Rf(0.9f, 1.15f);
		it.SpinSpeed = 0f;   // forks fall straight, tines down - no tilting or spinning
		it.Rotation = 0f;
		return it;
	}

	void OnSpawnTimeout()
	{
		if (state != GameState.Playing)
			return;
		var c = LevelData.All[levelIdx];
		float t = LevelTime();
		float prog = t / c.Duration;
		float sm = Mathf.Min(2f, 1f + 0.3f * prog);
		bool early = levelIdx == 0 && t < 20f;
		float rp = early ? 0f : c.ForkChance + (endless ? Mathf.Min(0.15f, t / 1200f) : 0f);
		float r = GD.Randf();
		float x = Rf(50f, W - 50f);
		float v = c.Speed * sm * Rf(0.9f, 1.1f);
		if (r < rp)
		{
			if (levelIdx == 3)
			{
				// the Devi spits forks from his mouth
				var thrown = SpawnFork(Mathf.Clamp(bossX + Rf(-90f, 90f), 50f, W - 50f), v);
				thrown.Position = new Vector2(thrown.Position.X, boss.Position.Y + 90f);
			}
			else
				SpawnFork(x, v);
			if (c.Dbl && GD.Randf() < 0.45f)
				SpawnFork(Mathf.Clamp(x + Rf(-160f, 160f), 50f, W - 50f), v * 0.95f);
		}
		else if (r < rp + 0.03f)
			Spawn(QvevriScene, x, v * 0.8f);
		else if (r < rp + 0.28f && !early)
			Spawn(GrapesScene, x, v);
		else
			Spawn(VineLeafScene, x, v);
		spawnTimer.Start(c.Interval * Rf(0.7f, 1.3f) / sm);
	}

	void OnWaveTimeout()
	{
		if (state != GameState.Playing)
			return;
		var c = LevelData.All[levelIdx];
		float sm = Mathf.Min(2f, 1f + 0.3f * (LevelTime() / c.Duration));
		int slots = 26;
		bool bossStorm = levelIdx == 3;
		int gapW = bossStorm ? 7 : (endless ? 5 : 4);   // the boss storm leaves a wider gap...
		int gap = GD.RandRange(1, slots - gapW - 2);
		if (bossStorm || endless)
		{
			// ...and opens it close to the player, so the storm can always be dodged
			int ps = Mathf.Clamp((int)(player.Position.X / (W / slots)), 0, slots - 1);
			int centre = Mathf.Clamp(ps + GD.RandRange(-4, 4), gapW / 2 + 1, slots - gapW / 2 - 2);
			gap = centre - gapW / 2;
		}
		for (int k = 0; k < slots; k++)
		{
			if (k >= gap && k < gap + gapW)
				continue;
			SpawnFork((k + 0.5f) * W / slots, (bossStorm ? 220f : 260f) * sm);
		}
		AddPopup(new Vector2(W * 0.5f - 60f, 160f), "Fork storm!", new Color("#fff0f6"));
		PlaySfx("storm");
		Say("Fork storm! Run!");
		if (bossStorm)
			bossTimer.Start(Math.Max(bossTimer.TimeLeft, 4.5));   // no giant fork right after a storm; storms only come with a new phase
		else
			waveTimer.Start(endless ? 25.0 : c.Avalanche);
	}

	void OnBossTimeout()
	{
		if (state != GameState.Playing || bossDown)
			return;
		int count = 1;   // never two giant-fork lanes at once
		var lanes = new List<int>();
		while (lanes.Count < count)
		{
			int l = GD.RandRange(0, Lanes - 1);
			if (!lanes.Contains(l))
				lanes.Add(l);
		}
		PlaySfx("warning");
		if (speechLeft <= 0f)
			Say("Giant fork! Dodge!");
		foreach (var l in lanes)
		{
			var w = LaneWarningScene.Instantiate<LaneWarning>();
			w.Position = new Vector2((l + 0.5f) * W / Lanes, 0f);
			w.Expired += OnWarningExpired;
			warnings.AddChild(w);
		}
		bossTimer.Start(Mathf.Lerp(5.2f, 3.4f, bossPhase / 2f));
	}

	void OnWarningExpired(float x)
	{
		if (state == GameState.Playing)
			Spawn(GiantForkScene, x, 520f);
	}

	void OnItemTouched(Item it)
	{
		if (state != GameState.Playing || it.IsQueuedForDeletion())
			return;
		var p = it.GlobalPosition;
		bool shielded = !shieldTimer.IsStopped();
		bool recovering = !hitTimer.IsStopped();
		switch (it.ItemKind)
		{
			case Item.Kind.VineLeaf:
				AddPoints(it.Points, p);
				Burst(p, new Color("#8fd36b"));
				PlaySfx("vineleaf");
				player.PlaySteam();
				it.QueueFree();
				break;
			case Item.Kind.Grapes:
				AddPoints(it.Points, p);
				Burst(p, new Color("#c77dff"));
				PlaySfx("grapes");
		if (speechLeft <= 0f && GD.Randf() < 0.15f)
			Say("Yummy grapes!", 1.4f);
				it.QueueFree();
				break;
			case Item.Kind.Qvevri:
				AddPoints(it.Points, p);
				shieldTimer.Start(5.0);
				player.SetShield(true);
				Say("Safe in the qvevri!");
				Burst(p, new Color("#ffd166"));
				PlaySfx("qvevri");
				it.QueueFree();
				break;
			case Item.Kind.Supra:
				doubleTimer.Start(8.0);
				player.SetDouble(true);
				Say("Feast time! Double points!");
				AddPopup(p, "x2", new Color("#fff1a8"));
				PlaySfx("supra");
				Burst(p, new Color("#fff1a8"));
				it.QueueFree();
				break;
			case Item.Kind.Fork:
				if (shielded)
				{
					PlaySfx("block");
					Burst(p, new Color("#cfd3dc"));
					it.QueueFree();
				}
				else if (!recovering)
				{
					Hurt();
					Burst(p, new Color("#cfd3dc"));
					it.QueueFree();
				}
				break;
			case Item.Kind.GiantFork:
				if (!shielded && !recovering)
					Hurt();
				break;
		}
	}

	void AddPoints(int n, Vector2 p)
	{
		int v = doubleTimer.IsStopped() ? n : n * 2;
		score += v;
		levelScore += v;
		AddPopup(p, "+" + v, new Color("#fff0f6"));
		if (levelIdx == 3)
			ThrowAtBoss(v, p);
		else if (state == GameState.Playing && !endless && levelScore >= TargetFor(levelIdx))
			CallDeferred(nameof(FinishLevel)); // goal reached: end the level right away, no more waiting for the timer
	}

	void Hurt()
	{
		lives--;
		PlaySfx("hurt");
		string[] ouch = { "Ouch!", "Not my dough!", "Careful, I'm fragile!" };
		Say(ouch[GD.RandRange(0, ouch.Length - 1)], 1.4f);
		player.Flash();
		player.Blinking = true;
		hitTimer.Start(1.4);
		if (lives <= 0)
			OutOfLives();
	}

	void Burst(Vector2 pos, Color col)
	{
		var burst = new CpuParticles2D
		{
			Position = pos,
			Amount = 10,
			Lifetime = 0.6f,
			OneShot = true,
			Explosiveness = 1f,
			Direction = Vector2.Up,
			Spread = 180f,
			InitialVelocityMin = 60f,
			InitialVelocityMax = 160f,
			Gravity = new Vector2(0f, 200f),
			ScaleAmountMin = 3f,
			ScaleAmountMax = 5f,
			Color = col,
			Emitting = true
		};
		effects.AddChild(burst);
		GetTree().CreateTimer(1.0).Timeout += burst.QueueFree;
	}

	void Say(string text, float seconds = 1.8f)
	{
		speech.Text = text;
		speech.ResetSize();
		speech.Visible = true;
		speechLeft = seconds;
		speech.Position = new Vector2(Mathf.Clamp(player.Position.X - speech.Size.X / 2f, 10f, W - speech.Size.X - 10f), player.Position.Y - 135f);
	}

	void AddPopup(Vector2 pos, string text, Color col, float time = 0.9f, int size = 28)
	{
		var label = new Label { Text = text, Position = pos - new Vector2(20f, 20f) };
		label.AddThemeFontSizeOverride("font_size", size);
		label.AddThemeColorOverride("font_color", col);
		effects.AddChild(label);
		var tween = CreateTween();
		tween.SetParallel();
		tween.TweenProperty(label, "position:y", label.Position.Y - 60f, time);
		tween.TweenProperty(label, "modulate:a", 0f, Mathf.Min(0.9f, time)).SetDelay(Mathf.Max(0f, time - 0.9f));
		tween.Chain().TweenCallback(Callable.From(label.QueueFree));
	}

	// ---------- Final boss: the Devi ----------

	void BuildBoss()
	{
		bossTex = new[]
		{
			GD.Load<Texture2D>("res://assets/devi_angry.png"),
			GD.Load<Texture2D>("res://assets/devi_tipsy.png"),
			GD.Load<Texture2D>("res://assets/devi_sleepy.png"),
			GD.Load<Texture2D>("res://assets/devi_asleep.png")
		};
		boss = new Node2D { Visible = false };
		bossSprite = new Sprite2D { Texture = bossTex[0], Scale = Vector2.One * 0.62f };
		boss.AddChild(bossSprite);
		boss.AddChild(new ColorRect
		{
			Color = new Color(0.08f, 0.02f, 0.12f, 0.85f),
			Position = new Vector2(-BossBarW / 2f - 3f, 126f),
			Size = new Vector2(BossBarW + 6f, 20f)
		});
		bossBarFill = new ColorRect
		{
			Color = new Color("#ff6f91"),
			Position = new Vector2(-BossBarW / 2f, 129f),
			Size = new Vector2(BossBarW, 14f)
		};
		boss.AddChild(bossBarFill);
		var name = new Label { Text = "Devi", Position = new Vector2(-18f, 146f) };
		name.AddThemeFontSizeOverride("font_size", 20);
		name.AddThemeColorOverride("font_color", new Color("#fff0f6"));
		boss.AddChild(name);
		AddChild(boss);
		MoveChild(boss, items.GetIndex()); // items and forks draw in front of the boss
	}

	void StartBossFight()
	{
		var c = LevelData.All[levelIdx];
		bossHp = TargetFor(levelIdx);
		bossPhase = 0;
		bossDown = false;
		bossX = W * 0.5f;
		bossShake = Vector2.Zero;
		bossSprite.Texture = bossTex[0];
		bossSprite.Modulate = Colors.White;
		boss.Position = new Vector2(bossX, 200f);
		boss.Visible = true;
		UpdateBossBar();
	}

	void MoveBoss()
	{
		float speed = 0.5f + 0.25f * bossPhase;
		bossX = W * 0.5f + Mathf.Sin(clock * speed) * 420f;
		bossShake *= 0.8f;
		boss.Position = new Vector2(bossX, 200f + Mathf.Sin(clock * 2f) * 8f) + bossShake;
	}

	void UpdateBossBar()
	{
		var c = LevelData.All[levelIdx];
		float frac = Mathf.Clamp(bossHp / (float)TargetFor(levelIdx), 0f, 1f);
		bossBarFill.Size = new Vector2(BossBarW * frac, 14f);
		bossBarFill.Color = bossPhase == 0 ? new Color("#ff6f91") : bossPhase == 1 ? new Color("#ffb347") : new Color("#9d7bff");
	}

	void ThrowAtBoss(int dmg, Vector2 from)
	{
		if (bossDown)
			return;
		var orb = new Polygon2D { Color = new Color("#ffd166"), Position = from };
		var pts = new Vector2[12];
		for (int i = 0; i < pts.Length; i++)
			pts[i] = new Vector2(Mathf.Cos(i * Mathf.Tau / 12f), Mathf.Sin(i * Mathf.Tau / 12f)) * 9f;
		orb.Polygon = pts;
		effects.AddChild(orb);
		var tween = CreateTween();
		tween.TweenMethod(Callable.From<float>(t =>
		{
			if (IsInstanceValid(orb))
				orb.Position = from.Lerp(boss.Position + new Vector2(0f, 40f), t * t);
		}), 0f, 1f, 0.4);
		tween.TweenCallback(Callable.From(() =>
		{
			orb.QueueFree();
			BossHit(dmg);
		}));
	}

	void BossHit(int dmg)
	{
		if (state != GameState.Playing || levelIdx != 3 || bossDown)
			return;
		var c = LevelData.All[levelIdx];
		bossHp = Math.Max(0, bossHp - dmg);
		PlaySfx("bosshit");
		bossShake = new Vector2(Rf(-8f, 8f), Rf(-6f, 6f));
		bossSprite.Modulate = new Color(1.6f, 1.4f, 1.6f);
		CreateTween().TweenProperty(bossSprite, "modulate", Colors.White, 0.2);
		Burst(boss.Position + new Vector2(0f, 40f), new Color("#ffd166"));
		if (bossHp <= 0)
		{
			DefeatBoss();
			return;
		}
		float frac = bossHp / (float)TargetFor(levelIdx);
		int phase = frac > 0.66f ? 0 : frac > 0.33f ? 1 : 2;
		if (phase > bossPhase)
			EnterBossPhase(phase);
		UpdateBossBar();
	}

	void EnterBossPhase(int phase)
	{
		bossPhase = phase;
		bossSprite.Texture = bossTex[phase];
		PlaySfx("roar");
		AddPopup(new Vector2(boss.Position.X - 90f, 340f), phase == 1 ? "The Devi is tipsy!" : "The Devi is flailing!", new Color("#ffd166"));
		OnWaveTimeout(); // fork storm
		Say(phase == 1 ? "He's getting tipsy!" : "He's flailing! Keep going!", 2.2f);
	}

	void DefeatBoss()
	{
		bossDown = true;
		spawnTimer.Stop();
		waveTimer.Stop();
		bossTimer.Stop();
		levelTimer.Stop();
		ClearChildren(items);
		ClearChildren(warnings);
		player.Active = false;
		music.Stop();
		bossSprite.Texture = bossTex[3];
		bossBarFill.Size = new Vector2(0f, 14f);
		PlaySfx("bossdown");
		for (int i = 0; i < 4; i++)
			Burst(boss.Position + new Vector2(Rf(-100f, 100f), Rf(-40f, 80f)), i % 2 == 0 ? new Color("#ffd166") : new Color("#c77dff"));
		AddPopup(new Vector2(Mathf.Clamp(boss.Position.X - 140f, 40f, W - 340f), 330f), "Gaumarjos!", new Color("#fff1a8"), 3.0f, 56);
		Say("We did it!", 3.0f);
		CreateTween().TweenProperty(boss, "position:y", boss.Position.Y + 30f, 1.2);
		GetTree().CreateTimer(3.6, false).Timeout += () =>
		{
			if (state == GameState.Playing && bossDown)
				Finish(true);
		};
	}

	void FinishLevel()
	{
		if (state != GameState.Playing)
			return;
		if (endless)
		{
			EndEndless();   // the one-hour timer ran out
			return;
		}
		var c = LevelData.All[levelIdx];
		if (levelIdx == 3 && bossDown)
			return;
		string title;
		string sub;
		if (levelIdx != 3 && levelScore >= TargetFor(levelIdx))
		{
			bool bonus = lives < MaxLives;
			lives = Math.Min(MaxLives, lives + 1);
			title = "Level complete!";
			sub = levelIdx + 1 == 3 ? "Final boss: the Devi of the Caucasus!" : "Next: " + LevelData.All[levelIdx + 1].Name;
			if (bonus)
				sub += "   (+1 life)";
			retry = false;
			if (levelIdx < 3 && unlocked < levelIdx + 1)
			{
				unlocked = levelIdx + 1;   // the next round opens
				SaveSettings();
			}
		}
		else
		{
			score -= levelScore;
			title = levelIdx == 3 ? "The Devi is still awake!" : "Not enough points collected";
			sub = "Try again: " + c.Name;
			retry = true;
		}
		StopAll();
		PlaySfx(retry ? "fail" : "complete");
		state = GameState.Interlude;
		hud.ShowInterlude(title, sub, score);
	}

	// Out of lives: retry the SAME round (with full lives) instead of ending the whole game.
	void OutOfLives()
	{
		if (state != GameState.Playing)
			return;
		if (endless)
		{
			EndEndless();
			return;
		}
		var c = LevelData.All[levelIdx];
		score -= levelScore;
		lives = MaxLives;
		retry = true;
		StopAll();
		PlaySfx("gameover");
		state = GameState.Interlude;
		hud.ShowInterlude("Out of lives!", "Try again: " + c.Name + "   (Backspace: choose round)", score);
	}

	void Finish(bool win)
	{
		if (win)
			endlessOpen = true;   // the Devi is beaten: endless mode opens
		StopAll();
		PlaySfx(win ? "win" : "gameover");
		state = GameState.End;
		hud.ShowEnd(win, score);
	}
}
