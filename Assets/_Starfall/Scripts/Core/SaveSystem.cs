using System;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    [Serializable]
    public class HighscoreEntry
    {
        public string name;
        public int score;
        public int wave;
        public int difficulty = 1;
        public bool seeded;   // default rivals of a fresh profile
        public string daily;  // date (yyyy-MM-dd) when the run was a daily challenge, otherwise empty
        public int act;       // campaign act the run ended in (0 = not a campaign run)
        public bool endless;  // endless mode run (unlocked by the campaign)
    }

    [Serializable]
    public class GameSettings
    {
        // audio
        public int master = 8;
        public int music = 7;
        public int sfx = 8;
        // graphics
        public int displayMode = 0;    // 0 borderless fullscreen, 1 exclusive fullscreen, 2 windowed
        public int resW, resH;         // 0 = native
        public bool vsync = true;
        public int fpsLimit = 0;       // index into GameManager.FpsOptions
        public int quality = 2;        // 0 low, 1 medium, 2 high
        // accessibility
        public int shake = 2;          // 0 off, 1 low, 2 full
        public bool flashes = true;
        public int gameSpeed = 0;      // index into TimeController.SpeedOptions
        public bool highContrast;
        public bool autoFire;
        public int reducedMotion = -1;  // -1 follow Windows setting, 0 off, 1 on
        public bool damageNumbers;      // floating damage numbers (off by default)
        public bool tutorial = true;    // contextual hints
        // general
        public int language = -1;      // -1 = detect from system
        public int[] keys;
    }

    /// <summary>Persistent progression across runs (credits, unlocks, chosen ship and difficulty).</summary>
    [Serializable]
    public class MetaData
    {
        public int credits;
        public int ship;
        public int difficulty = 1;
        public bool nightmareUnlocked;
        public bool[] ships = { true, false, false, false, false, false, false, false };
        public int[] perks = new int[5];
        public int runs;
        public int totalKills;
        public int bossKills;
        // achievements (ids from Achievements.All) and their counters
        public List<string> achievements = new List<string>();
        public int wardenKills;
        public int highestWave;
        public int bossTypesBeaten;     // bit mask of BossType
        public int tutorialSeen;        // bit mask of TutorialHint
        // daily challenge
        public string dailyDate = "";
        public int dailyBest;
        public string lastDailyDone = "";
        public int dailyStreak;
        // prototype market (one-run modules)
        public List<int> protoLoadout = new List<int>();
        public int[] marketStock;
        public int marketLocked = -1;
        public int marketRerolls;
        // new-game flow
        public bool storySeen;
        public bool trainingDone;
        // story campaign (acts, saved at the start of every act)
        public CampaignSave campaign = new CampaignSave();
        public List<string> radioSeen = new List<string>();   // campaign radio scenes already heard in full
        public bool endlessUnlocked;                          // set when the campaign is won
    }

    /// <summary>The pilot profiles on this machine: which slots exist, their names and which one is active.</summary>
    [Serializable]
    public class ProfileIndex
    {
        public int active = -1;
        public string[] names = new string[SaveSystem.MaxProfiles];
        public string[] lastPlayed = new string[SaveSystem.MaxProfiles];
    }

    /// <summary>
    /// Persists settings (shared by everyone on this machine) and, per pilot profile, meta progression and
    /// highscores (PlayerPrefs, JSON). Without an active profile the game runs on a blank state that is never written.
    /// </summary>
    public static class SaveSystem
    {
        const string KeyScores = "starfall.highscores.v1";
        const string KeySettings = "starfall.settings.v1";
        const string KeyMeta = "starfall.meta.v1";
        const string KeyProfiles = "starfall.profiles.v1";
        public const int MaxEntries = 10;
        public const int MaxShips = 8;
        public const int MaxProfiles = 8;
        public const int MaxProfileName = 12;

        static ProfileIndex profiles = new ProfileIndex();
        public static int ActiveProfile => profiles.active;
        public static bool HasProfile => profiles.active >= 0;
        public static string ProfileName(int i) => i >= 0 && i < MaxProfiles ? profiles.names[i] : null;
        public static bool ProfileUsed(int i) => !string.IsNullOrEmpty(ProfileName(i));
        public static string ProfileLastPlayed(int i) => i >= 0 && i < MaxProfiles ? profiles.lastPlayed[i] : null;
        public static string ActiveProfileName => HasProfile ? profiles.names[profiles.active] : "";
        /// <summary>Raised after a profile was loaded, created, renamed or deleted.</summary>
        public static event Action ProfileChanged;

        static string MetaKey(int i) => KeyMeta + ".p" + i;
        static string ScoresKey(int i) => KeyScores + ".p" + i;

        [Serializable] class ScoreList { public List<HighscoreEntry> entries = new List<HighscoreEntry>(); }

        public static GameSettings Settings { get; private set; } = new GameSettings();
        public static MetaData Meta { get; private set; } = new MetaData();
        public static List<HighscoreEntry> Highscores { get; private set; } = new List<HighscoreEntry>();

        public static int BestScore => Highscores.Count > 0 ? Highscores[0].score : 0;

        public static void Load()
        {
            try
            {
                var s = PlayerPrefs.GetString(KeySettings, "");
                Settings = string.IsNullOrEmpty(s) ? new GameSettings() : JsonUtility.FromJson<GameSettings>(s) ?? new GameSettings();
                LoadIndex();
                Meta = HasProfile ? ReadMeta(profiles.active) : new MetaData();
                Highscores = HasProfile ? ReadScores(profiles.active) : new List<HighscoreEntry>();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Starfall] Could not read save data, using defaults: " + e.Message);
                Settings = new GameSettings();
                Meta = new MetaData();
                Highscores = new List<HighscoreEntry>();
                profiles = new ProfileIndex();
            }
            Validate();
            if (Highscores.Count == 0) SeedDefaults();
            Highscores.Sort((a, b) => b.score.CompareTo(a.score));
        }

        static void Validate()
        {
            var s = Settings;
            if (s.language < 0) s.language = Application.systemLanguage == SystemLanguage.German ? 1 : 0;
            if (s.keys == null || s.keys.Length != GameInput.DefaultKeys.Length) s.keys = GameInput.DefaultKeys.Clone() as int[];
            var m = Meta;
            if (m.ships == null) m.ships = new bool[MaxShips];
            if (m.ships.Length < MaxShips)
            {
                // keep owned ships from older saves when the fleet grows
                var grown = new bool[MaxShips];
                for (int i = 0; i < m.ships.Length; i++) grown[i] = m.ships[i];
                m.ships = grown;
            }
            m.ships[0] = true;
            if (m.perks == null || m.perks.Length < 5) m.perks = new int[5];
            m.ship = Mathf.Clamp(m.ship, 0, MaxShips - 1);
            if (!m.ships[m.ship]) m.ship = 0;
            m.difficulty = Mathf.Clamp(m.difficulty, 0, m.nightmareUnlocked ? 3 : 2);
        }

        static void SeedDefaults()
        {
            string[] names = { "NOVA", "ORION", "VEGA", "LYRA", "ATLAS", "IRIS", "KAI", "ZED", "ECHO", "REX" };
            for (int i = 0; i < names.Length; i++)
                Highscores.Add(new HighscoreEntry { name = names[i], score = 50000 - i * 4500, wave = Mathf.Max(1, 9 - i), difficulty = 1, seeded = true });
        }

        public static void SaveSettings()
        {
            PlayerPrefs.SetString(KeySettings, JsonUtility.ToJson(Settings));
            PlayerPrefs.Save();
        }

        public static void SaveMeta()
        {
            if (!HasProfile) return;   // no profile chosen yet: nothing is written
            PlayerPrefs.SetString(MetaKey(profiles.active), JsonUtility.ToJson(Meta));
            profiles.lastPlayed[profiles.active] = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            SaveIndex();
        }

        // ------------------------------------------------------------------ profiles
        static void LoadIndex()
        {
            var json = PlayerPrefs.GetString(KeyProfiles, "");
            profiles = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<ProfileIndex>(json);
            if (profiles == null)
            {
                profiles = new ProfileIndex();
                // older builds kept one global save: it becomes profile 1, but the player still chooses on first start
                var old = PlayerPrefs.GetString(KeyMeta, "");
                if (!string.IsNullOrEmpty(old))
                {
                    PlayerPrefs.SetString(MetaKey(0), old);
                    var oldScores = PlayerPrefs.GetString(KeyScores, "");
                    if (!string.IsNullOrEmpty(oldScores)) PlayerPrefs.SetString(ScoresKey(0), oldScores);
                    profiles.names[0] = "PILOT";
                    PlayerPrefs.DeleteKey(KeyMeta);
                    PlayerPrefs.DeleteKey(KeyScores);
                }
                SaveIndex();
            }
            if (profiles.names == null || profiles.names.Length != MaxProfiles) Array.Resize(ref profiles.names, MaxProfiles);
            if (profiles.lastPlayed == null || profiles.lastPlayed.Length != MaxProfiles) Array.Resize(ref profiles.lastPlayed, MaxProfiles);
            if (profiles.active >= MaxProfiles || (profiles.active >= 0 && !ProfileUsed(profiles.active))) profiles.active = -1;
        }

        static void SaveIndex()
        {
            PlayerPrefs.SetString(KeyProfiles, JsonUtility.ToJson(profiles));
            PlayerPrefs.Save();
        }

        static MetaData ReadMeta(int i)
        {
            var m = PlayerPrefs.GetString(MetaKey(i), "");
            try { return string.IsNullOrEmpty(m) ? new MetaData() : JsonUtility.FromJson<MetaData>(m) ?? new MetaData(); }
            catch (Exception) { return new MetaData(); }
        }

        static List<HighscoreEntry> ReadScores(int i)
        {
            var h = PlayerPrefs.GetString(ScoresKey(i), "");
            try { return string.IsNullOrEmpty(h) ? new List<HighscoreEntry>() : (JsonUtility.FromJson<ScoreList>(h)?.entries ?? new List<HighscoreEntry>()); }
            catch (Exception) { return new List<HighscoreEntry>(); }
        }

        /// <summary>Read-only look at a profile for the profile list (null for an empty slot).</summary>
        public static MetaData PeekMeta(int i) => ProfileUsed(i) ? ReadMeta(i) : null;

        /// <summary>Best own score of a profile (the seeded rivals do not count).</summary>
        public static int PeekBest(int i)
        {
            if (!ProfileUsed(i)) return 0;
            int best = 0;
            foreach (var e in ReadScores(i)) if (!e.seeded) best = Mathf.Max(best, e.score);
            return best;
        }

        public static string CleanName(string name)
        {
            name = (name ?? "").Trim().ToUpperInvariant();
            if (name.Length > MaxProfileName) name = name.Substring(0, MaxProfileName).Trim();
            return name;
        }

        /// <summary>Starts a fresh save in an empty slot and makes it the active profile.</summary>
        public static void CreateProfile(int i, string name)
        {
            if (i < 0 || i >= MaxProfiles || ProfileUsed(i)) return;
            name = CleanName(name);
            profiles.names[i] = name.Length > 0 ? name : "PILOT " + (i + 1);
            profiles.active = i;
            Meta = new MetaData();
            Highscores = new List<HighscoreEntry>();
            Validate();
            SeedDefaults();
            WriteScores();
            SaveMeta();
            ProfileChanged?.Invoke();
        }

        public static void LoadProfile(int i)
        {
            if (!ProfileUsed(i)) return;
            profiles.active = i;
            Meta = ReadMeta(i);
            Highscores = ReadScores(i);
            Validate();
            if (Highscores.Count == 0) SeedDefaults();
            Highscores.Sort((a, b) => b.score.CompareTo(a.score));
            SaveMeta();
            ProfileChanged?.Invoke();
        }

        public static void RenameProfile(int i, string name)
        {
            name = CleanName(name);
            if (!ProfileUsed(i) || name.Length == 0) return;
            profiles.names[i] = name;
            SaveIndex();
            ProfileChanged?.Invoke();
        }

        /// <summary>Permanently removes a profile. Deleting the active one leaves the game without a profile.</summary>
        public static void DeleteProfile(int i)
        {
            if (!ProfileUsed(i)) return;
            PlayerPrefs.DeleteKey(MetaKey(i));
            PlayerPrefs.DeleteKey(ScoresKey(i));
            profiles.names[i] = null;
            profiles.lastPlayed[i] = null;
            if (profiles.active == i)
            {
                profiles.active = -1;
                Meta = new MetaData();
                Highscores = new List<HighscoreEntry>();
                Validate();
                SeedDefaults();
            }
            SaveIndex();
            ProfileChanged?.Invoke();
        }

        static void WriteScores()
        {
            if (!HasProfile) return;
            PlayerPrefs.SetString(ScoresKey(profiles.active), JsonUtility.ToJson(new ScoreList { entries = Highscores }));
            PlayerPrefs.Save();
        }

        /// <summary>The Hall of Fame keeps one top list per mode (up to <see cref="MaxEntries"/> each).</summary>
        public enum Board { Campaign, Endless, Daily }

        /// <summary>Daily runs carry their date, campaign runs their act; everything else (endless, the seeded rivals and
        /// runs from before the campaign) sits on the endless board.</summary>
        public static Board BoardOf(string dailyDate, int act) => !string.IsNullOrEmpty(dailyDate) ? Board.Daily : act > 0 ? Board.Campaign : Board.Endless;
        public static Board BoardOf(HighscoreEntry e) => BoardOf(e.daily, e.act);

        /// <summary>One board, best first.</summary>
        public static List<HighscoreEntry> BoardEntries(Board b) => Highscores.FindAll(e => BoardOf(e) == b);

        public static bool Qualifies(int score, Board b)
        {
            var list = BoardEntries(b);
            return score > 0 && (list.Count < MaxEntries || score > list[list.Count - 1].score);
        }

        /// <summary>Inserts an entry and returns its rank on its board (0-based) or -1.</summary>
        public static int Submit(string name, int score, int wave, int difficulty, string dailyDate = "", int act = 0, bool endless = false)
        {
            var board = BoardOf(dailyDate, act);
            if (!Qualifies(score, board)) return -1;
            var e = new HighscoreEntry { name = string.IsNullOrWhiteSpace(name) ? "ACE" : name.Trim().ToUpperInvariant(), score = score, wave = wave, difficulty = difficulty, daily = dailyDate ?? "", act = act, endless = endless };
            Highscores.Add(e);
            Highscores.Sort((a, b) => b.score.CompareTo(a.score));
            var list = BoardEntries(board);
            for (int i = MaxEntries; i < list.Count; i++) Highscores.Remove(list[i]);
            WriteScores();
            return BoardEntries(board).IndexOf(e);
        }
    }
}
