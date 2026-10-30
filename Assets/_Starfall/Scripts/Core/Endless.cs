using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Endless mode (unlocked by winning the campaign): a pure roguelite run without saves.
    ///   - every wave is generated; the act specialists join early and stay in the mix
    ///   - every 5th wave is a boss of a random type (never the same twice in a row), its mark rising every 4 bosses;
    ///     from the 6th boss on the mothership itself can return
    ///   - every 10 waves a rule from the daily pool joins the run for good (and the scenery changes)
    ///   - after waves 7, 17, 27 … a short away mission, drawn from the campaign's five kinds
    /// The daily challenge stays the old endless run under its own rules.
    /// </summary>
    public static class Endless
    {
        public const int BossEvery = 5, RuleEvery = 10, MissionAt = 7;

        /// <summary>Rules that work when they join mid-run (no start-of-run rules, no specials).</summary>
        static readonly DailyModifier[] Pool =
        {
            DailyModifier.VeteranSurge, DailyModifier.Overdrive, DailyModifier.Swarm, DailyModifier.Ironclad, DailyModifier.HighVelocity,
            DailyModifier.EliteHunt, DailyModifier.MeteorStorm, DailyModifier.FragileCity, DailyModifier.LuckyStars, DailyModifier.BountyHunt,
        };

        static readonly BackgroundController.SpaceTheme[] Themes =
        {
            BackgroundController.SpaceTheme.Belt, BackgroundController.SpaceTheme.Ceres, BackgroundController.SpaceTheme.Siege,
            BackgroundController.SpaceTheme.EarthOrbit, BackgroundController.SpaceTheme.Mothership, BackgroundController.SpaceTheme.Default,
        };

        public static bool Active { get; private set; }
        /// <summary>Test hook: every boss is the mothership.</summary>
        public static bool TestMothership;
        /// <summary>Rules collected so far, in the order they joined.</summary>
        public static readonly List<DailyModifier> Rules = new List<DailyModifier>();
        public static BackgroundController.SpaceTheme Theme { get; private set; }

        static int bossCount, lastBossType = -1, lastMothership = -99;   // boss number = wave / 5

        public static void Begin()
        {
            Active = true;
            Rules.Clear();
            bossCount = 0;
            lastBossType = -1;
            lastMothership = -99;
            Theme = BackgroundController.SpaceTheme.Default;
        }

        public static void End()
        {
            Active = false;
            Rules.Clear();
        }

        public static bool Has(DailyModifier m) => Active && Rules.Contains(m);

        public static bool IsBossWave(int wave) => wave % BossEvery == 0;
        public static bool RuleDue(int wave) => wave > 1 && (wave - 1) % RuleEvery == 0;
        public static bool MissionAfter(int wave) => wave % RuleEvery == MissionAt;

        /// <summary>Boss level for a boss wave: random type, mark I for bosses 1–4, II for 5–8 …</summary>
        public static int NextBossLevel(int wave)
        {
            bossCount = Mathf.Max(1, wave / BossEvery);
            if (TestMothership || bossCount >= 6 && bossCount - lastMothership >= 4 && Random.value < 0.3f)
            {
                lastMothership = bossCount;
                lastBossType = -1;
                return Boss.MothershipLevel;
            }
            int type;
            do type = Random.Range(0, Boss.BossTypes); while (type == lastBossType);
            lastBossType = type;
            int tier = 1 + (bossCount - 1) / 4;
            return (tier - 1) * Boss.BossTypes + type + 1;
        }

        /// <summary>Adds a new rule (one the run does not have, no clashing pair). Null when the pool is spent.</summary>
        public static DailyModifier? AddRule()
        {
            var options = new List<DailyModifier>();
            foreach (var m in Pool)
            {
                if (Rules.Contains(m)) continue;
                var r = DailyChallenge.RuleOf(m);
                bool clash = false;
                foreach (var c in Rules)
                    if (System.Array.IndexOf(r.conflicts, c) >= 0 || System.Array.IndexOf(DailyChallenge.RuleOf(c).conflicts, m) >= 0) clash = true;
                if (!clash) options.Add(m);
            }
            if (options.Count == 0) return null;
            var pick = options[Random.Range(0, options.Count)];
            Rules.Add(pick);
            return pick;
        }

        /// <summary>The scenery changes with every new rule (never the same twice in a row).</summary>
        public static BackgroundController.SpaceTheme NextTheme()
        {
            BackgroundController.SpaceTheme t;
            do t = Themes[Random.Range(0, Themes.Length)]; while (t == Theme);
            Theme = t;
            return t;
        }

        /// <summary>A short away mission built from one of the campaign's five.</summary>
        public static MissionDef RandomMission()
        {
            var src = Campaign.Acts[Random.Range(0, Campaign.Acts.Length)].mission;
            return new MissionDef
            {
                kind = src.kind, title = src.title, objective = src.objective, objectName = src.objectName,
                waves = src.kind == MissionKind.Collect || src.kind == MissionKind.Survive ? 99 : 3,
                meteorChance = src.meteorChance,
                target = src.target,
                duration = src.kind == MissionKind.Survive ? 50f : src.duration,
                theme = src.theme,
            };
        }

        /// <summary>"VETERAN SURGE · SWARM" in the current language.</summary>
        public static string RulesTitle()
        {
            var parts = new List<string>();
            foreach (var m in Rules) parts.Add(Loc.T(DailyChallenge.ModifierName(m)));
            return string.Join("  ·  ", parts);
        }
    }
}
