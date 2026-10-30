using UnityEngine;

namespace Starfall
{
    public enum MissionKind { Escort, Destroy, Sabotage, Collect, Survive }

    /// <summary>
    /// An away mission inside a campaign act: the squadron leaves the colony (no dome, full flight height) for a
    /// few short, hard waves with one objective. See WaveDirector.AwayMission for the flow.
    /// </summary>
    public class MissionDef
    {
        public MissionKind kind;
        public string title, objective, objectName;
        public int waves = 5;
        public float meteorChance;     // debris / rocks drifting through the waves
        public int target;             // Collect: data cores to recover
        public float duration;         // Survive: seconds to hold out
        public BackgroundController.SpaceTheme theme;   // Default = keep the act's look
    }

    /// <summary>Collect objective: a data core dropped by a courier. Drifts down slowly; fly through it to recover it.</summary>
    public class DataCore : MonoBehaviour
    {
        SpriteRenderer sr, glow;
        Vector2 pos;
        float t;

        public static DataCore Create(Transform parent, Vector2 at)
        {
            var go = new GameObject("DataCore");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<DataCore>();
            var db = GameManager.I.Database;
            c.glow = go.AddComponent<SpriteRenderer>();
            c.glow.sprite = db.glow;
            c.glow.sharedMaterial = db.spriteAdditive;
            c.glow.sortingOrder = 6;
            c.glow.color = new Color(0.35f, 1f, 0.9f, 0.8f);
            var igo = new GameObject("Icon");
            igo.transform.SetParent(go.transform, false);
            c.sr = igo.AddComponent<SpriteRenderer>();
            var vis = db.GetPowerUp(PowerUpType.GridCell);
            c.sr.sprite = vis != null ? vis.icon : db.glow;
            c.sr.sharedMaterial = db.spriteAlpha;
            c.sr.sortingOrder = 7;
            c.sr.color = new Color(0.7f, 1f, 0.95f);
            go.transform.localScale = Vector3.one * 1.1f;
            c.pos = at;
            go.transform.position = at;
            return c;
        }

        void Update()
        {
            var gm = GameManager.I;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            t += dt;
            var pl = gm.Player;
            // a short-range magnet: flying close is enough, a pixel-perfect pass is not needed
            Vector2 toPlayer = pl != null && pl.IsAlive ? pl.Position - pos : Vector2.zero;
            if (toPlayer.sqrMagnitude < 3.5f * 3.5f && toPlayer.sqrMagnitude > 0.001f) pos += toPlayer.normalized * 7f * dt;
            else pos += new Vector2(Mathf.Sin(t * 2f) * 0.6f, -0.9f) * dt;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, 0f, t * 60f);
            glow.color = new Color(0.35f, 1f, 0.9f, 0.55f + 0.3f * Mathf.Sin(t * 6f));
            if (pl != null && pl.IsAlive && (pl.Position - pos).sqrMagnitude < 1.1f * 1.1f)
            {
                gm.FX.Shockwave(pos, 2.5f, new Color(0.4f, 1f, 0.9f), 0.3f);
                gm.Audio.Play(SfxId.PowerUp, 0.9f, 1.2f);
                gm.Waves.OnDataCoreCollected();
                Destroy(gameObject);
                return;
            }
            if (pos.y < Arena.Bottom - 1f) Destroy(gameObject);
        }
    }

    /// <summary>Escort objective: a refugee ark crossing low through the battle. Enemy fire, dives and debris hurt it.</summary>
    public class EscortShip : MonoBehaviour
    {
        public const float MaxHealth = 150f;
        SpriteRenderer sr, deflectorSr;
        float health, flash, t, leave;
        // deflector: absorbs stray fire while charged, recharges after a moment without hits (like the dome)
        public const float MaxDeflector = 6f;
        float deflector = MaxDeflector, sinceHit = 99f, deflectFlash;
        bool alive;
        Vector2 pos;
        // the ark flies nose-up (the story sprite is upright): a narrow, long hull
        const float HalfW = 0.55f, HalfH = 1.45f, Length = 3.2f, LaneY = 2.7f;

        public float Health01 => health / MaxHealth;
        public bool Alive => alive;
        public Vector2 Position => pos;

        public static EscortShip Create(Transform parent)
        {
            var go = new GameObject("EscortArk");
            go.transform.SetParent(parent, false);
            var e = go.AddComponent<EscortShip>();
            e.sr = go.AddComponent<SpriteRenderer>();
            e.sr.sprite = MenuKit.S("story_ark");
            e.sr.sharedMaterial = GameManager.I.Database.spriteAlpha;
            e.sr.sortingOrder = 4;
            if (e.sr.sprite != null)
            {
                float h = e.sr.sprite.bounds.size.y;
                go.transform.localScale = Vector3.one * (Length / Mathf.Max(0.01f, h));
            }
            var dgo = new GameObject("Deflector");
            dgo.transform.SetParent(go.transform, false);
            e.deflectorSr = dgo.AddComponent<SpriteRenderer>();
            e.deflectorSr.sprite = MenuKit.S("mission_shield");
            e.deflectorSr.sharedMaterial = GameManager.I.Database.spriteAdditive;
            e.deflectorSr.sortingOrder = 5;
            if (e.deflectorSr.sprite != null)
            {
                // an upright oval around the hull, in the ark's local space
                var b = e.deflectorSr.sprite.bounds.size;
                float s = go.transform.localScale.x;
                dgo.transform.localScale = new Vector3(HalfW * 3.4f / b.x / s, HalfH * 2.5f / b.y / s, 1f);
            }
            e.health = MaxHealth;
            e.alive = true;
            e.pos = new Vector2(-Arena.HalfWidth - 3f, Arena.Bottom + LaneY);
            go.transform.position = e.pos;
            return e;
        }

        /// <summary>Hit test against the ark's hull (an ellipse).</summary>
        public bool Absorbs(Vector2 p, float r)
        {
            if (!alive || leave > 0f) return false;
            Vector2 d = p - pos;
            float nx = d.x / (HalfW + r), ny = d.y / (HalfH + r);
            return nx * nx + ny * ny < 1f;
        }

        public void Hit(float amount, Vector2 at)
        {
            if (!alive || leave > 0f) return;
            var gm = GameManager.I;
            sinceHit = 0f;
            // the deflector catches everything while it holds – heavy hits (dives, debris) drain it faster
            if (deflector >= 1f)
            {
                deflector = Mathf.Max(0f, deflector - Mathf.Ceil(amount / 3f));
                deflectFlash = 1f;
                if (Random.value < 0.5f) gm.FX.Embers(at, 3, new Color(0.5f, 0.95f, 1f), 2.5f, 0.05f);
                return;
            }
            if (ShieldGrid.TestInvulnerable) amount = 0f;   // automated test hook (-autotest-city-god)
            if (AutoTest.Requested) Debug.Log("[AUTOTEST] ark hit " + amount.ToString("F0") + " hp " + health.ToString("F0") + " at y " + at.y.ToString("F1"));
            health = Mathf.Max(0f, health - amount * Progression.Difficulty.cityDamage);
            flash = 1f;
            gm.FX.Hit(at, new Color(1f, 0.6f, 0.35f), Vector2.up, 1.4f);
            gm.Audio.Play(SfxId.ShieldHit, 0.5f, 0.7f);
            if (health < MaxHealth * 0.5f) Radio.Cue(RadioCue.EscortDamaged);
            if (health <= 0f)
            {
                alive = false;
                gm.FX.MegaExplosion(pos, new Color(1f, 0.6f, 0.3f));
                gm.CamRig.AddTrauma(0.9f);
                gm.Audio.Play(SfxId.ExplodeBoss, 0.9f);
                sr.enabled = false;
                if (Endless.Active) gm.Waves.FailMission();
                else gm.OnMissionFailed("THE ARK WAS LOST");
            }
        }

        /// <summary>Between two mission waves the ark's crew patches the hull a little.</summary>
        public void Repair(float amount) { if (alive) health = Mathf.Min(MaxHealth, health + amount); }

        /// <summary>Mission done: the ark burns for the jump point and leaves at the top.</summary>
        public void JumpOut() { if (alive) leave = 0.01f; }

        void Update()
        {
            var gm = GameManager.I;
            float dt = Time.deltaTime;
            if (dt <= 0f || !alive) return;
            t += dt;
            Vector2 target;
            if (leave > 0f)
            {
                leave += dt;
                target = pos + new Vector2(0f, 6f + leave * 14f) * dt;
                pos = target;
                if (Random.value < 0.8f) gm.FX.Trail(pos + Vector2.down * (HalfH + 0.1f), Vector2.down * 3f, 0.5f, 0.4f, new Color(0.5f, 0.85f, 1f, 0.8f));
                if (pos.y > Arena.Top + 3f) { alive = false; gameObject.SetActive(false); }
            }
            else
            {
                // glides in from the left, then weaves slowly across the low lanes – the player has to cover it
                float x = t < 4f ? Mathf.Lerp(-Arena.HalfWidth - 3f, -5f, Mathf.SmoothStep(0f, 1f, t / 4f)) : -5f * Mathf.Cos((t - 4f) * 0.22f);
                target = new Vector2(x, Arena.Bottom + LaneY + Mathf.Sin(t * 0.7f) * 0.25f);
                pos = Vector2.Lerp(pos, target, 1f - Mathf.Exp(-dt * 4f));
                if (Random.value < 0.35f) gm.FX.Trail(pos + new Vector2(Random.Range(-0.25f, 0.25f), -HalfH - 0.1f), Vector2.down * 2f, 0.3f, 0.3f, new Color(0.5f, 0.85f, 1f, 0.6f));
            }
            transform.position = pos;
            flash = Mathf.MoveTowards(flash, 0f, dt * 4f);
            sr.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.35f), flash);
            sinceHit += dt;
            // stray fire mostly drains the deflector; it recovers quickly once the fire moves away
            if (sinceHit > 1f) deflector = Mathf.Min(MaxDeflector, deflector + dt / 0.6f);
            deflectFlash = Mathf.MoveTowards(deflectFlash, 0f, dt * 3f);
            float charge = deflector / MaxDeflector;
            deflectorSr.color = new Color(0.55f, 0.95f, 1f, (deflector >= 1f ? 0.18f + 0.3f * charge : 0f) + deflectFlash * 0.5f);
            gm.UI.UpdateBossBar(Health01, 1);
        }
    }

    /// <summary>
    /// Destroy objective: the Kryth relay. Shielded while its escort lives; every cleared wave drops the shield
    /// for a short window. It answers with aimed bursts, faster while exposed.
    /// </summary>
    public class RelayStation : MonoBehaviour, ITarget
    {
        SpriteRenderer sr, shieldSr;
        float maxHp, hp, flash, fireTimer, t, shieldBlend = 1f;
        bool alive, shielded = true;
        Vector2 pos;
        const float Radius = 1.9f;

        public bool Alive => alive;
        public bool Shielded => shielded;
        public float Health01 => maxHp > 0f ? hp / maxHp : 0f;
        public bool IsTargetable => alive;
        public Vector2 Position => pos;

        bool pylon;
        float homeX;

        /// <summary>Sabotage objective: one of three shield pylons – no shield, lighter, shorter bursts.</summary>
        public static RelayStation CreatePylon(Transform parent, float hpMult, float x)
        {
            var r = Create(parent, hpMult);
            r.pylon = true;
            r.shielded = false;
            r.shieldSr.enabled = false;
            r.maxHp = r.hp = 45f * hpMult;
            r.homeX = x;
            r.pos = new Vector2(x, Arena.Top + 2f);
            r.transform.localScale *= 0.55f;
            r.sr.color = new Color(1f, 0.8f, 0.65f);
            r.fireTimer = Random.Range(2f, 4f);
            return r;
        }

        public static RelayStation Create(Transform parent, float hpMult)
        {
            var go = new GameObject("KrythRelay");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<RelayStation>();
            var db = GameManager.I.Database;
            r.sr = go.AddComponent<SpriteRenderer>();
            r.sr.sprite = MenuKit.S("mission_relay");
            r.sr.sharedMaterial = db.spriteAlpha;
            r.sr.sortingOrder = 2;
            var sgo = new GameObject("Shield");
            sgo.transform.SetParent(go.transform, false);
            r.shieldSr = sgo.AddComponent<SpriteRenderer>();
            r.shieldSr.sprite = MenuKit.S("mission_shield");
            r.shieldSr.sharedMaterial = db.spriteAdditive;
            r.shieldSr.sortingOrder = 3;
            if (r.sr.sprite != null) go.transform.localScale = Vector3.one * (Radius * 2.4f / Mathf.Max(0.01f, r.sr.sprite.bounds.size.x));
            r.maxHp = r.hp = 110f * hpMult;
            r.alive = true;
            r.pos = new Vector2(0f, Arena.Top + 3f);
            go.transform.position = r.pos;
            GameManager.I.Combat.Register(r);
            return r;
        }

        public void SetShield(bool on)
        {
            if (!alive || shielded == on) return;
            shielded = on;
            var gm = GameManager.I;
            gm.Audio.Play(on ? SfxId.ShieldUp : SfxId.ShieldDown, 0.8f);
            if (AutoTest.Requested) Debug.Log("[AUTOTEST] relay shield " + (on ? "up" : "down") + " hp " + Health01.ToString("F2"));
            if (!on) gm.UI.Announce(Loc.T("RELAY SHIELD DOWN"), Theme.Accent2, 1.4f);
        }

        public bool Overlaps(Vector2 p, float r) => alive && (p - pos).sqrMagnitude < (Radius + r) * (Radius + r);

        public bool OverlapsColumn(float x, float halfWidth, float yMin, out Vector2 hitPoint)
        {
            hitPoint = new Vector2(x, pos.y - Radius * 0.8f);
            return alive && Mathf.Abs(x - pos.x) < Radius + halfWidth && pos.y > yMin;
        }

        public void TakeDamage(float amount, Vector2 point, DamageKind kind)
        {
            if (!alive) return;
            var gm = GameManager.I;
            if (shielded)
            {
                // the shield eats the shot
                shieldBlend = 1.6f;
                if (Random.value < 0.3f) gm.FX.Embers(point, 2, new Color(1f, 0.55f, 0.9f), 2f, 0.05f);
                return;
            }
            hp -= amount;
            flash = 1f;
            if (hp > 0f) return;
            alive = false;
            gm.Combat.Unregister(this);
            gm.FX.MegaExplosion(pos, new Color(1f, 0.4f, 0.85f));
            gm.FX.Shockwave(pos, 14f, new Color(1f, 0.5f, 0.9f), 0.8f);
            gm.CamRig.AddTrauma(1f);
            gm.Audio.Play(SfxId.ExplodeBoss);
            gm.Score.Add(5000);
            sr.enabled = false;
            shieldSr.enabled = false;
        }

        void Update()
        {
            var gm = GameManager.I;
            float dt = Time.deltaTime;
            if (dt <= 0f || !alive) return;
            t += dt;
            // descends into position, then sways slowly
            Vector2 home = pylon ? new Vector2(homeX + Mathf.Sin(t * 0.4f + homeX) * 0.8f, Arena.Top - 4.0f)
                : new Vector2(Mathf.Sin(t * 0.3f) * 3.5f, Arena.Top - 4.1f);
            pos = Vector2.Lerp(pos, home, 1f - Mathf.Exp(-dt * (t < 4f ? 1.2f : 3f)));
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * 4f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            sr.color = Color.Lerp(pylon ? new Color(1f, 0.8f, 0.65f) : Color.white, new Color(1f, 0.7f, 0.95f), flash);
            shieldBlend = Mathf.MoveTowards(shieldBlend, shielded ? 1f : 0f, dt * 3f);
            shieldSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(shieldBlend) * (0.75f + 0.25f * Mathf.Sin(t * 5f)));
            if (!pylon) gm.UI.UpdateBossBar(Health01, shielded ? 1 : 2);

            // aimed bursts at the player, faster while the shield is down
            if (t < 4f || gm.Player == null || !gm.Player.IsAlive || gm.RunEnding) return;
            fireTimer -= dt;
            if (fireTimer > 0f) return;
            fireTimer = (pylon ? 3.2f : shielded ? 2.6f : 1.5f) / Mathf.Max(0.5f, Progression.Difficulty.fire);
            Vector2 dir = (gm.Player.AimPoint - pos).normalized;
            float speed = 6.2f * gm.Waves.BulletSpeedMultiplier;
            int spread = pylon ? 1 : 2;
            for (int i = -spread; i <= spread; i++)
            {
                float a = i * 9f * Mathf.Deg2Rad;
                Vector2 v = new Vector2(dir.x * Mathf.Cos(a) - dir.y * Mathf.Sin(a), dir.x * Mathf.Sin(a) + dir.y * Mathf.Cos(a));
                gm.Combat.FireEnemy(pos + v * 1.2f, v * speed, gm.Database.orbViolet, 0.15f);
            }
            gm.Audio.Play(SfxId.EnemyHeavy, 0.55f, 0.8f);
        }

        void OnDestroy()
        {
            if (GameManager.I != null && GameManager.I.Combat != null) GameManager.I.Combat.Unregister(this);
        }
    }
}
