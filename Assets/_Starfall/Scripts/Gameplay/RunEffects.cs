using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Runtime side of the second card wave and of the prototypes: everything that needs timers, spawned
    /// helpers or per-frame logic (gravity wells, orbital blades, decoys, sentries, mines, orbital strikes,
    /// bullet time, graze stacks …). The other systems only call the small hooks below.
    /// </summary>
    public class RunEffects : MonoBehaviour
    {
        class Well { public Vector2 pos; public float t; }
        class Sentry { public SpriteRenderer sr; public Vector2 pos; public float life, timer; }
        class PlayerMine { public SpriteRenderer sr; public Vector2 pos; }

        GameDatabase db;
        readonly List<Well> wells = new List<Well>();
        readonly List<SpriteRenderer> blades = new List<SpriteRenderer>();
        readonly Dictionary<ITarget, float> bladeHits = new Dictionary<ITarget, float>();
        readonly List<Sentry> sentries = new List<Sentry>();
        readonly List<PlayerMine> mines = new List<PlayerMine>();
        readonly HashSet<ITarget> kineticHits = new HashSet<ITarget>();
        SpriteRenderer decoy;
        float decoyTime;
        Vector2 decoyPos;
        float wellCooldown, phaseTimer, grazeTimer, orbitalTimer, orbitalWarn;
        int grazeStacks, absorbCount, chainBudget;
        float orbitalX;
        SpriteRenderer orbitalLine, orbitalBeam;
        float orbitalBeamTime;

        public float BulletTime { get; private set; }
        public bool PactActive { get; private set; }
        /// <summary>Extra card picks owed after the wave (prototype Predator AI).</summary>
        public int BonusCards { get; set; }
        public float GrazeBonus => grazeTimer > 0f ? grazeStacks * 0.04f : 0f;
        public bool DecoyActive => decoyTime > 0f;
        public Vector2 DecoyPos => decoyPos;

        UpgradeSystem Up => GameManager.I.Upgrades;

        public void Init(GameDatabase database)
        {
            db = database;
            decoy = MakeSR("Decoy", null, 9, db.spriteAlpha);
            orbitalLine = MakeSR("OrbitalWarn", db.line, 18, db.spriteAdditive);
            orbitalBeam = MakeSR("OrbitalBeam", db.beamPlayer, 18, db.spriteAdditive);
        }

        SpriteRenderer MakeSR(string n, Sprite s, int order, Material m)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sharedMaterial = m;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        public void ResetRun()
        {
            wells.Clear();
            foreach (var s in sentries) Destroy(s.sr.gameObject);
            sentries.Clear();
            foreach (var m in mines) Destroy(m.sr.gameObject);
            mines.Clear();
            decoyTime = 0f;
            decoy.enabled = false;
            BulletTime = 0f;
            PactActive = false;
            BonusCards = 0;
            grazeStacks = 0;
            grazeTimer = 0f;
            absorbCount = 0;
            phaseTimer = 6f;
            orbitalTimer = 18f;
            orbitalWarn = 0f;
            orbitalLine.enabled = orbitalBeam.enabled = false;
            foreach (var b in blades) b.enabled = false;
        }

        // ------------------------------------------------------------------ hooks
        public void OnWaveStart(int wave)
        {
            var gm = GameManager.I;
            if (Up.Level(UpgradeId.BloodPact) > 0)
            {
                // the pact: the city pays, the guns burn hotter for this wave
                gm.Grid.DrainCity(gm.Grid.MaxCity * 0.08f);
                PactActive = true;
                gm.UI.Announce(Loc.T("BLOOD PACT"), Theme.Danger, 1.0f);
            }
            int pods = Up.Level(UpgradeId.SentryPod);
            for (int i = 0; i < pods; i++) DeploySentry(new Vector2(Random.Range(-Arena.HalfWidth + 2f, Arena.HalfWidth - 2f), gm.Grid.Y + Random.Range(1.4f, 2.4f)));
            if (Prototypes.Equipped(ProtoId.Minefield))
            {
                foreach (var m in mines) Destroy(m.sr.gameObject);
                mines.Clear();
                for (int i = 0; i < 3; i++) DeployMine(new Vector2(Mathf.Lerp(-8f, 8f, i / 2f) + Random.Range(-1.5f, 1.5f), gm.Grid.Y + Random.Range(1.2f, 3f)));
            }
        }

        public void OnWaveCleared() => PactActive = false;

        public void OnKill(Enemy e)
        {
            var gm = GameManager.I;
            if (Up.Level(UpgradeId.GravityWell) > 0 && wellCooldown <= 0f && Random.value < 0.14f)
            {
                wellCooldown = 1.6f;
                wells.Add(new Well { pos = e.Position, t = 0f });
                gm.Audio.Play(SfxId.BossCharge, 0.35f, 1.8f);
            }
            if (Up.Level(UpgradeId.ChainDetonation) > 0 && chainBudget > 0 && e.Role != EnemyRole.Hazard)
            {
                // the wreck goes up and takes neighbours with it (budgeted so chains stay readable)
                chainBudget--;
                gm.FX.Explosion(e.Position, ExplosionSize.Small, new Color(1f, 0.6f, 0.3f));
                gm.Combat.RadialBlast(e.Position, 1.7f, e.MaxHealth * 0.5f, false);
            }
        }

        public void OnPerfectDodge()
        {
            if (Up.Level(UpgradeId.TimeDilation) > 0) StartBulletTime(2.5f);
        }

        public void StartBulletTime(float seconds)
        {
            if (BulletTime <= 0f) GameManager.I.Post.Chroma(0.3f);
            BulletTime = Mathf.Max(BulletTime, seconds);
        }

        public void OnPlayerHullLost(Vector2 at)
        {
            if (Up.Level(UpgradeId.Vengeance) <= 0) return;
            var gm = GameManager.I;
            gm.Combat.RadialBlast(at, 6f, 8f * Up.DamageMult, true);
            gm.FX.Shockwave(at, 14f, new Color(1f, 0.4f, 0.4f), 0.5f);
            gm.UI.Announce(Loc.T("VENGEANCE"), Theme.Danger, 0.9f);
        }

        public void OnMultiplier(int mult)
        {
            if (Up.Level(UpgradeId.ComboNova) <= 0) return;
            var gm = GameManager.I;
            Vector2 p = gm.Player.Position;
            float r = 2.5f + mult * 0.35f;
            gm.Combat.RadialBlast(p, r, 3f * mult * Up.DamageMult, true);
            gm.FX.Shockwave(p, r * 2.2f, Theme.Accent2, 0.35f);
        }

        public void OnDash(Vector2 from)
        {
            kineticHits.Clear();
            if (Up.Level(UpgradeId.PhantomDash) <= 0) return;
            var gm = GameManager.I;
            decoyPos = from;
            decoyTime = 2f;
            decoy.sprite = gm.Player.ShipSprite;
            decoy.enabled = true;
        }

        public void WhileDashing(Vector2 at)
        {
            if (Up.Level(UpgradeId.KineticDash) <= 0) return;
            var gm = GameManager.I;
            var targets = gm.Combat.targets;
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                if (i >= targets.Count) continue;
                var t = targets[i];
                if (!t.IsTargetable || kineticHits.Contains(t) || !t.Overlaps(at, 0.7f)) continue;
                kineticHits.Add(t);
                t.TakeDamage(6f * Up.DamageMult, t.Position, DamageKind.Contact);
                gm.FX.Sparks(t.Position, 6, Theme.Accent, 8f);
                gm.CamRig.AddTrauma(0.08f);
            }
        }

        public void OnGraze(Vector2 at)
        {
            if (Up.Level(UpgradeId.DeathWish) <= 0) return;
            grazeStacks = Mathf.Min(10, grazeStacks + 1);
            grazeTimer = 3f;
            GameManager.I.Grid.AddChargeExternal(0.01f);
            if (Random.value < 0.4f) GameManager.I.FX.Sparks(at, 2, new Color(1f, 0.5f, 0.6f), 4f);
        }

        public void OnDomeAbsorb()
        {
            if (Up.Level(UpgradeId.DomeBatteries) <= 0) return;
            if (++absorbCount >= 12)
            {
                absorbCount = 0;
                GameManager.I.Player.Weapons.GrantOverdrive(3f);
                GameManager.I.UI.Announce(Loc.T("DOME BATTERIES"), Theme.Accent, 0.8f);
            }
        }

        public void OnPowerUpCollected()
        {
            if (Up.Level(UpgradeId.TractorLink) > 0) GameManager.I.Grid.AddChargeExternal(0.15f);
        }

        // ------------------------------------------------------------------ helpers
        void DeploySentry(Vector2 at)
        {
            var sr = MakeSR("Sentry", FindColony("col_flak"), 9, db.spriteAlpha);
            sr.enabled = true;
            float s = 0.55f / Mathf.Max(0.01f, sr.sprite != null ? sr.sprite.bounds.size.y : 1f);
            sr.transform.localScale = Vector3.one * s;
            sr.color = new Color(0.8f, 1f, 1f);
            sentries.Add(new Sentry { sr = sr, pos = at, life = 25f, timer = 0.5f });
            GameManager.I.FX.Flash(at, 1.4f, Theme.Accent, 0.2f);
        }

        void DeployMine(Vector2 at)
        {
            var sr = MakeSR("PlayerMine", db.mine != null ? db.mine.sprite : null, 9, db.spriteAlpha);
            sr.enabled = true;
            float s = 0.45f / Mathf.Max(0.01f, sr.sprite != null ? sr.sprite.bounds.size.x : 1f);
            sr.transform.localScale = Vector3.one * s;
            sr.color = new Color(0.5f, 1f, 1f);
            mines.Add(new PlayerMine { sr = sr, pos = at });
        }

        Sprite FindColony(string n)
        {
            if (db.colonySprites != null) foreach (var s in db.colonySprites) if (s != null && s.name == n) return s;
            return null;
        }

        static ITarget Nearest(Vector2 from, float range)
        {
            ITarget best = null;
            float bd = range * range;
            foreach (var t in GameManager.I.Combat.targets)
            {
                if (!t.IsTargetable) continue;
                float d = (t.Position - from).sqrMagnitude;
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            var gm = GameManager.I;
            float dt = Time.deltaTime;
            if (gm == null || dt <= 0f || gm.State != GameState.Playing) return;
            chainBudget = 12;
            wellCooldown -= dt;
            if (BulletTime > 0f) BulletTime -= Time.unscaledDeltaTime;
            if (grazeTimer > 0f) { grazeTimer -= dt; if (grazeTimer <= 0f) grazeStacks = 0; }
            Vector2 pp = gm.Player.Position;

            // gravity wells: pull enemy fire in, then implode
            for (int i = wells.Count - 1; i >= 0; i--)
            {
                var w = wells[i];
                w.t += dt;
                var shots = gm.Combat.enemyShots;
                for (int k = 0; k < shots.Count; k++)
                {
                    var s = shots[k];
                    Vector2 d = w.pos - s.pos;
                    float dist = d.magnitude;
                    if (dist < 3.2f) s.vel = Vector2.Lerp(s.vel, d.normalized * 6f, dt * 3f);
                }
                if (Random.value < 0.6f) gm.FX.Embers(w.pos + Random.insideUnitCircle * 1.5f, 1, new Color(0.7f, 0.6f, 1f), -2f, 0.1f);
                if (w.t >= 1.6f)
                {
                    gm.Combat.RadialBlast(w.pos, 2.8f, 6f * Up.DamageMult, true);
                    gm.FX.Shockwave(w.pos, 6f, new Color(0.7f, 0.6f, 1f), 0.4f);
                    gm.Audio.Play(SfxId.ExplodeMedium, 0.6f, 1.3f);
                    wells.RemoveAt(i);
                }
            }

            // orbital blades
            int bladeCount = Up.Level(UpgradeId.OrbitalBlades) * 2;
            while (blades.Count < bladeCount)
            {
                var b = MakeSR("Blade", db.boltRail, 12, db.spriteAdditive);
                b.transform.localScale = Vector3.one * 1.4f;
                blades.Add(b);
            }
            for (int i = 0; i < blades.Count; i++)
            {
                var b = blades[i];
                b.enabled = i < bladeCount && gm.Player.IsAlive;
                if (!b.enabled) continue;
                float a = Time.time * 3.2f + i * Mathf.PI * 2f / Mathf.Max(1, bladeCount);
                Vector2 bp = pp + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * 1.45f;
                b.transform.position = bp;
                b.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                var shots = gm.Combat.enemyShots;
                for (int k = shots.Count - 1; k >= 0; k--)
                {
                    if ((shots[k].pos - bp).sqrMagnitude < 0.35f * 0.35f) { gm.Combat.DestroyEnemyShot(k); break; }
                }
                foreach (var t in gm.Combat.targets)
                {
                    if (!t.IsTargetable || !t.Overlaps(bp, 0.3f)) continue;
                    bladeHits.TryGetValue(t, out float last);
                    if (Time.time - last < 0.25f) continue;
                    bladeHits[t] = Time.time;
                    t.TakeDamage(2.5f * Up.DamageMult, bp, DamageKind.Contact);
                    gm.FX.Sparks(bp, 2, new Color(0.75f, 0.55f, 1f), 5f);
                    break;
                }
            }

            // phantom decoy
            if (decoyTime > 0f)
            {
                decoyTime -= dt;
                decoy.transform.position = decoyPos;
                decoy.transform.localScale = gm.Player.ShipScale;
                decoy.color = new Color(0.6f, 0.95f, 1f, 0.35f + 0.2f * Mathf.Sin(Time.time * 20f));
                if (decoyTime <= 0f)
                {
                    decoy.enabled = false;
                    gm.Combat.RadialBlast(decoyPos, 2.2f, 6f * Up.DamageMult, true);
                    gm.FX.Shockwave(decoyPos, 5f, Theme.Accent, 0.3f);
                }
            }

            // sentries
            for (int i = sentries.Count - 1; i >= 0; i--)
            {
                var s = sentries[i];
                s.life -= dt;
                s.sr.transform.position = s.pos;
                s.timer -= dt;
                if (s.timer <= 0f)
                {
                    s.timer = 0.5f;
                    var t = Nearest(s.pos, 14f);
                    if (t != null)
                    {
                        Vector2 dir = (t.Position - s.pos).normalized;
                        var pr = gm.Combat.FirePlayer(s.pos + dir * 0.3f, dir * 22f, 1.2f * Up.DamageMult, db.boltPlayer, Theme.Accent, 0.7f, false);
                        pr.align = true;
                        pr.Orient();
                    }
                }
                if (s.life <= 0f)
                {
                    gm.FX.Explosion(s.pos, ExplosionSize.Small, Theme.Accent);
                    Destroy(s.sr.gameObject);
                    sentries.RemoveAt(i);
                }
            }

            // prototype: dome minefield
            for (int i = mines.Count - 1; i >= 0; i--)
            {
                var m = mines[i];
                m.sr.transform.position = m.pos + new Vector2(0f, Mathf.Sin(Time.time * 2f + i) * 0.08f);
                m.sr.color = new Color(0.5f, 1f, 1f, 0.7f + 0.3f * Mathf.Sin(Time.time * 6f + i));
                var t = Nearest(m.pos, 1.3f);
                if (t != null)
                {
                    gm.Combat.RadialBlast(m.pos, 2.4f, 10f * Up.DamageMult, true);
                    gm.FX.Explosion(m.pos, ExplosionSize.Medium, Theme.Accent);
                    gm.Audio.Play(SfxId.ExplodeMedium, 0.7f);
                    Destroy(m.sr.gameObject);
                    mines.RemoveAt(i);
                }
            }

            // prototype: orbital strike on the densest column
            if (Prototypes.Equipped(ProtoId.OrbitalStrike) && gm.Waves.ActiveEnemies.Count > 0)
            {
                orbitalTimer -= dt;
                if (orbitalTimer <= 0f && orbitalWarn <= 0f)
                {
                    orbitalX = DensestColumn(gm);
                    orbitalWarn = 0.9f;
                    gm.Audio.Play(SfxId.BossCharge, 0.5f, 1.6f);
                }
            }
            if (orbitalWarn > 0f)
            {
                orbitalWarn -= dt;
                orbitalLine.enabled = true;
                FXManager.PlaceLine(orbitalLine, new Vector2(orbitalX, Arena.Top + 1f), new Vector2(orbitalX, gm.Grid.Y + 0.5f), 0.08f);
                orbitalLine.color = new Color(0.6f, 1f, 1f, Mathf.Repeat(Time.time * 10f, 1f) < 0.5f ? 0.7f : 0.3f);
                if (orbitalWarn <= 0f)
                {
                    orbitalLine.enabled = false;
                    orbitalTimer = 24f;
                    orbitalBeamTime = 0.45f;
                    gm.Combat.ColumnBlast(orbitalX, 0.9f, gm.Grid.Y, 14f * Up.DamageMult);
                    gm.Audio.Play(SfxId.BossLaser, 0.8f, 1.5f);
                    gm.CamRig.AddTrauma(0.3f);
                }
            }
            if (orbitalBeamTime > 0f)
            {
                orbitalBeamTime -= dt;
                orbitalBeam.enabled = orbitalBeamTime > 0f;
                float top = Arena.Top + 1f, y0 = gm.Grid.Y;
                orbitalBeam.transform.position = new Vector3(orbitalX, (y0 + top) * 0.5f, 0f);
                orbitalBeam.transform.localScale = new Vector3(1.6f * (orbitalBeamTime / 0.45f), top - y0, 1f);
                orbitalBeam.color = new Color(0.7f, 1f, 1f, orbitalBeamTime / 0.45f);
            }

            // card: phase shield – a free 1-hit shield every 14 s
            if (Up.Level(UpgradeId.PhaseShield) > 0)
            {
                phaseTimer -= dt;
                if (phaseTimer <= 0f)
                {
                    phaseTimer = 14f;
                    gm.Player.Weapons.GrantShieldHits(1, 14f);
                }
            }
        }

        static float DensestColumn(GameManager gm)
        {
            float bestX = 0f;
            int best = -1;
            var list = gm.Waves.ActiveEnemies;
            foreach (var e in list)
            {
                if (!e.IsTargetable) continue;
                int n = 0;
                foreach (var o in list) if (o.IsTargetable && Mathf.Abs(o.Position.x - e.Position.x) < 1f) n++;
                if (n > best) { best = n; bestX = e.Position.x; }
            }
            return Mathf.Clamp(bestX, -Arena.HalfWidth, Arena.HalfWidth);
        }
    }
}
