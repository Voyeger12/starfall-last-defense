using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Run-based colony progression: the colony gains a level after every boss (+max integrity and perk points)
    /// and the player spends the points in the colony perk tree (see <see cref="CityPerks"/>).
    /// Also runs the active colony perks (flak turrets, repair drones).
    /// </summary>
    public class ColonyDevelopment : MonoBehaviour
    {
        public const float IntegrityPerLevel = 20f;

        readonly int[] ranks = new int[CityPerks.All.Length];
        float flakTimer;
        int flakTurret;

        public int Level { get; private set; } = 1;
        public int Points { get; private set; }

        public void ResetRun()
        {
            Level = 1;
            Points = 0;
            for (int i = 0; i < ranks.Length; i++) ranks[i] = 0;
            flakTimer = 0f;
            pointTimer = 0f;
            lanceTimer = LanceInterval;
            wavesForHospital = 0;
        }

        public int Rank(CityPerkId id) => ranks[(int)id];

        public int[] RanksSnapshot() => (int[])ranks.Clone();

        /// <summary>Campaign: the colony as it stood at the end of the last act (level, unspent points, perks).</summary>
        public void Restore(int level, int points, int[] savedRanks)
        {
            ResetRun();
            Level = Mathf.Max(1, level);
            Points = Mathf.Max(0, points);
            var grid = GameManager.I.Grid;
            grid.RaiseMaxCity(IntegrityPerLevel * (Level - 1));
            if (savedRanks == null) return;
            for (int i = 0; i < ranks.Length && i < savedRanks.Length; i++)
            {
                ranks[i] = Mathf.Max(0, savedRanks[i]);
                for (int k = 0; k < ranks[i]; k++) ApplyOnBuy((CityPerkId)i);
            }
        }

        public int SpentIn(CityBranch b)
        {
            int n = 0;
            foreach (var p in CityPerks.All) if (p.branch == b) n += ranks[(int)p.id];
            return n;
        }

        /// <summary>Tier rules: advanced perks need a base rank, keystones need 3 points in their branch.</summary>
        public bool Unlocked(CityPerkDef d)
        {
            if (d.tier == 0) return true;
            if (d.tier == 1)
            {
                // the advanced perk below its own base perk
                foreach (var p in CityPerks.All)
                    if (p.branch == d.branch && p.tier == 0 && p.slot == d.slot && ranks[(int)p.id] > 0) return true;
                return false;
            }
            if (d.tier == 2) return SpentIn(d.branch) >= CityPerks.KeystoneRequirement;
            // capstone: needs the branch keystone
            foreach (var p in CityPerks.All)
                if (p.branch == d.branch && p.tier == 2 && ranks[(int)p.id] > 0) return true;
            return false;
        }

        /// <summary>Reason a perk is still locked (localisation key).</summary>
        public static string LockReason(CityPerkDef d) => d.tier == 1 ? "NEEDS BASE PERK" : d.tier == 2 ? "NEEDS 3 POINTS IN BRANCH" : "NEEDS KEYSTONE";

        public int NextCost(CityPerkDef d) => CityPerks.Cost(d, ranks[(int)d.id]);

        public bool AnyAffordable
        {
            get
            {
                foreach (var p in CityPerks.All) if (CanBuy(p)) return true;
                return false;
            }
        }
        public bool Maxed(CityPerkDef d) => ranks[(int)d.id] >= d.maxRank;
        public bool CanBuy(CityPerkDef d) => Points >= NextCost(d) && !Maxed(d) && Unlocked(d);

        public bool Buy(CityPerkDef d)
        {
            if (!CanBuy(d)) return false;
            Points -= NextCost(d);
            ranks[(int)d.id]++;
            var gm = GameManager.I;
            ApplyOnBuy(d.id);
            if (d.tier == 2) Achievements.OnKeystone();
            return true;
        }

        /// <summary>Perks that change something once when bought (and again when a campaign act restores them).</summary>
        void ApplyOnBuy(CityPerkId id)
        {
            var gm = GameManager.I;
            switch (id)
            {
                case CityPerkId.DomePlating: gm.Grid.AddMaxHp(1); break;
                case CityPerkId.HardenedShell: gm.Grid.RaiseMaxCity(25f); break;
                case CityPerkId.WingSupport: gm.ApplyCardById(UpgradeId.Drone); gm.ApplyCardById(UpgradeId.Drone); break;
            }
        }

        /// <summary>Called after every boss.</summary>
        public void LevelUp()
        {
            Level++;
            Points += CityPerks.PointsPerLevel;
            Tutorial.Trigger(TutorialHint.Colony);
            GameManager.I.Grid.RaiseMaxCity(IntegrityPerLevel);
        }

        /// <summary>Wave on which the next colony level is reached.</summary>
        public int NextLevelWave(int currentWave)
        {
            if (Campaign.Active)
            {
                // campaign: supply runs, the mid boss and the act boss
                var act = Campaign.Current;
                int first = Campaign.FirstWave(act.number);
                int local = currentWave - first + 1;
                int next = act.waves;
                // the colony view is open in the depot after a wave – that wave's level is already earned
                foreach (int r in act.resupplyAt) if (r > local && r < next) next = r;
                if (act.MidBossAt > local && act.MidBossAt < next) next = act.MidBossAt;
                return first + next - 1;
            }
            int every = GameManager.I.Database.waveSet != null ? GameManager.I.Database.waveSet.bossEvery : 5;
            return (currentWave / every + 1) * every;
        }

        // ------------------------------------------------------------------ modifiers
        public float RechargeMult => 1f + 0.4f * Rank(CityPerkId.RapidRecharge);
        public float CityDamageMult => Rank(CityPerkId.Phalanx) > 0 ? 0.7f : 1f;
        public float SurgeDamageMult => 1f + 0.5f * Rank(CityPerkId.SurgeAmp);
        public float SurgeWidthMult => 1f + 0.25f * Rank(CityPerkId.SurgeAmp);
        public bool Retaliation => Rank(CityPerkId.Retaliation) > 0;
        public float RepairPerMinute => 8f * Rank(CityPerkId.RepairDrones);
        public int SupplyDrops => Rank(CityPerkId.SupplyDrop);
        public float CreditMult => Rank(CityPerkId.TradePost) > 0 ? 1.3f : 1f;
        public int FlakTurrets => Rank(CityPerkId.Flak);
        public float ReformMult => 1f + 0.6f * Rank(CityPerkId.QuickReform);
        public bool Bastion => Rank(CityPerkId.AegisBastion) > 0;
        public float ChargeMult => 1f + 0.25f * Rank(CityPerkId.Overcharge);
        public float DropMult => 1f + 0.2f * Rank(CityPerkId.SalvageCrews);
        float PointDefenseInterval => Rank(CityPerkId.PointDefense) == 0 ? 0f : 3f / (1f + 0.6f * (Rank(CityPerkId.PointDefense) - 1));
        const float LanceInterval = 16f;
        float pointTimer, lanceTimer = LanceInterval;
        int wavesForHospital;

        /// <summary>Field hospital: a hull point after every second wave (rank 1) or every wave (rank 2).</summary>
        public void OnWaveCleared()
        {
            int r = Rank(CityPerkId.FieldHospital);
            if (r == 0) return;
            wavesForHospital++;
            if (wavesForHospital < (r >= 2 ? 1 : 2)) return;
            wavesForHospital = 0;
            var pl = GameManager.I.Player;
            if (pl != null && pl.IsAlive && pl.Hull < pl.MaxHull)
            {
                pl.Collect(PowerUpType.Repair, pl.Position);
                GameManager.I.UI.Announce(Loc.T("FIELD HOSPITAL"), Theme.Success, 0.9f);
            }
        }

        /// <summary>Value shown in the perk tree for a given rank.</summary>
        public string EffectValue(CityPerkId id, int rank)
        {
            switch (id)
            {
                case CityPerkId.DomePlating: return "+" + rank;
                case CityPerkId.RapidRecharge: return "+" + rank * 40 + "%";
                case CityPerkId.Phalanx: return rank > 0 ? "-30%" : "0%";
                case CityPerkId.Flak: return rank.ToString();
                case CityPerkId.SurgeAmp: return "+" + rank * 50 + "%";
                case CityPerkId.Retaliation: return rank > 0 ? "12" : "0";
                case CityPerkId.RepairDrones: return (rank * 8) + "%";
                case CityPerkId.SupplyDrop: return rank.ToString();
                case CityPerkId.HardenedShell: return "+" + rank * 25;
                case CityPerkId.QuickReform: return "+" + rank * 60 + "%";
                case CityPerkId.AegisBastion: return rank > 0 ? "1x" : "0";
                case CityPerkId.PointDefense: return rank == 0 ? "—" : (3f / (1f + 0.6f * (rank - 1))).ToString("0.#") + " s";
                case CityPerkId.Overcharge: return "+" + rank * 25 + "%";
                case CityPerkId.OrbitalLance: return rank > 0 ? LanceInterval.ToString("0") + " s" : "—";
                case CityPerkId.SalvageCrews: return "+" + rank * 20 + "%";
                case CityPerkId.FieldHospital: return rank == 0 ? "—" : rank == 1 ? "1 / 2" : "1 / 1";
                case CityPerkId.WingSupport: return rank > 0 ? "2" : "0";
                default: return rank > 0 ? "+30%" : "+0%";
            }
        }

        // ------------------------------------------------------------------ active perks
        void UpdatePointDefense(GameManager gm, float dt)
        {
            float every = PointDefenseInterval;
            if (every <= 0f || gm.Grid.OpenSpace) return;
            pointTimer -= dt;
            if (pointTimer > 0f) return;
            if (!gm.Combat.BurnLowestShot(gm.Grid.Y + 3.5f, out Vector2 at)) { pointTimer = 0.2f; return; }
            pointTimer = every;
            var from = new Vector2(Mathf.Clamp(at.x, -Arena.HalfWidth, Arena.HalfWidth), gm.Grid.DomeY(at.x));
            gm.FX.Beam(from, at, new Color(0.5f, 1f, 0.9f), 0.12f);
            gm.Audio.Play(SfxId.ShootPulse, 0.3f, 1.8f);
        }

        void UpdateOrbitalLance(GameManager gm, float dt)
        {
            if (Rank(CityPerkId.OrbitalLance) == 0) return;
            lanceTimer -= dt;
            if (lanceTimer > 0f) return;
            // strikes the enemy furthest down the screen – the one closest to the city
            ITarget best = null;
            float by = float.MaxValue;
            foreach (var t in gm.Combat.targets)
            {
                if (!t.IsTargetable || t is RelayStation) continue;
                if (t.Position.y < by && t.Position.y < Arena.Top - 0.5f) { by = t.Position.y; best = t; }
            }
            if (best == null) { lanceTimer = 1f; return; }
            lanceTimer = LanceInterval;
            float dmg = 24f * WaveScaling.HpMult(gm.Waves.ThreatWave) * gm.Upgrades.DamageMult;
            Vector2 p = best.Position;
            gm.FX.Beam(new Vector2(p.x, Arena.Top + 1f), p, new Color(1f, 0.85f, 0.4f), 0.35f);
            gm.FX.Shockwave(p, 4f, new Color(1f, 0.85f, 0.4f), 0.4f);
            gm.Audio.Play(SfxId.BossLaser, 0.5f, 1.4f);
            best.TakeDamage(dmg, p, DamageKind.Beam);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing || gm.RunEnding) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (RepairPerMinute > 0f && gm.Grid.City > 0f) gm.Grid.RepairCity(RepairPerMinute / 60f * dt);
            UpdatePointDefense(gm, dt);
            UpdateOrbitalLance(gm, dt);

            int turrets = FlakTurrets;
            if (turrets <= 0 || gm.Grid.OpenSpace) return;
            flakTimer -= dt;
            if (flakTimer > 0f) return;
            flakTimer = 1.5f / turrets;

            // aim at the enemy closest to the colony
            ITarget best = null;
            float by = float.MaxValue;
            foreach (var t in gm.Combat.targets)
            {
                if (!t.IsTargetable) continue;
                if (t.Position.y < by) { by = t.Position.y; best = t; }
            }
            if (best == null) return;
            float[] xs = { -8f, 8f, 0f };
            flakTurret = (flakTurret + 1) % Mathf.Min(3, turrets);
            float x = xs[flakTurret];
            var from = new Vector2(x, gm.Grid.DomeY(x) + 0.2f);
            Vector2 dir = (best.Position - from).normalized;
            if (dir.y < 0.2f) dir = new Vector2(dir.x, 0.2f).normalized;
            gm.Combat.FirePlayer(from, dir * 24f, 1.4f, gm.Database.boltCannon, new Color(0.45f, 1f, 0.6f), 0.9f, false);
            gm.FX.MuzzleFlash(from, new Color(0.5f, 1f, 0.7f), 0.8f);
            gm.Audio.Play(SfxId.ShootPulse, 0.35f, 0.75f);
        }
    }
}
