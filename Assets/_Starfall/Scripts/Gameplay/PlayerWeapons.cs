using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public enum WeaponMode { Pulse, Spread, Laser }

    /// <summary>Weapon logic: Pulse Cannon, Spread Shot, Laser Beam plus Overdrive, Shield and Nova power-ups.</summary>
    public class PlayerWeapons : MonoBehaviour
    {
        public SpriteRenderer beam;
        public SpriteRenderer beamMuzzle;

        static readonly Color PulseColor = new Color(0.3f, 0.9f, 1f);
        static readonly Color SpreadColor = new Color(0.75f, 0.5f, 1f);
        static readonly Color OverdriveColor = new Color(1f, 0.65f, 0.25f);

        GameDatabase db;
        WeaponTuning w;
        PlayerShip ship;

        float fireTimer;
        bool muzzleToggle;
        float beamFxTimer;
        float missileTimer;
        float droneTimer;
        float droneAngle;
        int needleCount;
        int slugCount;
        float barrageTimer = 3.5f;
        readonly List<SpriteRenderer> drones = new List<SpriteRenderer>();
        readonly List<Vector2> beamHits = new List<Vector2>(16);

        UpgradeSystem Up => GameManager.I.Upgrades;
        float DamageMult => (ship.Ship != null ? ship.Ship.damage : 1f) * Up.DamageMult;
        float IntervalMult => (ship.Ship != null ? 1f / ship.Ship.fireRate : 1f) * Up.FireIntervalMult;

        public WeaponMode Mode { get; private set; }
        public float WeaponTimer { get; private set; }
        public int SpreadLevel { get; private set; }
        public float OverdriveTimer { get; private set; }
        public int ShieldHits { get; private set; }
        public float ShieldTimer { get; private set; }
        public bool OverdriveActive => OverdriveTimer > 0f;
        public bool ShieldActive => ShieldHits > 0 && ShieldTimer > 0f;
        public bool BeamFiring { get; private set; }

        public float Weapon01 => Mode == WeaponMode.Pulse ? 0f : WeaponTimer / ((Mode == WeaponMode.Spread ? w.spreadDuration : w.laserDuration) * GameManager.I.Upgrades.PowerDurationMult);
        public float Overdrive01 => Mathf.Clamp01(OverdriveTimer / (w.overdriveDuration * GameManager.I.Upgrades.PowerDurationMult));
        public float ShieldTime01 => Mathf.Clamp01(ShieldTimer / (w.shieldDuration * GameManager.I.Upgrades.PowerDurationMult));

        public void Init(GameDatabase database, PlayerShip owner)
        {
            db = database;
            w = db.weapons;
            ship = owner;
            ResetAll();
        }

        public void ResetAll()
        {
            Mode = WeaponMode.Pulse;
            WeaponTimer = 0f;
            SpreadLevel = 0;
            OverdriveTimer = 0f;
            ShieldHits = 0;
            ShieldTimer = 0f;
            fireTimer = 0f;
            missileTimer = 1f;
            SetBeam(false);
            foreach (var d in drones) d.enabled = false;
        }

        public void GrantShield()
        {
            ShieldHits = w.shieldHits;
            ShieldTimer = w.shieldDuration;
        }

        /// <summary>BASTION card: a small shield at the start of every wave.</summary>
        public void GrantShieldHits(int hits, float seconds)
        {
            if (ShieldActive) return;
            ShieldHits = hits;
            ShieldTimer = seconds;
        }

        public void GrantOverdrive(float seconds)
        {
            OverdriveTimer = Mathf.Max(OverdriveTimer, seconds);
        }

        void UpdateSupport(float dt, Vector2 p)
        {
            var gm = GameManager.I;
            int missiles = Up.Missiles + (ship.Ship != null && ship.Ship.innateMissiles ? 1 : 0) + (Up.BroadsideBarrage ? 1 : 0);
            if (missiles > 0)
            {
                missileTimer -= dt;
                if (missileTimer <= 0f)
                {
                    missileTimer = Mathf.Max(0.9f, 2.4f - 0.45f * missiles);
                    for (int i = 0; i < missiles; i++)
                    {
                        float side = i % 2 == 0 ? -1f : 1f;
                        gm.Combat.FireMissile(p + new Vector2(0.5f * side, 0.2f), new Vector2(side * 5f, 7f), 2.5f * DamageMult);
                    }
                    gm.Audio.Play(SfxId.ShootSpread, 0.35f, 1.5f);
                }
            }

            // LEVIATHAN card: periodic broadside barrage
            if (Up.BroadsideBarrage)
            {
                barrageTimer -= dt;
                if (barrageTimer <= 0f)
                {
                    barrageTimer = 3.5f;
                    var prof = ShipArsenal.Profile(ShipWeapon.Broadside);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = -30f + i * 10f;
                        var pr = gm.Combat.FirePlayer(p + new Vector2(0f, 0.4f), Rotate(Vector2.up, a) * prof.speed, prof.damage * DamageMult, ShipArsenal.Sprite(ShipWeapon.Broadside, db), prof.color, prof.scale, false);
                        pr.align = true;
                        pr.Orient();
                    }
                    gm.Audio.Play(SfxId.ShootSpread, 0.7f, 0.7f);
                    ship.Recoil(0.12f);
                }
            }

            int count = Up.Drones;
            while (drones.Count < count) drones.Add(MakeDrone());
            droneAngle += dt * 140f;
            droneTimer -= dt;
            bool fire = droneTimer <= 0f;
            if (fire) droneTimer = 0.45f * IntervalMult;
            for (int i = 0; i < drones.Count; i++)
            {
                var d = drones[i];
                d.enabled = i < count;
                if (!d.enabled) continue;
                float a = (droneAngle + i * 180f) * Mathf.Deg2Rad;
                Vector2 dp = p + new Vector2(Mathf.Cos(a) * 1.25f, 0.35f + Mathf.Sin(a) * 0.45f);
                d.transform.position = dp;
                if (fire)
                {
                    gm.Combat.FirePlayer(dp + Vector2.up * 0.3f, Vector2.up * 24f, 0.7f * DamageMult, db.boltPlayer, new Color(0.4f, 1f, 0.9f), 0.7f, false);
                    gm.FX.MuzzleFlash(dp + Vector2.up * 0.3f, new Color(0.4f, 1f, 0.9f), 0.4f);
                }
            }
        }

        SpriteRenderer MakeDrone()
        {
            var go = new GameObject("Drone");
            go.transform.SetParent(transform.parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = db.lifeIcon;
            sr.sharedMaterial = db.spriteAlpha;
            sr.sortingOrder = 10;
            sr.color = new Color(0.5f, 1f, 0.9f);
            go.transform.localScale = Vector3.one * 0.42f;
            return sr;
        }

        void SetBeam(bool on)
        {
            if (BeamFiring == on && beam.enabled == on) return;
            BeamFiring = on;
            beam.enabled = on;
            beamMuzzle.enabled = on;
            if (GameManager.I != null && GameManager.I.Audio != null) GameManager.I.Audio.SetLaser(on);
        }

        public void Tick(float dt, bool fire)
        {
            var gm = GameManager.I;
            if (WeaponTimer > 0f)
            {
                WeaponTimer -= dt;
                if (WeaponTimer <= 0f)
                {
                    Mode = WeaponMode.Pulse;
                    SpreadLevel = 0;
                    gm.Audio.Play(SfxId.ShieldDown, 0.5f, 1.3f);
                }
            }
            if (OverdriveTimer > 0f) OverdriveTimer -= dt;
            if (ShieldTimer > 0f)
            {
                ShieldTimer -= dt;
                if (ShieldTimer <= 0f && ShieldHits > 0)
                {
                    ShieldHits = 0;
                    gm.Audio.Play(SfxId.ShieldDown);
                }
            }

            fireTimer -= dt;
            Vector2 p = transform.position;
            UpdateSupport(dt, p);
            float rate = (OverdriveActive ? w.overdriveFireMultiplier : 1f) * IntervalMult;

            if (Mode == WeaponMode.Laser)
            {
                SetBeam(fire);
                if (fire) UpdateBeam(dt, p);
                return;
            }
            SetBeam(false);
            if (!fire || fireTimer > 0f) return;

            if (Mode == WeaponMode.Pulse)
            {
                FireHullWeapon(gm, p, rate);
            }
            else
            {
                fireTimer += w.spreadInterval * rate;
                if (fireTimer < -0.05f) fireTimer = 0f;
                int count = 1 + 2 * Mathf.Clamp(SpreadLevel, 1, 3);
                float step = count >= 7 ? 8f : 10f;
                Vector2 mp = p + new Vector2(0f, 0.75f);
                Color c = OverdriveActive ? OverdriveColor : SpreadColor;
                for (int i = 0; i < count; i++)
                {
                    float a = (i - (count - 1) * 0.5f) * step;
                    gm.Combat.FirePlayer(mp, Rotate(Vector2.up, a) * w.spreadSpeed, w.spreadDamage * DamageMult, db.boltSpread, c);
                }
                gm.FX.MuzzleFlash(mp, c, 1.0f);
                gm.Audio.Play(SfxId.ShootSpread, 0.55f);
                ship.Recoil(0.08f);
            }
        }

        void UpdateBeam(float dt, Vector2 p)
        {
            var gm = GameManager.I;
            float half = w.laserWidth * (OverdriveActive ? 1.35f : 1f);
            float y0 = p.y + 0.75f;
            float top = Arena.Top + 1f;
            float t = Time.time;
            float wob = 1f + Mathf.Sin(t * 50f) * 0.08f + Mathf.PerlinNoise(t * 30f, 0f) * 0.1f;

            beam.transform.position = new Vector3(p.x, (y0 + top) * 0.5f, 0f);
            beam.transform.localScale = new Vector3(half * 2.6f * wob, top - y0, 1f);
            beam.color = OverdriveActive ? new Color(1f, 0.8f, 0.6f) : Color.white;
            beamMuzzle.transform.position = new Vector3(p.x, y0, 0f);
            beamMuzzle.transform.localScale = Vector3.one * (1.3f + Mathf.Sin(t * 40f) * 0.15f);

            beamHits.Clear();
            float dps = w.laserDps * (OverdriveActive ? 1.5f : 1f) * DamageMult;
            gm.Combat.BeamDamage(p.x, half, y0, dps * dt, beamHits);

            beamFxTimer -= dt;
            if (beamFxTimer <= 0f)
            {
                beamFxTimer = 0.05f;
                Color c = OverdriveActive ? OverdriveColor : PulseColor;
                foreach (var h in beamHits) gm.FX.Hit(h, c, Vector2.down + Random.insideUnitCircle, 0.7f);
                gm.FX.Embers(new Vector2(p.x, y0 + Random.Range(0.5f, 8f)), 1, c, 1.5f, half);
                gm.Score.Stats.shotsFired++;
                if (beamHits.Count > 0) gm.Score.Stats.shotsHit++;
            }
            ship.Recoil(0.04f);
        }

        /// <summary>The hull's own primary weapon (see <see cref="ShipArsenal"/>).</summary>
        void FireHullWeapon(GameManager gm, Vector2 p, float rate)
        {
            var hull = ship.Ship;
            var weapon = hull != null ? hull.weapon : ShipWeapon.TwinPulse;
            var prof = ShipArsenal.Profile(weapon);
            var sprite = ShipArsenal.Sprite(weapon, db);
            fireTimer += prof.interval * rate;
            if (fireTimer < -0.05f) fireTimer = 0f;
            bool od = OverdriveActive;
            Color c = od ? OverdriveColor : prof.color;
            float dmg = prof.damage * DamageMult;
            if (weapon == ShipWeapon.TwinPulse && Up.TwinLink) dmg *= 0.75f;
            if (weapon == ShipWeapon.Rail && Up.PhaseRail) dmg *= 1.25f;
            if (weapon == ShipWeapon.TriCannon && Up.ScatterShells) dmg *= 0.85f;
            float nose = ship.NoseY;
            float side = prof.muzzleX * ship.ShipWidth;

            void Shot(Vector2 at, float angle)
            {
                var pr = gm.Combat.FirePlayer(at, Rotate(Vector2.up, angle) * prof.speed, dmg, sprite, c, prof.scale);
                pr.pierce += prof.pierce + (weapon == ShipWeapon.Rail && Up.PhaseRail ? 2 : 0);
                pr.splash = prof.splash * (weapon == ShipWeapon.HeavyShell && Up.ClusterShells ? 1.5f : 1f);
                pr.cluster = weapon == ShipWeapon.HeavyShell && Up.ClusterShells;
                pr.seek = Up.Level(UpgradeId.HeatSeekers) > 0;
                gm.FX.MuzzleFlash(at, c, 0.5f + prof.scale * 0.3f);
            }

            int slug = Up.Level(UpgradeId.HeavySlug);
            if (slug > 0 && ++slugCount >= 5)
            {
                // card Heavy Slug: every fifth volley adds a slow, piercing slug
                slugCount = 0;
                var s = gm.Combat.FirePlayer(p + new Vector2(0f, nose), Vector2.up * 15f, Mathf.Max(3f, prof.damage * 3f) * (1f + 0.5f * (slug - 1)) * DamageMult, db.shellHeavy != null ? db.shellHeavy : sprite, new Color(1f, 0.75f, 0.4f), 1.4f, false);
                s.pierce = 3;
                s.radius = 0.3f;
                gm.Audio.Play(SfxId.EnemyHeavy, 0.4f, 1.6f);
                ship.Recoil(0.08f);
            }

            switch (weapon)
            {
                case ShipWeapon.TwinPulse:
                case ShipWeapon.Needle:
                    if (od)
                    {
                        for (int s = -1; s <= 1; s += 2) Shot(p + new Vector2(side * s, nose), -2.5f * s);
                    }
                    else if (weapon == ShipWeapon.TwinPulse && Up.TwinLink)
                    {
                        // AEGIS-7 card: both guns fire every volley
                        for (int s = -1; s <= 1; s += 2) Shot(p + new Vector2(side * s, nose), 0f);
                    }
                    else
                    {
                        muzzleToggle = !muzzleToggle;
                        Shot(p + new Vector2(muzzleToggle ? side : -side, nose), 0f);
                    }
                    if (weapon == ShipWeapon.Needle && Up.NeedleStorm && ++needleCount >= 20)
                    {
                        // VALKYRIE card: every 20th needle releases a fan
                        needleCount = 0;
                        for (int k = -2; k <= 2; k++) Shot(p + new Vector2(0f, nose), k * 8f);
                    }
                    gm.Audio.Play(SfxId.ShootPulse, weapon == ShipWeapon.Needle ? 0.4f : 0.55f, weapon == ShipWeapon.Needle ? 1.35f : 1f);
                    ship.Recoil(0.04f);
                    break;
                case ShipWeapon.Rail:
                    Shot(p + new Vector2(0f, nose), 0f);
                    if (od) { Shot(p + new Vector2(-0.3f, nose * 0.8f), 3f); Shot(p + new Vector2(0.3f, nose * 0.8f), -3f); }
                    gm.Audio.Play(SfxId.ShootSpread, 0.6f, 0.7f);
                    gm.Audio.Play(SfxId.ShootPulse, 0.4f, 1.6f);
                    ship.Recoil(0.1f);
                    break;
                case ShipWeapon.TriCannon:
                    Shot(p + new Vector2(-side, nose * 0.4f), od ? 4f : 0f);
                    Shot(p + new Vector2(0f, nose), 0f);
                    Shot(p + new Vector2(side, nose * 0.4f), od ? -4f : 0f);
                    if (Up.ScatterShells)
                    {
                        // KODIAK card: two extra outward shells
                        Shot(p + new Vector2(-side, nose * 0.4f), 7f);
                        Shot(p + new Vector2(side, nose * 0.4f), -7f);
                    }
                    gm.Audio.Play(SfxId.ShootSpread, 0.55f, 0.9f);
                    ship.Recoil(0.07f);
                    break;
                case ShipWeapon.HeavyShell:
                    Shot(p + new Vector2(0f, nose), 0f);
                    if (od) Shot(p + new Vector2(0f, nose * 0.6f), 0f);
                    gm.Audio.Play(SfxId.ShootSpread, 0.75f, 0.55f);
                    gm.CamRig.Kick(new Vector2(0f, -0.04f));
                    ship.Recoil(0.14f);
                    break;
                case ShipWeapon.Broadside:
                    for (int s = -1; s <= 1; s += 2) Shot(p + new Vector2(side * s, nose * 0.7f), -prof.angle * s);
                    if (od) Shot(p + new Vector2(0f, nose), 0f);
                    gm.Audio.Play(SfxId.ShootSpread, 0.65f, 0.8f);
                    ship.Recoil(0.09f);
                    break;
            }
        }

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        public void AbsorbShieldHit()
        {
            ShieldHits = Mathf.Max(0, ShieldHits - 1);
            if (ShieldHits == 0)
            {
                ShieldTimer = 0f;
                GameManager.I.Audio.Play(SfxId.ShieldDown);
                GameManager.I.FX.Shockwave(transform.position, 4f, new Color(0.5f, 1f, 0.9f), 0.4f);
            }
        }

        public void Collect(PowerUpType type, Vector2 at)
        {
            var gm = GameManager.I;
            var vis = db.GetPowerUp(type);
            Color c = vis != null ? vis.color : Color.white;
            string label = Loc.T(vis != null ? vis.label : type.ToString());
            float dur = Up.PowerDurationMult * (ship.Ship != null ? ship.Ship.powerDuration : 1f);

            switch (type)
            {
                case PowerUpType.Spread:
                    if (Mode == WeaponMode.Spread) SpreadLevel = Mathf.Min(3, SpreadLevel + 1);
                    else { Mode = WeaponMode.Spread; SpreadLevel = 1; }
                    WeaponTimer = w.spreadDuration * dur;
                    if (SpreadLevel > 1) label += " " + Loc.T("LV") + SpreadLevel;
                    gm.Audio.Play(SfxId.PowerUp);
                    break;
                case PowerUpType.Laser:
                    Mode = WeaponMode.Laser;
                    SpreadLevel = 0;
                    WeaponTimer = Mathf.Max(WeaponTimer, 0f) + w.laserDuration * dur;
                    WeaponTimer = Mathf.Min(WeaponTimer, w.laserDuration * 1.5f * dur);
                    gm.Audio.Play(SfxId.PowerUp);
                    break;
                case PowerUpType.Overdrive:
                    OverdriveTimer = w.overdriveDuration * dur;
                    gm.Audio.Play(SfxId.Overdrive);
                    gm.Post.Chroma(0.4f);
                    break;
                case PowerUpType.Shield:
                    ShieldHits = w.shieldHits + (Up.BulwarkField ? 2 : 0);
                    ShieldTimer = w.shieldDuration * dur;
                    gm.Audio.Play(SfxId.ShieldUp);
                    break;
                case PowerUpType.Repair:
                    gm.Audio.Play(SfxId.Repair);
                    break;
                case PowerUpType.Nova:
                    Nova();
                    break;
                case PowerUpType.GridCell:
                    gm.Grid.RepairSegments(gm.Grid.MaxSegmentHp);
                    gm.Grid.RepairCity(5f);
                    gm.Audio.Play(SfxId.ShieldUp);
                    label = Loc.T("GRID RESTORED");
                    break;
            }

            gm.FX.Shockwave(at, 3.5f, c, 0.35f);
            gm.FX.Sparks(at, 16, Color.Lerp(c, Color.white, 0.5f), 8f);
            gm.FX.Flash(at, 2.5f, c, 0.2f);
            gm.Post.Bloom(0.35f);
            gm.UI.Announce(label, c, 1.0f);
            gm.Score.Add(150);
        }

        void Nova()
        {
            var gm = GameManager.I;
            Vector2 p = transform.position;
            gm.Audio.Play(SfxId.Nova);
            gm.Combat.ClearEnemyShots(true);
            gm.Combat.DamageAll(w.novaDamage);
            gm.FX.Shockwave(p, 40f, new Color(1f, 0.95f, 0.6f), 0.9f);
            gm.FX.Shockwave(p, 26f, new Color(1f, 0.6f, 0.3f), 0.7f);
            gm.FX.Flash(p, 10f, Color.white, 0.4f);
            gm.UI.FlashScreen(new Color(1f, 0.95f, 0.8f), 0.55f, 0.5f);
            gm.CamRig.AddTrauma(0.7f);
            gm.Post.Lens(1f);
            gm.Post.Bloom(1f);
            gm.TimeCtl.HitStop(0.1f);
        }
    }
}
