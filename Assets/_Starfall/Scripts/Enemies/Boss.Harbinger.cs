using System.Collections;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// HARBINGER – the mothership. Strength: wide bullet patterns. Weakness: once its armour breaks (phase 2)
    /// the exposed core takes double damage, so aiming pays off.
    ///   Phase 1: fan barrages, turret bursts, drone launches
    ///   Phase 2: spiral storm, sweeping annihilator beams, ring pulses with a moving gap
    ///   Phase 3 (core overload): spiral + turrets at once, faster beams, four ring pulses
    /// </summary>
    public partial class Boss
    {
        IEnumerator HarbingerPattern(int p, int i)
        {
            if (p == 1)
            {
                switch (i)
                {
                    case 0: return FanBarrage();
                    case 1: return TurretBursts();
                    default: return DroneLaunch();
                }
            }
            if (p == 2)
            {
                switch (i)
                {
                    case 0: return SpiralStorm(3.2f, false);
                    case 1: return AnnihilatorBeams();
                    case 2: return RingPulse(3);
                    default: return Random.value < 0.5f ? DroneLaunch() : FanBarrage();
                }
            }
            switch (i)
            {
                case 0: return Overload();
                case 1: return AnnihilatorBeams();
                default: return RingPulse(4);
            }
        }

        IEnumerator FanBarrage()
        {
            var gm = GameManager.I;
            Color c = new Color(1f, 0.3f, 0.8f);
            // warning lines show the outer edges of the fan
            for (int i = 0; i < 2; i++) warnLines[i] = gm.FX.AcquireLine(new Color(1f, 0.3f, 0.8f, 0.5f), 0.1f);
            float t = 0f;
            float dur = 0.75f / Speed;
            gm.Audio.Play(SfxId.BossCharge, 0.8f);
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = t / dur;
                muzzleGlow.color = new Color(c.r, c.g, c.b, k);
                muzzleGlow.transform.localScale = Vector3.one * (0.8f + k * 1.6f);
                Vector2 m = World(MuzzleLocal);
                for (int i = 0; i < 2; i++)
                {
                    Vector2 d = Rotate(Vector2.down, i == 0 ? -58f : 58f);
                    FXManager.PlaceLine(warnLines[i], m, m + d * 12f, 0.08f + 0.08f * k);
                    warnLines[i].color = new Color(1f, 0.3f, 0.8f, 0.2f + 0.5f * k * (Mathf.Repeat(t * 14f, 1f) < 0.5f ? 1f : 0.5f));
                }
                yield return null;
            }
            ClearWarnings();
            int bullets = tier > 1 ? 13 : 11;
            for (int v = 0; v < 3; v++)
            {
                Vector2 m = World(MuzzleLocal);
                float spread = 116f;
                for (int i = 0; i < bullets; i++)
                {
                    float a = -spread * 0.5f + spread * i / (bullets - 1) + (v % 2) * (spread / (bullets - 1) * 0.5f);
                    gm.Combat.FireEnemy(m, Rotate(Vector2.down, a) * 6.2f * Speed, db.orbMagenta, 0.15f);
                }
                gm.FX.Flash(m, 2.5f, c, 0.12f);
                gm.Audio.Play(SfxId.EnemyHeavy, 0.85f);
                gm.CamRig.AddTrauma(0.1f);
                yield return Wait(0.32f / Speed);
            }
            FadeGlow(muzzleGlow);
        }

        IEnumerator TurretBursts()
        {
            var gm = GameManager.I;
            Color c = new Color(1f, 0.45f, 0.3f);
            gm.Audio.Play(SfxId.Telegraph, 0.9f);
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                float k = t / 0.55f;
                foreach (var g in turretGlows)
                {
                    g.color = new Color(c.r, c.g, c.b, k);
                    g.transform.localScale = Vector3.one * (0.5f + k);
                }
                yield return null;
            }
            int shots = tier > 1 ? 10 : 8;
            for (int i = 0; i < shots; i++)
            {
                Vector2 m = World(TurretLocal(i % 2));
                gm.Combat.FireEnemy(m, ToPlayer(m) * 10.5f * Speed, db.boltEnemy, 0.13f, 1.2f, true);
                gm.FX.MuzzleFlash(m, c, 1f);
                gm.Audio.Play(SfxId.EnemyShoot, 0.7f, 0.9f);
                yield return Wait(0.13f);
            }
            foreach (var g in turretGlows) FadeGlow(g);
        }

        IEnumerator DroneLaunch()
        {
            var gm = GameManager.I;
            yield return Charge(coreGlow, new Color(0.9f, 0.4f, 1f), 0.5f, false);
            int n = 3 + tier;
            for (int i = 0; i < n; i++)
            {
                Vector2 bay = World(new Vector2((i % 2 == 0 ? -1f : 1f) * 1.1f, -0.9f) * scale);
                gm.Waves.SpawnDrone(bay);
                gm.FX.Flash(bay, 1.8f, new Color(0.9f, 0.4f, 1f), 0.12f);
                gm.Audio.Play(SfxId.KamikazeDive, 0.5f, 1.4f);
                yield return Wait(0.35f);
            }
            coreGlow.color = new Color(0.9f, 0.3f, 1f, 0.5f);
            coreGlow.transform.localScale = Vector3.one;
        }

        IEnumerator SpiralStorm(float duration, bool withTurrets)
        {
            var gm = GameManager.I;
            yield return Charge(coreGlow, new Color(1f, 0.4f, 0.2f), 0.6f);
            int arms = tier > 1 || phase >= 3 ? 4 : 3;
            float theta = Random.Range(0f, 360f);
            float dirSign = Random.value < 0.5f ? -1f : 1f;
            float t = 0f, shot = 0f, turret = 0.6f;
            int turretShot = 0;
            while (t < duration)
            {
                t += Time.deltaTime;
                shot -= Time.deltaTime;
                if (shot <= 0f)
                {
                    shot = 0.085f / Speed;
                    Vector2 c = World(CoreLocal);
                    for (int a = 0; a < arms; a++)
                    {
                        Vector2 d = Rotate(Vector2.down, theta + a * 360f / arms);
                        gm.Combat.FireEnemy(c + d * 0.8f, d * 4.8f * Speed, db.orbViolet, 0.16f, 0.85f);
                    }
                    theta += 11f * dirSign;
                    gm.Audio.Play(SfxId.EnemyShoot, 0.35f, 0.8f);
                }
                if (withTurrets)
                {
                    turret -= Time.deltaTime;
                    if (turret <= 0f)
                    {
                        turret = 0.5f;
                        Vector2 m = World(TurretLocal(turretShot++ % 2));
                        gm.Combat.FireEnemy(m, ToPlayer(m) * 9f, db.boltEnemy, 0.13f, 1.2f, true);
                        gm.FX.MuzzleFlash(m, new Color(1f, 0.45f, 0.3f), 1f);
                    }
                }
                yield return null;
            }
            coreGlow.color = new Color(1f, 0.35f, 0.15f, 0.8f);
            coreGlow.transform.localScale = Vector3.one * 1.2f;
        }

        IEnumerator Overload()
        {
            GameManager.I.UI.Announce(Loc.T("CORE OVERLOAD"), new Color(1f, 0.35f, 0.3f), 1f);
            yield return SpiralStorm(3.8f, true);
        }

        IEnumerator AnnihilatorBeams()
        {
            var gm = GameManager.I;
            moving = false;
            float startAngle = 38f, endAngle = -18f; // degrees away from straight down, outwards → inwards
            for (int i = 0; i < 2; i++) warnLines[i] = gm.FX.AcquireLine(new Color(1f, 0.2f, 0.35f, 0.5f), 0.1f);
            gm.Audio.Play(SfxId.BossCharge, 1f, 0.8f);
            float t = 0f;
            float warn = phase >= 3 ? 0.95f : 1.15f;
            while (t < warn)
            {
                t += Time.deltaTime;
                float k = t / warn;
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    Vector2 from = World(TurretLocal(i));
                    Vector2 d = Rotate(Vector2.down, -side * startAngle);
                    FXManager.PlaceLine(warnLines[i], from, from + d * 30f, 0.06f + 0.1f * k);
                    warnLines[i].color = new Color(1f, 0.2f, 0.35f, 0.25f + 0.6f * k * (Mathf.Repeat(t * 16f, 1f) < 0.5f ? 1f : 0.4f));
                    turretGlows[i].color = new Color(1f, 0.3f, 0.4f, k);
                    turretGlows[i].transform.localScale = Vector3.one * (0.5f + k * 1.5f);
                }
                yield return null;
            }
            ClearWarnings();
            gm.Audio.Play(SfxId.BossLaser);
            gm.CamRig.AddTrauma(0.35f);
            beamsLive = true;
            foreach (var b in beams) b.enabled = true;
            float sweep = 2.4f / Speed;
            t = 0f;
            while (t < sweep)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / sweep);
                float ang = Mathf.Lerp(startAngle, endAngle, k);
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? -1f : 1f;
                    Vector2 from = World(TurretLocal(i));
                    Vector2 d = Rotate(Vector2.down, -side * ang);
                    SetBeam(i, from, from + d * 30f, gm);
                }
                CheckBeamHit(gm);
                gm.CamRig.AddTrauma(Time.deltaTime * 0.4f);
                yield return null;
            }
            beamsLive = false;
            foreach (var b in beams) b.enabled = false;
            foreach (var g in turretGlows) FadeGlow(g);
            moving = true;
        }

        /// <summary>Places a boss beam and lets it carve into the AEGIS dome where it touches it.</summary>
        void SetBeam(int i, Vector2 from, Vector2 to, GameManager gm, float width = 0.85f)
        {
            beamFrom[i] = from;
            beamTo[i] = to;
            float w = width + Mathf.Sin(Time.time * 45f + i) * 0.08f;
            FXManager.PlaceLine(beams[i], from, to, w);
            Vector2 d = (to - from).normalized;
            if (Mathf.Abs(d.y) > 0.01f)
            {
                float ty = gm.Grid.Y;
                Vector2 hit = from;
                for (int it = 0; it < 3; it++)
                {
                    hit = from + d * ((ty - from.y) / d.y);
                    ty = gm.Grid.DomeY(hit.x);
                }
                if (Mathf.Abs(hit.x) < Arena.HalfWidth) gm.Grid.BeamContact(hit.x, Time.deltaTime);
                if (Random.value < 0.6f) gm.FX.Sparks(hit, 1, new Color(1f, 0.5f, 0.5f), 8f);
            }
        }

        void CheckBeamHit(GameManager gm, float halfWidth = 0.32f)
        {
            var p = gm.Player;
            if (p == null || !p.CanBeHit) return;
            for (int i = 0; i < 2; i++)
            {
                if (!beams[i].enabled) continue;
                if (CombatSystem.SegmentDistance(beamFrom[i], beamTo[i], p.Position) < halfWidth + p.HitRadius)
                {
                    p.TakeHit(p.Position + Vector2.up);
                    return;
                }
            }
        }

        public bool GetBeam(int i, out Vector2 from, out Vector2 to)
        {
            from = beamFrom[i];
            to = beamTo[i];
            return beamsLive && beams[i].enabled;
        }

        IEnumerator RingPulse(int rings)
        {
            var gm = GameManager.I;
            int n = tier > 1 ? 26 : 22;
            for (int r = 0; r < rings; r++)
            {
                yield return Charge(coreGlow, new Color(1f, 0.5f, 0.2f), 0.4f, r == 0);
                Vector2 c = World(CoreLocal);
                // a gap of 3 bullets: first ring opens towards the player, the others shift → forces movement
                Vector2 tp = ToPlayer(c);
                float playerAngle = Vector2.SignedAngle(Vector2.down, tp);
                float gapCenter = playerAngle + (r == 0 ? 0f : (r % 2 == 1 ? 32f : -32f));
                for (int i = 0; i < n; i++)
                {
                    float a = i * 360f / n;
                    if (Mathf.Abs(Mathf.DeltaAngle(a, gapCenter)) < 360f / n * 1.6f) continue;
                    gm.Combat.FireEnemy(c, Rotate(Vector2.down, a) * 5.2f * Speed, db.orbOrange, 0.14f, 1.1f);
                }
                gm.FX.Shockwave(c, 4f, new Color(1f, 0.5f, 0.2f), 0.3f);
                gm.Audio.Play(SfxId.EnemyHeavy, 0.9f, 0.9f);
                yield return Wait(0.45f / Speed);
            }
            coreGlow.color = new Color(1f, 0.35f, 0.15f, 0.8f);
            coreGlow.transform.localScale = Vector3.one * 1.2f;
        }
    }
}
