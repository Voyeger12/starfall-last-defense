using System.Collections;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// HIVE QUEEN – a living carrier. Strength: endless swarms from four brood sacs; the body only takes half
    /// damage while sacs live. Weakness: the sacs – each one destroyed rips 12% off the queen.
    ///   Phase 1: swarm releases, acid rain, aimed spit, brood walls
    ///   Phase 2 (regrowth): the sacs grow back once and spawn faster
    ///   Phase 3 (frenzy): the queen sinks lower, acid never stops
    /// </summary>
    public partial class Boss
    {
        static readonly Vector2[] SacLocal = { new Vector2(-1.79f, -0.22f), new Vector2(-0.9f, -0.72f), new Vector2(0.9f, -0.72f), new Vector2(1.79f, -0.22f) };
        int sacsAlive;

        void HiveOnArrive()
        {
            SpawnSacs();
            GameManager.I.UI.Announce(Loc.T("BURST THE BROOD SACS"), Theme.Accent2, 2f);
        }

        void SpawnSacs()
        {
            var gm = GameManager.I;
            pods.Clear();
            for (int i = 0; i < SacLocal.Length; i++)
            {
                pods.Add(gm.Waves.SpawnSac(this, i, PodHpMult * 0.8f));
                gm.FX.Flash(PodWorld(i), 1.8f, new Color(0.75f, 1f, 0.45f), 0.2f);
            }
            sacsAlive = SacLocal.Length;
            gm.Audio.Play(SfxId.BossCharge, 0.7f, 1.5f);
        }

        void HiveUpdate(float dt)
        {
            if (Defeated || !IsActive || pods.Count == 0) return;
            int alive = PodsAlive();
            if (alive < sacsAlive)
            {
                // every burst sac tears a chunk out of the queen
                var gm = GameManager.I;
                int lost = sacsAlive - alive;
                sacsAlive = alive;
                for (int i = 0; i < lost; i++)
                {
                    gm.FX.Explosion(pos, ExplosionSize.Medium, new Color(0.75f, 1f, 0.45f));
                    float chunk = maxHp * 0.12f;
                    float floor = phase == 1 ? maxHp * 0.5f : phase == 2 ? maxHp * Phase3Threshold : 0f;
                    hp = Mathf.Max(floor + 1f, hp - chunk);
                    flash = 1f;
                }
                gm.Audio.Play(SfxId.BossRoar, 0.6f, 1.4f);
                gm.CamRig.AddTrauma(0.3f);
                if (phase == 1 && hp <= maxHp * 0.5f + 1.5f) { hp = maxHp * 0.5f; invulnerable = true; EnterPhase(2); }
                else if (phase == 2 && hp <= maxHp * Phase3Threshold + 1.5f) EnterPhase(3);
            }
        }

        void HiveOnPhase2()
        {
            KillPods();
            SpawnSacs();
            GameManager.I.UI.Announce(Loc.T("THE BROOD REGROWS"), Theme.Enemy, 1.4f);
        }

        void HiveOnPhase3()
        {
            baseY = 2.6f;
            swayAmp = 6.5f;
            swaySpeed = 0.55f;
        }

        IEnumerator HivePattern(int p, int i)
        {
            if (p == 3)
            {
                switch (i)
                {
                    case 0: return AcidRain(26);
                    case 1: return SwarmRelease(5);
                    default: return Spit(5);
                }
            }
            switch (i)
            {
                case 0: return SwarmRelease(p == 1 ? 3 : 5);
                case 1: return AcidRain(p == 1 ? 16 : 22);
                case 2: return Spit(p == 1 ? 3 : 4);
                default: return BroodWall(p == 1 ? 4 : 6);
            }
        }

        IEnumerator SwarmRelease(int count)
        {
            var gm = GameManager.I;
            yield return Charge(coreGlow, new Color(0.75f, 1f, 0.45f), 0.45f, false);
            for (int i = 0; i < count; i++)
            {
                Vector2 at = World(new Vector2(Random.Range(-1.5f, 1.5f), -0.9f) * scale);
                gm.Waves.SpawnDrone(at);
                yield return Wait(0.18f);
            }
            coreGlow.color = new Color(0.75f, 1f, 0.45f, 0.5f);
            coreGlow.transform.localScale = Vector3.one;
        }

        /// <summary>Slow globs arcing out of the queen that speed up as they fall.</summary>
        IEnumerator AcidRain(int count)
        {
            var gm = GameManager.I;
            gm.Audio.Play(SfxId.Telegraph, 0.7f, 1.3f);
            for (int i = 0; i < count; i++)
            {
                Vector2 m = World(new Vector2(Random.Range(-2f, 2f), -0.6f) * scale);
                Vector2 v = new Vector2(Random.Range(-3.5f, 3.5f), Random.Range(-1.6f, -0.6f));
                var shot = gm.Combat.FireEnemy(m, v * Speed, db.orbMagenta, 0.15f, 1.2f);
                if (shot != null)
                {
                    shot.accel = 3.2f;
                    shot.maxSpeed = 8f;
                }
                if (i % 3 == 0) gm.Audio.Play(SfxId.EnemyShoot, 0.4f, 0.6f);
                yield return Wait(0.09f);
            }
        }

        IEnumerator Spit(int bursts)
        {
            var gm = GameManager.I;
            for (int b = 0; b < bursts; b++)
            {
                Vector2 m = World(MuzzleLocal);
                Vector2 aim = ToPlayer(m);
                for (int k = -2; k <= 2; k++) gm.Combat.FireEnemy(m, Rotate(aim, k * 6f) * 7.5f * Speed, db.orbViolet, 0.15f);
                gm.FX.Flash(m, 1.6f, new Color(0.75f, 1f, 0.45f), 0.1f);
                gm.Audio.Play(SfxId.EnemyHeavy, 0.6f, 1.4f);
                yield return Wait(0.4f / Speed);
            }
        }

        IEnumerator BroodWall(int count)
        {
            var gm = GameManager.I;
            for (int i = 0; i < count; i++)
            {
                Vector2 at = new Vector2(Mathf.Lerp(-Arena.HalfWidth + 2f, Arena.HalfWidth - 2f, (i + 0.5f) / count), Arena.Top + 0.5f);
                gm.Waves.SpawnEscort(db.scout, at);
                yield return Wait(0.12f);
            }
        }
    }
}
