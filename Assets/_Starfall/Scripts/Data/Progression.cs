using System;
using UnityEngine;

namespace Starfall
{
    /// <summary>A playable ship (Hangar). Stats are multipliers / absolute values applied at run start.</summary>
    [Serializable]
    public class ShipDefinition
    {
        public string name = "AEGIS-7";
        public string description = "";
        public int cost;
        public Color tint = Color.white;
        public float speed = 13f;
        public int hull = 3;
        public float dashCooldown = 1.1f;
        public float fireRate = 1f;
        public float damage = 1f;
        public bool startShield;

        [Header("Hull type")]
        public ShipClass shipClass = ShipClass.Fighter;
        public string role = "INTERCEPTOR";
        public Sprite sprite;
        [Tooltip("Visual scale on top of the sprite size (big hulls look bigger).")]
        public float visualScale = 1f;
        [Tooltip("Collision radius. Bigger ships are easier to hit.")]
        public float hitRadius = 0.28f;
        public ShipWeapon weapon = ShipWeapon.TwinPulse;
        public bool innateMissiles;
        [Tooltip("Pickup radius multiplier (freighters have big cargo bays).")]
        public float magnetBonus = 1f;
        [Tooltip("Power-up duration multiplier.")]
        public float powerDuration = 1f;
        [Tooltip("Engine nozzles in normalised sprite coordinates (0..1, y down).")]
        public Vector2[] engines = { new Vector2(0.5f, 0.92f) };
    }

    public enum UpgradeId
    {
        Damage, FireRate, Pierce, Missiles, Drone, DashNova, QuickDash, Hull,
        GridCapacitor, GridRegen, GridReflect, Magnet, Salvage, ComboKeeper, CityRepair, Overclock,
        Ricochet, ArcEmitter, Concussive, Momentum, Executioner, GlassCannon, Bounty, LastStand,
        // ship-exclusive cards (only offered while flying that hull)
        TwinLink, NeedleStorm, PhaseRail, BulwarkField, ScatterShells, ClusterShells, BroadsideBarrage,
        // second wave: mechanics, risk and synergy cards
        GravityWell, Splitter, OrbitalBlades, ChainDetonation, HeavySlug, HeatSeekers, CryoRounds, TimeDilation,
        Vengeance, ComboNova, PhantomDash, KineticDash, BerserkCore, DeathWish, BloodPact, OverloadReactor,
        DomeBatteries, SentryPod, PhaseShield, TractorLink
    }

    /// <summary>What a card changes – offers mix categories so every pick is a choice of play style.</summary>
    public enum UpgradeCategory { Weapon, Combat, Risk, Defence, Ship }

    /// <summary>Roguelite upgrade card offered between waves.</summary>
    [Serializable]
    public class UpgradeDefinition
    {
        public UpgradeId id;
        public string nameEn, nameDe;
        [TextArea] public string descEn, descDe;
        public int maxLevel = 3;
        public float weight = 1f;
        [Range(0, 2)] public int rarity;
        public UpgradeCategory category;
        [Tooltip("Ship index this card is exclusive to (-1 = every ship).")]
        public int shipOnly = -1;
        public Sprite icon;
        public Color color = Color.white;

        public string Name => Loc.Current == Language.German ? nameDe : nameEn;
        public string Description => Loc.Current == Language.German ? descDe : descEn;
    }

    public struct DifficultyDef
    {
        public string name, description;
        public float fire, bulletSpeed, enemyHp, cityDamage, score, credits;
        /// <summary>Attack-pattern speed: dives, strafes, warden links and boss patterns come this much more often.</summary>
        public float tempo;
        /// <summary>Dome section strength: a normal shot costs 0.5, a heavy shell 1, a crash 1.25.</summary>
        public int domeHp;
        /// <summary>Veteran chance multiplier and extra elites per wave.</summary>
        public float veterans;
        public int extraElites;
    }

    public struct PerkDef
    {
        public string name, description;
        public int[] costs;
        public int MaxLevel => costs.Length;
    }

    /// <summary>Difficulty table, permanent hangar perks and credit rewards.</summary>
    public static class Progression
    {
        public static readonly DifficultyDef[] Difficulties =
        {
            new DifficultyDef { name = "CADET", description = "Enemies fire less, the city takes less damage.", fire = 0.85f, bulletSpeed = 0.92f, enemyHp = 1.1f, cityDamage = 0.6f, score = 0.75f, credits = 0.75f,
                tempo = 1f, domeHp = 6, veterans = 0.7f },
            new DifficultyDef { name = "PILOT", description = "The intended experience.", fire = 1.15f, bulletSpeed = 1.03f, enemyHp = 1.3f, cityDamage = 0.9f, score = 1f, credits = 1f,
                tempo = 1.2f, domeHp = 5, veterans = 1f },
            new DifficultyDef { name = "VETERAN", description = "Faster bullets, more fire, fragile city.", fire = 1.45f, bulletSpeed = 1.14f, enemyHp = 1.65f, cityDamage = 1.2f, score = 1.5f, credits = 1.4f,
                tempo = 1.4f, domeHp = 4, veterans = 1.5f },
            new DifficultyDef { name = "NIGHTMARE", description = "Everything wants you dead. Score x2.", fire = 1.8f, bulletSpeed = 1.26f, enemyHp = 2.1f, cityDamage = 1.45f, score = 2f, credits = 2f,
                tempo = 1.7f, domeHp = 4, veterans = 2.3f, extraElites = 1 },
        };

        // slot 0 used to be REINFORCED GRID (+1 dome shield); it now upgrades the ship hull instead, the dome is the
        // colony's job (DOME PLATING). Save files keep their level in the same slot.
        public const int PerkHull = 0, PerkGrid = PerkHull, PerkArsenal = 1, PerkReroll = 2, PerkCredits = 3, PerkLife = 4;

        public static readonly PerkDef[] Perks =
        {
            new PerkDef { name = "HULL PLATING", description = "+1 hull for every ship in the fleet.", costs = new[] { 600, 1400 } },
            new PerkDef { name = "STARTING ARSENAL", description = "Start every run with a random weapon power-up.", costs = new[] { 800 } },
            new PerkDef { name = "REROLL MODULE", description = "+1 upgrade reroll per run.", costs = new[] { 700, 1500 } },
            new PerkDef { name = "CREDIT BOOSTER", description = "+10% credits per level.", costs = new[] { 500, 1000, 1800 } },
            new PerkDef { name = "EMERGENCY SHIP", description = "+1 ship (life) at the start of each run.", costs = new[] { 2200 } },
        };

        public static DifficultyDef Difficulty => Difficulties[DifficultyIndex];
        /// <summary>0 Cadet, 1 Pilot, 2 Veteran, 3 Nightmare (dailies always play on Pilot).</summary>
        public static int DifficultyIndex => DailyChallenge.Active ? 1 : Mathf.Clamp(SaveSystem.Meta.difficulty, 0, Difficulties.Length - 1);

        /// <summary>
        /// Extra lives earned through score, per run (every campaign act counts as its own run):
        /// Cadet a few, Pilot one at most, Veteran and Nightmare none – there only the reserve ships you launch with count.
        /// </summary>
        public static int MaxScoreLives => DifficultyIndex == 0 ? 3 : DifficultyIndex == 1 ? 1 : 0;
        /// <summary>Score gap to the first extra life (later ones need 50% more each).</summary>
        public static float ScoreLifeGapMult => DifficultyIndex == 0 ? 1.3f : 3f;
        /// <summary>Permanent perk level (0 in daily runs so everyone starts equal).</summary>
        public static int Perk(int i) => DailyChallenge.Active && i != PerkCredits ? 0 : SaveSystem.Meta.perks[i];

        public static int CreditsForRun(RunStats s)
        {
            float c = s.score / 200f + s.wavesCleared * 20f + s.bossesDefeated * 200f + s.bonusCredits;
            c *= Difficulty.credits * (1f + 0.1f * Perk(PerkCredits));
            if (GameManager.I != null && GameManager.I.Colony != null) c *= GameManager.I.Colony.CreditMult;
            if (GameManager.I != null && GameManager.I.Upgrades != null) c *= GameManager.I.Upgrades.CreditMult;
            c *= Prototypes.CreditMult;
            return Mathf.Max(0, Mathf.RoundToInt(c));
        }

        public static bool TryBuyPerk(int i)
        {
            var m = SaveSystem.Meta;
            int lvl = m.perks[i];
            if (lvl >= Perks[i].MaxLevel) return false;
            int cost = Perks[i].costs[lvl];
            if (m.credits < cost) return false;
            m.credits -= cost;
            m.perks[i]++;
            SaveSystem.SaveMeta();
            return true;
        }

        public static bool TryBuyShip(int i, int cost)
        {
            var m = SaveSystem.Meta;
            if (m.ships[i]) return true;
            if (m.credits < cost) return false;
            m.credits -= cost;
            m.ships[i] = true;
            m.ship = i;
            SaveSystem.SaveMeta();
            return true;
        }
    }
}
