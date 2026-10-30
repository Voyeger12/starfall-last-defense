using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Per-run upgrade cards. Cards are the system for tactical decisions inside a run: they change how the
    /// ship fights (ricochets, arcs, dash resets, risk trades) instead of repeating the permanent stats of the
    /// hangar or the city perks of the colony.
    /// </summary>
    public class UpgradeSystem : MonoBehaviour
    {
        GameDatabase db;
        int[] levels;
        readonly List<UpgradeDefinition> pool = new List<UpgradeDefinition>();
        float momentum;

        public int RerollsLeft { get; set; }
        public float Momentum => momentum;

        static CombatTuning T => CombatTuning.Current;

        public void Init(GameDatabase database)
        {
            db = database;
            levels = new int[System.Enum.GetValues(typeof(UpgradeId)).Length];
        }

        public void ResetRun(int rerolls)
        {
            for (int i = 0; i < levels.Length; i++) levels[i] = 0;
            RerollsLeft = rerolls;
            momentum = 0f;
            EpicOfferPending = false;
        }

        public int Level(UpgradeId id) => levels[(int)id];

        // pairs of cards that reward each other – an owned card makes its partner more likely to show up
        static readonly UpgradeId[,] Synergies =
        {
            { UpgradeId.Momentum, UpgradeId.ComboKeeper },
            { UpgradeId.Pierce, UpgradeId.Ricochet },
            { UpgradeId.ArcEmitter, UpgradeId.Concussive },
            { UpgradeId.Missiles, UpgradeId.Executioner },
            { UpgradeId.QuickDash, UpgradeId.DashNova },
            { UpgradeId.GlassCannon, UpgradeId.LastStand },
            { UpgradeId.GridCapacitor, UpgradeId.GridReflect },
            { UpgradeId.Splitter, UpgradeId.Ricochet },
            { UpgradeId.ChainDetonation, UpgradeId.Executioner },
            { UpgradeId.HeatSeekers, UpgradeId.Splitter },
            { UpgradeId.CryoRounds, UpgradeId.Concussive },
            { UpgradeId.TimeDilation, UpgradeId.QuickDash },
            { UpgradeId.PhantomDash, UpgradeId.KineticDash },
            { UpgradeId.ComboNova, UpgradeId.Momentum },
            { UpgradeId.BerserkCore, UpgradeId.OverloadReactor },
            { UpgradeId.DeathWish, UpgradeId.TimeDilation },
            { UpgradeId.BloodPact, UpgradeId.CityRepair },
            { UpgradeId.DomeBatteries, UpgradeId.GridReflect },
            { UpgradeId.SentryPod, UpgradeId.Drone },
            { UpgradeId.GravityWell, UpgradeId.ArcEmitter },
            { UpgradeId.OrbitalBlades, UpgradeId.KineticDash },
            { UpgradeId.Vengeance, UpgradeId.LastStand },
            { UpgradeId.TractorLink, UpgradeId.GridCapacitor },
            { UpgradeId.HeavySlug, UpgradeId.Pierce },
            { UpgradeId.PhaseShield, UpgradeId.BerserkCore },
        };

        /// <summary>Prototype Heirloom: the next offer is epic only (consumed by the first roll).</summary>
        public bool EpicOfferPending { get; set; }

        public List<UpgradeDefinition> Roll(int count)
        {
            var gm = GameManager.I;
            pool.Clear();
            foreach (var u in db.upgrades)
            {
                if (u == null || Level(u.id) >= u.maxLevel) continue;
                if (!Achievements.CardUnlocked(u.id)) continue;                       // earned through achievements
                if (u.shipOnly >= 0 && u.shipOnly != gm.SelectedShipIndex) continue;  // other hull's card
                if (u.id == UpgradeId.CityRepair && gm.Grid.City >= gm.Grid.MaxCity * 0.8f) continue;
                if (u.id == UpgradeId.GlassCannon && gm.Player.MaxHull <= 1) continue;
                if (EpicOfferPending && u.rarity < 2) continue;
                pool.Add(u);
            }
            if (EpicOfferPending && pool.Count >= count) EpicOfferPending = false;
            else if (EpicOfferPending) { EpicOfferPending = false; return Roll(count); }
            var result = new List<UpgradeDefinition>(count);
            for (int n = 0; n < count && pool.Count > 0; n++)
            {
                float total = 0f;
                foreach (var u in pool) total += Weight(u, result);
                float r = RunRng.Value * total;
                int pick = pool.Count - 1;
                for (int i = 0; i < pool.Count; i++)
                {
                    r -= Weight(pool[i], result);
                    if (r <= 0f) { pick = i; break; }
                }
                result.Add(pool[pick]);
                pool.RemoveAt(pick);
            }
            return result;
        }

        float Weight(UpgradeDefinition u, List<UpgradeDefinition> offered)
        {
            bool lucky = Prototypes.Equipped(ProtoId.LuckyCharm);
            float w = u.weight * (u.rarity == 0 ? 1f : u.rarity == 1 ? (lucky ? 0.85f : 0.55f) : (lucky ? 0.55f : 0.28f));
            if (u.shipOnly >= 0) w *= 1.6f;   // your hull's own card shows up regularly
            // city repair becomes more likely the more the city suffers
            if (u.id == UpgradeId.CityRepair) w *= 1f + (1f - GameManager.I.Grid.City / GameManager.I.Grid.MaxCity) * 4f;
            // different categories in one offer → a real choice between play styles
            foreach (var o in offered) if (o.category == u.category) w *= 0.35f;
            for (int i = 0; i < Synergies.GetLength(0); i++)
            {
                if (Synergies[i, 0] == u.id && Level(Synergies[i, 1]) > 0) w *= 1.8f;
                if (Synergies[i, 1] == u.id && Level(Synergies[i, 0]) > 0) w *= 1.8f;
            }
            return w;
        }

        /// <summary>Name of an owned card that combos with this one (shown on the card), or null.</summary>
        public UpgradeDefinition SynergyPartner(UpgradeDefinition u)
        {
            for (int i = 0; i < Synergies.GetLength(0); i++)
            {
                UpgradeId other = Synergies[i, 0] == u.id ? Synergies[i, 1] : Synergies[i, 1] == u.id ? Synergies[i, 0] : u.id;
                if (other != u.id && Level(other) > 0) return db.upgrades.Find(x => x != null && x.id == other);
            }
            return null;
        }

        public void Apply(UpgradeDefinition u)
        {
            var gm = GameManager.I;
            levels[(int)u.id]++;
            switch (u.id)
            {
                case UpgradeId.Hull:
                    gm.Player.AddMaxHull(1);
                    break;
                case UpgradeId.GlassCannon:
                    gm.Player.RemoveMaxHull(1);
                    break;
                case UpgradeId.CityRepair:
                    gm.Grid.RepairCity(25f);
                    gm.Grid.RepairSegments(1);
                    break;
            }
        }

        // ------------------------------------------------------------------ events
        public void OnKill()
        {
            if (Level(UpgradeId.Momentum) > 0 && T != null) momentum = Mathf.Min(T.momentumMax, momentum + T.momentumPerKill);
        }

        public void OnPlayerHit() => momentum = 0f;

        // ------------------------------------------------------------------ modifiers
        bool LastStandActive => Level(UpgradeId.LastStand) > 0 && GameManager.I.Player != null && GameManager.I.Player.Hull == 1;

        public float DamageMult
        {
            get
            {
                float m = 1f + 0.12f * Level(UpgradeId.Damage);
                m *= 1f - 0.1f * Pierce;                                   // phase rounds trade damage for reach
                if (T != null && Level(UpgradeId.GlassCannon) > 0) m *= 1f + T.glassCannonDamage;
                m *= 1f + momentum;
                var gm = GameManager.I;
                // card Berserk Core: the more the city burns, the harder the guns hit
                if (Level(UpgradeId.BerserkCore) > 0 && gm != null && gm.Grid != null && gm.Grid.MaxCity > 0f)
                    m *= 1f + 0.6f * Mathf.Clamp01(1f - gm.Grid.City / gm.Grid.MaxCity);
                if (gm != null && gm.Effects != null)
                {
                    if (gm.Effects.PactActive) m *= 1.35f;
                    m *= 1f + gm.Effects.GrazeBonus;
                }
                if (T != null && LastStandActive) m *= T.lastStandMult;
                return m;
            }
        }

        public float FireIntervalMult
        {
            get
            {
                float m = 1f / (1f + 0.12f * Level(UpgradeId.FireRate));
                var gm = GameManager.I;
                if (gm != null && gm.Effects != null && gm.Effects.PactActive) m /= 1.2f;
                if (T != null && LastStandActive) m /= T.lastStandMult;
                return m;
            }
        }

        public int Pierce => Level(UpgradeId.Pierce);
        public int Missiles => Level(UpgradeId.Missiles);
        public int Drones => Level(UpgradeId.Drone);
        public int DashNova => Level(UpgradeId.DashNova);
        public int Ricochet => Level(UpgradeId.Ricochet);
        public int ArcEmitter => Level(UpgradeId.ArcEmitter);
        public bool Concussive => Level(UpgradeId.Concussive) > 0;
        public bool Executioner => Level(UpgradeId.Executioner) > 0;
        /// <summary>AFTERBURNER: a perfect dodge resets the dash and grants a short overdrive.</summary>
        public bool Afterburner => Level(UpgradeId.QuickDash) > 0;
        public float DashCooldownMult => 1f;
        /// <summary>SURGE LINK: faster surge charge, and firing the surge overdrives the ship.</summary>
        public bool SurgeLink => Level(UpgradeId.GridCapacitor) > 0;
        public float GridChargeMult => (SurgeLink ? 1.2f : 1f) * (Level(UpgradeId.OverloadReactor) > 0 ? 2.5f : 1f) * Prototypes.SurgeChargeMult;
        public float GridRegenInterval => Level(UpgradeId.GridRegen) > 0 ? 22f / Level(UpgradeId.GridRegen) : 0f;
        public float ReflectChance => 0.2f * Level(UpgradeId.GridReflect);
        public float MagnetMult => (1f + 0.4f * Level(UpgradeId.Magnet)) * Prototypes.MagnetMult * (Level(UpgradeId.TractorLink) > 0 ? 3f : 1f);
        public float PowerDurationMult => (1f + 0.2f * Level(UpgradeId.Magnet)) * (Overclock ? 0.75f : 1f) * Prototypes.PowerDurationMult;
        public float DropMult => 1f + 0.35f * Level(UpgradeId.Salvage);
        public float ComboBonus => 0.7f * Level(UpgradeId.ComboKeeper);
        public bool Overclock => Level(UpgradeId.Overclock) > 0;
        /// <summary>ARMOR PLATING: every level costs a little top speed.</summary>
        public float SpeedMult => 1f - 0.06f * Level(UpgradeId.Hull);
        public bool Bounty => Level(UpgradeId.Bounty) > 0;
        public float EnemyHpMult => Bounty && T != null ? T.bountyHp : 1f;
        public float EnemyFireMult => Bounty && T != null ? T.bountyFire : 1f;
        public float ScoreMult => Bounty && T != null ? T.bountyScore : 1f;
        public float CreditMult => Bounty && T != null ? T.bountyCredits : 1f;
        public bool TwinLink => Level(UpgradeId.TwinLink) > 0;
        public bool NeedleStorm => Level(UpgradeId.NeedleStorm) > 0;
        public bool PhaseRail => Level(UpgradeId.PhaseRail) > 0;
        public bool BulwarkField => Level(UpgradeId.BulwarkField) > 0;
        public bool ScatterShells => Level(UpgradeId.ScatterShells) > 0;
        public bool ClusterShells => Level(UpgradeId.ClusterShells) > 0;
        public bool BroadsideBarrage => Level(UpgradeId.BroadsideBarrage) > 0;
    }
}
