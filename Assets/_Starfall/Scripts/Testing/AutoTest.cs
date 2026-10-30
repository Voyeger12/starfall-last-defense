using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Automated play-test harness, enabled with the command line flag <c>-autotest</c>.
    /// An AI pilot dodges bullets and fights while the script walks through menu → settings → highscores →
    /// gameplay → pause → game over → retry → main menu, taking screenshots and logging performance.
    /// Options: -autotest-god, -autotest-wave N, -autotest-duration S, -autotest-shots DIR, -autotest-interval S, -autotest-passive S
    /// </summary>
    public class AutoTest : MonoBehaviour, IInputOverride
    {
        public static bool Requested => HasArg("-autotest");
        /// <summary>-autotest-hints shows tutorial hints during the test (off by default to keep screenshots clean).</summary>
        public static bool HintsWanted => HasArg("-autotest-hints");
        public static bool DailyWanted => HasArg("-autotest-daily");
        public static bool IntroWanted => HasArg("-autotest-intro");
        public static bool StoryWanted => HasArg("-autotest-story");
        public static bool CampaignWanted => HasArg("-autotest-campaign");

        static bool HasArg(string a) => Array.IndexOf(Environment.GetCommandLineArgs(), a) >= 0;

        static string Arg(string a, string def)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, a);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : def;
        }

        public float Move { get; private set; }
        // the pilot slowly weaves up and down to exercise the vertical flight corridor
        public float MoveY => Mathf.Sin(Time.unscaledTime * 0.9f);
        public bool Fire => true;
        bool surgeRequest;
        public bool SurgePressed { get { bool s = surgeRequest; surgeRequest = false; return s; } }
        bool cardShot;
        float depotTimer;

        bool depotBusy;

        IEnumerator DepotRoutine(GameManager gm)
        {
            depotBusy = true;
            Log("depot open, colony level " + gm.Colony.Level + " points " + gm.Colony.Points + " colony tab " + gm.UI.ColonyTabActive);
            yield return ShotWait("colony_tree");
            while (gm.Colony.AnyAffordable)
            {
                gm.UI.ColonyBuyForTest();
                Log("colony perk bought, points left " + gm.Colony.Points + " dome plating " + gm.Colony.Rank(CityPerkId.DomePlating));
                yield return new WaitForSecondsRealtime(0.5f);
            }
            yield return ShotWait("colony_after");
            gm.UI.ShowSupplyTabInDepotForTest();
            yield return new WaitForSecondsRealtime(1.0f);
            yield return ShotWait("supply_depot");
            gm.UI.CloseDepotForTest();
            Log("depot closed, max city " + gm.Grid.MaxCity);
            depotBusy = false;
        }
        float cardTimer;
        string build;
        bool buildApplied;

        /// <summary>-autotest-build Id,Id,... applies cards at run start to test combinations (e.g. GlassCannon,Momentum).</summary>
        void ApplyBuild(GameManager gm)
        {
            buildApplied = true;
            foreach (var part in build.Split(','))
            {
                if (!Enum.TryParse(part.Trim(), out UpgradeId id)) continue;
                var def = gm.Database.upgrades.Find(u => u != null && u.id == id);
                if (def == null) continue;
                gm.Upgrades.Apply(def);
                Log("build card " + id + " -> level " + gm.Upgrades.Level(id));
            }
            Log("build damage mult " + gm.Upgrades.DamageMult.ToString("F2"));
        }
        bool dashRequest;
        public bool DashPressed
        {
            get
            {
                bool d = dashRequest;
                dashRequest = false;
                return d;
            }
        }

        string shotDir;
        float duration, interval, passiveAfter;
        bool god;
        float bossDps;
        bool wasInMission;
        float nextMissionShot;
        int shotIndex;
        float fpsTime, worstFrame;
        int fpsFrames;
        float runTime;
        int lastWave = -1;
        int lastBossPhase;
        bool bossSeen, beamShot;
        int gc0;

        void Start()
        {
            god = HasArg("-autotest-god");
            duration = float.Parse(Arg("-autotest-duration", "150"), System.Globalization.CultureInfo.InvariantCulture);
            interval = float.Parse(Arg("-autotest-interval", "12"), System.Globalization.CultureInfo.InvariantCulture);
            passiveAfter = float.Parse(Arg("-autotest-passive", "99999"), System.Globalization.CultureInfo.InvariantCulture);
            shotDir = Arg("-autotest-shots", Path.Combine(Application.dataPath, "..", "AutoTest"));
            Directory.CreateDirectory(shotDir);
            int wave = int.Parse(Arg("-autotest-wave", "1"));
            GameManager.I.StartWave = wave;
            PlayerShip.GodMode = god;
            ShieldGrid.TestInvulnerable = HasArg("-autotest-city-god");
            Endless.TestMothership = HasArg("-autotest-endless-mothership");
            TimeController.TestScale = float.Parse(Arg("-autotest-timescale", "1"), System.Globalization.CultureInfo.InvariantCulture);
            bossDps = float.Parse(Arg("-autotest-boss-dps", "0"), System.Globalization.CultureInfo.InvariantCulture);
            int shipArg = int.Parse(Arg("-autotest-ship", "-1"));
            if (shipArg >= 0 && shipArg < GameManager.I.Database.ships.Count)
            {
                SaveSystem.Meta.ships[shipArg] = true;
                SaveSystem.Meta.ship = shipArg;
                GameManager.I.Player.ApplyShip(GameManager.I.SelectedShip);
                Log("flying ship " + GameManager.I.SelectedShip.name);
            }
            GameInput.Override = this;
            gc0 = GC.CollectionCount(0);
            if (HasArg("-autotest-dmgnumbers")) SaveSystem.Settings.damageNumbers = true;
            BalanceProbe.Enabled = true;
            DailyChallenge.DayOffset = int.Parse(Arg("-autotest-daily-offset", "0"));
            if (HasArg("-autotest-daily-dump"))
            {
                // a year of daily rule sets: count, total cost, conflicts – the balance budget at a glance
                var hist = new int[4];
                int maxCost = int.MinValue, minCost = int.MaxValue;
                for (int d = 0; d < 365; d++)
                {
                    var day = DateTime.Now.AddDays(d);
                    var rules = DailyChallenge.RulesFor(day.Year * 10000 + day.Month * 100 + day.Day);
                    int cost = 0;
                    foreach (var r in rules) cost += DailyChallenge.RuleOf(r).cost;
                    hist[rules.Count]++;
                    maxCost = Mathf.Max(maxCost, cost);
                    minCost = Mathf.Min(minCost, cost);
                    if (d < 21) Log("daily +" + d + ": " + string.Join(" + ", rules) + "  (cost " + cost + ")");
                }
                Log("daily year: 1 rule " + hist[1] + ", 2 rules " + hist[2] + ", 3 rules " + hist[3] + ", cost " + minCost + ".." + maxCost);
            }
            BalanceProbe.LogTheory(GameManager.I.Database);
            build = Arg("-autotest-build", "");
            Log("start god=" + god + " wave=" + wave + " duration=" + duration + " screen=" + Screen.width + "x" + Screen.height);
            StartCoroutine(Script());
        }

        static void Log(string msg) => Debug.Log("[AUTOTEST] " + msg);

        void Shot(string name)
        {
            string file = Path.Combine(shotDir, (shotIndex++).ToString("00") + "_" + name + ".png");
            ScreenCapture.CaptureScreenshot(file);
            Log("screenshot " + file);
        }

        /// <summary>Screenshot that is guaranteed to be written before the script changes the UI.</summary>
        IEnumerator ShotWait(string name)
        {
            Shot(name);
            yield return new WaitForEndOfFrame();
            yield return null;
        }

        /// <summary>-autotest-story: new profile → story intro → training simulation → first real mission.</summary>
        IEnumerator StoryScript()
        {
            var gm = GameManager.I;
            yield return new WaitForSecondsRealtime(2.5f);
            gm.UI.OpenNameEntryForTest(6, "STORYTEST");
            yield return new WaitForSecondsRealtime(0.5f);
            gm.UI.ConfirmProfileNameForTest();
            int lastShot = -2;
            float shotAge = 0f, guard = 0f;
            int taken = 0;
            while (!gm.UI.TrainingPromptVisible && guard < 90f)
            {
                guard += Time.unscaledDeltaTime;
                if (StoryIntro.Shot != lastShot) { lastShot = StoryIntro.Shot; shotAge = 0f; taken = 0; }
                shotAge += Time.unscaledDeltaTime;
                // a frame every 0.75 s of every shot, so motion can be judged as a contact sheet
                if (lastShot >= 0 && shotAge > 0.4f + taken * 0.75f) { Shot("story_" + lastShot + "_" + taken.ToString("00")); taken++; }
                yield return null;
            }
            Log("story finished after " + guard.ToString("F1") + " s, continuity errors " + StoryIntro.ContinuityErrors);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return ShotWait("training_prompt");
            gm.UI.ChooseTrainingForTest(true);
            guard = 0f;
            float next = 4f;
            while ((gm.InSimulation || gm.State != GameState.Playing) && guard < 240f)
            {
                guard += Time.unscaledDeltaTime;
                if (gm.InSimulation && guard > next) { next += 7f; Shot("training_t" + Mathf.RoundToInt(guard)); }
                yield return null;
            }
            Log("training finished after " + guard.ToString("F1") + " s, trainingDone=" + SaveSystem.Meta.trainingDone + " state=" + gm.State);
            // the Fleet Ops tour: film every step, then launch from its last one
            guard = 0f;
            while (!gm.UI.FleetTourActive && guard < 6f) { guard += Time.unscaledDeltaTime; yield return null; }
            int steps = 0;
            while (gm.UI.FleetTourActive && steps < 8)
            {
                yield return new WaitForSecondsRealtime(1.6f);
                yield return ShotWait("tour_" + gm.UI.FleetTourStep);
                gm.UI.FleetTourNextForTest();
                steps++;
                yield return new WaitForSecondsRealtime(0.5f);
            }
            Log("fleet ops tour: " + steps + " steps");
            guard = 0f;
            while (gm.State != GameState.Playing && guard < 10f) { guard += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(6f);
            yield return ShotWait("first_mission");
            Log("first mission wave=" + gm.Waves.WaveNumber + " hull=" + gm.Player.Hull + " city=" + gm.Grid.City.ToString("F0"));
            Log("finished.");
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        static int CardCount(GameManager gm)
        {
            int n = 0;
            foreach (var u in gm.Database.upgrades) if (u != null) n += gm.Upgrades.Level(u.id);
            return n;
        }

        static string CampaignState()
        {
            var c = SaveSystem.Meta.campaign;
            return "act=" + c.act + " score=" + c.score + " kept=" + c.keptCards.Count + " colony=" + c.colonyLevel + "/" + c.colonyPoints + " best=" + c.bestAct;
        }

        /// <summary>
        /// -autotest-campaign: campaign overview → hangar → act → act-complete screen (keeps cards) → next act …
        /// -autotest-campaign-act N starts at act N, -autotest-act-wave N at that wave of the act (to reach the act boss fast).
        /// </summary>
        IEnumerator CampaignScript()
        {
            var gm = GameManager.I;
            yield return new WaitForSecondsRealtime(2.5f);
            if (!SaveSystem.HasProfile)
            {
                gm.UI.OpenNameEntryForTest(7, "AUTOTEST");
                yield return new WaitForSecondsRealtime(0.7f);
                gm.UI.ConfirmProfileNameForTest();
                yield return new WaitForSecondsRealtime(1.0f);
            }
            int startAct = int.Parse(Arg("-autotest-campaign-act", "0"));
            if (startAct > 0)
            {
                SaveSystem.Meta.campaign = new CampaignSave { act = startAct };
                SaveSystem.SaveMeta();
            }
            Campaign.TestStartWave = int.Parse(Arg("-autotest-act-wave", "1"));
            int difficulty = int.Parse(Arg("-autotest-difficulty", "-1"));
            if (difficulty >= 0) { SaveSystem.Meta.difficulty = difficulty; Log("difficulty " + Progression.Difficulty.name); }
            yield return ShotWait("menu");
            gm.UI.OpenCampaign();
            yield return new WaitForSecondsRealtime(1.0f);
            yield return ShotWait("campaign");
            Log("campaign " + CampaignState());
            gm.UI.LaunchCampaignForTest();
            yield return new WaitForSecondsRealtime(1.2f);
            gm.UI.LaunchFromHangarForTest();
            runTime = 0f;
            float nextShot = 6f;
            int acts = 0;
            int retries = int.Parse(Arg("-autotest-retries", "0")), attempt = 1;
            bool radioWasBusy = false;
            string lastEndingStage = "";
            while (runTime < duration)
            {
                yield return null;
                if (gm.State == GameState.Playing) runTime += Time.unscaledDeltaTime;
                if (runTime > nextShot) { nextShot += interval; Shot("act_t" + Mathf.RoundToInt(runTime)); }
                // the radio panel: a frame of every scene once its first line is typed
                if (gm.UI.RadioBusy && !radioWasBusy) StartCoroutine(DelayedShot("radio_w" + gm.Waves.WaveNumber, 2.4f));
                radioWasBusy = gm.UI.RadioBusy;
                if (gm.UI.ActCompleteVisible)
                {
                    acts++;
                    yield return new WaitForSecondsRealtime(0.6f);
                    yield return ShotWait("act_complete_" + acts);
                    bool next = Campaign.Get(Campaign.Current.number + 1) != null;
                    gm.UI.ActCompleteForTest(next);
                    yield return new WaitForSecondsRealtime(1.5f);
                    Log("act complete: " + CampaignState() + " next=" + next + " attempts=" + attempt + " gameTime=" + gm.Score.Stats.time.ToString("F0"));
                    attempt = 1;
                    if (!next) break;
                    float g = 0f;
                    while (!gm.UI.HangarOpen && g < 6f) { g += Time.unscaledDeltaTime; yield return null; }
                    yield return new WaitForSecondsRealtime(1.0f);
                    yield return ShotWait("between_acts_hangar");
                    gm.UI.LaunchFromHangarForTest();
                    Campaign.TestStartWave = int.Parse(Arg("-autotest-act-wave", "1"));
                }
                if (EndingSequence.Stage != "" && EndingSequence.Stage != lastEndingStage)
                {
                    lastEndingStage = EndingSequence.Stage;
                    Log("ending " + lastEndingStage);
                    StartCoroutine(DelayedShot("ending_" + lastEndingStage, lastEndingStage == "credits" ? 12f : 3.5f));
                }
                if (gm.State == GameState.GameOver && Campaign.Won)
                {
                    if (EndingSequence.Stage != "" || !gm.UI.GameOverReady && !gm.UI.CallsignEntryOpen) continue;
                    Log("campaign won: wave=" + gm.Waves.WaveNumber + " score=" + gm.Score.Stats.score + " " + CampaignState() + " endless=" + SaveSystem.Meta.endlessUnlocked);
                    yield return new WaitForSecondsRealtime(1.5f);
                    yield return ShotWait("victory");
                    gm.UI.ConfirmCallsignForTest();
                    yield return new WaitForSecondsRealtime(1.0f);
                    break;
                }
                if (gm.State == GameState.GameOver)
                {
                    Log("act lost: wave=" + gm.Waves.WaveNumber + " score=" + gm.Score.Stats.score + " " + CampaignState());
                    yield return new WaitForSecondsRealtime(2.5f);
                    yield return ShotWait("gameover_campaign");
                    gm.UI.ConfirmCallsignForTest();
                    yield return new WaitForSecondsRealtime(1.0f);
                    if (attempt > retries) break;
                    attempt++;
                    Log("retry act, attempt " + attempt);
                    gm.Mode = RunMode.Campaign;
                    gm.StartRun();
                    float g2 = 0f;
                    while (gm.State != GameState.Playing && g2 < 8f) { g2 += Time.unscaledDeltaTime; yield return null; }
                }
            }
            Log("campaign run ended state=" + gm.State + " wave=" + gm.Waves.WaveNumber + " threat=" + gm.Waves.ThreatWave + " score=" + gm.Score.Stats.score + " t=" + runTime.ToString("F0"));
            gm.ReturnToMenu();
            yield return new WaitForSecondsRealtime(2.5f);
            gm.UI.OpenCampaign();
            yield return new WaitForSecondsRealtime(1.0f);
            yield return ShotWait("campaign_after");
            Log("campaign " + CampaignState());
            foreach (var e in SaveSystem.Highscores) if (!e.seeded) Log("highscore " + e.name + " " + e.score + " wave " + e.wave + (e.act > 0 ? " act " + e.act : ""));
            Log("finished.");
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        IEnumerator Script()
        {
            var gm = GameManager.I;
            if (StoryWanted) { yield return StoryScript(); yield break; }
            if (CampaignWanted) { yield return CampaignScript(); yield break; }
            // the classic tour flies endless runs
            gm.Mode = RunMode.Endless;
            if (IntroWanted)
            {
                // film every intro card once it has settled, then wait for the hand-over to the menu
                string last = "";
                float stageTime = 0f;
                bool shot = false;
                float guard = 0f;
                while ((IntroSequence.Stage != "" || last == "") && guard < 30f)
                {
                    guard += Time.unscaledDeltaTime;
                    if (IntroSequence.Stage != last) { last = IntroSequence.Stage; stageTime = 0f; shot = false; }
                    stageTime += Time.unscaledDeltaTime;
                    if (!shot && last != "" && stageTime > (last == "warning" ? 1.2f : 1.7f)) { shot = true; Shot("intro_" + last); }
                    yield return null;
                }
                Log("intro finished after " + guard.ToString("F1") + " s");
            }
            yield return new WaitForSecondsRealtime(2.5f);
            yield return ShotWait("menu");
            if (!SaveSystem.HasProfile)
            {
                gm.UI.OpenProfilesForTest();
                yield return new WaitForSecondsRealtime(0.9f);
                yield return ShotWait("profiles");
                gm.UI.OpenNameEntryForTest(7, "AUTOTEST");
                yield return new WaitForSecondsRealtime(0.7f);
                yield return ShotWait("profile_name");
                gm.UI.ConfirmProfileNameForTest();
                yield return new WaitForSecondsRealtime(1.0f);
                Log("profile created: " + SaveSystem.ActiveProfileName + " slot " + SaveSystem.ActiveProfile);
                yield return ShotWait("menu_profile");
                gm.UI.OpenProfilesForTest();
                yield return new WaitForSecondsRealtime(0.9f);
                yield return ShotWait("profiles_after");
                gm.UI.CloseProfilesForTest();
                yield return new WaitForSecondsRealtime(0.5f);
            }
            gm.UI.OpenSettings(gm.UI.MainMenuScreen);
            yield return new WaitForSecondsRealtime(1.0f);
            yield return ShotWait("settings");
            gm.UI.OpenControlsForTest();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return ShotWait("controls");
            gm.UI.CloseControlsForTest();
            yield return new WaitForSecondsRealtime(0.3f);
            gm.UI.CloseSettings();
            yield return new WaitForSecondsRealtime(0.5f);
            gm.UI.OpenHangar();
            yield return new WaitForSecondsRealtime(1.0f);
            yield return ShotWait("hangar");
            gm.UI.ShowSupplyTabForTest();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return ShotWait("supply");
            int credits = int.Parse(Arg("-autotest-credits", "-1"));
            if (credits >= 0)
            {
                SaveSystem.Meta.credits = credits;
                gm.UI.RequisitionForTest();
                Log("requisition: credits now " + SaveSystem.Meta.credits + " grid perk lvl " + Progression.Perk(0));
                yield return new WaitForSecondsRealtime(0.45f);
                yield return ShotWait("supply_purchase");
            }
            gm.UI.ShowPrototypeTabForTest();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return ShotWait("prototypes");
            if (credits >= 0)
            {
                gm.UI.PrototypeBuyForTest();
                Log("prototype bought: loadout " + SaveSystem.Meta.protoLoadout.Count + " credits " + SaveSystem.Meta.credits);
                yield return new WaitForSecondsRealtime(0.45f);
                yield return ShotWait("prototypes_purchase");
            }
            // -autotest-proto Id,Id puts prototypes straight into the next run's loadout
            foreach (var part in Arg("-autotest-proto", "").Split(','))
            {
                if (!Enum.TryParse(part.Trim(), out ProtoId pid)) continue;
                if (!SaveSystem.Meta.protoLoadout.Contains((int)pid)) SaveSystem.Meta.protoLoadout.Add((int)pid);
                Log("prototype loadout " + pid);
            }
            gm.UI.CloseHangar();
            yield return new WaitForSecondsRealtime(0.5f);
            gm.UI.OpenHighscores();
            yield return new WaitForSecondsRealtime(1.0f);
            yield return ShotWait("highscores");
            for (int b = 1; b < 3; b++)
            {
                gm.UI.SwitchBoardForTest();
                yield return new WaitForSecondsRealtime(0.5f);
                yield return ShotWait("highscores_board" + b);
            }
            gm.UI.SwitchBoardForTest();
            gm.UI.CloseHighscores();
            yield return new WaitForSecondsRealtime(0.5f);
            gm.UI.OpenAchievements();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return ShotWait("achievements");
            gm.UI.CloseAchievementsForTest();
            yield return new WaitForSecondsRealtime(0.4f);
            gm.UI.OpenDaily();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return ShotWait("daily");
            gm.UI.CloseDailyForTest();
            yield return new WaitForSecondsRealtime(0.4f);

            for (int run = 0; run < 2; run++)
            {
                if (DailyWanted) gm.StartDaily(); else gm.StartRun();
                float wait = 0f;
                while (gm.State != GameState.Playing && wait < 5f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }
                Log("run " + run + " started, state=" + gm.State);
                runTime = 0f;
                float nextShot = 4f;
                bool pausedTested = false;
                while (gm.State != GameState.GameOver && runTime < duration)
                {
                    yield return null;
                    runTime += Time.unscaledDeltaTime;
                    if (runTime > nextShot)
                    {
                        nextShot += interval;
                        Shot("run" + run + "_t" + Mathf.RoundToInt(runTime));
                    }
                    if (!pausedTested && runTime > 18f && gm.State == GameState.Playing && !gm.RunEnding)
                    {
                        pausedTested = true;
                        gm.Pause();
                        yield return new WaitForSecondsRealtime(0.8f);
                        yield return ShotWait("pause");
                        gm.Resume();
                        Log("pause/resume ok, state=" + gm.State);
                    }
                }
                Log("city=" + gm.Grid.City.ToString("F0") + " credits=" + SaveSystem.Meta.credits);
                Log("run " + run + " ended state=" + gm.State + " score=" + gm.Score.Stats.score + " wave=" + gm.Waves.WaveNumber + " kills=" + gm.Score.Stats.kills + " t=" + runTime.ToString("F0"));
                if (gm.State != GameState.GameOver) break;
                yield return new WaitForSecondsRealtime(2.5f);
                yield return ShotWait("gameover_run" + run);
                gm.UI.ConfirmCallsignForTest();
                yield return new WaitForSecondsRealtime(1.5f);
                Shot("gameover_confirmed_run" + run);
            }

            gm.ReturnToMenu();
            yield return new WaitForSecondsRealtime(2.5f);
            Shot("back_to_menu");
            Log("finished. highscores top=" + SaveSystem.BestScore + " gen0 GCs=" + (GC.CollectionCount(0) - gc0));
            foreach (var e in SaveSystem.Highscores) if (!e.seeded) Log("highscore " + e.name + " " + e.score + " wave " + e.wave + (string.IsNullOrEmpty(e.daily) ? "" : " daily " + e.daily) + (e.endless ? " ENDLESS" : ""));
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        void Update()
        {
            var gm = GameManager.I;
            float dt = Time.unscaledDeltaTime;
            fpsFrames++;
            fpsTime += dt;
            worstFrame = Mathf.Max(worstFrame, dt);
            if (fpsTime >= 5f)
            {
                Log(string.Format("perf avgFps={0:F1} worstFrameMs={1:F1} enemyShots={2} playerShots={3} enemies={4} monoMB={5:F1} state={6} wave={7}",
                    fpsFrames / fpsTime, worstFrame * 1000f, gm.Combat.enemyShots.Count, gm.Combat.playerShots.Count, gm.Waves.ActiveEnemies.Count,
                    GC.GetTotalMemory(false) / 1048576f, gm.State, gm.Waves.WaveNumber));
                fpsFrames = 0;
                fpsTime = 0f;
                worstFrame = 0f;
            }

            if (gm.Waves.WaveNumber != lastWave && gm.State == GameState.Playing)
            {
                lastWave = gm.Waves.WaveNumber;
                Log("wave " + lastWave + " '" + gm.Waves.WaveTitle + "' lives=" + gm.Lives + " score=" + gm.Score.Stats.score
                    + " t=" + gm.Score.Stats.time.ToString("F0") + " city=" + Mathf.RoundToInt(gm.Grid.City / gm.Grid.MaxCity * 100f) + "%"
                    + " hull=" + gm.Player.Hull + "/" + gm.Player.MaxHull + " cards=" + CardCount(gm) + " colony=" + gm.Colony.Level
                    + " cityDmg shots/crash/beam=" + ShieldGrid.TestCityDamage[0].ToString("F0") + "/" + ShieldGrid.TestCityDamage[1].ToString("F0") + "/" + ShieldGrid.TestCityDamage[2].ToString("F0")
                    + (gm.Waves.MeteorWaveForTest ? " METEOR" : "")
                    + (Endless.Active && Endless.Rules.Count > 0 ? " rules=" + string.Join(",", Endless.Rules) : ""));
                for (int k = 0; k < 3; k++) ShieldGrid.TestCityDamage[k] = 0f;
            }
            var boss = gm.Waves.ActiveBoss;
            // -autotest-boss-dps N: extra damage per second on the boss, to test what comes after a boss quickly
            if (boss != null && bossDps > 0f && boss.IsTargetable && gm.State == GameState.Playing)
                boss.TakeDamage(bossDps * Time.deltaTime, boss.Position, default);
            if (boss != null && bossDps > 0f && boss.Type == BossType.Mothership && gm.State == GameState.Playing)
                boss.TestDamageParts(bossDps * 0.5f * Time.deltaTime);
            var relayT = gm.Waves.MissionTargetForTest;
            if (relayT != null && bossDps > 0f && !relayT.Shielded && gm.State == GameState.Playing)
                relayT.TakeDamage(bossDps * Time.deltaTime, relayT.Position, default);
            if (gm.Waves.InMission != wasInMission)
            {
                wasInMission = gm.Waves.InMission;
                Log("away mission " + (wasInMission ? "started" : "ended") + " wave=" + gm.Waves.WaveNumber + " lives=" + gm.Lives + (gm.Waves.Escort != null ? " ark=" + gm.Waves.Escort.Health01.ToString("F2") : ""));
                if (wasInMission) StartCoroutine(DelayedShot("mission_start", 2.5f));
            }
            if (gm.Waves.InMission && Time.unscaledTime > nextMissionShot)
            {
                nextMissionShot = Time.unscaledTime + 14f;
                var esc = gm.Waves.Escort;
                Shot("mission_w" + gm.Waves.WaveNumber + (esc != null ? "_ark" + Mathf.RoundToInt(esc.Health01 * 100f) : ""));
            }
            if (boss != null)
            {
                if (!bossSeen && boss.Health01 > 0f && runTime > 0f)
                {
                    bossSeen = true;
                    StartCoroutine(DelayedShot("boss_intro", 4.5f));
                }
                if (boss.Phase != lastBossPhase)
                {
                    lastBossPhase = boss.Phase;
                    Log("boss phase " + boss.Phase + " hp=" + boss.Health01.ToString("F2"));
                    if (boss.Phase == 2) StartCoroutine(DelayedShot("boss_phase2", 4f));
                }
                if (boss.BeamsLive && !beamShot)
                {
                    beamShot = true;
                    StartCoroutine(DelayedShot("boss_beams", 0.6f));
                }
            }
            else if (bossSeen && lastBossPhase != 0)
            {
                Log("boss gone");
                lastBossPhase = 0;
                bossSeen = false;
                beamShot = false;
                StartCoroutine(DelayedShot("boss_destroyed", 0.3f));
            }

            // depot after a boss: colony tree first (spend points), then supply, then continue
            if (gm.UI.DepotVisible && !depotBusy)
            {
                depotTimer += dt;
                if (depotTimer > 1.2f)
                {
                    depotTimer = 0f;
                    StartCoroutine(DepotRoutine(gm));
                }
            }

            if (!buildApplied && !string.IsNullOrEmpty(build) && gm.State == GameState.Playing && gm.Waves.WaveNumber >= 1) ApplyBuild(gm);

            // roguelite card screen: take a screenshot once, then pick the first card
            if (gm.UI.UpgradesVisible)
            {
                cardTimer += dt;
                if (!cardShot && cardTimer > 1.0f)
                {
                    cardShot = true;
                    Shot("upgrade_cards");
                }
                if (cardTimer > 1.4f)
                {
                    cardTimer = 0f;
                    gm.UI.PickUpgradeForTest();
                    Log("upgrade picked, damage mult " + gm.Upgrades.DamageMult.ToString("F2"));
                }
            }
            if (gm.Grid.SurgeReady && gm.State == GameState.Playing && !gm.RunEnding && gm.Combat.enemyShots.Count > 6)
            {
                surgeRequest = true;
                Log("surge fired, city=" + gm.Grid.City.ToString("F0"));
                StartCoroutine(DelayedShot("surge", 0.12f));
            }

            Pilot(gm);
        }

        IEnumerator DelayedShot(string n, float d)
        {
            yield return new WaitForSecondsRealtime(d);
            Shot(n);
        }

        // ------------------------------------------------------------------ AI pilot
        void Pilot(GameManager gm)
        {
            var player = gm.Player;
            // passive mode: the pilot stops dodging to exercise damage, respawn and game over
            if (player == null || !player.IsAlive || gm.State != GameState.Playing || runTime > passiveAfter)
            {
                Move = 0f;
                return;
            }
            Vector2 p = player.Position;
            float bestX = p.x, bestCost = float.MaxValue, hereCost = 0f;
            float aimX = AimTarget(gm, p);
            for (float c = -Arena.HalfWidth + 1f; c <= Arena.HalfWidth - 1f; c += 0.5f)
            {
                float cost = Danger(gm, p, c) + Mathf.Abs(c - aimX) * 0.05f + Mathf.Abs(c - p.x) * 0.02f;
                foreach (var pu in gm.Combat.powerUps)
                    if (pu.transform.position.y < 2f) cost -= 1.2f * Mathf.Exp(-(c - pu.transform.position.x) * (c - pu.transform.position.x) / 2f);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestX = c;
                }
            }
            hereCost = Danger(gm, p, p.x);
            float diff = bestX - p.x;
            Move = Mathf.Abs(diff) < 0.15f ? 0f : Mathf.Clamp(diff * 1.6f, -1f, 1f);
            if (hereCost > 2.5f && Mathf.Abs(diff) > 1.5f && player.DashReady01 >= 1f) dashRequest = true;
        }

        float AimTarget(GameManager gm, Vector2 p)
        {
            var boss = gm.Waves.ActiveBoss;
            if (boss != null) return boss.Position.x;
            float best = p.x, bd = float.MaxValue;
            foreach (var e in gm.Waves.ActiveEnemies)
            {
                if (!e.IsTargetable) continue;
                float d = Mathf.Abs(e.Position.x - p.x) + (e.Position.y - p.y) * 0.1f;
                if (d < bd)
                {
                    bd = d;
                    best = e.Position.x;
                }
            }
            return best;
        }

        float Danger(GameManager gm, Vector2 p, float c)
        {
            float cost = 0f;
            float travel = Mathf.Abs(c - p.x) / 13f;
            foreach (var s in gm.Combat.enemyShots)
                cost += Threat(s.pos, s.vel, p, c, travel, 0.45f + s.radius);
            foreach (var e in gm.Waves.ActiveEnemies)
                if (e.IsRamming) cost += Threat(e.Position, e.Velocity, p, c, travel, 0.9f);
            var boss = gm.Waves.ActiveBoss;
            if (boss != null && boss.BeamsLive)
            {
                for (int i = 0; i < 2; i++)
                {
                    boss.GetBeam(i, out var a, out var b);
                    Vector2 d = b - a;
                    if (Mathf.Abs(d.y) < 0.01f) continue;
                    float xb = a.x + d.x * (p.y - a.y) / d.y;
                    cost += 10f * Mathf.Exp(-(c - xb) * (c - xb) / 2.5f);
                    // the beams sweep inwards: avoid the space between turret and beam
                    if ((i == 0 && c > xb && c < boss.Position.x) || (i == 1 && c < xb && c > boss.Position.x)) cost += 3f;
                }
            }
            return cost;
        }

        static float Threat(Vector2 pos, Vector2 vel, Vector2 p, float c, float travel, float width)
        {
            if (vel.y > -0.3f || pos.y < p.y - 0.4f || pos.y > p.y + 9f) return 0f;
            float t = (pos.y - p.y) / -vel.y;
            if (t > 1.6f) return 0f;
            float xp = pos.x + vel.x * t;
            float d = c - xp;
            float w = 3f / (t + 0.2f);
            float cost = Mathf.Exp(-d * d / (width * width * 2f)) * w;
            // crossing a bullet's lane on the way there is dangerous when it arrives first
            if (t < travel + 0.15f && ((xp > p.x && xp < c) || (xp < p.x && xp > c))) cost += 1.5f;
            return cost;
        }
    }
}
