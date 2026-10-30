using System;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>What a run is: an act of the story campaign or the classic endless run (dailies set their own flag).</summary>
    public enum RunMode { Campaign, Endless }

    /// <summary>Campaign progress of a pilot profile: written at the start of every act (see docs/CAMPAIGN.md).</summary>
    [Serializable]
    public class CampaignSave
    {
        public int act;                                     // act to play next (1-based), 0 = no campaign started
        public int score;                                   // campaign score carried into that act
        public List<int> keptCards = new List<int>();       // UpgradeId per level (a card kept at level 2 is listed twice)
        public int colonyLevel = 1;
        public int[] colonyRanks;                           // CityPerkId → rank
        public int colonyPoints;
        public int bestAct;                                 // highest act ever completed
        public bool won;                                    // the mothership fell – the campaign is complete
        // totals over the completed acts (the victory screen shows the whole campaign)
        public int kills, bosses, maxCombo, shotsFired, shotsHit;
    }

    /// <summary>
    /// The story campaign: acts with their own wave plan, a mid boss and an act boss. Wave numbers run on across
    /// acts, so enemy scaling continues where the last act ended. At the end of an act the player keeps up to
    /// <see cref="KeepPerAct"/> cards; a lost act restarts from its saved start.
    /// </summary>
    public static class Campaign
    {
        public const int KeepPerAct = 2;
        public const int PlannedActs = 5;

        public class Act
        {
            public int number;
            public string title, location;
            public int waves;          // including both bosses
            public int midBossLevel, actBossLevel;
            public float meteorChance; // chance of a meteor event on generated waves
            public MissionDef mission;   // away mission of this act (null = none)
            public BackgroundController.SpaceTheme theme;
            public int missionAfter;     // local wave after which the squadron leaves for it
            public int MidBossAt => (waves + 1) / 2;
            /// <summary>Supply runs from HAVEN between the bosses: depot and colony level without a boss fight,
            /// so the colony grows as often as in the classic run (a level about every 4–5 waves).</summary>
            public int[] resupplyAt = { 5, 14 };
            public bool IsResupply(int local) => System.Array.IndexOf(resupplyAt, local) >= 0;
        }

        public static readonly Act[] Acts =
        {
            new Act { number = 1, title = "FIRST CONTACT", location = "VESTA ORBIT  ·  HAVEN", waves = 18, midBossLevel = 1, actBossLevel = 2, meteorChance = 0.12f, theme = BackgroundController.SpaceTheme.Default,
                missionAfter = 12, mission = new MissionDef { kind = MissionKind.Escort, title = "WRECK OF THE SHIPYARD", objective = "Escort the last ark out of the debris.",
                    objectName = "ARK  ·  LAST LIGHT", waves = 4, meteorChance = 0.45f } },
            new Act { number = 2, title = "THE BELT", location = "ASTEROID BELT", waves = 18, midBossLevel = 5, actBossLevel = 3, meteorChance = 0.3f, theme = BackgroundController.SpaceTheme.Belt,
                missionAfter = 14, mission = new MissionDef { kind = MissionKind.Destroy, title = "THE BEACON", objective = "Destroy the Kryth relay. Its shield drops when its escort falls.",
                    objectName = "KRYTH RELAY", waves = 4, meteorChance = 0.5f } },
            new Act { number = 3, title = "COUNTERSTRIKE", location = "CERES OUTPOST", waves = 18, midBossLevel = 7, actBossLevel = 4, meteorChance = 0.15f, theme = BackgroundController.SpaceTheme.Ceres,
                missionAfter = 12, mission = new MissionDef { kind = MissionKind.Sabotage, title = "BEHIND ENEMY LINES", objective = "Destroy the three shield pylons of the Kryth base.",
                    objectName = "SHIELD PYLONS", waves = 4 } },
            new Act { number = 4, title = "SIEGE", location = "HAVEN  ·  UNDER SIEGE", waves = 18, midBossLevel = 8, actBossLevel = 10, meteorChance = 0.2f, theme = BackgroundController.SpaceTheme.Siege,
                missionAfter = 12, mission = new MissionDef { kind = MissionKind.Collect, title = "EARTH ORBIT", objective = "Shoot the glowing couriers and recover five data cores.",
                    objectName = "DATA CORES", waves = 99, target = 5, meteorChance = 0.3f, theme = BackgroundController.SpaceTheme.EarthOrbit } },
            // act 5 ends with the finale: the mothership itself (Boss.Mothership.cs)
            new Act { number = 5, title = "STARFALL", location = "IN THE SHADOW OF THE MOTHERSHIP", waves = 18, midBossLevel = 9, actBossLevel = Boss.MothershipLevel, meteorChance = 0.2f, theme = BackgroundController.SpaceTheme.Mothership,
                missionAfter = 15, mission = new MissionDef { kind = MissionKind.Survive, title = "INTO THE HANGARS", objective = "Break through the hangar defences – hold out until the core is in sight.",
                    objectName = "HANGAR BREACH", waves = 99, duration = 80f, theme = BackgroundController.SpaceTheme.Hangars } },
        };

        /// <summary>True while a campaign act is being played.</summary>
        public static bool Active { get; private set; }
        public static Act Current { get; private set; }
        /// <summary>Test hook: starts the act at this local wave (1 = normal start).</summary>
        public static int TestStartWave = 1;

        static CampaignSave Save => SaveSystem.Meta.campaign ?? (SaveSystem.Meta.campaign = new CampaignSave());

        public static int NextAct => Save.act;
        public static bool Started => Save.act > 0;
        /// <summary>Every act is done – the campaign was won.</summary>
        public static bool CaughtUp => Save.act > Acts.Length;
        public static bool Won => Save.won;
        public static bool IsFinalAct => Current != null && Current.number == Acts.Length;
        public static Act Get(int number) => number >= 1 && number <= Acts.Length ? Acts[number - 1] : null;

        public static int FirstWave(int act)
        {
            int n = 1;
            for (int i = 0; i < act - 1 && i < Acts.Length; i++) n += Acts[i].waves;
            return n;
        }

        /// <summary>Wipes the saved campaign and starts over at act 1.</summary>
        public static void StartNew()
        {
            int best = Save.bestAct;
            SaveSystem.Meta.campaign = new CampaignSave { act = 1, bestAct = best };
            SaveSystem.SaveMeta();
        }

        public static void Begin()
        {
            if (!Started || CaughtUp) StartNew();
            Current = Get(Save.act);
            Active = Current != null;
        }

        public static void End() => Active = false;

        public static CampaignSave Snapshot => Save;

        /// <summary>Threat added before each act starts: act 2 starts 8 waves up, then the steps get smaller –
        /// the player carries only a couple of cards per act, so the late acts must not run away from them.</summary>
        static readonly int[] ActThreat = { 0, 8, 15, 21, 26 };

        /// <summary>Enemy scaling in the campaign: act 1 waves 1–18 → 1–18, act 2 → 9–26, act 3 → 16–33, act 4 → 22–39, act 5 → 27–44.</summary>
        public static int ThreatWave(int globalWave) => Current == null ? globalWave : LocalWave(globalWave) + ActThreat[Mathf.Clamp(Current.number - 1, 0, ActThreat.Length - 1)];

        /// <summary>Wave number inside the current act (1-based).</summary>
        public static int LocalWave(int globalWave) => Current == null ? 0 : globalWave - FirstWave(Current.number) + 1;
        public static bool IsLastWave(int globalWave) => Current != null && LocalWave(globalWave) >= Current.waves;

        /// <summary>The act was won: stores the run's state as the start of the next act.</summary>
        public static void CompleteAct(int score, List<UpgradeId> keep, ColonyDevelopment colony)
        {
            var s = Save;
            int done = Current != null ? Current.number : s.act;
            s.bestAct = Mathf.Max(s.bestAct, done);
            s.act = done + 1;
            s.score = score;
            foreach (var id in keep) s.keptCards.Add((int)id);
            s.colonyLevel = colony.Level;
            s.colonyPoints = colony.Points;
            s.colonyRanks = colony.RanksSnapshot();
            var st = GameManager.I != null ? GameManager.I.Score.Stats : null;
            if (st != null)
            {
                s.kills += st.kills;
                s.bosses += st.bossesDefeated;
                s.maxCombo = Mathf.Max(s.maxCombo, st.maxCombo);
                s.shotsFired += st.shotsFired;
                s.shotsHit += st.shotsHit;
            }
            SaveSystem.SaveMeta();
            Active = false;
        }
    }
}
