using System;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public enum DailyModifier
    {
        // classic rules
        VeteranSurge, GlassDome, BountyHunt, Overdrive, Swarm, Ironclad, LuckyStars,
        // special rules (at most one per day)
        BossRush, PrototypeTrial,
        // extra rules
        GlassCannon, HeadStart, HighVelocity, FixedDeck, EliteHunt, MeteorStorm, FragileCity, SecondWind, IronHull,
    }

    /// <summary>
    /// One shared run per day: the same ship, the same set of one to three rules and the same card offers and wave
    /// templates for everyone (all seeded from the date). Hangar perks are ignored so the run stays comparable.
    ///
    /// Balance: every rule has a cost (difficulty points; helping rules are negative). A day draws its rules from a
    /// seeded shuffle and only keeps rules that fit the budget (total cost ≤ <see cref="MaxCost"/>), do not clash with
    /// a rule already chosen and do not add a second special rule. Days of three rules always carry a helper so the
    /// run stays winnable.
    /// </summary>
    public static class DailyChallenge
    {
        public const int MaxRules = 3;
        public const int MaxCost = 4;
        public const int MinCost = 1;

        public class Rule
        {
            public DailyModifier id;
            public int cost;
            public bool special;
            public DailyModifier[] conflicts;
            public string name, description;
        }

        static Rule R(DailyModifier id, int cost, string name, string desc, bool special = false, params DailyModifier[] conflicts)
            => new Rule { id = id, cost = cost, special = special, conflicts = conflicts, name = name, description = desc };

        public static readonly Rule[] Rules =
        {
            R(DailyModifier.VeteranSurge, 2, "VETERAN SURGE", "Veterans appear from wave 1 and three times as often."),
            R(DailyModifier.GlassDome, 2, "GLASS DOME", "Dome sections hold only 2 points, but the surge charges twice as fast.", false, DailyModifier.FragileCity),
            R(DailyModifier.BountyHunt, 1, "BOUNTY HUNT", "Bounty Contract is active: tougher enemies, +50% score."),
            R(DailyModifier.Overdrive, 0, "OVERDRIVE", "Every wave starts with Plasma Overdrive, enemies fire 20% more."),
            R(DailyModifier.Swarm, 1, "SWARM", "Kamikaze dives come much more often."),
            R(DailyModifier.Ironclad, 1, "IRONCLAD", "All enemies are armoured – Concussive Rounds are active."),
            R(DailyModifier.LuckyStars, 0, "LUCKY STARS", "Twice the power-ups, but the city takes 30% more damage.", false, DailyModifier.FragileCity),
            R(DailyModifier.BossRush, 3, "BOSS RUSH", "Every second wave is a boss. More depots, more colony levels – no time to breathe.", true, DailyModifier.EliteHunt, DailyModifier.MeteorStorm),
            R(DailyModifier.PrototypeTrial, -1, "PROTOTYPE TRIAL", "Two prototypes of the day are installed for this run.", true),
            R(DailyModifier.GlassCannon, 1, "GLASS CANNON", "You start with Glass Cannon: +40% damage, one hull point less.", false, DailyModifier.IronHull),
            R(DailyModifier.HeadStart, -1, "HEAD START", "You start with two rare upgrade cards."),
            R(DailyModifier.HighVelocity, 1, "HIGH VELOCITY", "Enemy shots fly 25% faster."),
            R(DailyModifier.FixedDeck, 1, "FIXED DECK", "No rerolls, and every card offer shows only two cards."),
            R(DailyModifier.EliteHunt, 1, "ELITE HUNT", "One more elite in every wave."),
            R(DailyModifier.MeteorStorm, 1, "METEOR STORM", "Meteors rain through every wave."),
            R(DailyModifier.FragileCity, 2, "FRAGILE CITY", "The city takes 50% more damage."),
            R(DailyModifier.SecondWind, -1, "SECOND WIND", "One extra ship in reserve."),
            R(DailyModifier.IronHull, -1, "IRON HULL", "+1 maximum hull for your ship."),
        };

        /// <summary>Prototypes a "Prototype Trial" day can install (no pure economy modules).</summary>
        static readonly ProtoId[] TrialPool =
        {
            ProtoId.Minefield, ProtoId.OrbitalStrike, ProtoId.ComboBank, ProtoId.ChronoCore, ProtoId.WeaponKit,
            ProtoId.NaniteHull, ProtoId.OverchargedSurge, ProtoId.MagneticHull, ProtoId.PredatorAI, ProtoId.SecondChance,
        };

        public static bool Active { get; private set; }
        /// <summary>Test hook: shifts "today" by this many days.</summary>
        public static int DayOffset;

        public static DateTime Day => DateTime.Now.AddDays(DayOffset);
        public static string Today => Day.ToString("yyyy-MM-dd");
        public static int Seed => SeedFor(Day);
        static int SeedFor(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;

        public static int ShipIndex(int shipCount) => shipCount > 0 ? Hash(Seed, 13) % shipCount : 0;

        static int cachedSeed = -1;
        static readonly List<DailyModifier> cached = new List<DailyModifier>();
        static readonly List<ProtoId> cachedProtos = new List<ProtoId>();

        /// <summary>Today's rules (one to three).</summary>
        public static List<DailyModifier> Modifiers { get { Compose(Seed); return cached; } }
        /// <summary>The prototypes of a Prototype Trial day.</summary>
        public static List<ProtoId> TrialPrototypes { get { Compose(Seed); return cachedProtos; } }

        public static Rule RuleOf(DailyModifier m) => Rules[(int)m];
        public static int TotalCost { get { int c = 0; foreach (var m in Modifiers) c += RuleOf(m).cost; return c; } }

        static int Hash(int seed, int salt)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u ^ (uint)salt * 40503u;
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return (int)(h & 0x7fffffff);
            }
        }

        /// <summary>Draws a balanced rule set for a seed (deterministic).</summary>
        public static List<DailyModifier> RulesFor(int seed, List<ProtoId> protos = null)
        {
            var rng = new System.Random(seed * 31 + 7);
            int wanted = 1 + (rng.Next(100) < 30 ? 0 : rng.Next(100) < 64 ? 1 : 2);   // ~30% one, ~45% two, ~25% three rules
            var order = new List<Rule>(Rules);
            for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var tmp = order[i]; order[i] = order[j]; order[j] = tmp; }
            var chosen = new List<Rule>();
            int cost = 0;
            bool Fits(Rule r)
            {
                if (cost + r.cost > MaxCost) return false;
                if (r.cost < 0 && cost + r.cost < MinCost) return false;   // a daily is never easier than a normal run
                foreach (var c in chosen)
                {
                    if (c.special && r.special) return false;
                    if (Array.IndexOf(c.conflicts, r.id) >= 0 || Array.IndexOf(r.conflicts, c.id) >= 0) return false;
                }
                return true;
            }
            // the first rule is always a real challenge (cost > 0), helpers only come along with others
            foreach (var r in order) if (r.cost > 0 && Fits(r)) { chosen.Add(r); cost += r.cost; break; }
            foreach (var r in order)
            {
                if (chosen.Count >= wanted) break;
                if (chosen.Contains(r) || !Fits(r)) continue;
                // the third rule of a hard day must help
                if (chosen.Count == 2 && cost >= 3 && r.cost >= 0) continue;
                chosen.Add(r);
                cost += r.cost;
            }
            var result = new List<DailyModifier>();
            foreach (var r in chosen) result.Add(r.id);
            if (protos != null)
            {
                protos.Clear();
                if (result.Contains(DailyModifier.PrototypeTrial))
                {
                    int a = rng.Next(TrialPool.Length), b = (a + 1 + rng.Next(TrialPool.Length - 1)) % TrialPool.Length;
                    protos.Add(TrialPool[a]);
                    protos.Add(TrialPool[b]);
                }
            }
            return result;
        }

        static void Compose(int seed)
        {
            if (seed == cachedSeed) return;
            cachedSeed = seed;
            cached.Clear();
            cached.AddRange(RulesFor(seed, cachedProtos));
        }

        public static string ModifierName(DailyModifier m) => RuleOf(m).name;
        public static string ModifierDescription(DailyModifier m) => RuleOf(m).description;

        /// <summary>"VETERAN SURGE · SWARM" in the current language.</summary>
        public static string RulesTitle()
        {
            var parts = new List<string>();
            foreach (var m in Modifiers) parts.Add(Loc.T(ModifierName(m)));
            return string.Join("  ·  ", parts);
        }

        public static void Begin()
        {
            Active = true;
            Compose(Seed);
            RunRng.Init(Seed);
        }

        public static void End() => Active = false;

        // rule effects (queried by the systems they touch)
        public static bool Is(DailyModifier m)
        {
            // the endless mode collects rules from this pool as it goes
            if (Endless.Has(m)) return true;
            if (!Active) return false;
            Compose(Seed);
            return cached.Contains(m);
        }
        public static float VeteranChanceMult => Is(DailyModifier.VeteranSurge) ? 3f : 1f;
        public static int VeteranFromWave => Is(DailyModifier.VeteranSurge) ? 1 : int.MaxValue;
        public static float SurgeChargeMult => Is(DailyModifier.GlassDome) ? 2f : 1f;
        public static float EnemyFireMult => Is(DailyModifier.Overdrive) ? 1.2f : 1f;
        public static float KamikazeIntervalMult => Is(DailyModifier.Swarm) ? 0.45f : 1f;
        public static float ArmorBonus => Is(DailyModifier.Ironclad) ? 0.3f : 0f;
        public static float DropMult => Is(DailyModifier.LuckyStars) ? 2f : 1f;
        public static float CityDamageMult => (Is(DailyModifier.LuckyStars) ? 1.3f : 1f) * (Is(DailyModifier.FragileCity) ? 1.5f : 1f);
        public static float BulletSpeedMult => Is(DailyModifier.HighVelocity) ? 1.25f : 1f;
        public static int ExtraElites => Is(DailyModifier.EliteHunt) ? 1 : 0;
        public static bool Meteors => Is(DailyModifier.MeteorStorm);
        public static bool BossEveryOther => Is(DailyModifier.BossRush);
        /// <summary>Cards per offer (Fixed Deck: two) – null when the daily does not decide.</summary>
        public static int? CardChoices => Is(DailyModifier.FixedDeck) ? 2 : (int?)null;
        public static bool NoRerolls => Is(DailyModifier.FixedDeck);

        /// <summary>Records the daily result. Returns true for a new personal best today.</summary>
        public static bool Submit(int score)
        {
            var m = SaveSystem.Meta;
            string today = Today;
            if (m.dailyDate != today)
            {
                m.dailyDate = today;
                m.dailyBest = 0;
            }
            bool best = score > m.dailyBest;
            if (best) m.dailyBest = score;
            if (m.lastDailyDone != today)
            {
                string yesterday = Day.AddDays(-1).ToString("yyyy-MM-dd");
                m.dailyStreak = m.lastDailyDone == yesterday ? m.dailyStreak + 1 : 1;
                m.lastDailyDone = today;
            }
            SaveSystem.SaveMeta();
            Achievements.Grant(AchievementId.DailyDuty);
            if (m.dailyStreak >= 3) Achievements.Grant(AchievementId.Dedicated);
            return best;
        }
    }

    /// <summary>
    /// Run-level random numbers for decisions that should be identical for everyone in a daily run
    /// (card offers, wave templates). Falls back to UnityEngine.Random outside daily runs.
    /// </summary>
    public static class RunRng
    {
        static System.Random rng;

        public static void Init(int seed) => rng = new System.Random(seed);
        public static void Clear() => rng = null;

        public static float Value => rng != null ? (float)rng.NextDouble() : UnityEngine.Random.value;
        public static int Range(int minInclusive, int maxExclusive) => rng != null ? rng.Next(minInclusive, maxExclusive) : UnityEngine.Random.Range(minInclusive, maxExclusive);
    }
}
