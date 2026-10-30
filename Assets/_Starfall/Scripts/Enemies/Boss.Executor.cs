using System.Collections;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// EXECUTOR – agile duelist. Strength: precise, devastating lances aimed at the player. Weakness: after every
    /// lance its heat vents open and the whole hull takes double damage for a short window.
    ///   Phase 1: single lance, shotgun bursts, seeker drones; dashes to a new position between attacks
    ///   Phase 2: twin lances (current and predicted position), bursts get wider
    ///   Phase 3 (final verdict): sweeping lance across the arena – dash through it (the dash makes you immune)
    /// </summary>
    public partial class Boss
    {
        bool vented;
        float ventTimer;
        bool ventHint;
        float dashTimer;
        Vector2 dashFrom, dashTo;

        void ExecutorUpdate(float dt)
        {
            var gm = GameManager.I;
            if (ventTimer > 0f)
            {
                ventTimer -= dt;
                vented = ventTimer > 0f;
                coreGlow.color = new Color(1f, 0.7f, 0.25f, 0.6f + 0.35f * Mathf.Sin(Time.time * 18f));
                coreGlow.transform.localScale = Vector3.one * (2.2f + 0.2f * Mathf.Sin(Time.time * 12f));
                if (Random.value < 0.5f) gm.FX.Embers(World(CoreLocal) + Random.insideUnitCircle * 1.5f * scale, 1, new Color(1f, 0.7f, 0.3f), 3f, 0.2f);
                if (!vented)
                {
                    coreGlow.color = new Color(0.9f, 0.3f, 1f, 0.5f);
                    coreGlow.transform.localScale = Vector3.one;
                }
            }
            if (dashTimer > 0f)
            {
                dashTimer -= dt;
                float k = 1f - Mathf.Clamp01(dashTimer / 0.4f);
                pos = Vector2.Lerp(dashFrom, dashTo, k * k * (3f - 2f * k));
                if (Random.value < 0.6f) gm.FX.Afterimage(hull.sprite, transform.position, Quaternion.identity, hull.transform.lossyScale, new Color(1f, 0.4f, 0.6f, 0.5f), 0.25f);
            }
        }

        IEnumerator ExecutorPattern(int p, int i)
        {
            if (p == 3)
            {
                switch (i)
                {
                    case 0: return LanceSweep();
                    case 1: return Lance(2);
                    default: return ShotgunBursts(4);
                }
            }
            switch (i)
            {
                case 0: return Lance(p == 1 ? 1 : 2);
                case 1: return ShotgunBursts(p == 1 ? 3 : 4);
                case 2: return ExecutorDash();
                default: return SeekerDrones();
            }
        }

        IEnumerator ExecutorDash()
        {
            var gm = GameManager.I;
            float px = PlayerX;
            float x = Mathf.Clamp(px + (Random.value < 0.5f ? -1f : 1f) * Random.Range(3f, 7f), -Arena.HalfWidth + 3f, Arena.HalfWidth - 3f);
            dashFrom = pos;
            dashTo = new Vector2(x, baseY + Random.Range(-0.4f, 0.6f));
            dashTimer = 0.4f;
            gm.Audio.Play(SfxId.Dash, 0.8f, 0.6f);
            yield return Wait(0.5f);
            // a quick aimed burst right after repositioning
            for (int s = -1; s <= 1; s++)
            {
                Vector2 m = World(MuzzleLocal);
                gm.Combat.FireEnemy(m, Rotate(ToPlayer(m), s * 9f) * 9f * Speed, db.boltEnemy, 0.13f, 1.2f, true);
            }
            gm.Audio.Play(SfxId.EnemyShoot, 0.7f, 1.1f);
        }

        IEnumerator ShotgunBursts(int bursts)
        {
            var gm = GameManager.I;
            yield return Charge(muzzleGlow, new Color(1f, 0.4f, 0.5f), 0.45f);
            int pellets = phase >= 2 ? 9 : 7;
            for (int b = 0; b < bursts; b++)
            {
                Vector2 m = World(MuzzleLocal);
                Vector2 aim = ToPlayer(m);
                for (int i = 0; i < pellets; i++)
                {
                    float a = (i - (pellets - 1) * 0.5f) * 7f;
                    gm.Combat.FireEnemy(m, Rotate(aim, a) * Random.Range(7.5f, 9f) * Speed, db.orbOrange, 0.13f);
                }
                gm.FX.Flash(m, 2f, new Color(1f, 0.5f, 0.4f), 0.1f);
                gm.Audio.Play(SfxId.EnemyHeavy, 0.7f, 1.2f);
                yield return Wait(0.42f / Speed);
            }
            FadeGlow(muzzleGlow);
        }

        IEnumerator SeekerDrones()
        {
            var gm = GameManager.I;
            for (int i = 0; i < 2 + tier; i++)
            {
                Vector2 bay = World(new Vector2(i % 2 == 0 ? -1.6f : 1.6f, -0.6f) * scale);
                gm.Waves.SpawnDrone(bay);
                gm.FX.Flash(bay, 1.5f, new Color(1f, 0.4f, 0.6f), 0.1f);
                yield return Wait(0.3f);
            }
        }

        /// <summary>Telegraphed vertical lance at the player's position (and a predicted one in phase 2).</summary>
        IEnumerator Lance(int count)
        {
            var gm = GameManager.I;
            moving = false;
            var player = gm.Player;
            float px = PlayerX;
            float vx = player != null ? player.Velocity.x : 0f;
            float[] xs = new float[2];
            xs[0] = px;
            xs[1] = Mathf.Clamp(px + (Mathf.Abs(vx) > 1f ? Mathf.Sign(vx) : (px > 0f ? -1f : 1f)) * 3.2f, -Arena.HalfWidth + 0.8f, Arena.HalfWidth - 0.8f);
            float warn = phase >= 2 ? 1.0f : 1.2f;
            for (int i = 0; i < count * 2; i++) warnLines[i] = gm.FX.AcquireLine(new Color(1f, 0.25f, 0.3f, 0.5f), 0.08f);
            gm.Audio.Play(SfxId.BossCharge, 1f, 1.1f);
            float t = 0f;
            float top = Arena.Top + 1f, bottom = gm.Grid.Y - 0.6f;
            while (t < warn)
            {
                t += Time.deltaTime;
                float k = t / warn;
                float half = Mathf.Lerp(1.1f, 0.6f, k);
                for (int c = 0; c < count; c++)
                {
                    for (int e = 0; e < 2; e++)
                    {
                        var l = warnLines[c * 2 + e];
                        if (l == null) continue;
                        float x = xs[c] + (e == 0 ? -half : half);
                        FXManager.PlaceLine(l, new Vector2(x, top), new Vector2(x, bottom), 0.05f + 0.06f * k);
                        l.color = new Color(1f, 0.25f, 0.3f, (0.2f + 0.6f * k) * (Mathf.Repeat(t * 14f, 1f) < 0.5f ? 1f : 0.45f));
                    }
                }
                muzzleGlow.color = new Color(1f, 0.3f, 0.35f, k);
                muzzleGlow.transform.localScale = Vector3.one * (0.8f + k * 1.8f);
                yield return null;
            }
            ClearWarnings();
            gm.Audio.Play(SfxId.BossLaser, 1f, 1.2f);
            gm.CamRig.AddTrauma(0.4f);
            beamsLive = true;
            for (int c = 0; c < count; c++) beams[c].enabled = true;
            t = 0f;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                for (int c = 0; c < count; c++) SetBeam(c, new Vector2(xs[c], top), new Vector2(xs[c], bottom - 1f), gm, 1.1f);
                CheckBeamHit(gm, 0.55f);
                yield return null;
            }
            beamsLive = false;
            foreach (var b in beams) b.enabled = false;
            FadeGlow(muzzleGlow);
            // heat vent: the punish window
            ventTimer = phase >= 3 ? 1.8f : 2.4f;
            vented = true;
            gm.Audio.Play(SfxId.ShieldDown, 0.8f, 0.6f);
            if (!ventHint)
            {
                ventHint = true;
                gm.UI.Announce(Loc.T("WEAK POINT EXPOSED"), Theme.Accent2, 1.4f);
            }
            yield return Wait(ventTimer);
            moving = true;
        }

        /// <summary>Phase 3: a lance that sweeps across the whole arena. Only a dash gets you through it.</summary>
        IEnumerator LanceSweep()
        {
            var gm = GameManager.I;
            bool leftToRight = PlayerX > 0f;
            float x0 = leftToRight ? -Arena.HalfWidth - 1f : Arena.HalfWidth + 1f;
            float x1 = -x0;
            float top = Arena.Top + 1f, bottom = gm.Grid.Y - 0.6f;
            warnLines[0] = gm.FX.AcquireLine(new Color(1f, 0.25f, 0.3f, 0.5f), 0.1f);
            gm.UI.Announce(Loc.T("DASH THROUGH!") + "  [" + GameInput.KeyName(Bind.Dash) + "]", Theme.Danger, 1.6f);
            gm.Audio.Play(SfxId.BossCharge, 1f, 0.9f);
            float t = 0f;
            while (t < 1.3f)
            {
                t += Time.deltaTime;
                FXManager.PlaceLine(warnLines[0], new Vector2(x0, top), new Vector2(x0, bottom), 0.12f + 0.2f * t);
                warnLines[0].color = new Color(1f, 0.25f, 0.3f, 0.3f + 0.5f * (Mathf.Repeat(t * 12f, 1f) < 0.5f ? 1f : 0.4f));
                yield return null;
            }
            ClearWarnings();
            gm.Audio.Play(SfxId.BossLaser);
            beamsLive = true;
            beams[0].enabled = true;
            t = 0f;
            float dur = 2.6f / Speed;
            while (t < dur)
            {
                t += Time.deltaTime;
                float x = Mathf.Lerp(x0, x1, Mathf.SmoothStep(0f, 1f, t / dur));
                SetBeam(0, new Vector2(x, top), new Vector2(x, bottom - 1f), gm, 1.0f);
                CheckBeamHit(gm, 0.5f);
                gm.CamRig.AddTrauma(Time.deltaTime * 0.5f);
                yield return null;
            }
            beamsLive = false;
            beams[0].enabled = false;
            ventTimer = 2.2f;
            vented = true;
            yield return Wait(2.2f);
        }
    }
}
