using System.Collections;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// THE MOTHERSHIP – the campaign finale (act 5). One fortress, three stages:
    ///   Stage 1 (shield): four generators on the flanks feed a barrier over the whole hull. Destroy them.
    ///   Stage 2 (hangars): the barrier is gone but the hull armour holds; three hangar gates launch fighters
    ///                      without pause. Destroy the gates.
    ///   Stage 3 (reactor): the dome is torn open. Thanks to the data cores from act 4 the reactor vents on a
    ///                      fixed rhythm – while it glows it takes double damage, closed only a quarter.
    /// The boss bar shows the whole fight: a third per stage.
    /// </summary>
    public partial class Boss
    {
        /// <summary>Boss level reserved for the finale (outside the five-type rotation).</summary>
        public const int MothershipLevel = 50;

        static readonly Vector2[] MotherGenLocal = { new Vector2(-2.43f, -0.43f), new Vector2(-1.28f, -0.72f), new Vector2(1.28f, -0.72f), new Vector2(2.43f, -0.43f) };
        static readonly Vector2[] MotherGateLocal = { new Vector2(-0.9f, -1.1f), new Vector2(0f, -1.1f), new Vector2(0.9f, -1.1f) };
        static readonly Vector3[] MothershipCircles =
        {
            new Vector3(0f, 0.3f, 1.35f), new Vector3(1.75f, 0.1f, 0.95f), new Vector3(-1.75f, 0.1f, 0.95f),
            new Vector3(2.75f, -0.15f, 0.55f), new Vector3(-2.75f, -0.15f, 0.55f), new Vector3(0f, -0.85f, 0.75f)
        };
        static readonly Vector2[] MothershipTurrets = { new Vector2(-1.9f, -0.62f), new Vector2(1.9f, -0.62f) };

        int motherStage;
        bool motherArmored;
        float ventClock;
        const float VentClosed = 6.5f, VentOpen = 5.5f;

        /// <summary>Seconds between fighters from a hatching part (hangar gates launch faster than brood sacs).</summary>
        public float HatchInterval => type == BossType.Mothership ? 4.2f : phase >= 2 ? 6.5f : 8f;

        float MotherHealth01
        {
            get
            {
                if (motherStage <= 1) return 2f / 3f + PodsAlive() / (float)MotherGenLocal.Length / 3f;
                if (motherStage == 2) return 1f / 3f + PodsAlive() / (float)MotherGateLocal.Length / 3f;
                return maxHp > 0f ? Mathf.Clamp01(hp / maxHp) / 3f : 0f;
            }
        }

        void MothershipOnArrive()
        {
            var gm = GameManager.I;
            motherStage = 1;
            motherArmored = false;
            pods.Clear();
            for (int i = 0; i < MotherGenLocal.Length; i++)
            {
                pods.Add(gm.Waves.SpawnGenerator(this, i, PodHpMult * 1.6f));
                gm.FX.Flash(PodWorld(i), 2.4f, new Color(1f, 0.5f, 0.9f), 0.2f);
            }
            shielded = true;
            bubbleFlash = 1f;
            hintShown = true;
            gm.Audio.Play(SfxId.ShieldUp, 0.8f, 0.6f);
            gm.UI.Announce(Loc.T("DESTROY THE SHIELD GENERATORS"), Theme.Accent2, 2.4f);
        }

        void MothershipUpdate(float dt)
        {
            if (Defeated || !IsActive) return;
            var gm = GameManager.I;
            if (motherStage == 1 && pods.Count > 0 && PodsAlive() == 0)
            {
                if (brain != null) StopCoroutine(brain);
                brain = StartCoroutine(MotherStageTwo());
            }
            else if (motherStage == 2 && pods.Count > 0 && PodsAlive() == 0)
            {
                if (brain != null) StopCoroutine(brain);
                brain = StartCoroutine(MotherStageThree());
            }
            if (motherStage == 3 && !invulnerable)
            {
                // the decoded signature keeps the reactor venting on a rhythm
                ventClock += dt;
                bool open = Mathf.Repeat(ventClock, VentClosed + VentOpen) >= VentClosed;
                if (open != vented)
                {
                    vented = open;
                    if (open)
                    {
                        gm.Audio.Play(SfxId.ShieldDown, 0.9f, 0.6f);
                        gm.UI.Announce(Loc.T("REACTOR OPEN – FIRE!"), new Color(1f, 0.85f, 0.4f), 1.6f);
                        gm.FX.Shockwave(World(CoreLocal), 5f, new Color(1f, 0.7f, 0.3f), 0.4f);
                    }
                    else gm.Audio.Play(SfxId.ShieldUp, 0.6f, 0.7f);
                }
                coreGlow.color = vented ? new Color(1f, 0.8f, 0.4f, 0.95f) : new Color(1f, 0.3f, 0.2f, 0.55f);
                coreGlow.transform.localScale = Vector3.one * (vented ? 2.2f + Mathf.Sin(Time.time * 12f) * 0.2f : 1.2f);
            }
        }

        IEnumerator MotherStageTwo()
        {
            var gm = GameManager.I;
            motherStage = 2;
            phase = 2;
            shielded = false;
            motherArmored = true;
            ClearWarnings();
            gm.Combat.ClearEnemyShots(true);
            gm.FX.Shockwave(pos, 12f * scale, new Color(1f, 0.5f, 0.9f), 0.6f);
            gm.Audio.Play(SfxId.ShieldDown, 1f, 0.5f);
            gm.Audio.Play(SfxId.BossRoar, 0.9f, 0.8f);
            gm.CamRig.AddTrauma(0.6f);
            gm.UI.Announce(Loc.T("SHIELD DOWN – CLOSE THE HANGARS"), Theme.Accent2, 2.4f);
            Radio.Cue(RadioCue.FinaleHangars);
            yield return Wait(1.2f);
            pods.Clear();
            for (int i = 0; i < MotherGateLocal.Length; i++)
            {
                pods.Add(gm.Waves.SpawnHangarGate(this, i, PodHpMult * 1.4f));
                gm.FX.Flash(PodWorld(i), 2f, new Color(1f, 0.45f, 0.85f), 0.2f);
            }
            gm.Combat.SpawnPowerUp(gm.Player.Hull < gm.Player.MaxHull ? PowerUpType.Repair : PowerUpType.Shield, pos + Vector2.down * 2f);
            yield return PhaseLoop(2);
        }

        IEnumerator MotherStageThree()
        {
            var gm = GameManager.I;
            motherStage = 3;
            invulnerable = true;
            moving = false;
            motherArmored = false;
            ClearWarnings();
            gm.Combat.ClearEnemyShots(true);
            gm.Audio.Play(SfxId.BossRoar);
            float t = 0f, next = 0f;
            while (t < 2.6f)
            {
                t += Time.deltaTime;
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = 0.2f;
                    gm.FX.Explosion(pos + new Vector2(Random.Range(-3.5f, 3.5f), Random.Range(-1.2f, 1.4f)) * scale, ExplosionSize.Medium, new Color(1f, 0.45f, 0.3f));
                    gm.Audio.Play(SfxId.ExplodeMedium, 0.7f);
                }
                transform.position = pos + Random.insideUnitCircle * 0.1f;
                gm.CamRig.AddTrauma(Time.deltaTime * 0.7f);
                yield return null;
            }
            phase = 3;
            hull.sprite = HullSprite(3);
            gm.FX.MegaExplosion(World(CoreLocal), new Color(1f, 0.5f, 0.25f));
            gm.Audio.Play(SfxId.ExplodeLarge);
            gm.UI.FlashScreen(Color.white, 0.5f, 0.4f);
            gm.Post.Chroma(1f);
            gm.TimeCtl.HitStop(0.12f);
            gm.UI.Announce(Loc.T("REACTOR EXPOSED"), new Color(1f, 0.4f, 0.3f), 2.2f);
            Radio.Cue(RadioCue.FinaleReactor);
            ventClock = VentClosed - 2.5f;   // the first window opens soon after the reveal
            gm.Combat.SpawnPowerUp(PowerUpType.Nova, pos + Vector2.down * 2f);
            yield return Wait(0.8f);
            invulnerable = false;
            moving = true;
            swayAmp = 3.2f;
            swaySpeed = 0.24f;
            yield return PhaseLoop(3);
        }

        IEnumerator MothershipPattern(int p, int i)
        {
            switch (p)
            {
                case 1:
                    switch (i)
                    {
                        case 0: return Curtain(1);
                        case 1: return TurretBursts();
                        case 2: return EscortCall(3);
                        default: return MineField(4);
                    }
                case 2:
                    switch (i)
                    {
                        case 0: return Curtain(2);
                        case 1: return RingPulse(2);
                        case 2: return TurretBursts();
                        default: return MineField(5);
                    }
                default:
                    switch (i)
                    {
                        case 0: return Curtain(2);
                        case 1: return RingPulse(3);
                        case 2: return EscortCall(4);
                        default: return TurretBursts();
                    }
            }
        }

        /// <summary>Automated test hook: damages the generators / gates of the current stage.</summary>
        public void TestDamageParts(float amount)
        {
            foreach (var p in pods)
                if (p != null && p.Alive && p.IsTargetable) p.TakeDamage(amount, p.Position, DamageKind.Bullet);
        }
    }
}
