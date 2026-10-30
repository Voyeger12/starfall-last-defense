using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// MATRIARCH – shielded carrier. Strength: an impenetrable barrier while any generator pod is alive.
    /// Weakness: the pods. Destroying all of them drops the barrier for a damage window, then they regrow.
    ///   Phase 1: mine fields, bullet curtains with gaps, escort dives, turret volleys
    ///   Phase 2: pods return faster, ring pulses join the rotation, windows get shorter
    ///   Phase 3 (last brood): no more pods – barrier gone for good, but mines and curtains rain down
    /// </summary>
    public partial class Boss
    {
        static readonly Vector2[] PodLocalBase = { new Vector2(-2.4f, -1.3f), new Vector2(0f, -1.58f), new Vector2(2.4f, -1.3f) };

        bool shielded;
        float bubbleFlash;
        float windowTimer;
        float podRespawnTimer;
        readonly List<Enemy> pods = new List<Enemy>(3);

        public Vector2 PodWorld(int i)
        {
            var local = type == BossType.Hive ? SacLocal
                : type == BossType.Mothership ? (motherStage >= 2 ? MotherGateLocal : MotherGenLocal) : PodLocalBase;
            return pos + local[Mathf.Clamp(i, 0, local.Length - 1)] * scale + new Vector2(0f, Mathf.Sin(Time.time * 2f + i) * 0.08f);
        }

        float PodHpMult => (1f + (tier - 1) * 0.6f) * WaveScaling.BossHpMult(GameManager.I.Waves.ThreatWave) * Progression.Difficulty.enemyHp;

        void MatriarchOnArrive()
        {
            SpawnPods();
            GameManager.I.UI.Announce(Loc.T("DESTROY THE GENERATORS"), Theme.Accent2, 2.2f);
            hintShown = true;
        }

        void MatriarchOnPhase2()
        {
            KillPods();
            SpawnPods();
        }

        void MatriarchOnPhase3()
        {
            KillPods();
            shielded = false;
            windowTimer = 0f;
            podRespawnTimer = 0f;
        }

        void SpawnPods()
        {
            var gm = GameManager.I;
            pods.Clear();
            for (int i = 0; i < PodLocalBase.Length; i++)
            {
                var e = gm.Waves.SpawnGenerator(this, i, PodHpMult);
                pods.Add(e);
                gm.FX.Flash(PodWorld(i), 2f, new Color(1f, 0.5f, 0.9f), 0.2f);
            }
            shielded = true;
            bubbleFlash = 1f;
            gm.Audio.Play(SfxId.ShieldUp, 0.7f, 0.7f);
        }

        void KillPods()
        {
            foreach (var p in pods) if (p != null && p.Alive) p.Die(false);
            pods.Clear();
        }

        int PodsAlive()
        {
            int n = 0;
            foreach (var p in pods) if (p != null && p.Alive && (p.Kind == EnemyKind.Generator || p.Kind == EnemyKind.Sac)) n++;
            return n;
        }

        void MatriarchUpdate(float dt)
        {
            var gm = GameManager.I;
            if (Defeated || !IsActive) return;
            if (shielded && phase < 3 && PodsAlive() == 0 && !invulnerable)
            {
                // barrier collapses – damage window
                shielded = false;
                windowTimer = phase == 1 ? 10f : 8f;
                gm.FX.Shockwave(pos, 9f * scale, new Color(1f, 0.5f, 0.9f), 0.5f);
                gm.Audio.Play(SfxId.ShieldDown, 1f, 0.7f);
                gm.UI.Announce(Loc.T("SHIELD DOWN"), Theme.Accent2, 1.4f);
                gm.CamRig.AddTrauma(0.3f);
            }
            if (!shielded && phase < 3 && windowTimer > 0f)
            {
                windowTimer -= dt;
                if (windowTimer <= 0f) podRespawnTimer = 1.5f;
            }
            if (podRespawnTimer > 0f)
            {
                podRespawnTimer -= dt;
                if (Random.value < 0.3f) gm.FX.Embers(PodWorld(Random.Range(0, 3)), 1, new Color(1f, 0.5f, 0.9f), -2f, 0.3f);
                if (podRespawnTimer <= 0f && phase < 3)
                {
                    SpawnPods();
                    gm.UI.Announce(Loc.T("SHIELD RESTORED"), Theme.Enemy, 1.2f);
                }
            }
        }

        void UpdateBubble(float dt)
        {
            bubbleFlash = Mathf.MoveTowards(bubbleFlash, 0f, dt * 3f);
            bubble.enabled = shielded && IsActive;
            if (!bubble.enabled) return;
            float size = 7.4f * scale / Mathf.Max(0.01f, bubble.sprite != null ? bubble.sprite.bounds.size.x : 1f);
            bubble.transform.localScale = new Vector3(size, size * 0.62f, 1f);
            bubble.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            bubble.color = new Color(0.84f, 0.36f, 0.69f, 0.1f + 0.03f * Mathf.Sin(Time.time * 3f) + bubbleFlash * 0.22f);
        }

        IEnumerator MatriarchPattern(int p, int i)
        {
            if (p == 3)
            {
                switch (i)
                {
                    case 0: return MineField(7);
                    case 1: return Curtain(2);
                    default: return EscortCall(4);
                }
            }
            switch (i)
            {
                case 0: return MineField(p == 1 ? 4 : 6);
                case 1: return Curtain(p == 1 ? 1 : 2);
                case 2: return EscortCall(p == 1 ? 3 : 4);
                case 3: return TurretBursts();
                default: return RingPulse(2);
            }
        }

        IEnumerator MineField(int count)
        {
            var gm = GameManager.I;
            yield return Charge(coreGlow, new Color(1f, 0.4f, 0.75f), 0.55f);
            for (int i = 0; i < count; i++)
            {
                Vector2 bay = World(new Vector2((i % 2 == 0 ? -1.4f : 1.4f), -1.1f) * scale);
                float tx = Random.Range(-Arena.HalfWidth + 1.5f, Arena.HalfWidth - 1.5f);
                Vector2 v = new Vector2((tx - bay.x) / 2.5f, -1.4f);
                gm.Waves.SpawnMine(bay, v);
                gm.FX.Flash(bay, 1.4f, new Color(1f, 0.4f, 0.75f), 0.1f);
                gm.Audio.Play(SfxId.EnemyShoot, 0.5f, 0.5f);
                yield return Wait(0.28f);
            }
            coreGlow.color = new Color(0.9f, 0.3f, 1f, 0.5f);
            coreGlow.transform.localScale = Vector3.one;
        }

        /// <summary>A descending wall of bullets with gaps; the gaps are telegraphed by warning markers.</summary>
        IEnumerator Curtain(int gaps)
        {
            var gm = GameManager.I;
            float width = Arena.HalfWidth * 2f;
            int n = 30;
            float px = PlayerX;
            var gapX = new float[gaps];
            for (int g = 0; g < gaps; g++)
            {
                // never centred on the player – they have to move
                float x;
                int guard = 0;
                do { x = Random.Range(-Arena.HalfWidth + 2f, Arena.HalfWidth - 2f); } while (Mathf.Abs(x - px) < 2.5f && guard++ < 20);
                gapX[g] = x;
            }
            for (int g = 0; g < gaps && g < warnLines.Length; g++) warnLines[g] = gm.FX.AcquireLine(new Color(0.6f, 1f, 1f, 0.5f), 0.12f);
            gm.Audio.Play(SfxId.Telegraph, 0.8f, 0.7f);
            float t = 0f;
            while (t < 0.9f)
            {
                t += Time.deltaTime;
                for (int g = 0; g < gaps && g < warnLines.Length; g++)
                {
                    if (warnLines[g] == null) continue;
                    FXManager.PlaceLine(warnLines[g], new Vector2(gapX[g], Arena.Top), new Vector2(gapX[g], gm.Grid.Y + 0.5f), 0.08f);
                    warnLines[g].color = new Color(0.6f, 1f, 1f, 0.15f + 0.3f * (Mathf.Repeat(t * 8f, 1f) < 0.5f ? 1f : 0.4f));
                }
                yield return null;
            }
            ClearWarnings();
            for (int i = 0; i < n; i++)
            {
                float x = -Arena.HalfWidth + width * (i + 0.5f) / n;
                bool inGap = false;
                foreach (var gx in gapX) if (Mathf.Abs(x - gx) < 1.1f) inGap = true;
                if (inGap) continue;
                gm.Combat.FireEnemy(new Vector2(x, Arena.Top - 0.3f), Vector2.down * 3.6f * Speed, db.orbMagenta, 0.15f);
            }
            gm.Audio.Play(SfxId.EnemyHeavy, 0.8f, 0.8f);
            yield return Wait(0.6f);
        }

        IEnumerator EscortCall(int count)
        {
            var gm = GameManager.I;
            gm.Audio.Play(SfxId.BossCharge, 0.6f, 1.3f);
            for (int i = 0; i < count; i++)
            {
                Vector2 at = World(new Vector2(Random.Range(-2.5f, 2.5f), -0.6f) * scale);
                gm.Waves.SpawnEscort(db.drone, at);
                gm.FX.Flash(at, 1.6f, new Color(0.9f, 0.4f, 1f), 0.1f);
                yield return Wait(0.3f);
            }
        }
    }
}
