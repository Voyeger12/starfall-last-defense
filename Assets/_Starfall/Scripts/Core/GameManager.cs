using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Starfall
{
    public enum GameState { Boot, Menu, Playing, Paused, GameOver }

    /// <summary>
    /// Composition root and game state machine (Menu → Playing ⇄ Paused → GameOver → Menu/Retry).
    /// Creates every subsystem at start-up; systems talk to each other through this object.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }
        public static readonly int[] FpsOptions = { 0, 60, 120, 144, 240 };

        [SerializeField] GameDatabase database;
        [SerializeField] Camera mainCamera;
        [SerializeField] Volume postVolume;

        public GameDatabase Database => database;
        public Camera MainCamera => mainCamera;
        public GameState State { get; private set; } = GameState.Boot;
        public bool RunEnding { get; private set; }
        public bool ChoosingUpgrade { get; private set; }
        public int Lives { get; private set; }
        public int StartWave { get; set; } = 1;
        /// <summary>What the next <see cref="StartRun"/> launches (set by the menu: campaign or endless).</summary>
        public RunMode Mode { get; set; } = RunMode.Campaign;

        public TimeController TimeCtl { get; private set; }
        public AudioManager Audio { get; private set; }
        public FXManager FX { get; private set; }
        public CameraRig CamRig { get; private set; }
        public PostFX Post { get; private set; }
        public BackgroundController Background { get; private set; }
        public CombatSystem Combat { get; private set; }
        public WaveDirector Waves { get; private set; }
        public ScoreSystem Score { get; private set; }
        public UIManager UI { get; private set; }
        public PlayerShip Player { get; private set; }
        public ShieldGrid Grid { get; private set; }
        public UpgradeSystem Upgrades { get; private set; }
        public ColonyDevelopment Colony { get; private set; }
        public RunEffects Effects { get; private set; }

        public bool IsGameplayActive => State == GameState.Playing;

        int lastScreenW, lastScreenH;
        bool transitioning;
        int stateFrame;
        Coroutine gameOverRoutine;
        int creditsBanked;
        public bool InDepot { get; private set; }
        /// <summary>True during the training simulation: no damage to hull or city, no progress recorded.</summary>
        public bool InSimulation { get; private set; }
        TrainingMission training;
        public TrainingMission Training => InSimulation ? training : null;
        Coroutine trainingRoutine;

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;
            if (database == null) database = Resources.Load<GameDatabase>("GameDatabase");
            CombatTuning.Current = database.tuning != null ? database.tuning : ScriptableObject.CreateInstance<CombatTuning>();

            SaveSystem.Load();
            Achievements.CreditExisting();
            if (!AutoTest.Requested) ApplyDisplaySettings();
            ApplyPerformanceSettings();
            Arena.Fit(mainCamera);
            lastScreenW = Screen.width;
            lastScreenH = Screen.height;

            TimeCtl = Create<TimeController>("Time");
            Audio = Create<AudioManager>("Audio");
            Audio.Init(database);
            CamRig = mainCamera.gameObject.AddComponent<CameraRig>();
            Post = Create<PostFX>("PostFX");
            Post.Init(postVolume);
            Background = Create<BackgroundController>("Background");
            Background.Init(database, mainCamera);
            FX = Create<FXManager>("FX");
            FX.Init(database);
            Upgrades = Create<UpgradeSystem>("Upgrades");
            Upgrades.Init(database);
            Colony = Create<ColonyDevelopment>("Colony");
            Grid = Create<ShieldGrid>("AegisGrid");
            Grid.Init(database);
            Combat = Create<CombatSystem>("Combat");
            Combat.Init(database);
            Combat.SetGrid(Grid);
            Score = Create<ScoreSystem>("Score");
            Waves = Create<WaveDirector>("Waves");
            Waves.Init(database);
            UI = Create<UIManager>("UI");
            UI.Init(database);
            Effects = Create<RunEffects>("RunEffects");
            Effects.Init(database);

            Player = Instantiate(database.playerPrefab);
            Player.name = "Player";
            Player.Init(database);
            Player.ApplyShip(SelectedShip);
            ApplyPerformanceSettings();

            SaveSystem.ProfileChanged += OnProfileChanged;
            if (AutoTest.Requested) gameObject.AddComponent<AutoTest>();
        }

        /// <summary>Another pilot profile was loaded: its ship, achievements and prototype shelf take over.</summary>
        void OnProfileChanged()
        {
            Achievements.CreditExisting();
            Prototypes.Validate();
            if (State == GameState.Menu)
            {
                Player.ApplyShip(SelectedShip);
                Player.SetMenuMode(true);
            }
        }

        T Create<T>(string objName) where T : Component
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        /// <summary>Hull in use: the hangar choice, or the day's ship during a daily challenge.</summary>
        public int SelectedShipIndex => database.ships == null || database.ships.Count == 0 ? 0
            : DailyChallenge.Active ? DailyChallenge.ShipIndex(database.ships.Count) : Mathf.Clamp(SaveSystem.Meta.ship, 0, database.ships.Count - 1);

        public ShipDefinition SelectedShip => database.ships != null && database.ships.Count > 0 ? database.ships[SelectedShipIndex] : null;

        /// <summary>Starts the daily challenge run directly (no hangar: ship and rules are fixed for the day).</summary>
        public void StartDaily()
        {
            if (transitioning) return;
            DailyChallenge.Begin();
            StartRun();
        }

        void Start()
        {
            // the automated test skips the intro unless it is asked to film it
            if (AutoTest.Requested && !AutoTest.IntroWanted) StartCoroutine(MenuRoutine(true));
            else StartCoroutine(BootRoutine());
        }

        /// <summary>First launch flow: studio card → photosensitivity notice → title over the live scene → main menu.</summary>
        IEnumerator BootRoutine()
        {
            transitioning = true;
            CleanupGameplay();
            SetState(GameState.Menu);
            Player.ApplyShip(SelectedShip);
            Player.SetMenuMode(true);
            Post.SetDesaturated(false);
            yield return UI.Intro.PlayFront();
            UI.SetFade(0f);
            Audio.PlayMusic(database.musicMenu, 2.5f);
            yield return UI.Intro.PlayTitle(() => UI.ShowMainMenu());
            transitioning = false;
        }

        void Update()
        {
            if (Screen.width != lastScreenW || Screen.height != lastScreenH)
            {
                lastScreenW = Screen.width;
                lastScreenH = Screen.height;
                Arena.Fit(mainCamera);
                Background.Refit();
                Grid.Layout();
            }

            if (State == GameState.Playing && !RunEnding && !transitioning && !ChoosingUpgrade && Time.frameCount != stateFrame && GameInput.PausePressed)
                Pause();
        }

        void SetState(GameState s)
        {
            State = s;
            stateFrame = Time.frameCount;
        }

        // ------------------------------------------------------------------ settings
        public static List<Vector2Int> AvailableResolutions()
        {
            var list = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (v.x >= 1024 && v.y >= 576 && !list.Contains(v)) list.Add(v);
            }
            if (list.Count == 0) list.Add(new Vector2Int(Display.main.systemWidth, Display.main.systemHeight));
            list.Sort((a, b) => (b.x * b.y).CompareTo(a.x * a.y));
            return list;
        }

        /// <summary>Display mode and resolution (not applied in the editor or during automated tests).</summary>
        public void ApplyDisplaySettings()
        {
            if (Application.isEditor || AutoTest.Requested) return;
            var s = SaveSystem.Settings;
            var mode = s.displayMode == 1 ? FullScreenMode.ExclusiveFullScreen : s.displayMode == 2 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            int w = s.resW > 0 ? s.resW : Display.main.systemWidth;
            int h = s.resH > 0 ? s.resH : Display.main.systemHeight;
            if (mode == FullScreenMode.Windowed && s.resW <= 0)
            {
                w = Mathf.Min(1600, Display.main.systemWidth);
                h = Mathf.Min(900, Display.main.systemHeight);
            }
            Screen.SetResolution(w, h, mode);
        }

        /// <summary>VSync, frame cap and visual quality.</summary>
        public void ApplyPerformanceSettings()
        {
            var s = SaveSystem.Settings;
            QualitySettings.vSyncCount = s.vsync ? 1 : 0;
            int cap = FpsOptions[Mathf.Clamp(s.fpsLimit, 0, FpsOptions.Length - 1)];
            Application.targetFrameRate = s.vsync || cap == 0 ? -1 : cap;
            FXManager.Density = s.quality == 0 ? 0.5f : s.quality == 1 ? 0.75f : 1f;
            if (Post != null) Post.SetQuality(s.quality);
        }

        // ------------------------------------------------------------------ flow
        IEnumerator MenuRoutine(bool instant)
        {
            transitioning = true;
            if (!instant) yield return UI.Fade(1f, 0.35f);
            CleanupGameplay();
            SetState(GameState.Menu);
            Player.ApplyShip(SelectedShip);
            Player.SetMenuMode(true);
            Post.SetDesaturated(false);
            UI.ShowMainMenu();
            Audio.PlayMusic(database.musicMenu, instant ? 2.5f : 1f);
            yield return UI.Fade(0f, instant ? 1.2f : 0.5f);
            transitioning = false;
        }

        public void StartRun()
        {
            if (transitioning) return;
            StartCoroutine(StartRunRoutine());
        }

        IEnumerator StartRunRoutine()
        {
            transitioning = true;
            yield return UI.Fade(1f, 0.35f);
            InSimulation = false;
            UI.SetSimulation(false);
            CleanupGameplay();
            if (!DailyChallenge.Active) RunRng.Clear();
            if (!DailyChallenge.Active && Mode == RunMode.Campaign) Campaign.Begin();
            else Campaign.End();
            if (!DailyChallenge.Active && Mode == RunMode.Endless) Endless.Begin();
            else Endless.End();
            Radio.BeginAttempt();
            Achievements.BeginRun();
            DamageNumbers.Clear();
            Score.ResetRun(database.player.extraLifeScore);
            creditsBanked = 0;
            Upgrades.ResetRun(Progression.Perk(Progression.PerkReroll));
            Prototypes.BeginRun();
            Effects.ResetRun();
            Colony.ResetRun();
            Lives = database.player.lives + Progression.Perk(Progression.PerkLife);
            RunEnding = false;
            Post.SetDesaturated(false);
            Player.ApplyShip(SelectedShip);
            Player.SetMenuMode(false);
            Player.BeginRun();
            // permanent hangar perk: hull plating for every ship (the dome itself grows through the colony)
            if (Progression.Perk(Progression.PerkHull) > 0) Player.AddMaxHull(Progression.Perk(Progression.PerkHull));
            // dome strength comes from the difficulty; the Glass Dome daily halves it
            Grid.BeginRun(DailyChallenge.Is(DailyModifier.GlassDome) ? Mathf.Max(2, Progression.Difficulty.domeHp / 2) : Progression.Difficulty.domeHp);
            if (Campaign.Active) RestoreCampaign();
            Background.SetTheme(Campaign.Active ? Campaign.Current.theme : BackgroundController.SpaceTheme.Default, true);
            if (DailyChallenge.Active)
            {
                // the day's rules
                if (DailyChallenge.Is(DailyModifier.BountyHunt)) ApplyCard(UpgradeId.Bounty);
                if (DailyChallenge.Is(DailyModifier.Ironclad)) ApplyCard(UpgradeId.Concussive);
                if (DailyChallenge.Is(DailyModifier.GlassCannon)) ApplyCard(UpgradeId.GlassCannon);
                if (DailyChallenge.Is(DailyModifier.IronHull)) Player.AddMaxHull(1);
                if (DailyChallenge.Is(DailyModifier.SecondWind)) Lives++;
                if (DailyChallenge.NoRerolls) Upgrades.RerollsLeft = 0;
                if (DailyChallenge.Is(DailyModifier.HeadStart))
                {
                    GrantRandomCard(1, "HEAD START");
                    GrantRandomCard(1, "HEAD START");
                }
            }
            // prototypes that act once at launch
            if (Prototypes.Equipped(ProtoId.EscortWing)) ApplyCard(UpgradeId.Drone);
            if (Prototypes.Equipped(ProtoId.BlackBox)) GrantRandomCard(1, null);
            if (Prototypes.Equipped(ProtoId.Heirloom)) Upgrades.EpicOfferPending = true;
            phoenixUsed = false;
            if (Progression.Perk(Progression.PerkArsenal) > 0)
            {
                var pick = new[] { PowerUpType.Spread, PowerUpType.Laser, PowerUpType.Overdrive }[Random.Range(0, 3)];
                Player.Weapons.Collect(pick, Player.Position);
            }
            SetState(GameState.Playing);
            UI.ShowHUD();
            Audio.PlayMusic(database.musicCombat, 0.8f);
            Background.Warp(1.6f, 7f);
            Waves.BeginRun(Campaign.Active ? Campaign.FirstWave(Campaign.Current.number) + Mathf.Max(0, Campaign.TestStartWave - 1) : Mathf.Max(1, StartWave));
            yield return UI.Fade(0f, 0.45f);
            transitioning = false;
            if (DailyChallenge.Active)
                UI.Announce(Loc.T("DAILY CHALLENGE") + "  ·  " + DailyChallenge.RulesTitle(), Theme.Accent2, 2.6f);
            else if (Endless.Active)
                UI.Announce(Loc.T("ENDLESS MODE") + "  ·  " + Loc.T("A NEW RULE EVERY 10 WAVES"), Theme.Accent2, 2.6f);
            yield return new WaitForSeconds(2.2f);
            Tutorial.Trigger(TutorialHint.Move);
        }

        /// <summary>An act starts where the last one ended: colony, kept cards and the campaign score.</summary>
        void RestoreCampaign()
        {
            var save = Campaign.Snapshot;
            Colony.Restore(save.colonyLevel, save.colonyPoints, save.colonyRanks);
            foreach (int id in save.keptCards) ApplyCard((UpgradeId)id);
            Score.Restore(save.score);
            // the carried score was already paid out in credits
            creditsBanked = Progression.CreditsForRun(Score.Stats);
        }

        /// <summary>How many levels of a card the campaign already carries from earlier acts.</summary>
        public static int KeptLevel(UpgradeId id)
        {
            int n = 0;
            foreach (int k in Campaign.Snapshot.keptCards) if (k == (int)id) n++;
            return n;
        }

        /// <summary>
        /// The act boss fell: the colony grows, credits are paid, the player picks the cards to keep and the
        /// campaign is saved at the start of the next act. Then on to the hangar (next act) or the main menu.
        /// </summary>
        public IEnumerator ActComplete()
        {
            var act = Campaign.Current;
            Colony.LevelUp();
            int earned = BankCredits();
            Audio.Play(SfxId.Highscore);
            UI.Announce(Loc.F("ACT {0} COMPLETE", act.number), Theme.Accent2, 2.4f);
            Radio.Cue(RadioCue.ActEnd);
            yield return new WaitForSeconds(1.6f);
            if (earned > 0) UI.Announce(Loc.F("+{0} CREDITS", earned.ToString("N0")), new Color(1f, 0.85f, 0.4f), 1.2f);
            yield return new WaitForSeconds(1.4f);
            // let the closing radio lines finish before the act screen covers the HUD
            for (float t = 0f; UI.RadioBusy && t < 10f; t += Time.deltaTime) yield return null;
            ChoosingUpgrade = true;
            TimeCtl.Paused = true;
            Audio.SetLaser(false);

            // cards that gained levels in this act can be kept
            var choices = new List<UpgradeDefinition>();
            foreach (var u in database.upgrades)
                if (u != null && Upgrades.Level(u.id) > KeptLevel(u.id)) choices.Add(u);
            bool done = false, next = false;
            List<UpgradeDefinition> keep = null;
            UI.ShowActComplete(act, Score.Stats, Colony.Level, choices, Campaign.KeepPerAct, (k, n) => { keep = k; next = n; done = true; });
            while (!done) yield return null;

            var ids = new List<UpgradeId>();
            foreach (var u in keep)
                for (int i = KeptLevel(u.id); i < Upgrades.Level(u.id); i++) ids.Add(u.id);
            Campaign.CompleteAct(Score.Stats.score, ids, Colony);
            var meta = SaveSystem.Meta;
            meta.runs++;
            meta.totalKills += Score.Stats.kills;
            meta.bossKills += Score.Stats.bossesDefeated;
            if (Waves.WaveNumber > meta.highestWave) meta.highestWave = Waves.WaveNumber;
            SaveSystem.SaveMeta();
            Prototypes.EndRun();
            Achievements.CheckFleet();
            ChoosingUpgrade = false;
            TimeCtl.Paused = false;
            if (next && !Campaign.CaughtUp) StartCoroutine(ToHangarRoutine());
            else ReturnToMenu();
        }

        /// <summary>
        /// The mothership fell: closing radio, the campaign is saved as won (endless mode unlocked), then the ending
        /// and the credits, and finally the victory screen with the callsign entry for the Hall of Fame.
        /// </summary>
        public IEnumerator CampaignVictory()
        {
            RunEnding = true;
            Radio.Cue(RadioCue.ActEnd);
            UI.Announce(Loc.T("THE MOTHERSHIP IS DESTROYED"), Theme.Accent2, 3f);
            Audio.StopMusic(3f);
            for (float t = 0f; t < 4f || UI.RadioBusy && t < 12f; t += Time.deltaTime) yield return null;

            var stats = Score.Stats;
            stats.waveReached = Waves.WaveNumber;
            stats.wavesCleared = Waves.WavesCleared;
            int earned = BankCredits();
            var meta = SaveSystem.Meta;
            meta.runs++;
            meta.totalKills += stats.kills;
            meta.bossKills += stats.bossesDefeated;
            if (Waves.WaveNumber > meta.highestWave) meta.highestWave = Waves.WaveNumber;
            Campaign.CompleteAct(stats.score, new List<UpgradeId>(), Colony);
            meta.campaign.won = true;
            meta.endlessUnlocked = true;
            SaveSystem.SaveMeta();
            // the victory screen sums up the whole campaign, not only the last act
            var total = meta.campaign;
            stats.wavesCleared = Waves.WaveNumber;
            stats.kills = total.kills;
            stats.bossesDefeated = total.bosses;
            stats.maxCombo = total.maxCombo;
            stats.shotsFired = total.shotsFired;
            stats.shotsHit = total.shotsHit;
            Prototypes.EndRun();
            Achievements.CheckFleet();

            yield return UI.Fade(1f, 1.2f);
            Waves.StopAll();
            Combat.ClearAll();
            UI.HideBossBar();
            UI.ClearRadio();
            Player.Deactivate();
            SetState(GameState.GameOver);
            UI.SetFade(0f);
            yield return UI.Ending.Play(SaveSystem.ActiveProfileName);
            Audio.PlayMusic(database.musicMenu, 2f);
            UI.ShowVictory(stats, creditsBanked);
            yield return UI.Fade(0f, 0.8f);
        }

        /// <summary>Between two acts: back to the menu scene, straight into the hangar to prepare the next launch.</summary>
        IEnumerator ToHangarRoutine()
        {
            transitioning = true;
            yield return UI.Fade(1f, 0.4f);
            TimeCtl.ResetAll();
            Campaign.End();
            CleanupGameplay();
            SetState(GameState.Menu);
            Player.ApplyShip(SelectedShip);
            Player.SetMenuMode(true);
            Post.SetDesaturated(false);
            Mode = RunMode.Campaign;
            UI.OpenPreflight();
            Audio.PlayMusic(database.musicMenu, 1f);
            yield return UI.Fade(0f, 0.5f);
            transitioning = false;
        }

        /// <summary>Cards per offer: the daily's Fixed Deck rule wins over the Salvage Contract prototype.</summary>
        static int CardChoices => DailyChallenge.CardChoices ?? Prototypes.CardChoices;

        /// <summary>Applies a random unlocked card of at least this rarity (Black Box, Mystery Crate).</summary>
        public void GrantRandomCard(int minRarity, string source)
        {
            var list = Upgrades.Roll(8);
            list.RemoveAll(u => u.rarity < minRarity);
            if (list.Count == 0) list = Upgrades.Roll(1);
            if (list.Count == 0) return;
            var pick = list[Random.Range(0, list.Count)];
            Upgrades.Apply(pick);
            UI.Announce((source != null ? Loc.T(source) + ":  " : "") + pick.Name, pick.color, 1.8f);
        }

        bool phoenixUsed;

        // ------------------------------------------------------------------ new game: story → training → mission
        public void BeginNewGame()
        {
            if (transitioning) return;
            StartCoroutine(NewGameRoutine());
        }

        IEnumerator NewGameRoutine()
        {
            transitioning = true;
            yield return UI.Fade(1f, 0.4f);
            UI.HideMenusForStory();
            UI.SetFade(0f);
            yield return UI.Story.Play();
            Mode = RunMode.Campaign;
            Campaign.StartNew();
            SaveSystem.Meta.storySeen = true;
            SaveSystem.SaveMeta();
            Audio.PlayMusic(database.musicMenu, 2.5f);
            transitioning = false;
            UI.AskTraining(StartTraining, StartRun);
        }

        /// <summary>Training simulation: a guided mini-run where nothing can be lost.</summary>
        public void StartTraining()
        {
            if (transitioning) return;
            StartCoroutine(TrainingRoutine());
        }

        IEnumerator TrainingRoutine()
        {
            transitioning = true;
            yield return UI.Fade(1f, 0.35f);
            CleanupGameplay();
            DailyChallenge.End();
            Endless.End();
            RunRng.Clear();
            Prototypes.EndRun();
            Score.ResetRun(database.player.extraLifeScore);
            Upgrades.ResetRun(0);
            Effects.ResetRun();
            Colony.ResetRun();
            Lives = database.player.lives;
            RunEnding = false;
            InSimulation = true;
            Player.ApplyShip(SelectedShip);
            Player.SetMenuMode(false);
            Player.BeginRun();
            Grid.BeginRun(3);
            Waves.BeginTraining();
            SetState(GameState.Playing);
            UI.ShowHUD();
            UI.SetSimulation(true);
            Audio.PlayMusic(database.musicCombat, 0.8f);
            Background.Warp(1.2f, 4f);
            yield return UI.Fade(0f, 0.45f);
            transitioning = false;
            if (training == null) training = gameObject.AddComponent<TrainingMission>();
            trainingRoutine = StartCoroutine(training.Run());
        }

        /// <summary>Ends the simulation (finished or skipped from the pause menu) and launches the real mission.</summary>
        public void FinishTraining(bool completed)
        {
            if (!InSimulation) return;
            if (trainingRoutine != null) StopCoroutine(trainingRoutine);
            trainingRoutine = null;
            var m = SaveSystem.Meta;
            if (completed)
            {
                m.trainingDone = true;
                // the sim already taught these – the contextual hints would only repeat it
                foreach (var h in new[] { TutorialHint.Move, TutorialHint.Dome, TutorialHint.Dash, TutorialHint.Surge, TutorialHint.PowerUp, TutorialHint.Cards })
                    m.tutorialSeen |= 1 << (int)h;
            }
            SaveSystem.SaveMeta();
            if (State == GameState.Paused)
            {
                SetState(GameState.Playing);
                TimeCtl.Paused = false;
                Audio.SetPaused(false);
                Post.SetPaused(false);
                UI.ShowPause(false);
            }
            InSimulation = false;
            UI.SetSimulation(false);
            // a finished training ends with the Fleet Ops tour (hangar, supply, prototypes, colony) – skipping goes straight in
            if (completed) StartCoroutine(TrainingDebrief());
            else StartRun();
        }

        IEnumerator TrainingDebrief()
        {
            transitioning = true;
            yield return UI.Fade(1f, 0.4f);
            CleanupGameplay();
            SetState(GameState.Menu);
            Player.ApplyShip(SelectedShip);
            Player.SetMenuMode(true);
            Audio.PlayMusic(database.musicMenu, 1.5f);
            UI.OpenFleetOpsTour();
            yield return UI.Fade(0f, 0.5f);
            transitioning = false;
        }

        /// <summary>Applies a card by id (colony capstones grant cards too).</summary>
        public void ApplyCardById(UpgradeId id) => ApplyCard(id);

        void ApplyCard(UpgradeId id)
        {
            var def = database.upgrades.Find(u => u != null && u.id == id);
            if (def != null) Upgrades.Apply(def);
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Paused);
            TimeCtl.Paused = true;
            Audio.SetPaused(true);
            Post.SetPaused(true);
            UI.ShowPause(true);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            SetState(GameState.Playing);
            TimeCtl.Paused = false;
            Audio.SetPaused(false);
            Post.SetPaused(false);
            UI.ShowPause(false);
        }

        public void ReturnToMenu()
        {
            if (transitioning) return;
            TimeCtl.ResetAll();
            Audio.SetPaused(false);
            Post.SetPaused(false);
            DailyChallenge.End();
            Campaign.End();
            Endless.End();
            Prototypes.EndRun();
            RunRng.Clear();
            if (InSimulation)
            {
                if (trainingRoutine != null) StopCoroutine(trainingRoutine);
                trainingRoutine = null;
                InSimulation = false;
                UI.SetSimulation(false);
            }
            StartCoroutine(MenuRoutine(false));
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void CleanupGameplay()
        {
            if (gameOverRoutine != null) StopCoroutine(gameOverRoutine);
            gameOverRoutine = null;
            ChoosingUpgrade = false;
            InDepot = false;
            TimeCtl.ResetAll();
            Waves.StopAll();
            Combat.ClearAll();
            Effects.ResetRun();
            FX.ClearAll();
            Player.Deactivate();
            Grid.StopRun();
            Grid.ResetFull(3);
            UI.HideBossBar();
            UI.HideUpgrades();
            UI.ClearRadio();
            Audio.SetLaser(false);
            if (Background != null && Background.Theme != BackgroundController.SpaceTheme.Default) Background.SetTheme(BackgroundController.SpaceTheme.Default, true);
            RunEnding = false;
        }

        // ------------------------------------------------------------------ roguelite choice
        /// <summary>Freezes the game and lets the player pick one of three upgrade cards.</summary>
        public IEnumerator UpgradeChoice(int minRarity = 0)
        {
            var options = RollChoices(minRarity);
            if (options.Count == 0 || RunEnding) yield break;
            Tutorial.Trigger(TutorialHint.Cards);
            ChoosingUpgrade = true;
            TimeCtl.Paused = true;
            Audio.SetLaser(false);
            bool done = false;
            void Pick(UpgradeDefinition u)
            {
                Upgrades.Apply(u);
                done = true;
            }
            void Reroll()
            {
                if (Upgrades.RerollsLeft <= 0) return;
                Upgrades.RerollsLeft--;
                UI.ShowUpgrades(RollChoices(minRarity), Upgrades.RerollsLeft, Pick, Reroll);
            }
            UI.ShowUpgrades(options, Upgrades.RerollsLeft, Pick, Reroll);
            while (!done) yield return null;
            UI.HideUpgrades();
            TimeCtl.Paused = false;
            ChoosingUpgrade = false;
            SetState(GameState.Playing);
        }

        /// <summary>A card offer; with a minimum rarity (away mission reward) commons are left out where possible.</summary>
        List<UpgradeDefinition> RollChoices(int minRarity)
        {
            if (minRarity <= 0) return Upgrades.Roll(CardChoices);
            var list = Upgrades.Roll(12);
            var rare = list.FindAll(u => u.rarity >= minRarity);
            foreach (var u in list) if (rare.Count < CardChoices && !rare.Contains(u)) rare.Add(u);
            if (rare.Count > CardChoices) rare.RemoveRange(CardChoices, rare.Count - CardChoices);
            return rare;
        }

        /// <summary>Credits earned so far are paid out immediately (after a boss) so they can be spent in the depot.</summary>
        public int BankCredits()
        {
            var s = Score.Stats;
            s.wavesCleared = Waves.WavesCleared;
            int earned = Mathf.Max(0, Progression.CreditsForRun(s) - creditsBanked);
            creditsBanked += earned;
            SaveSystem.Meta.credits += earned;
            SaveSystem.SaveMeta();
            return earned;
        }

        /// <summary>In-run hangar shown after every boss: spend credits on perks that apply immediately.</summary>
        public IEnumerator SupplyDepot()
        {
            if (RunEnding) yield break;
            // the colony grows with the threat: new level, more integrity, perk points
            Colony.LevelUp();
            Audio.Play(SfxId.Highscore);
            UI.Announce(Loc.F("COLONY LEVEL {0}", Colony.Level), new Color(0.45f, 1f, 0.65f), 1.6f);
            yield return new WaitForSeconds(1.4f);
            int earned = BankCredits();
            if (earned > 0) UI.Announce(Loc.F("+{0} CREDITS", earned.ToString("N0")), new Color(1f, 0.85f, 0.4f), 1.2f);
            yield return new WaitForSeconds(1.0f);
            ChoosingUpgrade = true;
            InDepot = true;
            TimeCtl.Paused = true;
            Audio.SetLaser(false);
            bool done = false;
            UI.ShowDepot(() => done = true);
            while (!done) yield return null;
            InDepot = false;
            TimeCtl.Paused = false;
            ChoosingUpgrade = false;
            SetState(GameState.Playing);
        }

        /// <summary>Perks bought in the depot take effect right away.</summary>
        public void OnPerkBoughtInRun(int perk)
        {
            switch (perk)
            {
                case Progression.PerkHull: Player.AddMaxHull(1); break;
                case Progression.PerkReroll: Upgrades.RerollsLeft++; break;
                case Progression.PerkLife: Lives++; break;
                case Progression.PerkArsenal:
                    Player.Weapons.Collect(new[] { PowerUpType.Spread, PowerUpType.Laser, PowerUpType.Overdrive }[Random.Range(0, 3)], Player.Position);
                    break;
            }
        }

        // ------------------------------------------------------------------ events
        /// <summary>Called by the player after its destruction sequence. Returns true when a respawn follows.</summary>
        public bool OnPlayerDestroyed()
        {
            Lives = Mathf.Max(0, Lives - 1);
            if (Lives > 0) return true;
            if (Prototypes.Equipped(ProtoId.PhoenixProtocol) && !phoenixUsed && !RunEnding)
            {
                // prototype: the ship rises once more and burns the sky clean
                phoenixUsed = true;
                Lives = 1;
                Combat.RadialBlast(new Vector2(0f, 0f), 40f, 20f * Upgrades.DamageMult, true);
                FX.Shockwave(Player.Position, 30f, new Color(1f, 0.6f, 0.25f), 0.9f);
                UI.FlashScreen(new Color(1f, 0.55f, 0.2f), 0.4f, 0.6f);
                UI.Announce(Loc.T("PHOENIX PROTOCOL"), new Color(1f, 0.65f, 0.3f), 2f);
                return true;
            }
            if (!RunEnding) gameOverRoutine = StartCoroutine(GameOverRoutine(false));
            return false;
        }

        public void OnCityDestroyed()
        {
            if (RunEnding || State != GameState.Playing) return;
            FX.MegaExplosion(new Vector2(0f, Arena.Bottom + 0.5f), new Color(1f, 0.5f, 0.2f));
            CamRig.AddTrauma(1f);
            Audio.Play(SfxId.ExplodeBoss, 0.9f);
            UI.FlashScreen(new Color(1f, 0.5f, 0.3f), 0.6f, 1f);
            gameOverRoutine = StartCoroutine(GameOverRoutine(true));
        }

        /// <summary>An away mission objective was lost (the escorted ark): the act is lost like the city.</summary>
        public void OnMissionFailed(string reason)
        {
            if (RunEnding || State != GameState.Playing) return;
            UI.FlashScreen(new Color(1f, 0.5f, 0.3f), 0.6f, 1f);
            gameOverRoutine = StartCoroutine(GameOverRoutine(true, reason));
        }

        IEnumerator GameOverRoutine(bool cityLost, string reason = null)
        {
            RunEnding = true;
            TimeCtl.SlowMotion(0.3f, 1.6f);
            Audio.StopMusic(2f);
            Audio.SetLaser(false);
            Post.SetDesaturated(true);
            if (reason == null) reason = cityLost ? "THE CITY HAS FALLEN" : "SIGNAL LOST";
            UI.Announce(Loc.T(reason), new Color(1f, 0.25f, 0.35f), 2.0f);
            yield return new WaitForSecondsRealtime(2.6f);
            var stats = Score.Stats;
            stats.waveReached = Waves.WaveNumber;
            stats.wavesCleared = Waves.WavesCleared;

            // meta progression
            var meta = SaveSystem.Meta;
            int credits = Mathf.Max(0, Progression.CreditsForRun(stats) - creditsBanked);
            meta.credits += credits;
            credits += creditsBanked;
            meta.runs++;
            meta.totalKills += stats.kills;
            meta.bossKills += stats.bossesDefeated;
            bool unlocked = false;
            if (!meta.nightmareUnlocked && meta.difficulty >= 2 && stats.bossesDefeated > 0)
            {
                meta.nightmareUnlocked = true;
                unlocked = true;
            }
            if (stats.waveReached > meta.highestWave) meta.highestWave = stats.waveReached;
            SaveSystem.SaveMeta();
            bool dailyBest = DailyChallenge.Active && DailyChallenge.Submit(stats.score);
            Prototypes.EndRun();
            Achievements.CheckFleet();

            SetState(GameState.GameOver);
            Waves.StopAll();
            Grid.StopRun();
            UI.HideBossBar();
            Audio.Play(SfxId.GameOver);
            UI.ShowGameOver(stats, credits, reason, unlocked);
            if (dailyBest) UI.Announce(Loc.T("NEW DAILY BEST"), Theme.Accent2, 2f);
            gameOverRoutine = null;
        }

        /// <summary>Endless mode: a failed away mission costs a reserve ship (never the last one in the air).</summary>
        public void LoseReserveShip()
        {
            if (Lives <= 0) return;
            Lives--;
            UI.Announce(Loc.T("RESERVE SHIP LOST"), Theme.Danger, 1.6f);
        }

        public void OnExtraLife()
        {
            Lives++;
            Audio.Play(SfxId.Repair);
            UI.Announce(Loc.T("EXTRA LIFE"), new Color(0.4f, 1f, 0.6f), 1.4f);
        }

        public void OnMultiplierUp(int multiplier)
        {
            Audio.Play(SfxId.Combo, 0.9f, 0.9f + multiplier * 0.07f);
            Achievements.OnMultiplier(multiplier);
            Effects?.OnMultiplier(multiplier);
            UI.ComboBurst(multiplier);
            Background.SetIntensity(Score.MultiplierLevel);
            if (multiplier >= 4) Post.Bloom(0.6f);
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && State == GameState.Playing && !RunEnding && !ChoosingUpgrade && !Application.isEditor && !AutoTest.Requested) Pause();
        }
    }
}
