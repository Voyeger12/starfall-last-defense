using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public enum DamageKind { Bullet, Beam, Nova, Contact }

    /// <summary>Anything the player's weapons can damage.</summary>
    public interface ITarget
    {
        bool IsTargetable { get; }
        Vector2 Position { get; }
        bool Overlaps(Vector2 p, float r);
        /// <summary>Vertical beam test; returns the lowest hit point.</summary>
        bool OverlapsColumn(float x, float halfWidth, float yMin, out Vector2 hitPoint);
        void TakeDamage(float amount, Vector2 point, DamageKind kind);
    }

    /// <summary>
    /// Moves all bullets and resolves every collision with simple circle tests:
    /// player shots ↔ targets, enemy shots ↔ player, beams ↔ targets. Also owns power-up pickups.
    /// </summary>
    public class CombatSystem : MonoBehaviour
    {
        public const int SortPlayerShots = 15;
        public const int SortEnemyShots = 20;

        public readonly List<Projectile> playerShots = new List<Projectile>(256);
        public readonly List<Projectile> enemyShots = new List<Projectile>(512);
        public readonly List<ITarget> targets = new List<ITarget>(128);
        public readonly List<PowerUp> powerUps = new List<PowerUp>(16);

        Pool<Projectile> shotPool;
        Pool<PowerUp> powerUpPool;
        GameDatabase db;
        public int MaxEnemyShots = 170;
        ShieldGrid grid;

        /// <summary>Grid that catches enemy fire below the player (null outside of runs).</summary>
        public void SetGrid(ShieldGrid g) => grid = g;

        public void Init(GameDatabase database)
        {
            db = database;
            var root = new GameObject("Projectiles").transform;
            root.SetParent(transform, false);
            shotPool = new Pool<Projectile>(db.projectilePrefab, root, 400);
            var proot = new GameObject("PowerUps").transform;
            proot.SetParent(transform, false);
            powerUpPool = new Pool<PowerUp>(db.powerUpPrefab, proot, 8);
        }

        public void Register(ITarget t) { if (!targets.Contains(t)) targets.Add(t); }
        public void Unregister(ITarget t) { targets.Remove(t); }

        // ------------------------------------------------------------------ spawning
        public Projectile FirePlayer(Vector2 pos, Vector2 vel, float damage, Sprite sprite, Color hitColor, float scale = 1f, bool countStat = true)
        {
            var p = shotPool.Get();
            p.Setup(Team.Player, pos, vel, sprite, Color.white, scale * 1.45f, 0.18f * scale, SortPlayerShots, true, db.spriteAdditive);
            p.damage = damage;
            p.hitColor = hitColor;
            p.pierce = GameManager.I.Upgrades.Pierce;
            playerShots.Add(p);
            if (countStat) GameManager.I.Score.Stats.shotsFired++;
            return p;
        }

        public Projectile FireMissile(Vector2 pos, Vector2 vel, float damage)
        {
            var p = FirePlayer(pos, vel, damage, db.missile, new Color(1f, 0.6f, 0.3f), 1f, false);
            p.homing = true;
            p.pierce = 0;
            return p;
        }

        public Projectile FireEnemy(Vector2 pos, Vector2 vel, Sprite sprite, float radius, float scale = 1f, bool align = false)
        {
            if (enemyShots.Count >= MaxEnemyShots) return null;
            var p = shotPool.Get();
            if (SaveSystem.Settings.highContrast)
                p.Setup(Team.Enemy, pos, vel, db.orbContrast, Color.white, Mathf.Max(1f, radius / 0.13f) * 1.25f, radius, SortEnemyShots, false, db.spriteAlpha);
            else
                p.Setup(Team.Enemy, pos, vel, sprite, Color.white, scale * 1.45f, radius, SortEnemyShots, align, db.spriteAdditive);
            enemyShots.Add(p);
            return p;
        }

        public void SpawnPowerUp(PowerUpType type, Vector2 pos)
        {
            var pu = powerUpPool.Get();
            pu.Setup(type, pos, db);
            Tutorial.Trigger(TutorialHint.PowerUp);
            powerUps.Add(pu);
        }

        public void ReleasePowerUp(PowerUp pu)
        {
            int i = powerUps.IndexOf(pu);
            if (i >= 0) powerUps.RemoveAtSwap(i);
            powerUpPool.Release(pu);
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var gm = GameManager.I;

            for (int i = playerShots.Count - 1; i >= 0; i--)
            {
                var p = playerShots[i];
                if (p.homing) Steer(p, dt);
                else if (p.seek) Seek(p, dt);
                p.pos += p.vel * dt;
                if (p.pos.y > Arena.Top + 1f || Mathf.Abs(p.pos.x) > Arena.ViewHalfWidth + 1f)
                {
                    ReleaseAt(playerShots, i);
                    continue;
                }
                bool hit = false;
                for (int t = 0; t < targets.Count; t++)
                {
                    var target = targets[t];
                    if (target == p.lastHit || !target.IsTargetable || !target.Overlaps(p.pos, p.radius)) continue;
                    gm.Score.Stats.shotsHit++;
                    gm.FX.Hit(p.pos, p.hitColor, -p.vel, 0.8f);
                    target.TakeDamage(p.damage, p.pos, DamageKind.Bullet);
                    bool killed = target is Enemy && !target.IsTargetable;
                    OnPlayerShotHit(p, target, killed);
                    if (p.splash > 0f)
                    {
                        // battleship shells detonate and hit everything close by
                        RadialBlast(p.pos, p.splash, p.damage * 0.45f, false);
                        gm.FX.Explosion(p.pos, ExplosionSize.Small, p.hitColor);
                        if (p.cluster)
                        {
                            // TITAN card: shrapnel bursts out of the detonation
                            for (int k = 0; k < 4; k++)
                            {
                                float a = (-60f + k * 40f) * Mathf.Deg2Rad;
                                var sh = FirePlayer(p.pos, new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 16f, p.damage * 0.3f, db.boltPlayer, p.hitColor, 0.6f, false);
                                sh.lastHit = target;
                                sh.pierce = 0;
                                sh.align = true;
                                sh.Orient();
                            }
                        }
                        gm.Audio.Play(SfxId.ExplodeSmall, 0.4f, 1.3f);
                    }
                    if (p.pierce > 0)
                    {
                        p.pierce--;
                        p.lastHit = target;
                        break;
                    }
                    hit = true;
                    break;
                }
                if (hit)
                {
                    ReleaseAt(playerShots, i);
                    continue;
                }
                p.transform.position = p.pos;
            }

            var player = gm.Player;
            bool canHit = player != null && player.CanBeHit;
            bool dashing = player != null && player.IsDashing;
            Vector2 pp = player != null ? player.Position : Vector2.zero;
            float pr = player != null ? player.HitRadius : 0f;

            // card Time Dilation / prototype Chrono Core: enemy fire crawls during bullet time
            var fx = gm.Effects;
            float edt = dt * (fx != null && fx.BulletTime > 0f ? 0.4f : 1f);
            bool deathWish = gm.Upgrades.Level(UpgradeId.DeathWish) > 0;
            for (int i = enemyShots.Count - 1; i >= 0; i--)
            {
                var p = enemyShots[i];
                float dt0 = dt;
                dt = edt;
                p.age += dt;
                if (p.accel != 0f)
                {
                    float sp = p.vel.magnitude;
                    float ns = sp + p.accel * dt;
                    if (p.maxSpeed > 0f) ns = Mathf.Min(ns, p.maxSpeed);
                    if (sp > 0.001f) p.vel *= ns / sp;
                }
                p.pos += p.vel * dt;
                dt = dt0;
                if (p.splitTime > 0f && p.age >= p.splitTime)
                {
                    // mortar shell bursts into a ring
                    var at = p.pos;
                    int n = p.splitCount;
                    float speed = p.splitSpeed;
                    var sprite = p.splitSprite != null ? p.splitSprite : db.orbViolet;
                    ReleaseAt(enemyShots, i);
                    float off = Random.Range(0f, 360f / Mathf.Max(1, n));
                    for (int k = 0; k < n; k++)
                    {
                        float a = (off + k * 360f / n) * Mathf.Deg2Rad;
                        FireEnemy(at, new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * speed, sprite, 0.14f);
                    }
                    gm.FX.Shockwave(at, 2.2f, new Color(1f, 0.4f, 0.8f), 0.25f);
                    gm.Audio.Play(SfxId.EnemyHeavy, 0.45f, 1.5f);
                    continue;
                }
                if (Arena.IsOutside(p.pos, 1f))
                {
                    ReleaseAt(enemyShots, i);
                    continue;
                }
                if (grid != null && grid.Covers(p.pos))
                {
                    grid.Absorb(p.pos, p.heavy);
                    ReleaseAt(enemyShots, i);
                    continue;
                }
                var escort = gm.Waves.Escort;
                if (escort != null && escort.Absorbs(p.pos, p.radius))
                {
                    escort.Hit(p.heavy ? 3f : 1f, p.pos);
                    ReleaseAt(enemyShots, i);
                    continue;
                }
                float d2 = (p.pos - pp).sqrMagnitude;
                float rr = pr + p.radius;
                if (canHit && d2 < rr * rr)
                {
                    player.TakeHit(p.pos);
                    gm.FX.Hit(p.pos, new Color(1f, 0.4f, 0.4f), p.vel, 1.2f);
                    // a hit can trigger blasts that clear enemy fire (Vengeance) – the list may have changed
                    if (i < enemyShots.Count && enemyShots[i] == p) ReleaseAt(enemyShots, i);
                    else i = Mathf.Min(i, enemyShots.Count);
                    canHit = player.CanBeHit;
                    continue;
                }
                if (dashing && !p.grazed && d2 < 1.3f * 1.3f)
                {
                    p.grazed = true;
                    player.OnNearMiss(p.pos);
                }
                else if (deathWish && canHit && !p.grazed && d2 < 1.1f * 1.1f)
                {
                    // card Death Wish: flying close to enemy fire (without dashing) feeds the guns
                    p.grazed = true;
                    fx?.OnGraze(p.pos);
                }
                p.transform.position = p.pos;
            }

            for (int i = powerUps.Count - 1; i >= 0; i--) powerUps[i].Tick(dt, player);
        }

        int arcCounter;

        /// <summary>Card effects that trigger on player hits: Ricochet and Arc Emitter.</summary>
        void OnPlayerShotHit(Projectile p, ITarget target, bool killed)
        {
            var gm = GameManager.I;
            var up = gm.Upgrades;
            var tu = CombatTuning.Current;
            if (tu == null) return;
            if (!killed && up.Level(UpgradeId.CryoRounds) > 0 && target is Enemy ce) ce.Chill(2f);
            int split = up.Level(UpgradeId.Splitter);
            if (split > 0 && !p.child && p.bounces == 0)
            {
                // card Splitter: every hit throws two fragments sideways
                Vector2 basis = p.vel.sqrMagnitude > 0.01f ? p.vel.normalized : Vector2.up;
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = 28f * s * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(basis.x * Mathf.Cos(a) - basis.y * Mathf.Sin(a), basis.x * Mathf.Sin(a) + basis.y * Mathf.Cos(a));
                    var f = FirePlayer(p.pos + dir * 0.25f, dir * 18f, p.damage * 0.35f * split, db.boltPlayer, p.hitColor, 0.6f, false);
                    f.child = true;
                    f.lastHit = target;
                    f.pierce = 0;
                    f.seek = p.seek;
                    f.align = true;
                    f.Orient();
                }
            }
            if (killed && up.Ricochet > 0 && p.bounces < up.Ricochet)
            {
                var next = Nearest(target.Position, target, 7f);
                if (next != null)
                {
                    Vector2 dir = (next.Position - target.Position).normalized;
                    var r = FirePlayer(target.Position + dir * 0.3f, dir * Mathf.Max(18f, p.vel.magnitude), p.damage * tu.ricochetDamage, p.sr.sprite, p.hitColor, 0.9f, false);
                    r.bounces = p.bounces + 1;
                    r.child = true;
                    r.seek = p.seek;
                    r.lastHit = target;
                    r.pierce = 0;
                    r.align = true;
                    r.Orient();
                }
            }
            if (up.ArcEmitter > 0)
            {
                arcCounter++;
                if (arcCounter >= tu.arcEvery)
                {
                    arcCounter = 0;
                    ChainArc(p.pos, target, 2 + up.ArcEmitter, p.damage * tu.arcDamage);
                }
            }
        }

        ITarget Nearest(Vector2 from, ITarget exclude, float range)
        {
            ITarget best = null;
            float bd = range * range;
            for (int t = 0; t < targets.Count; t++)
            {
                var target = targets[t];
                if (target == exclude || !target.IsTargetable) continue;
                float d = (target.Position - from).sqrMagnitude;
                if (d < bd) { bd = d; best = target; }
            }
            return best;
        }

        readonly List<ITarget> arcHits = new List<ITarget>(8);

        /// <summary>Lightning that jumps between nearby enemies.</summary>
        public void ChainArc(Vector2 start, ITarget first, int jumps, float damage)
        {
            var gm = GameManager.I;
            var tu = CombatTuning.Current;
            float range = tu != null ? tu.arcRange : 4.5f;
            arcHits.Clear();
            if (first != null) arcHits.Add(first);
            Vector2 from = start;
            for (int j = 0; j < jumps; j++)
            {
                ITarget best = null;
                float bd = range * range;
                for (int t = 0; t < targets.Count; t++)
                {
                    var target = targets[t];
                    if (!target.IsTargetable || arcHits.Contains(target)) continue;
                    float d = (target.Position - from).sqrMagnitude;
                    if (d < bd) { bd = d; best = target; }
                }
                if (best == null) break;
                arcHits.Add(best);
                Vector2 to = best.Position;
                StartCoroutine(ArcLine(from, to));
                best.TakeDamage(damage, to, DamageKind.Nova);
                gm.FX.Sparks(to, 4, new Color(0.7f, 0.95f, 1f), 6f);
                from = to;
            }
            if (arcHits.Count > 1) gm.Audio.Play(SfxId.ShieldHit, 0.4f, 1.9f);
        }

        System.Collections.IEnumerator ArcLine(Vector2 a, Vector2 b)
        {
            var fx = GameManager.I.FX;
            var line = fx.AcquireLine(new Color(0.7f, 0.95f, 1f, 0.9f), 0.12f);
            float t = 0f;
            while (t < 0.16f && line != null)
            {
                t += Time.deltaTime;
                Vector2 mid = (a + b) * 0.5f + Random.insideUnitCircle * 0.25f;
                FXManager.PlaceLine(line, a, Vector2.Lerp(mid, b, 0.5f + t * 3f), 0.1f);
                line.color = new Color(0.7f, 0.95f, 1f, 1f - t / 0.16f);
                yield return null;
            }
            if (line != null) fx.ReleaseLine(line);
        }

        void Steer(Projectile p, float dt)
        {
            ITarget best = null;
            float bd = float.MaxValue;
            for (int t = 0; t < targets.Count; t++)
            {
                var target = targets[t];
                if (!target.IsTargetable) continue;
                float d = (target.Position - p.pos).sqrMagnitude;
                if (d < bd) { bd = d; best = target; }
            }
            float speed = Mathf.Min(22f, p.vel.magnitude + dt * 30f);
            Vector2 dir = p.vel.normalized;
            if (best != null)
            {
                Vector2 want = (best.Position - p.pos).normalized;
                float ang = Mathf.Clamp(Vector2.SignedAngle(dir, want), -320f * dt, 320f * dt) * Mathf.Deg2Rad;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                dir = new Vector2(dir.x * c - dir.y * s, dir.x * s + dir.y * c);
            }
            p.vel = dir * speed;
            p.Orient();
            if (Random.value < 0.6f) GameManager.I.FX.Trail(p.pos - dir * 0.2f, -dir * 2f, 0.14f, 0.2f, new Color(1f, 0.55f, 0.2f, 0.6f));
        }

        /// <summary>Heat Seekers: a gentle curve towards the nearest target ahead (keeps aiming relevant).</summary>
        void Seek(Projectile p, float dt)
        {
            ITarget best = null;
            float bd = 7f * 7f;
            for (int t = 0; t < targets.Count; t++)
            {
                var target = targets[t];
                if (!target.IsTargetable || target == p.lastHit || target.Position.y < p.pos.y) continue;
                float d = (target.Position - p.pos).sqrMagnitude;
                if (d < bd) { bd = d; best = target; }
            }
            if (best == null) return;
            float speed = p.vel.magnitude;
            Vector2 dir = p.vel / Mathf.Max(0.001f, speed);
            Vector2 want = (best.Position - p.pos).normalized;
            float ang = Mathf.Clamp(Vector2.SignedAngle(dir, want), -110f * dt, 110f * dt) * Mathf.Deg2Rad;
            float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
            p.vel = new Vector2(dir.x * c - dir.y * s, dir.x * s + dir.y * c) * speed;
            p.Orient();
        }

        public void DestroyEnemyShot(int i)
        {
            if (i < 0 || i >= enemyShots.Count) return;
            GameManager.I.FX.Embers(enemyShots[i].pos, 2, new Color(0.8f, 0.6f, 1f), 2f, 0.05f);
            ReleaseAt(enemyShots, i);
        }

        /// <summary>Vertical blast (AEGIS surge): damages targets and erases enemy fire in a column.</summary>
        public void ColumnBlast(float x, float halfWidth, float yMin, float damage)
        {
            BeamDamage(x, halfWidth, yMin, damage, null);
            var fx = GameManager.I.FX;
            for (int i = enemyShots.Count - 1; i >= 0; i--)
            {
                if (Mathf.Abs(enemyShots[i].pos.x - x) < halfWidth + 0.2f)
                {
                    fx.Embers(enemyShots[i].pos, 2, new Color(0.6f, 1f, 1f), 2f, 0.05f);
                    ReleaseAt(enemyShots, i);
                }
            }
        }

        /// <summary>Radial blast (Dash Nova upgrade).</summary>
        public void RadialBlast(Vector2 c, float radius, float damage, bool clearShots = true)
        {
            var fx = GameManager.I.FX;
            for (int i = clearShots ? enemyShots.Count - 1 : -1; i >= 0; i--)
            {
                if ((enemyShots[i].pos - c).sqrMagnitude < radius * radius)
                {
                    fx.Embers(enemyShots[i].pos, 2, new Color(0.6f, 1f, 1f), 2f, 0.05f);
                    ReleaseAt(enemyShots, i);
                }
            }
            for (int t = targets.Count - 1; t >= 0; t--)
            {
                if (t >= targets.Count) continue;
                var target = targets[t];
                if (target.IsTargetable && target.Overlaps(c, radius)) target.TakeDamage(damage, target.Position, DamageKind.Nova);
            }
        }

        void ReleaseAt(List<Projectile> list, int i)
        {
            var p = list[i];
            list.RemoveAtSwap(i);
            shotPool.Release(p);
        }

        /// <summary>Applies beam damage to everything in a vertical column. Returns number of targets hit.</summary>
        public int BeamDamage(float x, float halfWidth, float yMin, float damage, List<Vector2> hitPoints)
        {
            int n = 0;
            for (int t = targets.Count - 1; t >= 0; t--)
            {
                if (t >= targets.Count) continue;
                var target = targets[t];
                if (!target.IsTargetable) continue;
                if (target.OverlapsColumn(x, halfWidth, yMin, out var hp))
                {
                    target.TakeDamage(damage, hp, DamageKind.Beam);
                    hitPoints?.Add(hp);
                    n++;
                }
            }
            return n;
        }

        /// <summary>Damages every target on screen (Nova power-up).</summary>
        public void DamageAll(float damage)
        {
            for (int t = targets.Count - 1; t >= 0; t--)
            {
                if (t >= targets.Count) continue;
                var target = targets[t];
                if (target.IsTargetable && Mathf.Abs(target.Position.y) < Arena.Top + 0.5f)
                    target.TakeDamage(damage, target.Position, DamageKind.Nova);
            }
        }

        /// <summary>Colony point defence: removes the lowest enemy shot below this height.</summary>
        public bool BurnLowestShot(float maxY, out Vector2 at)
        {
            at = Vector2.zero;
            int best = -1;
            float by = maxY;
            for (int i = 0; i < enemyShots.Count; i++)
            {
                float y = enemyShots[i].pos.y;
                if (y < by && y > Arena.Bottom) { by = y; best = i; }
            }
            if (best < 0) return false;
            at = enemyShots[best].pos;
            GameManager.I.FX.Embers(at, 3, new Color(0.5f, 1f, 0.9f), 2f, 0.05f);
            ReleaseAt(enemyShots, best);
            return true;
        }

        public void ClearEnemyShots(bool withFx)
        {
            var fx = GameManager.I.FX;
            for (int i = enemyShots.Count - 1; i >= 0; i--)
            {
                if (withFx) fx.Embers(enemyShots[i].pos, 2, new Color(1f, 0.7f, 0.9f), 2f, 0.05f);
                shotPool.Release(enemyShots[i]);
            }
            enemyShots.Clear();
        }

        public void ClearAll()
        {
            ClearEnemyShots(false);
            foreach (var p in playerShots) shotPool.Release(p);
            playerShots.Clear();
            for (int i = powerUps.Count - 1; i >= 0; i--) powerUpPool.Release(powerUps[i]);
            powerUps.Clear();
        }

        public static float SegmentDistance(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            return Vector2.Distance(a + ab * t, p);
        }
    }
}
