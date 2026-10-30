using System.Collections;
using UnityEngine;

namespace Starfall
{
    /// <summary>Player movement, dash, damage, shield, death and respawn. Firing lives in <see cref="PlayerWeapons"/>.</summary>
    [RequireComponent(typeof(PlayerWeapons))]
    public class PlayerShip : MonoBehaviour
    {
        [Header("Visuals")]
        public Transform visualRoot;
        public SpriteRenderer body;
        public SpriteRenderer[] flames;
        public SpriteRenderer shieldBubble;
        public SpriteRenderer engineGlow;

        GameDatabase db;
        PlayerTuning cfg;
        PlayerWeapons weapons;
        MaterialPropertyBlock mpb;

        float vx, vy;
        float lastDir = 1f;
        float dashTimer, dashCooldown, dashDir, afterimageTimer;
        float invulnerable;
        float flash;
        Color flashColor = Color.white;
        float recoil;
        float spawnAnim = 1f;
        int hull;
        bool alive;
        bool menuMode;
        bool nearMissThisDash;
        float shieldPulse;
        ShipDefinition ship;
        int maxHull = 3;
        float maxSpeed = 13f;
        float dashCd = 1.1f;

        public int Hull => hull;
        public Vector2 Velocity => new Vector2(vx, vy);
        public int MaxHull => maxHull;
        public ShipDefinition Ship => ship;
        public bool IsAlive => alive && !menuMode;
        public bool IsDashing => dashTimer > 0f;
        public float HitRadius => ship != null ? ship.hitRadius : cfg.hitRadius;
        /// <summary>Local width / nose height of the current hull (muzzle placement).</summary>
        public float ShipWidth { get; private set; } = 1.6f;
        public float NoseY { get; private set; } = 0.7f;
        float visualScale = 1f;
        public Vector2 Position => transform.position;
        /// <summary>Where aimed enemy attacks go: the ship, or the Phantom Dash decoy while it lives.</summary>
        public Vector2 AimPoint
        {
            get
            {
                var fx = GameManager.I != null ? GameManager.I.Effects : null;
                return fx != null && fx.DecoyActive ? fx.DecoyPos : (Vector2)transform.position;
            }
        }
        public Sprite ShipSprite => body.sprite;
        public Vector3 ShipScale => body.transform.lossyScale;
        public float DashReady01 => 1f - Mathf.Clamp01(dashCooldown / Mathf.Max(0.1f, CurrentDashCooldown));
        float CurrentDashCooldown => dashCd * (GameManager.I != null && GameManager.I.Upgrades != null ? GameManager.I.Upgrades.DashCooldownMult : 1f);
        public PlayerWeapons Weapons => weapons;
        public bool HitThisWave { get; set; }
        /// <summary>Test harness only: ignores all damage.</summary>
        public static bool GodMode;

        public bool CanBeHit
        {
            get
            {
                var gm = GameManager.I;
                return alive && !menuMode && invulnerable <= 0f && dashTimer <= 0f && gm.State == GameState.Playing && !gm.RunEnding && !GodMode;
            }
        }

        public void Init(GameDatabase database)
        {
            db = database;
            cfg = db.player;
            weapons = GetComponent<PlayerWeapons>();
            weapons.Init(db, this);
            mpb = new MaterialPropertyBlock();
            gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ lifecycle
        /// <summary>Applies the hangar ship (speed, hull, dash, tint).</summary>
        public void ApplyShip(ShipDefinition s)
        {
            ship = s;
            maxHull = s != null ? s.hull : cfg.hullPerLife;
            maxSpeed = s != null ? s.speed : cfg.maxSpeed;
            dashCd = s != null ? s.dashCooldown : cfg.dashCooldown;
            body.color = s != null ? s.tint : Color.white;
            if (s != null && s.sprite != null) body.sprite = s.sprite;
            visualScale = s != null ? s.visualScale : 1f;
            var size = body.sprite.bounds.size * visualScale;
            ShipWidth = size.x;
            NoseY = size.y * 0.42f;
            LayoutEngines(s);
        }

        /// <summary>Places one flame per engine nozzle of the hull (creates extra flames on demand).</summary>
        void LayoutEngines(ShipDefinition s)
        {
            var engines = s != null && s.engines != null && s.engines.Length > 0 ? s.engines : new[] { new Vector2(0.5f, 0.915f), new Vector2(0.355f, 0.915f), new Vector2(0.645f, 0.915f) };
            if (flames.Length < engines.Length)
            {
                var list = new System.Collections.Generic.List<SpriteRenderer>(flames);
                while (list.Count < engines.Length) list.Add(Instantiate(flames[0], flames[0].transform.parent));
                flames = list.ToArray();
            }
            var size = body.sprite.bounds.size;
            for (int i = 0; i < flames.Length; i++)
            {
                bool on = i < engines.Length;
                flames[i].gameObject.SetActive(on);
                if (!on) continue;
                var e = engines[i];
                flames[i].transform.localPosition = new Vector3((e.x - 0.5f) * size.x, (0.5f - e.y) * size.y + 0.02f, 0f);
            }
            flameScale = Mathf.Lerp(1f, 1.3f, Mathf.InverseLerp(1.6f, 2.6f, size.y * visualScale));
            if (engineGlow != null) engineGlow.transform.localPosition = new Vector3(0f, (0.5f - engines[0].y) * size.y, 0f);
        }

        float flameScale = 1f;

        public void AddMaxHull(int n)
        {
            maxHull += n;
            hull = Mathf.Min(maxHull, hull + n);
        }

        /// <summary>Risk cards (Glass Cannon): lowers the maximum hull but never below one.</summary>
        public void RemoveMaxHull(int n)
        {
            maxHull = Mathf.Max(1, maxHull - n);
            hull = Mathf.Clamp(hull, 1, maxHull);
        }

        public void SetMenuMode(bool on)
        {
            menuMode = on;
            if (on)
            {
                gameObject.SetActive(true);
                alive = true;
                // right third of the frame, clear of the menu column
                transform.position = new Vector3(Arena.ViewHalfWidth * 0.36f, Arena.Bottom + 6.2f, 0f);
                visualRoot.gameObject.SetActive(true);
                weapons.ResetAll();
                shieldBubble.enabled = false;
            }
        }

        public void BeginRun()
        {
            gameObject.SetActive(true);
            menuMode = false;
            weapons.ResetAll();
            HitThisWave = false;
            SpawnShip(true);
            if (ship != null && ship.startShield) weapons.GrantShield();
        }

        public void Deactivate()
        {
            StopAllCoroutines();
            alive = false;
            weapons.ResetAll();
            gameObject.SetActive(false);
        }

        void SpawnShip(bool firstSpawn)
        {
            hull = maxHull;
            alive = true;
            vx = 0f;
            vy = 0f;
            dashTimer = 0f;
            dashCooldown = 0f;
            invulnerable = firstSpawn ? 1.0f : 2.6f;
            spawnAnim = 0f;
            visualRoot.gameObject.SetActive(true);
            transform.position = new Vector3(0f, Arena.PlayerY, 0f);
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            float dt = Time.deltaTime;
            AnimateVisuals(dt);
            if (menuMode || !alive || dt <= 0f) return;

            var gm = GameManager.I;
            bool controllable = gm.State == GameState.Playing && !gm.RunEnding;
            float input = controllable ? GameInput.Move : 0f;

            // --- horizontal movement: fast acceleration, faster braking, instant reversal feel
            float target = input * maxSpeed * gm.Upgrades.SpeedMult;
            float rate;
            if (Mathf.Abs(target) < 0.01f) rate = cfg.deceleration;
            else if (Mathf.Sign(target) != Mathf.Sign(vx) && Mathf.Abs(vx) > 0.01f) rate = cfg.deceleration * 1.4f;
            else rate = cfg.acceleration;
            vx = Mathf.MoveTowards(vx, target, rate * dt);
            if (Mathf.Abs(input) > 0.1f) lastDir = Mathf.Sign(input);

            // --- dash
            dashCooldown -= dt;
            if (controllable && dashCooldown <= 0f && dashTimer <= 0f && GameInput.DashPressed)
            {
                dashDir = Mathf.Abs(input) > 0.1f ? Mathf.Sign(input) : (Mathf.Abs(vx) > 0.5f ? Mathf.Sign(vx) : lastDir);
                // card Kinetic Dash: a longer ram
                dashTimer = cfg.dashDuration * (gm.Upgrades.Level(UpgradeId.KineticDash) > 0 ? 1.3f : 1f);
                dashCooldown = CurrentDashCooldown;
                gm.Effects?.OnDash(transform.position);
                nearMissThisDash = false;
                int nova = gm.Upgrades.DashNova;
                if (nova > 0)
                {
                    float r = 2.2f + 0.6f * nova;
                    gm.Combat.RadialBlast(transform.position, r, 3f * nova * gm.Upgrades.DamageMult);
                    gm.FX.Shockwave(transform.position, r * 2.2f, new Color(0.5f, 1f, 1f), 0.35f);
                }
                afterimageTimer = 0f;
                gm.Audio.Play(SfxId.Dash);
                gm.FX.Flash(transform.position, 1.6f, new Color(0.4f, 0.9f, 1f, 0.8f), 0.12f);
                gm.CamRig.Kick(new Vector2(dashDir * 0.12f, 0f));
            }

            Vector3 pos = transform.position;
            if (dashTimer > 0f)
            {
                dashTimer -= dt;
                pos.x += dashDir * cfg.dashDistance / cfg.dashDuration * dt;
                gm.Effects?.WhileDashing(pos);
                vx = dashDir * maxSpeed;
                afterimageTimer -= dt;
                if (afterimageTimer <= 0f)
                {
                    afterimageTimer = 0.018f;
                    gm.FX.Afterimage(body.sprite, body.transform.position, body.transform.rotation, body.transform.lossyScale, new Color(0.3f, 0.85f, 1f, 0.55f), 0.22f);
                }
                if (dashTimer <= 0f) invulnerable = Mathf.Max(invulnerable, 0.1f);
            }
            else
            {
                pos.x += vx * dt;
            }

            float limit = Arena.HalfWidth - Mathf.Max(0.8f, ShipWidth * 0.45f);
            if (pos.x > limit || pos.x < -limit)
            {
                pos.x = Mathf.Clamp(pos.x, -limit, limit);
                vx = 0f;
            }
            // vertical strafing inside the flight corridor above the dome
            float inputY = controllable ? GameInput.MoveY : 0f;
            float targetY = inputY * maxSpeed * 0.7f * gm.Upgrades.SpeedMult;
            vy = Mathf.MoveTowards(vy, targetY, (Mathf.Abs(targetY) < 0.01f ? cfg.deceleration : cfg.acceleration) * dt);
            pos.y += vy * dt;
            if (pos.y < Arena.PlayerY || pos.y > Arena.PlayerMaxY)
            {
                pos.y = Mathf.Clamp(pos.y, Arena.PlayerY, Arena.PlayerMaxY);
                vy = 0f;
            }
            transform.position = pos;

            if (invulnerable > 0f) invulnerable -= dt;
            weapons.Tick(dt, controllable && GameInput.Fire);
            if (controllable && GameInput.SurgePressed) gm.Grid.TrySurge();
        }

        void AnimateVisuals(float dt)
        {
            float t = Time.time;
            if (spawnAnim < 1f) spawnAnim = Mathf.Min(1f, spawnAnim + dt * 1.8f);
            float rise = 1f - Mathf.Pow(1f - spawnAnim, 3f);

            float bank = Mathf.Clamp(vx / Mathf.Max(1f, maxSpeed), -1f, 1f);
            float roll = 1f;
            if (dashTimer > 0f)
            {
                float k = 1f - Mathf.Clamp01(dashTimer / cfg.dashDuration);
                roll = Mathf.Abs(Mathf.Cos(k * Mathf.PI)); // barrel roll squash
            }
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 1.2f);
            float bob = menuMode ? Mathf.Sin(t * 1.6f) * 0.18f : Mathf.Sin(t * 3f) * 0.04f;
            visualRoot.localPosition = new Vector3(0f, bob - recoil - (1f - rise) * 3.5f, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, -bank * 9f);
            visualRoot.localScale = new Vector3((1f - Mathf.Abs(bank) * 0.16f) * Mathf.Max(0.12f, roll) * visualScale, visualScale, 1f);

            // engine flames flicker and stretch with thrust
            float thrust = 1f + Mathf.Abs(bank) * 0.25f + (dashTimer > 0f ? 0.8f : 0f) + (weapons != null && weapons.OverdriveActive ? 0.3f : 0f);
            for (int i = 0; i < flames.Length; i++)
            {
                float f = 0.85f + Mathf.PerlinNoise(t * 18f, i * 3.1f) * 0.35f;
                var s = flames[i].transform;
                float baseScale = (flames.Length > 2 && i == 0 ? 1f : 0.8f) * flameScale;
                s.localScale = new Vector3(baseScale * (0.9f + f * 0.1f), baseScale * f * thrust, 1f);
                flames[i].color = weapons != null && weapons.OverdriveActive ? new Color(1f, 0.75f, 0.5f, 1f) : Color.white;
            }
            if (engineGlow != null) engineGlow.color = new Color(0.3f, 0.8f, 1f, 0.35f + 0.1f * Mathf.Sin(t * 20f));

            // engine trail particles
            var gm = GameManager.I;
            if (gm != null && alive && visualRoot.gameObject.activeSelf && dt > 0f && Random.value < 0.8f)
            {
                Vector2 basePos = (Vector2)flames[0].transform.position + new Vector2(Random.Range(-0.08f, 0.08f), -0.25f);
                Color tc = weapons != null && weapons.OverdriveActive ? new Color(1f, 0.55f, 0.2f, 0.7f) : new Color(0.25f, 0.7f, 1f, 0.6f);
                gm.FX.Trail(basePos, new Vector2(-vx * 0.05f, -Random.Range(3f, 5f)), Random.Range(0.12f, 0.22f), Random.Range(0.18f, 0.3f), tc);
            }

            // hit flash + invulnerability blink
            flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            bool blink = invulnerable > 0f && !menuMode && Mathf.Repeat(Time.time * 14f, 1f) < 0.45f;
            body.GetPropertyBlock(mpb);
            mpb.SetFloat("_Flash", Mathf.Max(flash, blink ? 0.55f : 0f));
            mpb.SetColor("_FlashColor", blink && flash <= 0.01f ? new Color(0.6f, 0.95f, 1f) : flashColor);
            body.SetPropertyBlock(mpb);

            // shield bubble
            bool shield = weapons != null && weapons.ShieldActive && alive;
            shieldBubble.enabled = shield;
            if (shield)
            {
                shieldPulse = Mathf.MoveTowards(shieldPulse, 0f, dt * 3f);
                float expiring = weapons.ShieldTime01 < 0.2f && Mathf.Repeat(t * 6f, 1f) < 0.4f ? 0.35f : 1f;
                float s = (1.55f + Mathf.Sin(t * 4f) * 0.03f + shieldPulse * 0.25f) * Mathf.Max(1f, ShipWidth / 1.6f);
                shieldBubble.transform.localScale = new Vector3(s, s, 1f);
                shieldBubble.transform.localRotation = Quaternion.Euler(0f, 0f, t * 20f);
                shieldBubble.color = new Color(0.6f, 1f, 0.9f, (0.55f + 0.35f * weapons.ShieldHits / Mathf.Max(1f, db.weapons.shieldHits) + shieldPulse * 0.4f) * expiring);
            }
        }

        public void Recoil(float amount)
        {
            recoil = Mathf.Max(recoil, amount);
        }

        // ------------------------------------------------------------------ damage
        public void TakeHit(Vector2 source)
        {
            if (!CanBeHit) return;
            var gm = GameManager.I;
            Vector2 dir = ((Vector2)transform.position - source).normalized;

            if (weapons.ShieldActive)
            {
                weapons.AbsorbShieldHit();
                shieldPulse = 1f;
                invulnerable = 0.35f;
                gm.Audio.Play(SfxId.ShieldHit);
                gm.FX.Hit(source, new Color(0.5f, 1f, 0.9f), -dir, 1.5f);
                gm.CamRig.AddTrauma(0.2f);
                return;
            }

            if (gm.InSimulation)
            {
                // training: the hit registers (and blocks the shot) but costs nothing
                gm.Training?.OnShipHit();
                invulnerable = 0.15f;
                flash = 0.8f;
                flashColor = new Color(0.5f, 0.9f, 1f);
                gm.Audio.Play(SfxId.ShieldHit, 0.6f, 1.2f);
                gm.FX.Hit(source, new Color(0.5f, 0.9f, 1f), -dir, 1.2f);
                return;
            }
            hull--;
            HitThisWave = true;
            if (hull == 1 && maxHull > 1) Radio.Cue(RadioCue.LowHull);
            gm.Effects?.OnPlayerHullLost(transform.position);
            gm.Upgrades.OnPlayerHit();
            gm.Score.BreakCombo(true);
            gm.Audio.Play(SfxId.PlayerHit);
            gm.Post.Damage();
            gm.CamRig.AddTrauma(0.55f);
            gm.CamRig.Kick(dir * 0.35f);
            gm.TimeCtl.HitStop(0.09f);
            gm.FX.Hit(transform.position, new Color(1f, 0.4f, 0.4f), dir, 2.5f);
            gm.FX.Sparks(transform.position, 14, new Color(1f, 0.6f, 0.4f), 9f);
            flash = 1f;
            flashColor = new Color(1f, 0.25f, 0.25f);
            gm.UI.FlashScreen(new Color(1f, 0.1f, 0.15f), 0.18f, 0.25f);

            if (hull <= 0) StartCoroutine(DeathRoutine());
            else invulnerable = cfg.invulnerableTime;
        }

        /// <summary>Contact with a kamikaze or asteroid.</summary>
        public void TakeContactHit(Vector2 source)
        {
            TakeHit(source);
        }

        public void OnNearMiss(Vector2 bulletPos)
        {
            if (nearMissThisDash) return;
            nearMissThisDash = true;
            var gm = GameManager.I;
            gm.Score.Add(500);
            gm.Score.KeepAlive(1.2f);
            gm.UI.ScorePopupText(transform.position + Vector3.up * 1.1f, Loc.T("PERFECT DODGE +500"), new Color(0.5f, 1f, 1f), true);
            gm.TimeCtl.SlowMotion(0.35f, 0.18f);
            gm.Audio.Play(SfxId.Combo, 0.8f, 1.6f);
            Achievements.OnPerfectDodge();
            gm.Effects?.OnPerfectDodge();
            if (gm.Upgrades.Afterburner)
            {
                // card: AFTERBURNER – a perfect dodge refunds the dash and overdrives the guns
                dashCooldown = 0f;
                weapons.GrantOverdrive(3f);
                gm.UI.Announce(Loc.T("AFTERBURNER"), new Color(1f, 0.7f, 0.3f), 0.8f);
            }
            gm.FX.Flash(bulletPos, 1.2f, new Color(0.5f, 1f, 1f), 0.15f);
        }

        IEnumerator DeathRoutine()
        {
            var gm = GameManager.I;
            alive = false;
            weapons.ResetAll();
            gm.Audio.SetLaser(false);
            Vector2 p = transform.position;
            gm.FX.Explosion(p, ExplosionSize.Large, new Color(0.3f, 0.8f, 1f));
            gm.FX.Shockwave(p, 9f, new Color(0.5f, 0.9f, 1f), 0.7f);
            gm.Audio.Play(SfxId.PlayerExplode);
            gm.CamRig.AddTrauma(1f);
            gm.CamRig.Punch(1f);
            gm.Post.Chroma(1f);
            gm.Post.Bloom(0.8f);
            gm.TimeCtl.HitStop(0.14f);
            visualRoot.gameObject.SetActive(false);
            shieldBubble.enabled = false;

            yield return new WaitForSeconds(0.35f);
            gm.Combat.ClearEnemyShots(true);
            yield return new WaitForSeconds(cfg.respawnDelay);

            if (gm.OnPlayerDestroyed())
            {
                SpawnShip(false);
                gm.Audio.Play(SfxId.ShieldUp, 0.7f);
                gm.UI.Announce(Loc.T("SHIP RESTORED"), new Color(0.4f, 0.9f, 1f), 1.2f);
            }
        }

        public void Collect(PowerUpType type, Vector2 at)
        {
            weapons.Collect(type, at);
            if (type == PowerUpType.Repair)
            {
                if (hull < maxHull) hull++;
                else
                {
                    GameManager.I.Score.Add(2500);
                    GameManager.I.UI.ScorePopupText(transform.position + Vector3.up, Loc.T("HULL FULL +2500"), new Color(1f, 0.5f, 0.7f), true);
                }
            }
            flash = 0.6f;
            flashColor = Color.white;
        }
    }
}
