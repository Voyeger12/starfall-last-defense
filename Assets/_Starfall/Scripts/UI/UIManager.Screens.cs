using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>All menu screens: main menu, hangar, settings (audio/graphics/controls/accessibility),
    /// highscores, pause, upgrade cards and game over with callsign entry.</summary>
    public partial class UIManager
    {
        MenuScreen mainMenu, settingsRoot, audioScreen, graphicsScreen, controlsScreen, accessScreen, highscores, pause, gameOver, upgrades, achievementsScreen, dailyScreen;
        // main menu positions (BACK from a sub screen lands on the button that opened it)
        const int MenuCampaign = 0, MenuEndless = 1, MenuDaily = 2, MenuHangar = 3, MenuAchievements = 4, MenuSettings = 5, MenuHighscores = 6;
        MenuScreen settingsReturn;
        Text titleText, subtitleText, bestText, menuCredits;
        Image rankMark;
        OpsScreen ops;
        MenuScreen hangarReturn;

        // highscore table
        readonly List<Text[]> scoreRows = new List<Text[]>();

        // controls
        int listeningBind = -1;
        int listenFrame;

        // game over
        Text goReason, goNewHigh, goRank, goUnlock;
        readonly Text[] goValues = new Text[7];
        // callsign entry: a single text field fed by the OS keyboard layout (QWERTZ, QWERTY, AZERTY … as configured)
        const int MaxCallsign = 12;
        Text callsignText, callsignCaret;
        Image callsignField, callsignBar;
        RectTransform entryRoot;
        bool entryActive;
        readonly System.Text.StringBuilder callsign = new System.Text.StringBuilder(MaxCallsign);
        Keyboard textKeyboard;
        float callsignPulse;
        RunStats lastStats;
        Coroutine goRoutine;
        int lastCredits;

        // upgrade cards
        class Card
        {
            public NeonButton button;
            public Image icon, strip, plate, hair;
            public Text name, level, desc, rarity;
            public UpgradeDefinition def;
        }
        readonly Card[] cards = new Card[4];
        NeonButton rerollButton;
        Text rerollText;
        Action<UpgradeDefinition> onPick;
        Action onReroll;

        static readonly string[] Rarities = { "COMMON", "RARE", "EPIC" };
        static readonly Color[] RarityColors = { Theme.TextDim, Theme.Accent, Theme.Accent2 };

        void BuildScreens()
        {
            BuildMainMenu();
            BuildOps();
            BuildSettings();
            BuildHighscores();
            BuildPause();
            BuildUpgrades();
            BuildGameOver();
            BuildAchievements();
            BuildDaily();
            BuildCampaign();
            BuildActComplete();
            BuildRadio();
            BuildProfiles();
            BuildTraining();
            string saved = PlayerPrefs.GetString("starfall.callsign", "ACE");
            callsign.Clear().Append(saved.Length > MaxCallsign ? saved.Substring(0, MaxCallsign) : saved);
            RefreshAll();
        }

        IEnumerable<MenuScreen> AllScreens()
        {
            yield return mainMenu; yield return settingsRoot; yield return audioScreen; yield return graphicsScreen;
            yield return controlsScreen; yield return accessScreen; yield return highscores; yield return pause; yield return gameOver; yield return upgrades; yield return achievementsScreen; yield return dailyScreen;
            yield return profilesScreen; yield return profileActions; yield return profileNameScreen; yield return trainingPrompt;
            yield return campaignScreen; yield return actScreen;
        }

        void HideAllScreens()
        {
            foreach (var s in AllScreens()) s.Hide();
            if (ops != null && ops.Visible) ops.Close();
            entryActive = false;
            nameEntry = false;
            EndNameTyping();
            listeningBind = -1;
        }

        void Open(MenuScreen s, int index = 0)
        {
            RefreshAll();
            s.defaultIndex = index;
            s.Show();
        }

        // ------------------------------------------------------------------ main menu
        void BuildMainMenu()
        {
            var s = mainMenu = NewScreen("MainMenu", false);
            // Asymmetric composition: a left column (wordmark → actions → record) against the open scene,
            // the player's ship sits on the right third above the colony.
            var col = UIFactory.Rect("Column", s.content);
            col.anchorMin = col.anchorMax = new Vector2(0f, 0.5f);
            col.pivot = new Vector2(0f, 0.5f);
            col.anchoredPosition = new Vector2(150f, 40f);
            col.sizeDelta = new Vector2(760f, 900f);

            var kicker = UIFactory.Label(col, UIFactory.Spaced("AEGIS COLONY  ·  SECTOR 7"), 20, Theme.TextDim, TextAnchor.LowerLeft);
            UIFactory.Place(kicker.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6, 352), new Vector2(760, 30));
            titleText = UIFactory.Label(col, "STARFALL", 168, Theme.Text, TextAnchor.MiddleLeft);
            UIFactory.Place(titleText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-4, 262), new Vector2(1000, 180));
            titleText.lineSpacing = 1f;
            UIFactory.Glow(titleText, Theme.Accent, 1f);
            var rule = UIFactory.Img(col, db.uiSolid, Theme.Accent);
            UIFactory.Place(rule.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6, 170), new Vector2(72, 5));
            subtitleText = UIFactory.Label(col, UIFactory.Spaced("LAST DEFENSE"), 34, Theme.Accent2, TextAnchor.MiddleLeft);
            UIFactory.Place(subtitleText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96, 170), new Vector2(700, 50));

            var mm = new System.Collections.Generic.List<NeonButton>
            {
                // without a pilot profile the first action is "new game", which leads to the profile slots
                AddButton(s, "START GAME", Vector2.zero, () =>
                {
                    if (NeedProfile()) return;
                    GameManager.I.Mode = RunMode.Campaign;
                    // a pilot that never saw the story (created, then quit) starts with the new-game flow
                    if (!SaveSystem.Meta.storySeen && SaveSystem.Meta.runs == 0) { mainMenu.Hide(); Campaign.StartNew(); GameManager.I.BeginNewGame(); }
                    else OpenCampaign();
                }, 440, true, true),
                AddButton(s, "ENDLESS MODE", Vector2.zero, () =>
                {
                    if (NeedProfile()) return;
                    if (!SaveSystem.Meta.endlessUnlocked)
                    {
                        GameManager.I.Audio.Play(SfxId.UiBack);
                        Announce(Loc.T("WIN THE CAMPAIGN TO UNLOCK THE ENDLESS MODE"), Theme.TextDim, 2f);
                        return;
                    }
                    GameManager.I.Mode = RunMode.Endless;
                    OpenHangar(OpsMode.PreFlight, mainMenu);
                }, 440, false, true),
                AddButton(s, "DAILY CHALLENGE", Vector2.zero, () => { if (!NeedProfile()) OpenDaily(); }, 440, false, true),
                AddButton(s, "HANGAR", Vector2.zero, () => { if (!NeedProfile()) OpenHangar(OpsMode.Menu, mainMenu); }, 440, false, true),
                AddButton(s, "ACHIEVEMENTS", Vector2.zero, () => OpenAchievements(), 440, false, true),
                AddButton(s, "SETTINGS", Vector2.zero, () => OpenSettings(mainMenu), 440, false, true),
                AddButton(s, "HIGHSCORES", Vector2.zero, () => OpenHighscores(), 440, false, true),
                AddButton(s, "PILOT PROFILES", Vector2.zero, () => { mainMenu.Hide(); OpenProfiles(); }, 440, false, true),
                AddButton(s, "QUIT GAME", Vector2.zero, () => GameManager.I.Quit(), 440, false, true),
            };
            float by = 110f;
            for (int i = 0; i < mm.Count; i++)
            {
                var brt = (RectTransform)mm[i].transform;
                brt.SetParent(col, false);
                brt.anchorMin = brt.anchorMax = new Vector2(0f, 0.5f);
                brt.pivot = new Vector2(0f, 0.5f);
                brt.anchoredPosition = new Vector2(0f, by);
                by -= i == 0 ? 78f : 62f;   // extra air below the primary action
            }

            bestText = UIFactory.Label(col, "", 22, Theme.TextDim, TextAnchor.MiddleLeft, FontStyle.Normal);
            UIFactory.Place(bestText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4, by - 34f), new Vector2(760, 34));
            menuCredits = UIFactory.Label(s.content, "", 24, Theme.Accent2, TextAnchor.UpperRight);
            UIFactory.Place(menuCredits.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48, -40), new Vector2(600, 40));

            var ver = UIFactory.Label(s.content, "v1.2", 18, Theme.TextFaint, TextAnchor.LowerRight, FontStyle.Normal);
            UIFactory.Place(ver.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30, 20), new Vector2(200, 30));

            var startLabel = mm[0].label.GetComponent<LocLabel>();
            var endlessLabel = mm[MenuEndless].label.GetComponent<LocLabel>();
            refreshers.Add(() =>
            {
                bool has = SaveSystem.HasProfile;
                startLabel.Set(has ? "START GAME" : "NEW GAME");
                endlessLabel.Set(!has || SaveSystem.Meta.endlessUnlocked ? "ENDLESS MODE" : "ENDLESS MODE  ·  LOCKED");
                var top = SaveSystem.Highscores.Count > 0 ? SaveSystem.Highscores[0] : null;
                bestText.text = has ? Loc.T("BEST") + "  " + SaveSystem.BestScore.ToString("N0") + (top != null ? "  ·  " + top.name : "") : "";
                menuCredits.text = has
                    ? SaveSystem.ActiveProfileName + "   ·   " + Loc.T("CREDITS") + "   " + SaveSystem.Meta.credits.ToString("N0")
                    : Loc.T("NO PILOT PROFILE");
            });
        }

        public void ShowMainMenu()
        {
            HideAllScreens();
            HideBanners();
            hudRoot.gameObject.SetActive(false);
            Open(mainMenu, 0);
        }

        public void ShowHUD()
        {
            HideAllScreens();
            HideBanners();
            hud.ResetHud();
            hudGroup.alpha = 1f;
            hudRoot.gameObject.SetActive(true);
        }

        public MenuScreen MainMenuScreen => mainMenu;

        // ------------------------------------------------------------------ fleet ops (hangar + supply)
        void BuildOps()
        {
            var go = new GameObject("FleetOpsController");
            ops = go.AddComponent<OpsScreen>();
            ops.Build(db, screenRoot);
            ops.onLaunch = () => GameManager.I.StartRun();
        }

        public void OpenHangar() => OpenHangar(OpsMode.Menu, mainMenu);

        void OpenHangar(OpsMode mode, MenuScreen from)
        {
            if (from != null) from.Hide();
            hangarReturn = from;
            ops.onBack = () =>
            {
                ops.Close();
                var back = hangarReturn != null ? hangarReturn : mainMenu;
                Open(back, back == mainMenu ? (mode == OpsMode.PreFlight ? (GameManager.I.Mode == RunMode.Endless ? MenuEndless : MenuCampaign) : MenuHangar) : 0);
            };
            ops.Open(mode, OpsTab.Hangar);
        }

        /// <summary>After the training: Fleet Ops with the guided tour; its last step launches the first mission.</summary>
        public void OpenFleetOpsTour()
        {
            HideAllScreens();
            HideBanners();
            hudRoot.gameObject.SetActive(false);
            OpenHangar(OpsMode.PreFlight, mainMenu);
            ops.StartTour(() => ops.Launch());
        }

        public bool FleetTourActive => ops.TourActive;
        public int FleetTourStep => ops.TourStep;
        public void FleetTourNextForTest() => ops.TourNextForTest();

        public void CloseHangar()
        {
            if (ops.Mode == OpsMode.Depot) ops.onDepotDone?.Invoke();
            else ops.onBack?.Invoke();
        }

        /// <summary>In-run supply depot after a boss.</summary>
        public void ShowDepot(Action onDone)
        {
            ops.onDepotDone = () =>
            {
                ops.Close();
                onDone?.Invoke();
            };
            // open the colony command first when perk points are waiting
            ops.Open(OpsMode.Depot, GameManager.I.Colony.Points > 0 ? OpsTab.Colony : OpsTab.Supply);
        }

        public bool DepotVisible => ops.Visible && ops.Mode == OpsMode.Depot;
        public void CloseDepotForTest() { if (DepotVisible) ops.onDepotDone?.Invoke(); }
        public void ShowSupplyTabForTest() => ops.RequestTab((int)OpsTab.Supply);
        public void ShowPrototypeTabForTest() => ops.RequestTab((int)OpsTab.Prototypes);
        public void PrototypeBuyForTest() => ops.PrototypeBuyForTest();
        public void ColonyBuyForTest() => ops.ColonyBuyForTest();
        public bool ColonyTabActive => ops.Visible && ops.ActiveTab == OpsTab.Colony;
        public void ShowSupplyTabInDepotForTest() => ops.RequestTab((int)OpsTab.Supply);
        public void RequisitionForTest() => ops.RequisitionForTest();

        // ------------------------------------------------------------------ settings
        static string OnOff(bool b) => Loc.T(b ? "ON" : "OFF");

        void BuildSettings()
        {
            var s = settingsRoot = NewScreen("Settings", true);
            Title(s, "SETTINGS", 330, 72, UIFactory.Cyan);
            Decor(s.content, 280, 800, new Color(0.4f, 0.9f, 1f, 0.7f));
            AddButton(s, "AUDIO", new Vector2(0, 190), () => OpenSub(audioScreen));
            AddButton(s, "GRAPHICS", new Vector2(0, 116), () => OpenSub(graphicsScreen));
            AddButton(s, "CONTROLS", new Vector2(0, 42), () => OpenSub(controlsScreen));
            AddButton(s, "ACCESSIBILITY", new Vector2(0, -32), () => OpenSub(accessScreen));
            AddOption(s, "LANGUAGE", new Vector2(0, -116), () => SaveSystem.Settings.language == 1 ? "DEUTSCH" : "ENGLISH", null, d =>
            {
                SaveSystem.Settings.language = 1 - SaveSystem.Settings.language;
                SaveSystem.SaveSettings();
                Loc.NotifyChanged();
            });
            AddButton(s, "BACK", new Vector2(0, -220), CloseSettings, 420);
            s.onBack = CloseSettings;

            // audio
            var a = audioScreen = NewScreen("Audio", true);
            Title(a, "AUDIO", 330, 72, UIFactory.Cyan);
            AddOption(a, "MASTER VOLUME", new Vector2(0, 170), null, () => SaveSystem.Settings.master, d => { SaveSystem.Settings.master = Mathf.Clamp(SaveSystem.Settings.master + d, 0, 10); GameManager.I.Audio.ApplySettings(); });
            AddOption(a, "MUSIC VOLUME", new Vector2(0, 100), null, () => SaveSystem.Settings.music, d => { SaveSystem.Settings.music = Mathf.Clamp(SaveSystem.Settings.music + d, 0, 10); GameManager.I.Audio.ApplySettings(); });
            AddOption(a, "EFFECTS VOLUME", new Vector2(0, 30), null, () => SaveSystem.Settings.sfx, d => { SaveSystem.Settings.sfx = Mathf.Clamp(SaveSystem.Settings.sfx + d, 0, 10); GameManager.I.Audio.Play(SfxId.HitEnemy); });
            AddButton(a, "BACK", new Vector2(0, -90), () => BackToSettings(0), 420);
            a.onBack = () => BackToSettings(0);

            // graphics
            var g = graphicsScreen = NewScreen("Graphics", true);
            Title(g, "GRAPHICS", 350, 72, UIFactory.Cyan);
            AddOption(g, "DISPLAY MODE", new Vector2(0, 220), () => Loc.T(new[] { "BORDERLESS", "FULLSCREEN", "WINDOWED" }[SaveSystem.Settings.displayMode]), null, d =>
            {
                SaveSystem.Settings.displayMode = (SaveSystem.Settings.displayMode + d + 3) % 3;
                GameManager.I.ApplyDisplaySettings();
            });
            AddOption(g, "RESOLUTION", new Vector2(0, 154), () =>
            {
                var st = SaveSystem.Settings;
                return st.resW > 0 ? st.resW + " x " + st.resH : Display.main.systemWidth + " x " + Display.main.systemHeight;
            }, null, d =>
            {
                var list = GameManager.AvailableResolutions();
                var st = SaveSystem.Settings;
                int cur = list.FindIndex(r => r.x == st.resW && r.y == st.resH);
                if (cur < 0) cur = 0;
                cur = (cur + d + list.Count) % list.Count;
                st.resW = list[cur].x;
                st.resH = list[cur].y;
                GameManager.I.ApplyDisplaySettings();
            });
            AddOption(g, "VSYNC", new Vector2(0, 88), () => OnOff(SaveSystem.Settings.vsync), null, d =>
            {
                SaveSystem.Settings.vsync = !SaveSystem.Settings.vsync;
                GameManager.I.ApplyPerformanceSettings();
            });
            AddOption(g, "FPS LIMIT", new Vector2(0, 22), () =>
            {
                int v = GameManager.FpsOptions[SaveSystem.Settings.fpsLimit];
                string txt = v == 0 ? Loc.T("UNLIMITED") : v.ToString();
                return SaveSystem.Settings.vsync ? txt + "  (VSYNC)" : txt;
            }, null, d =>
            {
                int n = GameManager.FpsOptions.Length;
                SaveSystem.Settings.fpsLimit = (SaveSystem.Settings.fpsLimit + d + n) % n;
                GameManager.I.ApplyPerformanceSettings();
            });
            AddOption(g, "QUALITY", new Vector2(0, -44), () => Loc.T(new[] { "LOW", "MEDIUM", "HIGH" }[SaveSystem.Settings.quality]), null, d =>
            {
                SaveSystem.Settings.quality = (SaveSystem.Settings.quality + d + 3) % 3;
                GameManager.I.ApplyPerformanceSettings();
            });
            AddButton(g, "BACK", new Vector2(0, -150), () => BackToSettings(1), 420);
            g.onBack = () => BackToSettings(1);

            // controls
            var c = controlsScreen = NewScreen("Controls", true);
            Title(c, "CONTROLS", 440, 60, UIFactory.Cyan);
            var gk = UIFactory.LocText(c.content, "IN-GAME  (REBINDABLE)", 18, UIFactory.Cyan, TextAnchor.MiddleCenter, true);
            UIFactory.Place(gk.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 372), new Vector2(900, 28));
            for (int i = 0; i < GameInput.BindOrder.Length; i++)
            {
                int bind = (int)GameInput.BindOrder[i];
                AddOption(c, GameInput.BindNames[i], new Vector2(0, 305 - i * 54), () => listeningBind == bind ? Loc.T("PRESS A KEY ...") : GameInput.KeyName((Bind)bind), null, null, () =>
                {
                    listeningBind = bind;
                    listenFrame = Time.frameCount;
                    controlsScreen.navigationLocked = true;
                    RefreshAll();
                });
            }
            AddButton(c, "RESET DEFAULTS", new Vector2(-230, -372), () =>
            {
                SaveSystem.Settings.keys = (int[])GameInput.DefaultKeys.Clone();
                SaveSystem.SaveSettings();
                RefreshAll();
            }, 420);
            AddButton(c, "BACK", new Vector2(230, -372), () => BackToSettings(2), 420);
            c.onBack = () => BackToSettings(2);
            BuildFixedKeys(c);

            // accessibility
            var x = accessScreen = NewScreen("Accessibility", true);
            Title(x, "ACCESSIBILITY", 370, 72, UIFactory.Cyan);
            AddOption(x, "GAME SPEED", new Vector2(0, 220), () => Mathf.RoundToInt(TimeController.SpeedOptions[SaveSystem.Settings.gameSpeed] * 100f) + "%", null, d =>
            {
                int n = TimeController.SpeedOptions.Length;
                SaveSystem.Settings.gameSpeed = (SaveSystem.Settings.gameSpeed + d + n) % n;
            });
            AddOption(x, "HIGH-CONTRAST BULLETS", new Vector2(0, 154), () => OnOff(SaveSystem.Settings.highContrast), null, d => SaveSystem.Settings.highContrast = !SaveSystem.Settings.highContrast);
            AddOption(x, "AUTO-FIRE", new Vector2(0, 88), () => OnOff(SaveSystem.Settings.autoFire), null, d => SaveSystem.Settings.autoFire = !SaveSystem.Settings.autoFire);
            AddOption(x, "SCREEN SHAKE", new Vector2(0, 22), () => Loc.T(new[] { "OFF", "LOW", "FULL" }[SaveSystem.Settings.shake]), null, d =>
            {
                SaveSystem.Settings.shake = (SaveSystem.Settings.shake + d + 3) % 3;
                GameManager.I.CamRig.AddTrauma(0.5f);
            });
            AddOption(x, "SCREEN FLASHES", new Vector2(0, -44), () => Loc.T(SaveSystem.Settings.flashes ? "ON" : "REDUCED"), null, d => SaveSystem.Settings.flashes = !SaveSystem.Settings.flashes);
            AddOption(x, "REDUCED MOTION", new Vector2(0, -110), () =>
            {
                int v = SaveSystem.Settings.reducedMotion;
                return v < 0 ? Loc.T("AUTO") + " (" + Loc.T(MenuKit.SystemPrefersReducedMotion() ? "ON" : "OFF") + ")" : Loc.T(v == 1 ? "ON" : "OFF");
            }, null, d =>
            {
                int v = SaveSystem.Settings.reducedMotion;
                SaveSystem.Settings.reducedMotion = v < 0 ? 1 : v == 1 ? 0 : -1;
            });
            AddOption(x, "DAMAGE NUMBERS", new Vector2(0, -176), () => OnOff(SaveSystem.Settings.damageNumbers), null, d => SaveSystem.Settings.damageNumbers = !SaveSystem.Settings.damageNumbers);
            AddOption(x, "TUTORIAL HINTS", new Vector2(0, -242), () => OnOff(SaveSystem.Settings.tutorial), null, d =>
            {
                SaveSystem.Settings.tutorial = !SaveSystem.Settings.tutorial;
                if (SaveSystem.Settings.tutorial) Tutorial.ResetSeen();   // switching hints back on shows them again
            });
            AddButton(x, "BACK", new Vector2(0, -330), () => BackToSettings(3), 420);
            x.onBack = () => BackToSettings(3);
        }

        /// <summary>Read-only overview of the fixed keys (menus, secondary game keys, gamepad).</summary>
        void BuildFixedKeys(MenuScreen c)
        {
            MenuKit.Panel(c.content, new Vector2(0, -212), new Vector2(880, 200), Theme.Line);
            var head = UIFactory.LocText(c.content, "MENUS & FIXED KEYS", 18, Theme.TextDim, TextAnchor.MiddleCenter, true);
            UIFactory.Place(head.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -134), new Vector2(860, 26));
            string[,] rows =
            {
                { "NAVIGATE", "ARROW KEYS / W A S D" },
                { "CONFIRM", "ENTER / SPACE" },
                { "BACK", "ESC / BACKSPACE" },
                { "HANGAR / SUPPLY", "Q / E / TAB" },
                { "ALWAYS ACTIVE", "ARROW KEYS = MOVE  ·  RIGHT SHIFT = DASH  ·  P = PAUSE" },
                { "GAMEPAD", "STICK MOVE · A FIRE · B DASH · Y SURGE · START PAUSE" },
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float y = -164 - i * 24;
                var l = UIFactory.LocText(c.content, rows[i, 0], 16, UIFactory.Dim, TextAnchor.MiddleLeft, true);
                UIFactory.Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-410, y), new Vector2(300, 24));
                var v = UIFactory.LocText(c.content, rows[i, 1], 17, Color.white, TextAnchor.MiddleLeft);
                UIFactory.Place(v.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-100, y), new Vector2(520, 24));
            }
        }

        public void OpenControlsForTest() => OpenSub(controlsScreen);
        public void CloseControlsForTest() => BackToSettings(2);

        void OpenSub(MenuScreen sub)
        {
            settingsRoot.Hide();
            Open(sub, 0);
        }

        void BackToSettings(int index)
        {
            foreach (var s in new[] { audioScreen, graphicsScreen, controlsScreen, accessScreen }) s.Hide();
            listeningBind = -1;
            controlsScreen.navigationLocked = false;
            Open(settingsRoot, index);
        }

        public void OpenSettings(MenuScreen from)
        {
            settingsReturn = from;
            from.Hide();
            Open(settingsRoot, 0);
        }

        public void CloseSettings()
        {
            settingsRoot.Hide();
            if (settingsReturn == pause && GameManager.I.State != GameState.Paused) return;
            var back = settingsReturn != null ? settingsReturn : mainMenu;
            Open(back, back == mainMenu ? MenuSettings : 1);
        }

        void UpdateRebind()
        {
            if (listeningBind < 0 || !controlsScreen.Visible || Time.frameCount == listenFrame) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            Key pressed = Key.None;
            foreach (var k in kb.allKeys)
            {
                if (k.wasPressedThisFrame && k.keyCode != Key.None)
                {
                    pressed = k.keyCode;
                    break;
                }
            }
            if (pressed == Key.None) return;
            var keys = SaveSystem.Settings.keys;
            if (pressed == Key.Escape && listeningBind != (int)Bind.Pause)
            {
                GameManager.I.Audio.Play(SfxId.UiBack);
            }
            else
            {
                // swap with any action already using that key
                for (int i = 0; i < keys.Length; i++)
                    if (i != listeningBind && keys[i] == (int)pressed) keys[i] = keys[listeningBind];
                keys[listeningBind] = (int)pressed;
                SaveSystem.SaveSettings();
                GameManager.I.Audio.Play(SfxId.UiSelect);
            }
            listeningBind = -1;
            StartCoroutine(UnlockControlsNextFrame());
            RefreshAll();
        }

        IEnumerator UnlockControlsNextFrame()
        {
            yield return null;
            controlsScreen.navigationLocked = false;
        }

        // ------------------------------------------------------------------ highscores
        void BuildHighscores()
        {
            var s = highscores = NewScreen("Highscores", true);
            Title(s, "HALL OF FAME", 360, 64, Theme.Text);
            Decor(s.content, 314, 900, Theme.Accent2);
            MenuKit.Panel(s.content, new Vector2(0, 20), new Vector2(1000, 540), Theme.Line);
            var headRule = UIFactory.Img(s.content, db.uiSolid, Theme.Line);
            UIFactory.Place(headRule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 234), new Vector2(920, 2));
            for (int r = 0; r < SaveSystem.MaxEntries; r += 2)
            {
                var zebra = UIFactory.Img(s.content, db.uiSolid, Theme.A(Theme.Surface, 0.45f));
                UIFactory.Place(zebra.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 205 - r * 46), new Vector2(920, 42));
            }
            rankMark = UIFactory.Img(s.content, db.uiSolid, Theme.Accent2);
            UIFactory.Place(rankMark.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-458, 205), new Vector2(4, 42));
            string[] heads = { "RANK", "CALLSIGN", "MODE", "WAVE", "SCORE" };
            float[] xs = { -420, -290, -20, 160, 430 };
            float[] pivots = { 0f, 0f, 0.5f, 0.5f, 1f };
            TextAnchor[] al = { TextAnchor.MiddleLeft, TextAnchor.MiddleLeft, TextAnchor.MiddleCenter, TextAnchor.MiddleCenter, TextAnchor.MiddleRight };
            for (int c = 0; c < heads.Length; c++)
            {
                var h = UIFactory.LocText(s.content, heads[c], 17, Theme.TextFaint, al[c], true);
                UIFactory.Place(h.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(pivots[c], 0.5f), new Vector2(xs[c], 255), new Vector2(260, 30));
            }
            for (int r = 0; r < SaveSystem.MaxEntries; r++)
            {
                var row = new Text[heads.Length];
                for (int c = 0; c < heads.Length; c++)
                {
                    row[c] = UIFactory.Label(s.content, "", c == 2 ? 18 : 26, Theme.Text, al[c], c == 2 || c == 3 ? FontStyle.Normal : FontStyle.Bold);
                    UIFactory.Place(row[c].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(pivots[c], 0.5f), new Vector2(xs[c], 205 - r * 46), new Vector2(300, 40));
                }
                scoreRows.Add(row);
            }
            AddOption(s, "LIST", new Vector2(0, -300), () => Loc.T(BoardNames[(int)board]), null, d => SwitchBoard(d), () => SwitchBoard(1));
            AddButton(s, "BACK", new Vector2(0, -376), CloseHighscores, 420);
            s.onBack = CloseHighscores;
        }

        static readonly string[] BoardNames = { "CAMPAIGN", "ENDLESS MODE", "DAILY CHALLENGE" };
        static SaveSystem.Board board = SaveSystem.Board.Campaign;

        public void SwitchBoardForTest() => SwitchBoard(1);

        void SwitchBoard(int d)
        {
            board = (SaveSystem.Board)(((int)board + d + 3) % 3);
            GameManager.I.Audio.Play(SfxId.UiMove, 0.7f);
            FillHighscores();
            RefreshAll();
        }

        static string FormatDailyDate(string iso)
        {
            if (!System.DateTime.TryParse(iso, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)) return iso;
            return d.ToString(Loc.Current == Language.German ? "dd.MM." : "MM-dd");
        }

        public void OpenHighscores()
        {
            mainMenu.Hide();
            FillHighscores();
            Open(highscores, 0);
        }

        void FillHighscores()
        {
            var list = SaveSystem.BoardEntries(board);
            for (int r = 0; r < scoreRows.Count; r++)
            {
                var row = scoreRows[r];
                bool has = r < list.Count;
                row[0].text = (r + 1).ToString("00");
                row[1].text = has ? list[r].name : "---";
                bool daily = has && !string.IsNullOrEmpty(list[r].daily);
                bool act = has && !daily && list[r].act > 0;
                bool endless = has && !daily && !act && list[r].endless;
                // daily runs are marked with their date – they are played under that day's rules, not a difficulty
                row[2].text = !has ? "-" : daily ? Loc.T("DAILY") + "  " + FormatDailyDate(list[r].daily)
                    : act ? (list[r].act > Campaign.Acts.Length ? Loc.T("VICTORY") : Loc.F("ACT {0}", list[r].act))
                    : Loc.T(Progression.Difficulties[Mathf.Clamp(list[r].difficulty, 0, 3)].name);
                row[3].text = has ? list[r].wave.ToString() : "-";
                row[4].text = has ? list[r].score.ToString("N0") : "0";
                Color c = !has ? Theme.TextFaint : r == 0 ? Theme.Accent2 : r < 3 ? Theme.Text : Theme.TextDim;
                foreach (var t in row) t.color = c;
                row[2].color = daily ? Theme.Accent2 : act ? (list[r].act > Campaign.Acts.Length ? Theme.Success : Theme.Accent) : endless ? EndlessTag : has ? Theme.TextDim : Theme.TextFaint;
            }
        }

        public void CloseHighscores()
        {
            highscores.Hide();
            Open(mainMenu, MenuHighscores);
        }

        // ------------------------------------------------------------------ pause
        void BuildPause()
        {
            var s = pause = NewScreen("Pause", true);
            // a card on top of the receding (dimmed + desaturated) game
            var card = UIFactory.Img(s.content, db.uiSolid, Theme.A(Theme.Bg2, 0.97f));
            UIFactory.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(560, 450));
            var edge = UIFactory.Img(s.content, db.uiSolid, Theme.Accent);
            UIFactory.Place(edge.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 274), new Vector2(520, 3));
            Title(s, "PAUSED", 222, 64, Theme.Text);
            AddButton(s, "RESUME", new Vector2(0, 110), () => GameManager.I.Resume(), 440, true);
            AddButton(s, "SETTINGS", new Vector2(0, 22), () => OpenSettings(pause), 440);
            AddButton(s, "MAIN MENU", new Vector2(0, -44), () => GameManager.I.ReturnToMenu(), 440);
            AddButton(s, "QUIT GAME", new Vector2(0, -110), () => GameManager.I.Quit(), 440);
            s.onBack = () => GameManager.I.Resume();
            // rules in force (endless mode collects them, a daily has its own)
            pauseRulesHead = UIFactory.Label(s.content, "", 18, Theme.Accent2, TextAnchor.MiddleCenter);
            UIFactory.Place(pauseRulesHead.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -222), new Vector2(1400, 30));
            pauseRules = UIFactory.Label(s.content, "", 20, Theme.TextDim, TextAnchor.UpperCenter, FontStyle.Normal);
            UIFactory.Place(pauseRules.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -300), new Vector2(1400, 130));
        }

        Text pauseRulesHead, pauseRules;

        void RefreshPauseRules()
        {
            var rules = Endless.Active ? Endless.Rules : DailyChallenge.Active ? DailyChallenge.Modifiers : null;
            bool any = rules != null && rules.Count > 0;
            pauseRulesHead.text = any ? UIFactory.Spaced(Loc.T("ACTIVE RULES")) : "";
            var lines = new List<string>();
            if (any) foreach (var m in rules) lines.Add(Loc.T(DailyChallenge.ModifierName(m)) + "  –  " + Loc.T(DailyChallenge.ModifierDescription(m)));
            pauseRules.text = string.Join("\n", lines);
        }

        public void ShowPause(bool on)
        {
            hudGroup.alpha = on ? 0.18f : 1f;
            if (on) { RefreshPauseRules(); Open(pause, 0); }
            else
            {
                pause.Hide();
                foreach (var s in new[] { settingsRoot, audioScreen, graphicsScreen, controlsScreen, accessScreen }) s.Hide();
            }
        }

        // ------------------------------------------------------------------ upgrade cards
        void BuildUpgrades()
        {
            var s = upgrades = NewScreen("Upgrades", true);
            Title(s, "CHOOSE AN UPGRADE", 318, 60, Theme.Text);
            Decor(s.content, 276, 1000, Theme.Accent2);
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                // calm card: flat plate + hairline, rarity as a thin top rule and caption, glyph on its own tile
                var rt = UIFactory.Place(UIFactory.Rect("Card" + i, s.content), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 440, -10), new Vector2(400, 480));
                // opaque backing so the scene never shows through, then the focus-driven plate on top
                MenuKit.Img(rt, "frame_solid", Theme.A(Theme.Bg2, 0.97f), Vector2.zero, new Vector2(400, 480), true).raycastTarget = false;
                var bg = MenuKit.Img(rt, "frame_solid", Theme.Surface, Vector2.zero, new Vector2(400, 480), true);
                bg.raycastTarget = true;
                var hair = MenuKit.Img(rt, "frame_card_line", Theme.Line, Vector2.zero, new Vector2(400, 480), true);

                hair.raycastTarget = false;
                var strip = UIFactory.Img(rt, db.uiSolid, Color.white);
                UIFactory.Place(strip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0, 0), new Vector2(400, 4));
                strip.rectTransform.anchorMax = new Vector2(1f, 1f);
                strip.rectTransform.sizeDelta = new Vector2(-60f, 4f);
                strip.rectTransform.anchoredPosition = new Vector2(0f, -1f);
                var rarity = UIFactory.Label(rt, "", 16, Color.white, TextAnchor.MiddleLeft);
                UIFactory.Place(rarity.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -34), new Vector2(330, 26));
                var plate = UIFactory.Img(rt, db.uiSolid, Theme.A(Theme.Bg2, 0.9f));
                UIFactory.Place(plate.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -88), new Vector2(112, 112));
                var icon = UIFactory.Img(plate.rectTransform, null, Theme.Text);
                UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72, 72));
                icon.preserveAspect = true;
                var name = UIFactory.Label(rt, "", 30, Theme.Text, TextAnchor.UpperLeft);
                name.horizontalOverflow = HorizontalWrapMode.Wrap;
                UIFactory.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -222), new Vector2(330, 44));
                var level = UIFactory.Label(rt, "", 18, Theme.TextDim, TextAnchor.MiddleLeft);
                UIFactory.Place(level.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -270), new Vector2(330, 26));
                var desc = UIFactory.Label(rt, "", 21, Theme.TextDim, TextAnchor.UpperLeft, FontStyle.Normal);
                desc.horizontalOverflow = HorizontalWrapMode.Wrap;
                desc.lineSpacing = 1.1f;
                UIFactory.Place(desc.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -312), new Vector2(330, 140));
                var b = rt.gameObject.AddComponent<NeonButton>();
                b.bg = bg;
                b.label = name;
                b.focusBar = FocusBar(rt);
                b.owner = s;
                b.index = s.items.Count;
                b.onClick = () => PickCard(idx);
                s.items.Add(b);
                cards[i] = new Card { button = b, icon = icon, strip = strip, plate = plate, hair = hair, name = name, level = level, desc = desc, rarity = rarity };
            }
            rerollButton = AddButton(s, "REROLL", new Vector2(0, -320), () => onReroll?.Invoke(), 360);
            rerollText = UIFactory.Label(rerollButton.transform, "", 20, Theme.Accent2, TextAnchor.MiddleRight);
            UIFactory.Place(rerollText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24, 0), new Vector2(80, 40));
            s.inputDelay = 0.6f;
        }

        public bool UpgradesVisible => upgrades.Visible;

        public void ShowUpgrades(List<UpgradeDefinition> options, int rerolls, Action<UpgradeDefinition> pick, Action reroll)
        {
            onPick = pick;
            onReroll = reroll;
            var ups = GameManager.I.Upgrades;
            // three cards sit at 440 px spacing; the Salvage Contract's fourth squeezes them to 420
            int shown = Mathf.Min(options.Count, cards.Length);
            float spacing = shown >= 4 ? 420f : 440f;
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                bool has = i < options.Count;
                ((RectTransform)c.button.transform).anchoredPosition = new Vector2((i - (shown - 1) * 0.5f) * spacing, -10f);
                c.button.gameObject.SetActive(has);
                c.button.enabledItem = has;
                if (!has) continue;
                var u = options[i];
                c.def = u;
                Color rc = RarityColors[Mathf.Clamp(u.rarity, 0, 2)];
                c.icon.sprite = u.icon;
                // common: neutral steel · rare: teal · epic: amber – tinted plate, rule, border and glyph tile
                float tint = u.rarity == 0 ? 0f : u.rarity == 1 ? 0.13f : 0.16f;
                c.button.plate = Theme.A(Color.Lerp(Theme.Surface, rc, tint), 1f);
                c.hair.color = u.rarity == 0 ? Theme.Line : Theme.A(rc, 0.55f);
                c.plate.color = Theme.A(Color.Lerp(Theme.Bg2, rc, u.rarity == 0 ? 0f : 0.18f), 0.95f);
                c.icon.color = u.category == UpgradeCategory.Ship ? Color.white : u.rarity > 0 ? rc : Theme.Text;
                c.name.text = u.Name;
                int lvl = ups.Level(u.id);
                c.level.text = u.maxLevel > 1 ? Loc.T("LV") + " " + lvl + "  >  " + (lvl + 1) + "   /  " + u.maxLevel : Loc.T("UNIQUE");
                c.desc.text = u.Description;
                var partner = ups.SynergyPartner(u);
                if (partner != null) c.desc.text += "\n<color=#E5A74F>" + Loc.T("SYNERGY") + ": " + partner.Name + "</color>";
                string cat = u.category == UpgradeCategory.Ship && u.shipOnly >= 0 && u.shipOnly < db.ships.Count ? db.ships[u.shipOnly].name : Loc.T(u.category.ToString().ToUpperInvariant());
                c.rarity.text = UIFactory.Spaced(Loc.T(Rarities[Mathf.Clamp(u.rarity, 0, 2)]) + "  ·  " + cat);
                c.rarity.color = rc;
                c.strip.color = rc;
            }
            rerollButton.gameObject.SetActive(rerolls > 0);
            rerollButton.enabledItem = rerolls > 0;
            rerollText.text = rerolls > 0 ? "x" + rerolls : "";
            bool reopen = upgrades.Visible;
            Open(upgrades, 1);
            if (reopen) upgrades.inputDelay = 0.6f;
            GameManager.I.Audio.Play(SfxId.WaveStart, 0.4f, 1.4f);
        }

        void PickCard(int i)
        {
            var c = cards[i];
            if (c.def == null || onPick == null) return;
            var pick = onPick;
            onPick = null;
            GameManager.I.Audio.Play(SfxId.PowerUp);
            Announce(c.def.Name, c.def.color, 1.2f);
            pick(c.def);
        }

        public void HideUpgrades()
        {
            if (upgrades != null) upgrades.Hide();
            onPick = null;
        }

        /// <summary>For the automated test: picks the first offered card.</summary>
        public void PickUpgradeForTest()
        {
            if (upgrades.Visible) PickCard(0);
        }

        // ------------------------------------------------------------------ game over
        void BuildGameOver()
        {
            var s = gameOver = NewScreen("GameOver", true);
            var title = goTitle = Title(s, "GAME OVER", 404, 96, Theme.Text);
            title.color = Theme.Text;
            goReason = UIFactory.Label(s.content, "", 22, Theme.Danger, TextAnchor.MiddleCenter);
            UIFactory.Place(goReason.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 334), new Vector2(1200, 36));
            goDecor = Decor(s.content, 308, 1000, Theme.Danger);
            MenuKit.Panel(s.content, new Vector2(0, 100), new Vector2(780, 400), Theme.Line);
            var scoreBand = UIFactory.Img(s.content, db.uiSolid, Theme.A(Theme.Surface, 0.7f));
            UIFactory.Place(scoreBand.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 255), new Vector2(740, 58));
            string[] labels = { "FINAL SCORE", "WAVES SURVIVED", "ENEMIES DESTROYED", "MAX CHAIN", "ACCURACY", "HIGHSCORE", "CREDITS EARNED" };
            for (int i = 0; i < labels.Length; i++)
            {
                float y = 255 - i * 52;
                var l = UIFactory.LocText(s.content, labels[i], 18, Theme.TextDim, TextAnchor.MiddleLeft, true);
                UIFactory.Place(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-340, y), new Vector2(440, 40));
                goValues[i] = UIFactory.Label(s.content, "", i == 0 ? 38 : 28, i == 6 ? Theme.Accent2 : Theme.Text, TextAnchor.MiddleRight);
                UIFactory.Place(goValues[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(340, y), new Vector2(400, 50));
                UIFactory.Shadow(goValues[i]);
            }
            goNewHigh = UIFactory.LocText(s.content, "NEW HIGHSCORE", 30, Theme.Accent2, TextAnchor.MiddleCenter, false);
            UIFactory.Place(goNewHigh.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(1000, 46));
            UIFactory.Shadow(goNewHigh);
            goUnlock = UIFactory.LocText(s.content, "NIGHTMARE UNLOCKED", 22, Theme.Danger, TextAnchor.MiddleCenter, true);
            UIFactory.Place(goUnlock.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(1000, 40));

            // name field in the menu language: caption, flat input plate with focus bar, confirm action
            entryRoot = UIFactory.Place(UIFactory.Rect("Entry", s.content), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(780, 100));
            var el = UIFactory.LocText(entryRoot, "ENTER CALLSIGN", 17, Theme.TextDim, TextAnchor.MiddleLeft, true);
            UIFactory.Place(el.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, 0), new Vector2(780, 26));
            callsignField = MenuKit.Img(entryRoot, "frame_solid", Theme.Surface, new Vector2(-110, -22), new Vector2(560, 64), true);
            MenuKit.Img(entryRoot, "frame_card_line", Theme.A(Theme.Accent, 0.6f), new Vector2(-110, -22), new Vector2(560, 64), true).raycastTarget = false;
            callsignBar = UIFactory.Img(callsignField.transform, db.uiSolid, Theme.Accent);
            UIFactory.Place(callsignBar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2, 0), new Vector2(4, 64));
            callsignText = UIFactory.Label(callsignField.transform, "", 34, Theme.Text, TextAnchor.MiddleLeft);
            UIFactory.Place(callsignText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26, 0), new Vector2(500, 56));
            callsignText.horizontalOverflow = HorizontalWrapMode.Overflow;
            callsignCaret = UIFactory.Label(callsignField.transform, "|", 34, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Normal);
            UIFactory.Place(callsignCaret.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26, 2), new Vector2(30, 56));
            var confirm = MenuKit.Img(entryRoot, "frame_solid", Theme.Accent, new Vector2(282, -22), new Vector2(196, 64), true);
            var cl = MenuKit.LocLabel(confirm.transform, "CONFIRM", 22, Theme.OnAccent, Vector2.zero, new Vector2(180, 40), TextAnchor.MiddleCenter);
            MenuHotspot.Add(confirm, null, () => { if (entryActive) ConfirmCallsign(); });
            goRank = UIFactory.Label(s.content, "", 26, Theme.Accent2, TextAnchor.MiddleCenter);
            UIFactory.Place(goRank.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(900, 40));

            goAgain = AddButton(s, "PLAY AGAIN", new Vector2(-250, -330), () =>
            {
                // after the victory the first button leads into the endless mode it unlocked
                if (victory) GameManager.I.Mode = RunMode.Endless;
                OpenHangar(OpsMode.PreFlight, gameOver);
            }, 460, true);
            AddButton(s, "MAIN MENU", new Vector2(250, -330), () => GameManager.I.ReturnToMenu(), 460);
            s.inputDelay = 1.0f;
        }

        Image goDecor;
        bool victoryNext;
        string lastDaily = "";
        int lastAct;
        bool lastEndless;
        static readonly Color EndlessTag = new Color(1f, 0.42f, 0.78f);
        NeonButton goAgain;
        Text goTitle;
        bool victory;

        /// <summary>Campaign won: the run summary as a victory, tagged "VICTORY" in the Hall of Fame.</summary>
        public void ShowVictory(RunStats stats, int credits)
        {
            victoryNext = true;
            ShowGameOver(stats, credits, "HAVEN IS SAVED", false);
            victory = true;
            goTitle.GetComponent<LocLabel>().Set("VICTORY");
            goTitle.color = Theme.Accent2;
            goReason.color = Theme.Success;
            goDecor.color = Theme.A(Theme.Accent2, 0.9f);
            goAgain.label.GetComponent<LocLabel>().Set("ENDLESS MODE");
        }

        public void ShowGameOver(RunStats stats, int credits, string reason, bool unlockedNightmare)
        {
            lastDaily = DailyChallenge.Active ? DailyChallenge.Today : "";
            lastAct = victoryNext ? Campaign.Acts.Length + 1 : Campaign.Active ? Campaign.Current.number : 0;
            lastEndless = !victoryNext && Endless.Active;
            victoryNext = false;
            board = SaveSystem.BoardOf(lastDaily, lastAct);
            victory = false;
            goTitle.GetComponent<LocLabel>().Set("GAME OVER");
            goTitle.color = Theme.Text;
            goReason.color = Theme.Danger;
            goDecor.color = Theme.A(Theme.Danger, 0.9f);
            goAgain.label.GetComponent<LocLabel>().Set(lastAct > 0 ? "RETRY ACT" : "PLAY AGAIN");
            HideAllScreens();
            HideBanners();
            hudRoot.gameObject.SetActive(false);
            lastStats = stats;
            lastCredits = credits;
            goReason.text = UIFactory.Spaced(Loc.T(reason));
            goUnlock.gameObject.SetActive(unlockedNightmare);
            bool qualifies = SaveSystem.Qualifies(stats.score, board);
            goNewHigh.gameObject.SetActive(stats.score > SaveSystem.BestScore);
            entryRoot.gameObject.SetActive(qualifies);
            goRank.text = "";
            entryActive = qualifies;
            gameOver.navigationLocked = qualifies;
            if (qualifies)
            {
                // the pilot's profile name is the natural callsign
                if (SaveSystem.HasProfile) callsign.Clear().Append(SaveSystem.CleanName(SaveSystem.ActiveProfileName));
                BeginTextEntry();
            }
            Open(gameOver, 0);
            if (goRoutine != null) StopCoroutine(goRoutine);
            goRoutine = StartCoroutine(CountStats(stats));
        }

        IEnumerator CountStats(RunStats s)
        {
            int best = Mathf.Max(SaveSystem.BestScore, s.score);
            for (int i = 0; i < goValues.Length; i++) goValues[i].text = "";
            float t = 0f;
            while (t < 1.4f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 1.2f));
                goValues[0].text = Mathf.RoundToInt(s.score * k).ToString("N0");
                goValues[1].text = Mathf.RoundToInt(s.wavesCleared * k).ToString();
                goValues[2].text = Mathf.RoundToInt(s.kills * k).ToString();
                goValues[3].text = Mathf.RoundToInt(s.maxCombo * k).ToString();
                goValues[4].text = Mathf.RoundToInt(s.Accuracy * 100f * k) + " %";
                goValues[5].text = best.ToString("N0");
                goValues[6].text = "+" + Mathf.RoundToInt(lastCredits * k).ToString("N0");
                yield return null;
            }
            goRoutine = null;
        }

        /// <summary>For the automated test: confirms the callsign entry.</summary>
        public void ConfirmCallsignForTest()
        {
            if (entryActive) ConfirmCallsign();
        }

        public bool GameOverReady => gameOver.Visible && !entryActive && gameOver.Interactive;
        public bool CallsignEntryOpen => gameOver.Visible && entryActive;

        void BeginTextEntry()
        {
            EndTextEntry();
            textKeyboard = Keyboard.current;
            if (textKeyboard != null) textKeyboard.onTextInput += OnCallsignChar;
        }

        void EndTextEntry()
        {
            if (textKeyboard != null) textKeyboard.onTextInput -= OnCallsignChar;
            textKeyboard = null;
        }

        /// <summary>Characters arrive already translated by the OS keyboard layout.</summary>
        void OnCallsignChar(char ch)
        {
            if (!entryActive || !gameOver.Visible) return;
            if (char.IsControl(ch)) return;
            char up = char.ToUpperInvariant(ch);
            bool ok = char.IsLetterOrDigit(up) || up == '-' || up == '_' || up == '.' || (up == ' ' && callsign.Length > 0);
            if (!ok || callsign.Length >= MaxCallsign) { callsignPulse = 1f; return; }
            callsign.Append(up);
            callsignPulse = 0.6f;
            GameManager.I.Audio.Play(SfxId.UiMove, 0.6f, 1.2f);
        }

        void ConfirmCallsign()
        {
            string name = callsign.ToString().Trim();
            if (name.Length == 0) { callsignPulse = 1f; GameManager.I.Audio.Play(SfxId.UiBack); return; }
            entryActive = false;
            EndTextEntry();
            PlayerPrefs.SetString("starfall.callsign", name);
            int rank = SaveSystem.Submit(name, lastStats.score, lastStats.waveReached, SaveSystem.Meta.difficulty, lastDaily, lastAct, lastEndless);
            entryRoot.gameObject.SetActive(false);
            goRank.text = rank >= 0 ? Loc.T("RANK") + "  #" + (rank + 1) + "   —   " + name : "";
            gameOver.navigationLocked = false;
            GameManager.I.Audio.Play(SfxId.Highscore);
        }

        void UpdateCallsignEntry()
        {
            if (!entryActive || !gameOver.Visible) return;
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            if (kb != textKeyboard) BeginTextEntry();   // keyboard reconnected / switched
            if (kb != null)
            {
                if (kb.backspaceKey.wasPressedThisFrame && callsign.Length > 0)
                {
                    callsign.Length--;
                    GameManager.I.Audio.Play(SfxId.UiMove, 0.6f, 0.9f);
                }
                if (kb.deleteKey.wasPressedThisFrame) callsign.Clear();
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) ConfirmCallsign();
            }
            if (gp != null)
            {
                // gamepad: up/down changes the last letter, right adds one, left removes one, A confirms
                if (callsign.Length == 0 && (gp.dpad.up.wasPressedThisFrame || gp.dpad.down.wasPressedThisFrame)) callsign.Append('A');
                if (gp.dpad.up.wasPressedThisFrame) Cycle(1);
                if (gp.dpad.down.wasPressedThisFrame) Cycle(-1);
                if (gp.dpad.right.wasPressedThisFrame && callsign.Length < MaxCallsign) callsign.Append('A');
                if ((gp.dpad.left.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame) && callsign.Length > 0) callsign.Length--;
                if (gp.buttonSouth.wasPressedThisFrame) ConfirmCallsign();
            }
            if (!entryActive) return;

            // presentation
            callsignPulse = Mathf.MoveTowards(callsignPulse, 0f, Time.unscaledDeltaTime * 3f);
            callsignText.text = callsign.ToString();
            float w = callsignText.preferredWidth;
            callsignCaret.rectTransform.anchoredPosition = new Vector2(26 + w + 2, 2);
            callsignCaret.enabled = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f) < 0.6f && callsign.Length < MaxCallsign;
            callsignField.color = Color.Lerp(Theme.Surface, Theme.SurfaceHi, callsignPulse);
            callsignBar.color = callsign.Length >= MaxCallsign ? Theme.Accent2 : Theme.Accent;
        }

        void Cycle(int d)
        {
            int i = callsign.Length - 1;
            if (i < 0) return;
            char c = callsign[i];
            int n = c >= 'A' && c <= 'Z' ? c - 'A' : 0;
            n = (n + d + 26) % 26;
            callsign[i] = (char)('A' + n);
            GameManager.I.Audio.Play(SfxId.UiMove, 1f, d > 0 ? 1.1f : 0.9f);
        }

        // ------------------------------------------------------------------ achievements
        class AchRow { public AchievementDef def; public Image plate, bar; public Text name, desc, reward; }
        readonly List<AchRow> achRows = new List<AchRow>();
        Text achCounter;

        void BuildAchievements()
        {
            var s = achievementsScreen = NewScreen("Achievements", true);
            Title(s, "ACHIEVEMENTS", 430, 60, Theme.Text);
            achCounter = UIFactory.Label(s.content, "", 18, Theme.TextDim, TextAnchor.MiddleCenter);
            UIFactory.Place(achCounter.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 378), new Vector2(600, 28));
            int perCol = (Achievements.All.Length + 1) / 2;
            for (int i = 0; i < Achievements.All.Length; i++)
            {
                int col = i / perCol, row = i % perCol;
                var rt = UIFactory.Place(UIFactory.Rect("Ach" + i, s.content), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(col == 0 ? -335 : 335, 320 - row * 66), new Vector2(650, 58));
                var r = new AchRow { def = Achievements.All[i] };
                r.plate = MenuKit.Img(rt, "frame_solid", Theme.Surface, Vector2.zero, new Vector2(650, 58), true);
                r.bar = UIFactory.Img(rt, db.uiSolid, Theme.Accent2);
                UIFactory.Place(r.bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2, 0), new Vector2(4, 58));
                r.name = UIFactory.Label(rt, "", 19, Theme.Text, TextAnchor.UpperLeft);
                UIFactory.Place(r.name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22, -6), new Vector2(380, 26));
                r.desc = UIFactory.Label(rt, "", 15, Theme.TextDim, TextAnchor.UpperLeft, FontStyle.Normal);
                UIFactory.Place(r.desc.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22, -32), new Vector2(430, 22));
                r.reward = UIFactory.Label(rt, "", 14, Theme.Accent2, TextAnchor.MiddleRight);
                UIFactory.Place(r.reward.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18, 0), new Vector2(190, 40));
                r.reward.horizontalOverflow = HorizontalWrapMode.Wrap;
                achRows.Add(r);
            }
            AddButton(s, "BACK", new Vector2(0, -430), CloseAchievements, 420);
            s.onBack = CloseAchievements;
        }

        public void OpenAchievements()
        {
            mainMenu.Hide();
            Achievements.CheckFleet();
            foreach (var r in achRows)
            {
                bool has = Achievements.Has(r.def.id);
                r.name.text = r.def.Name;
                r.desc.text = r.def.Description;
                r.name.color = has ? Theme.Text : Theme.TextDim;
                r.desc.color = has ? Theme.TextDim : Theme.TextFaint;
                r.plate.color = has ? Theme.Surface : Theme.A(Theme.Bg2, 0.92f);
                r.bar.color = has ? Theme.Accent2 : Theme.Line;
                if (r.def.hasReward)
                {
                    var card = db.upgrades.Find(u => u != null && u.id == r.def.reward);
                    r.reward.text = Loc.T("CARD") + ": " + (card != null ? card.Name : "");
                    r.reward.color = has ? Theme.Accent2 : Theme.TextFaint;
                }
                else r.reward.text = has ? Loc.T("DONE") : "";
            }
            achCounter.text = Achievements.UnlockedCount + " / " + Achievements.All.Length;
            Open(achievementsScreen, 0);
        }

        public void CloseAchievementsForTest() => CloseAchievements();
        public void CloseDailyForTest() => CloseDaily();

        void CloseAchievements()
        {
            achievementsScreen.Hide();
            Open(mainMenu, MenuAchievements);
        }

        // ------------------------------------------------------------------ daily challenge
        Text dailyDate, dailyShip, dailyStats;
        readonly Text[] dailyRuleName = new Text[DailyChallenge.MaxRules];
        readonly Text[] dailyRuleDesc = new Text[DailyChallenge.MaxRules];
        Image dailyShipImg;

        void BuildDaily()
        {
            var s = dailyScreen = NewScreen("Daily", true);
            Title(s, "DAILY CHALLENGE", 360, 60, Theme.Text);
            dailyDate = UIFactory.Label(s.content, "", 18, Theme.TextDim, TextAnchor.MiddleCenter);
            UIFactory.Place(dailyDate.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 306), new Vector2(800, 28));
            MenuKit.Panel(s.content, new Vector2(0, 60), new Vector2(940, 400), Theme.Line);
            // left: the ship of the day
            var shipCap = UIFactory.LocText(s.content, "SHIP OF THE DAY", 15, Theme.TextDim, TextAnchor.MiddleCenter, true);
            UIFactory.Place(shipCap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280, 220), new Vector2(320, 24));
            MenuKit.Img(s.content, "frame_solid", Theme.A(Theme.Surface, 0.9f), new Vector2(-280, 80), new Vector2(240, 220), true);
            dailyShipImg = UIFactory.Img(s.content, null, Color.white);
            UIFactory.Place(dailyShipImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280, 80), new Vector2(180, 180));
            dailyShipImg.preserveAspect = true;
            dailyShip = UIFactory.Label(s.content, "", 26, Theme.Text, TextAnchor.MiddleCenter);
            UIFactory.Place(dailyShip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280, -66), new Vector2(320, 34));
            // right: today's rules
            var modCap = UIFactory.LocText(s.content, "TODAY'S RULES", 15, Theme.TextDim, TextAnchor.MiddleLeft, true);
            UIFactory.Place(modCap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-90, 220), new Vector2(500, 24));
            // up to three rules: name (amber = challenge, cyan = special rule, green = help) and one line of text each
            for (int i = 0; i < DailyChallenge.MaxRules; i++)
            {
                float y = 186 - i * 78;
                dailyRuleName[i] = UIFactory.Label(s.content, "", 24, Theme.Accent2, TextAnchor.MiddleLeft);
                UIFactory.Place(dailyRuleName[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-90, y), new Vector2(540, 32));
                dailyRuleDesc[i] = UIFactory.Label(s.content, "", 16, Theme.TextDim, TextAnchor.UpperLeft, FontStyle.Normal);
                dailyRuleDesc[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                UIFactory.Place(dailyRuleDesc[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(-90, y - 16), new Vector2(540, 44));
            }
            var rules = UIFactory.LocText(s.content, "Same ship, rules and card offers for everyone today. Hangar perks are off.", 16, Theme.TextDim, TextAnchor.UpperLeft, false, FontStyle.Normal);
            rules.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.Place(rules.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(-90, -48), new Vector2(540, 44));
            dailyStats = UIFactory.Label(s.content, "", 20, Theme.Text, TextAnchor.MiddleLeft);
            UIFactory.Place(dailyStats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-90, -112), new Vector2(540, 30));
            AddButton(s, "START", new Vector2(0, -230), () => { dailyScreen.Hide(); GameManager.I.StartDaily(); }, 440, true);
            AddButton(s, "BACK", new Vector2(0, -300), CloseDaily, 420);
            s.onBack = CloseDaily;
        }

        public void OpenDaily()
        {
            mainMenu.Hide();
            var m = SaveSystem.Meta;
            var ships = db.ships;
            int si = DailyChallenge.ShipIndex(ships.Count);
            dailyDate.text = DailyChallenge.Day.ToString(Loc.Current == Language.German ? "dd.MM.yyyy" : "yyyy-MM-dd");
            dailyShipImg.sprite = ships[si].sprite != null ? ships[si].sprite : db.lifeIcon;
            dailyShip.text = ships[si].name;
            var rules = DailyChallenge.Modifiers;
            for (int i = 0; i < dailyRuleName.Length; i++)
            {
                bool has = i < rules.Count;
                dailyRuleName[i].text = has ? Loc.T(DailyChallenge.ModifierName(rules[i])) : "";
                dailyRuleDesc[i].text = has ? Loc.T(DailyChallenge.ModifierDescription(rules[i])) : "";
                if (has) dailyRuleName[i].color = DailyChallenge.RuleOf(rules[i]).special ? Theme.Accent : DailyChallenge.RuleOf(rules[i]).cost < 0 ? Theme.Success : Theme.Accent2;
            }
            if (rules.Contains(DailyModifier.PrototypeTrial))
            {
                var names = new List<string>();
                foreach (var p in DailyChallenge.TrialPrototypes) names.Add(Prototypes.Get(p).Name);
                int idx = 0;
                for (int i = 0; i < rules.Count; i++) if (rules[i] == DailyModifier.PrototypeTrial) idx = i;
                dailyRuleDesc[idx].text += "  (" + string.Join(", ", names) + ")";
            }
            int best = m.dailyDate == DailyChallenge.Today ? m.dailyBest : 0;
            dailyStats.text = Loc.T("TODAY'S BEST") + "  " + best.ToString("N0") + "    ·    " + Loc.F("STREAK {0}", m.dailyStreak);
            Open(dailyScreen, 0);
        }

        void CloseDaily()
        {
            dailyScreen.Hide();
            Open(mainMenu, MenuDaily);
        }

        // ------------------------------------------------------------------ per-frame
        void UpdateScreens()
        {
            if (mainMenu.Visible)
            {
                // the wordmark stays still – motion belongs to the scene, not the logo
            }
            if (gameOver.Visible)
            {
                goNewHigh.color = Color.Lerp(Theme.Accent2, Theme.Text, 0.25f * Mathf.PingPong(Time.unscaledTime * 0.8f, 1f));
                UpdateCallsignEntry();
            }
            UpdateProfileNameEntry();
            UpdateTraining(Time.unscaledDeltaTime);
            UpdateRebind();
        }
    }
}
