using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Pooled enemy. One component handles all archetypes; <see cref="EnemyDefinition.kind"/> selects
    /// movement and attack behaviour. Every dangerous attack is telegraphed (glow, shake or warning lines).
    ///
    /// Damage model: shield (regenerates) → armour (flat reduction per hit) → health. Veterans are stronger
    /// variants of regular enemies; numbers come from <see cref="CombatTuning"/> and <see cref="WaveScaling"/>.
    /// </summary>
    public class Enemy : MonoBehaviour, ITarget
    {
        public SpriteRenderer body;
        public SpriteRenderer glow;

        enum State { Inactive, Waiting, Entering, Formation, Strafing, Diving, Free, Hover, Leaving, Attached }
        enum Attack { None, Single, AimedPair, HeavyFan, StrafeBurst, Dive, EliteAimed, EliteRing, EliteSpread, Mortar, WardenLink, EliteLance, LayMines, Snipe, LaunchDrones }

        EnemyDefinition def;
        State state;
        Formation formation;
        int slot = -1;
        float hp, maxHp;
        Vector2 pos, vel;
        float waitTimer;

        // bezier path
        Vector2 p0, p1, p2, pEnd;
        float pathT, pathDur;
        bool pathToSlot;
        State afterPath;

        // attacks
        Attack pending;
        Attack lastSpecial;
        float telegraph, telegraphDur;
        float attackTimer;
        int burstLeft;
        float burstTimer;
        Attack burstKind;
        Vector2 fanDir;
        SpriteRenderer[] lines;
        const int FanCount = 5;
        int variant;
        float diveTime;
        Vector2 aimPoint;

        // elite
        float eliteTime;
        int elitePatterns;
        float eliteCenter;
        bool eliteShielded;
        readonly Attack[] eliteBag = { Attack.EliteAimed, Attack.EliteRing, Attack.EliteSpread, Attack.EliteLance };
        int eliteBagIndex = 99;

        // defence
        float shield, maxShield, armor;
        float sinceDamage = 99f;
        float shieldFlash;
        bool veteran;

        // evasion
        float dodgeOffset, dodgeTarget, dodgeHold, dodgeCd;

        // warden
        float wardenTimer;
        readonly Enemy[] linkTargets = new Enemy[4];
        int linkCount;

        // boss parts / hazards
        Boss ownerBoss;
        int podIndex;
        float mineTimer;

        // presentation
        float flash;
        float hitSoundTimer;
        float spin;
        MaterialPropertyBlock mpb;
        float hpScale = 1f;
        bool registered;
        SpriteRenderer shieldSr, barBg, barFill, barShield;
        float barShow;
        static Sprite white;

        // telemetry
        float firstHitTime;
        int hitsTaken;

        static CombatTuning T => CombatTuning.Current;

        public EnemyDefinition Definition => def;
        public EnemyKind Kind => def != null ? def.kind : EnemyKind.Scout;
        public EnemyRole Role => def != null ? def.role : EnemyRole.Standard;
        public bool Alive => state != State.Inactive;
        public bool HoldsSlot => state == State.Formation && slot >= 0;
        public bool InFormationIdle => state == State.Formation && pending == Attack.None && burstLeft == 0;
        public bool CountsForWave { get; private set; }
        public bool IsVeteran => veteran;
        public bool HasShield => shield > 0.05f;
        public float Health01 => maxHp > 0f ? hp / maxHp : 0f;
        public float MaxHealth => maxHp;
        /// <summary>Prototype Bounty Board: this enemy pays credits when killed.</summary>
        public bool Marked { get; set; }
        /// <summary>Collect missions: this ship carries a data core and drops it when shot down.</summary>
        public bool DataCourier { get; set; }
        float chill;

        /// <summary>Card Cryo Rounds: everything this enemy does runs slower, and it takes more damage.</summary>
        public void Chill(float seconds)
        {
            if (def != null && def.kind == EnemyKind.Asteroid) return;
            chill = Mathf.Max(chill, seconds);
        }
        public int Slot => slot;
        public Vector2 Position => pos;
        public Vector2 Velocity => state == State.Entering || state == State.Formation ? Vector2.zero : vel;
        /// <summary>True while the enemy flies freely and can ram the player.</summary>
        public bool IsRamming => state == State.Diving || (state == State.Free && def.kind != EnemyKind.Mine && def.kind != EnemyKind.Bomb);
        float Radius => def.hitRadius * def.scale;

        bool diveAtEscort;
        // dome breaker: the dome section it dives at (x)
        float breakerX;
        bool breakerDive;

        public bool IsTargetable => state != State.Inactive && state != State.Waiting && pos.y < Arena.Top + 0.1f && pos.y > Arena.Bottom - 0.5f;

        void Awake()
        {
            mpb = new MaterialPropertyBlock();
        }

        void EnsureVisuals()
        {
            if (shieldSr != null) return;
            var db = GameManager.I.Database;
            if (white == null) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            var sgo = new GameObject("Shield");
            sgo.transform.SetParent(transform, false);
            shieldSr = sgo.AddComponent<SpriteRenderer>();
            shieldSr.sprite = db.shield;
            shieldSr.sharedMaterial = db.spriteAdditive;
            shieldSr.sortingOrder = body.sortingOrder + 2;
            shieldSr.enabled = false;
            barBg = MakeBar("HpBg", db, 30);
            barFill = MakeBar("HpFill", db, 31);
            barShield = MakeBar("HpShield", db, 32);
        }

        SpriteRenderer MakeBar(string n, GameDatabase db, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform.parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = white;
            sr.sharedMaterial = db.spriteAlpha;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        // ------------------------------------------------------------------ spawning
        void Activate(EnemyDefinition d, float hpMultiplier, bool counts)
        {
            EnsureVisuals();
            def = d;
            hpScale = hpMultiplier;
            maxHp = Mathf.Max(1f, Mathf.Round(d.maxHealth * hpMultiplier));
            hp = maxHp;
            int wave = GameManager.I.Waves != null ? Mathf.Max(1, GameManager.I.Waves.ThreatWave) : 1;
            armor = d.armor > 0f ? d.armor + WaveScaling.ArmorBonus(wave) : 0f;
            if (d.role != EnemyRole.BossPart && d.role != EnemyRole.Hazard) armor += DailyChallenge.ArmorBonus;
            maxShield = d.shield * hpMultiplier;
            shield = maxShield;
            sinceDamage = 99f;
            veteran = false;
            body.sprite = d.sprite;
            body.color = Color.white;
            transform.localScale = Vector3.one * d.scale;
            glow.color = WithAlpha(d.glowColor, 0.35f);
            glow.transform.localScale = Vector3.one * 2.2f;
            flash = 0f;
            pending = Attack.None;
            lastSpecial = Attack.None;
            burstLeft = 0;
            telegraph = 0f;
            variant = 0;
            attackTimer = Random.Range(d.attackCooldown.x, d.attackCooldown.y);
            CountsForWave = counts;
            spin = 0f;
            dodgeOffset = dodgeTarget = dodgeHold = 0f;
            dodgeCd = Random.Range(0.4f, 1.4f);
            wardenTimer = Random.Range(2.5f, T != null ? T.wardenInterval : 6f);
            eliteShielded = false;
            eliteBagIndex = 99;
            ownerBoss = null;
            mineTimer = 0f;
            barShow = 0f;
            firstHitTime = -1f;
            hitsTaken = 0;
            transform.rotation = Quaternion.identity;
            SetVisible(true);
            ApplyFlash();
            if (!registered)
            {
                GameManager.I.Combat.Register(this);
                registered = true;
            }
        }

        /// <summary>Promotes the enemy to a veteran: more health, a shield and faster attacks.</summary>
        void MakeVeteran()
        {
            if (T == null) return;
            veteran = true;
            maxHp = Mathf.Round(maxHp * T.veteranHp);
            hp = maxHp;
            maxShield += maxHp * T.veteranShield;
            shield = maxShield;
            attackTimer *= T.veteranCooldown;
            glow.color = WithAlpha(Color.Lerp(def.glowColor, Color.white, 0.35f), 0.55f);
            glow.transform.localScale = Vector3.one * 2.7f;
            if (def.veteranSprite != null) body.sprite = def.veteranSprite;
        }

        void ApplyVariant(int variantIndex)
        {
            if (def.variants == null || def.variants.Length == 0 || variantIndex <= 0) return;
            var s = def.variants[(variantIndex - 1) % def.variants.Length];
            if (s != null) body.sprite = s;
        }

        public void SpawnInFormation(EnemyDefinition d, Formation f, int slotIndex, Vector2 from, float delay, float hpMultiplier, int variantIndex = 0)
        {
            Activate(d, hpMultiplier, true);
            ApplyVariant(variantIndex);
            int wave = GameManager.I.Waves.ThreatWave;
            if (d.role != EnemyRole.Hazard && d.role != EnemyRole.Elite && Random.value < WaveScaling.VeteranChance(wave))
            {
                MakeVeteran();
                Tutorial.Trigger(TutorialHint.Veteran);
            }
            if (d.kind == EnemyKind.Warden) Tutorial.Trigger(TutorialHint.Warden);
            formation = f;
            slot = slotIndex;
            pos = from;
            transform.position = pos;
            waitTimer = delay;
            state = State.Waiting;
            SetVisible(false);
            Vector2 target = f.SlotWorld(slotIndex);
            float side = Mathf.Sign(from.x == 0f ? 1f : from.x);
            p0 = from;
            p1 = new Vector2(from.x * 0.25f, Random.Range(-2f, 1f));
            p2 = new Vector2(target.x - side * 3f, target.y + 2.5f);
            pathDur = Random.Range(1.6f, 2.0f);
            pathT = 0f;
            pathToSlot = true;
            afterPath = State.Formation;
        }

        public void SpawnFree(EnemyDefinition d, Vector2 at, Vector2 velocity, float hpMultiplier, Sprite overrideSprite = null)
        {
            Activate(d, hpMultiplier, false);
            if (overrideSprite != null) body.sprite = overrideSprite;
            slot = -1;
            pos = at;
            vel = velocity;
            spin = d.kind == EnemyKind.Mine ? Random.Range(-90f, 90f) : Random.Range(-60f, 60f);
            state = State.Free;
            transform.position = pos;
        }

        public void SpawnElite(EnemyDefinition d, float hpMultiplier)
        {
            Activate(d, hpMultiplier, true);
            ApplyVariant(Random.Range(0, 1 + (d.variants != null ? d.variants.Length : 0)));
            slot = -1;
            bool left = Random.value < 0.5f;
            pos = new Vector2(left ? -Arena.ViewHalfWidth - 2f : Arena.ViewHalfWidth + 2f, 3.5f);
            eliteCenter = 0f;
            eliteTime = left ? -Mathf.PI * 0.5f / 0.75f : Mathf.PI * 0.5f / 0.75f;
            elitePatterns = 0;
            Vector2 hover = HoverPoint(eliteTime);
            StartPath(pos, new Vector2(pos.x * 0.5f, 1.5f), new Vector2(hover.x, hover.y - 2f), hover, 2.0f, State.Hover, false);
            attackTimer = 1.2f;
            GameManager.I.Audio.Play(SfxId.KamikazeDive, 0.8f, 0.6f);
        }

        public void SpawnDrone(EnemyDefinition d, Vector2 at, float hpMultiplier)
        {
            Activate(d, hpMultiplier, false);
            slot = -1;
            pos = at;
            vel = new Vector2(Random.Range(-3f, 3f), -2.5f);
            state = State.Free;
            pending = Attack.Dive;
            telegraphDur = telegraph = 0.55f;
            transform.position = pos;
        }

        /// <summary>Boss part (shield generator pod) that rides along with its boss.</summary>
        public void SpawnAttached(EnemyDefinition d, Boss boss, int index, float hpMultiplier)
        {
            Activate(d, hpMultiplier, false);
            ownerBoss = boss;
            podIndex = index;
            slot = -1;
            pos = boss.PodWorld(index);
            state = State.Attached;
            transform.position = pos;
            flash = 1f;
        }

        void StartPath(Vector2 a, Vector2 b, Vector2 c, Vector2 end, float duration, State then, bool toSlot)
        {
            p0 = a;
            p1 = b;
            p2 = c;
            pEnd = end;
            pathT = 0f;
            pathDur = duration;
            pathToSlot = toSlot;
            afterPath = then;
            state = State.Entering;
        }

        void SetVisible(bool v)
        {
            body.enabled = v;
            glow.enabled = v;
            if (!v && shieldSr != null)
            {
                shieldSr.enabled = false;
                barBg.enabled = barFill.enabled = barShield.enabled = false;
            }
        }

        static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        // ------------------------------------------------------------------ commands from WaveDirector
        public void FireBasic()
        {
            if (!InFormationIdle) return;
            switch (def.kind)
            {
                case EnemyKind.Scout:
                    Shoot(Vector2.down * def.bulletSpeed, GameManager.I.Database.orbOrange, 0.13f);
                    GameManager.I.Audio.Play(SfxId.EnemyShoot, 0.45f);
                    break;
                case EnemyKind.Assault:
                    BeginTelegraph(Attack.AimedPair, def.telegraphTime);
                    break;
                case EnemyKind.Destroyer:
                case EnemyKind.Minelayer:
                    BeginTelegraph(Attack.Single, 0.3f);
                    break;
            }
        }

        /// <summary>Kamikaze dive. Later waves unlock zig-zag and feint dives so dives stay readable but varied.</summary>
        public bool StartDive()
        {
            if (!InFormationIdle) return false;
            int wave = GameManager.I.Waves.ThreatWave;
            float r = Random.value;
            variant = wave >= 7 && r < 0.3f ? 2 : wave >= 4 && r < 0.6f ? 1 : 0;
            BeginTelegraph(Attack.Dive, def.telegraphTime);
            return true;
        }

        /// <summary>Strafing run. flankSide != 0 forces a low flanking pass from that screen side.</summary>
        public bool StartStrafe(int flankSide = 0)
        {
            if (!InFormationIdle) return false;
            variant = flankSide != 0 ? 1 : 0;
            if (variant == 1)
            {
                // flank: drop to a low lane on one side and sweep across, firing at the player
                Vector2 entry = new Vector2(flankSide * (Arena.HalfWidth - 1f), Random.Range(-0.6f, 1.2f));
                StartPath(pos, pos + new Vector2(flankSide * 4f, 0.5f), entry + new Vector2(0f, 3f), entry, 1.2f, State.Strafing, false);
            }
            else
            {
                Vector2 target = new Vector2(Random.Range(-Arena.HalfWidth + 2f, Arena.HalfWidth - 2f), Random.Range(0.2f, 2.6f));
                float side = Mathf.Sign(target.x - pos.x);
                StartPath(pos, pos + new Vector2(side * 3f, 1.5f), target + new Vector2(-side * 2f, 2.5f), target, 1.3f, State.Strafing, false);
            }
            return true;
        }

        void BeginTelegraph(Attack a, float duration)
        {
            pending = a;
            telegraph = telegraphDur = Mathf.Max(0.05f, duration);
            var gm = GameManager.I;
            if (a == Attack.HeavyFan)
            {
                Vector2 toPlayer = gm.Player != null ? (gm.Player.AimPoint - pos) : Vector2.down;
                fanDir = Vector2.Lerp(Vector2.down, toPlayer.normalized, 0.5f).normalized;
                AcquireLines(FanCount, new Color(0.8f, 0.4f, 1f, 0f), 0.12f);
                gm.Audio.Play(SfxId.Telegraph, 0.7f, 0.8f);
            }
            else if (a == Attack.Mortar)
            {
                // aim at where the player is heading
                Vector2 pp = gm.Player != null ? gm.Player.AimPoint : Vector2.zero;
                aimPoint = new Vector2(pp.x, Mathf.Max(gm.Grid.Y + 1.2f, pp.y + 1.2f));
                AcquireLines(1, new Color(1f, 0.35f, 0.7f, 0f), 0.1f);
                gm.Audio.Play(SfxId.Telegraph, 0.6f, 0.6f);
            }
            else if (a == Attack.WardenLink)
            {
                PickLinkTargets();
                AcquireLines(linkCount, new Color(1f, 0.45f, 0.85f, 0f), 0.08f);
                gm.Audio.Play(SfxId.BossCharge, 0.35f, 1.6f);
            }
            else if (a == Attack.EliteLance)
            {
                aimPoint = gm.Player != null ? gm.Player.AimPoint : Vector2.down;
                AcquireLines(2, new Color(1f, 0.3f, 0.4f, 0f), 0.08f);
                gm.Audio.Play(SfxId.BossCharge, 0.7f, 1.2f);
            }
            else if (a == Attack.Dive)
            {
                gm.Audio.Play(SfxId.Telegraph, 0.5f, def.kind == EnemyKind.Breaker ? 0.7f : 1.3f);
                if (def.kind == EnemyKind.Breaker && breakerDive)
                {
                    // a warning line marks the dome section the breaker is going for
                    aimPoint = new Vector2(breakerX, gm.Grid.DomeY(breakerX));
                    AcquireLines(1, new Color(1f, 0.6f, 0.2f, 0f), 0.1f);
                }
            }
            else if (a == Attack.Snipe)
            {
                // the sniper locks where the player is now – a dash or a side step beats it
                aimPoint = gm.Player != null ? gm.Player.AimPoint : pos + Vector2.down * 10f;
                AcquireLines(1, new Color(1f, 0.2f, 0.25f, 0f), 0.05f);
                gm.Audio.Play(SfxId.BossCharge, 0.5f, 1.8f);
            }
            else if (a == Attack.LayMines || a == Attack.LaunchDrones)
            {
                gm.Audio.Play(SfxId.Telegraph, 0.45f, a == Attack.LayMines ? 0.9f : 0.6f);
            }
        }

        void AcquireLines(int n, Color c, float width)
        {
            ReleaseLines();
            if (lines == null || lines.Length < FanCount) lines = new SpriteRenderer[FanCount];
            for (int i = 0; i < n && i < lines.Length; i++) lines[i] = GameManager.I.FX.AcquireLine(c, width);
        }

        void PickLinkTargets()
        {
            linkCount = 0;
            var list = GameManager.I.Waves.ActiveEnemies;
            float range = T != null ? T.wardenRange : 4.5f;
            int max = T != null ? T.wardenTargets : 3;
            // nearest allies first, unshielded ones preferred
            for (int pass = 0; pass < 2 && linkCount < max; pass++)
            {
                for (int n = 0; n < max && linkCount < max; n++)
                {
                    Enemy best = null;
                    float bd = range * range;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var e = list[i];
                        if (e == this || !e.IsTargetable || e.Role == EnemyRole.Hazard || e.Role == EnemyRole.BossPart) continue;
                        if (pass == 0 && e.HasShield) continue;
                        bool taken = false;
                        for (int k = 0; k < linkCount; k++) if (linkTargets[k] == e) taken = true;
                        if (taken) continue;
                        float d = (e.pos - pos).sqrMagnitude;
                        if (d < bd) { bd = d; best = e; }
                    }
                    if (best == null) break;
                    linkTargets[linkCount++] = best;
                }
            }
        }

        /// <summary>Warden support: projects (or tops up) a shield on this enemy.</summary>
        public void GiveShield(float amount)
        {
            maxShield = Mathf.Max(maxShield, amount);
            shield = Mathf.Min(maxShield, shield + amount);
            shieldFlash = 1f;
            sinceDamage = 99f;
            barShow = 2.5f;
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            if (state == State.Inactive) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var gm = GameManager.I;
            if (chill > 0f)
            {
                chill -= dt;
                dt *= 0.6f;
                if (Random.value < 0.08f) gm.FX.Embers(pos + Random.insideUnitCircle * Radius, 1, new Color(0.6f, 0.9f, 1f), 1f, 0.1f);
            }

            switch (state)
            {
                case State.Waiting:
                    waitTimer -= dt;
                    if (waitTimer <= 0f)
                    {
                        state = State.Entering;
                        SetVisible(true);
                    }
                    return;
                case State.Entering:
                    UpdatePath(dt);
                    break;
                case State.Formation:
                    UpdateDodge(dt, gm);
                    pos = formation.SlotWorld(slot) + new Vector2(dodgeOffset, 0f);
                    FaceDirection(Vector2.down, dt * 6f);
                    if (pending == Attack.None && gm.Waves.AllowSpecialAttacks)
                    {
                        if (def.kind == EnemyKind.Destroyer) UpdateDestroyer(dt, gm);
                        else if (def.kind == EnemyKind.Warden) UpdateWarden(dt, gm);
                        else if (def.kind >= EnemyKind.Minelayer) UpdateSpecialist(dt, gm);
                    }
                    break;
                case State.Strafing:
                    FaceDirection((gm.Player != null ? gm.Player.AimPoint : Vector2.down) - pos, dt * 6f);
                    if (variant == 1 && burstLeft > 0)
                    {
                        // flankers keep moving across the lane while they fire
                        pos.x = Mathf.MoveTowards(pos.x, -Mathf.Sign(pos.x) * (Arena.HalfWidth - 1f), dt * 7f);
                    }
                    if (pending == Attack.None && burstLeft == 0)
                    {
                        if (attackTimer > -1f)
                        {
                            BeginTelegraph(Attack.StrafeBurst, 0.3f);
                            attackTimer = -2f;
                        }
                        else
                        {
                            ReturnToSlot(pos);
                        }
                    }
                    break;
                case State.Diving:
                    UpdateDive(dt, gm);
                    break;
                case State.Free:
                    UpdateFree(dt);
                    if (state == State.Inactive) return;
                    break;
                case State.Hover:
                    UpdateElite(dt, gm);
                    break;
                case State.Attached:
                    if (ownerBoss == null || !ownerBoss.IsActive)
                    {
                        Remove(false);
                        return;
                    }
                    pos = ownerBoss.PodWorld(podIndex);
                    if (def.kind == EnemyKind.Sac)
                    {
                        // brood sacs pulse and hatch drones
                        float pulse = 1f + Mathf.Sin(Time.time * 4f + podIndex) * 0.06f;
                        transform.localScale = Vector3.one * def.scale * pulse;
                        mineTimer += dt;
                        float hatch = ownerBoss.HatchInterval;
                        if (mineTimer >= hatch)
                        {
                            mineTimer = Random.Range(-0.8f, 0.4f);
                            gm.Waves.SpawnDrone(pos + Vector2.down * 0.4f);
                            flash = 0.8f;
                        }
                    }
                    else transform.Rotate(0f, 0f, 40f * dt);
                    break;
                case State.Leaving:
                    vel += Vector2.up * 14f * dt;
                    pos += vel * dt;
                    if (pos.y > Arena.Top + 2.5f)
                    {
                        gm.UI.Announce(Loc.T("ELITE ESCAPED"), new Color(1f, 0.8f, 0.4f), 1.0f);
                        Remove(false);
                        return;
                    }
                    break;
            }

            if (state == State.Inactive) return;
            UpdateTelegraph(dt, gm);
            UpdateBurst(dt, gm);
            ContactCheck(gm);
            if (state == State.Inactive) return;
            UpdateDefence(dt);

            transform.position = pos;
            flash = Mathf.MoveTowards(flash, 0f, dt * 9f);
            hitSoundTimer -= dt;
            ApplyFlash();
            UpdateBars(dt);
        }

        void UpdateDefence(float dt)
        {
            sinceDamage += dt;
            if (maxShield > 0f && shield < maxShield && T != null && sinceDamage > T.shieldRegenDelay)
                shield = Mathf.Min(maxShield, shield + maxShield * T.shieldRegenRate * dt);
            shieldFlash = Mathf.MoveTowards(shieldFlash, 0f, dt * 4f);
            bool on = shield > 0.05f && body.enabled;
            shieldSr.enabled = on;
            if (on)
            {
                float k = shield / Mathf.Max(0.01f, maxShield);
                Color c = Color.Lerp(Theme.Enemy, Color.white, shieldFlash * 0.6f);
                shieldSr.color = WithAlpha(c, 0.18f + 0.32f * k + shieldFlash * 0.4f);
                float s = Radius * 2.4f / Mathf.Max(0.01f, def.scale) / Mathf.Max(0.01f, shieldSr.sprite != null ? shieldSr.sprite.bounds.size.x : 1f);
                shieldSr.transform.localScale = Vector3.one * s * (1f + shieldFlash * 0.08f);
                shieldSr.transform.rotation = Quaternion.identity;
            }
        }

        /// <summary>Health bar for enemies that take several hits (never for light fodder).</summary>
        void UpdateBars(float dt)
        {
            barShow -= dt;
            bool show = def.role != EnemyRole.Light && def.role != EnemyRole.Hazard && barShow > 0f && body.enabled;
            barBg.enabled = barFill.enabled = show;
            barShield.enabled = show && maxShield > 0f && shield > 0.05f;
            if (!show) return;
            float w = Mathf.Clamp(Radius * 2.2f, 0.8f, 2.4f);
            Vector3 at = new Vector3(pos.x, pos.y - Radius - 0.28f, 0f);
            float a = Mathf.Clamp01(barShow * 2f);
            barBg.transform.position = at;
            barBg.transform.localScale = new Vector3(w + 0.06f, 0.13f, 1f);
            barBg.color = new Color(0.04f, 0.06f, 0.1f, 0.8f * a);
            float k = Mathf.Clamp01(hp / maxHp);
            barFill.transform.position = at + new Vector3(-w * (1f - k) * 0.5f, 0f, 0f);
            barFill.transform.localScale = new Vector3(w * k, 0.07f, 1f);
            barFill.color = WithAlpha(veteran ? Color.Lerp(Theme.Enemy, Color.white, 0.35f) : Theme.Enemy, a);
            if (barShield.enabled)
            {
                float sk = Mathf.Clamp01(shield / maxShield);
                barShield.transform.position = at + new Vector3(-w * (1f - sk) * 0.5f, 0.07f, 0f);
                barShield.transform.localScale = new Vector3(w * sk, 0.04f, 1f);
                barShield.color = new Color(0.95f, 0.85f, 1f, a);
            }
        }

        // ---- light enemies sidestep incoming fire ---------------------------------
        void UpdateDodge(float dt, GameManager gm)
        {
            dodgeCd -= dt;
            dodgeHold -= dt;
            if (dodgeHold <= 0f) dodgeTarget = 0f;
            dodgeOffset = Mathf.MoveTowards(dodgeOffset, dodgeTarget, dt * 6f);
            if (!def.evasive || dodgeCd > 0f || pending != Attack.None) return;
            var shots = gm.Combat.playerShots;
            for (int i = 0; i < shots.Count; i++)
            {
                var p = shots[i];
                if (p.vel.y <= 0f) continue;
                float dy = pos.y - p.pos.y;
                if (dy < 0f || dy > 2.4f || Mathf.Abs(p.pos.x - pos.x) > Radius + 0.25f) continue;
                dodgeCd = T != null ? T.dodgeCooldown : 2f;
                if (Random.value < WaveScaling.DodgeChance(gm.Waves.ThreatWave))
                {
                    float dir = Mathf.Abs(p.pos.x - pos.x) > 0.05f ? Mathf.Sign(pos.x - p.pos.x) : (Random.value < 0.5f ? -1f : 1f);
                    dodgeTarget = dir * 0.8f;
                    dodgeHold = 1.1f;
                    gm.FX.Trail(pos, new Vector2(-dir * 3f, 0f), 0.25f, 0.2f, WithAlpha(def.glowColor, 0.5f));
                }
                return;
            }
        }

        // ---- heavy ship: alternates fan barrage and mortar shells ----------------
        void UpdateDestroyer(float dt, GameManager gm)
        {
            attackTimer -= dt;
            if (attackTimer > 0f) return;
            float cd = Random.Range(def.attackCooldown.x, def.attackCooldown.y) / gm.Waves.FireRate;
            attackTimer = veteran && T != null ? cd * T.veteranCooldown : cd;
            bool mortarUnlocked = gm.Waves.ThreatWave >= 6;
            Attack next = mortarUnlocked && lastSpecial != Attack.Mortar && Random.value < 0.55f ? Attack.Mortar : Attack.HeavyFan;
            lastSpecial = next;
            BeginTelegraph(next, next == Attack.Mortar ? 0.8f : 0.95f);
        }

        // ---- campaign specialists: minelayer, sniper, carrier, dome breaker ---------
        void UpdateSpecialist(float dt, GameManager gm)
        {
            attackTimer -= dt;
            if (attackTimer > 0f) return;
            float cd = Random.Range(def.attackCooldown.x, def.attackCooldown.y) / Mathf.Max(0.5f, gm.Waves.FireRate);
            attackTimer = veteran && T != null ? cd * T.veteranCooldown : cd;
            switch (def.kind)
            {
                case EnemyKind.Minelayer: BeginTelegraph(Attack.LayMines, def.telegraphTime); break;
                case EnemyKind.Sniper:
                    if (gm.Player != null && gm.Player.IsAlive) BeginTelegraph(Attack.Snipe, def.telegraphTime);
                    break;
                case EnemyKind.Carrier: BeginTelegraph(Attack.LaunchDrones, def.telegraphTime); break;
                case EnemyKind.Breaker:
                    breakerDive = !gm.Grid.OpenSpace;
                    breakerX = gm.Grid.WeakestSegmentX();
                    variant = 0;
                    BeginTelegraph(Attack.Dive, def.telegraphTime);
                    break;
            }
        }

        // ---- support: shield link to nearby allies --------------------------------
        void UpdateWarden(float dt, GameManager gm)
        {
            wardenTimer -= dt * (veteran ? 1.3f : 1f);
            if (wardenTimer > 0f) return;
            wardenTimer = (T != null ? T.wardenInterval * Random.Range(0.85f, 1.15f) : 6f) / Progression.Difficulty.tempo;
            BeginTelegraph(Attack.WardenLink, 0.7f);
            if (linkCount == 0) { pending = Attack.None; ReleaseLines(); }
        }

        void UpdatePath(float dt)
        {
            pathT += dt / pathDur;
            float t = Mathf.Clamp01(pathT);
            float e = t * t * (3f - 2f * t);
            Vector2 end = pathToSlot ? formation.SlotWorld(slot) : pEnd;
            float u = 1f - e;
            Vector2 next = u * u * u * p0 + 3f * u * u * e * p1 + 3f * u * e * e * p2 + e * e * e * end;
            Vector2 d = next - pos;
            pos = next;
            if (d.sqrMagnitude > 1e-6f) FaceDirection(d, Time.deltaTime * 10f);
            if (pathT >= 1f)
            {
                state = afterPath;
                if (state == State.Strafing) attackTimer = 0f;
            }
        }

        void FaceDirection(Vector2 d, float k)
        {
            if (d.sqrMagnitude < 1e-6f) return;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 0f, angle), Mathf.Clamp01(k));
        }

        void ReturnToSlot(Vector2 from)
        {
            Vector2 target = formation.SlotWorld(slot);
            StartPath(from, from + new Vector2(0f, 2f), target + new Vector2(0f, 2.5f), target, 1.4f, State.Formation, true);
        }

        void UpdateDive(float dt, GameManager gm)
        {
            diveTime += dt;
            float speed = vel.magnitude;
            float targetSpeed = def.kind == EnemyKind.Breaker ? 11f : 14f, turn = 62f;   // breakers are heavier and slower
            if (variant == 2)
            {
                // feint: hesitate, then lunge with a sharper turn
                if (diveTime < 0.55f) { targetSpeed = 2f; turn = 120f; }
                else { targetSpeed = 18f; turn = 90f; }
            }
            speed = Mathf.MoveTowards(speed, targetSpeed, dt * (variant == 2 && diveTime >= 0.55f ? 40f : 16f));
            var esc = diveAtEscort ? gm.Waves.Escort : null;
            bool atDome = def.kind == EnemyKind.Breaker && breakerDive && !gm.Grid.OpenSpace;
            Vector2 domeTarget = new Vector2(breakerX, gm.Grid.Y);
            bool homing = atDome ? pos.y > domeTarget.y + 0.5f
                : esc != null ? pos.y > esc.Position.y + 1.2f : gm.Player != null && gm.Player.IsAlive && pos.y > gm.Player.AimPoint.y + 1.8f;
            if (homing)
            {
                Vector2 want = ((atDome ? domeTarget : esc != null ? esc.Position : gm.Player.AimPoint) - pos).normalized;
                Vector2 cur = vel.sqrMagnitude > 0.01f ? vel.normalized : Vector2.down;
                float maxTurn = turn * Mathf.Deg2Rad * dt;
                float ang = Vector2.SignedAngle(cur, want) * Mathf.Deg2Rad;
                ang = Mathf.Clamp(ang, -maxTurn, maxTurn);
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                cur = new Vector2(cur.x * c - cur.y * s, cur.x * s + cur.y * c);
                vel = cur * speed;
            }
            else
            {
                vel = (vel.sqrMagnitude > 0.01f ? vel.normalized : Vector2.down) * speed;
            }
            pos += vel * dt;
            if (variant == 1)
            {
                // zig-zag: lateral weave around the dive line
                Vector2 perp = new Vector2(-vel.y, vel.x).normalized;
                pos += perp * Mathf.Cos(diveTime * 9f) * 4f * dt;
            }
            FaceDirection(vel, dt * 12f);
            if (Random.value < 0.7f) gm.FX.Trail(pos - vel.normalized * 0.4f, -vel * 0.1f, 0.25f, 0.25f, WithAlpha(def.glowColor, 0.6f));

            var grid = gm.Grid;
            var escort = gm.Waves.Escort;
            if (escort != null && escort.Absorbs(pos, 0.4f) && gm.State == GameState.Playing)
            {
                escort.Hit(def.kind == EnemyKind.Breaker ? 14f : def.kind == EnemyKind.Kamikaze ? 10f : 7f, pos);
                gm.FX.Shockwave(pos, 2f, def.glowColor, 0.3f);
                Die(false);
                return;
            }
            if (grid.Covers(pos) && gm.State == GameState.Playing)
            {
                // kamikazes and drones that slip past the player slam into the AEGIS grid
                grid.Impact(pos.x, def.kind == EnemyKind.Breaker ? 2.2f : def.kind == EnemyKind.Kamikaze ? 1f : 0.6f);
                Die(false);
                return;
            }
            if (pos.y < Arena.Bottom - 1.2f || Mathf.Abs(pos.x) > Arena.ViewHalfWidth + 2f)
            {
                if (slot >= 0 && formation != null)
                {
                    // loop around: re-enter from the top and fly back into formation
                    pos = new Vector2(Mathf.Clamp(pos.x, -Arena.HalfWidth, Arena.HalfWidth), Arena.Top + 1.5f);
                    Vector2 target = formation.SlotWorld(slot);
                    StartPath(pos, pos + Vector2.down * 2f, target + Vector2.up * 2f, target, 1.6f, State.Formation, true);
                }
                else
                {
                    Remove(false);
                }
            }
        }

        void UpdateFree(float dt)
        {
            var gm = GameManager.I;
            if (pending == Attack.Dive)
            {
                // drones: drop out of the bay before diving
                vel = Vector2.MoveTowards(vel, Vector2.zero, dt * 5f);
            }
            if (def.kind == EnemyKind.Mine)
            {
                // mines drift, arm and burst into a ring unless shot down
                mineTimer += dt;
                vel = Vector2.MoveTowards(vel, new Vector2(0f, -0.6f), dt * 1.5f);
                float fuse = 5f;
                float k = Mathf.Clamp01(mineTimer / fuse);
                flash = Mathf.Max(flash, Mathf.Repeat(Time.time * (2f + k * 10f), 1f) < 0.2f ? 0.6f * k : 0f);
                if (mineTimer >= fuse)
                {
                    int n = 10;
                    float off = Random.Range(0f, 36f);
                    for (int i = 0; i < n; i++)
                        Shoot(Rotate(Vector2.down, off + i * 360f / n) * 4.2f * gm.Waves.BulletSpeedMultiplier, gm.Database.orbMagenta, 0.14f);
                    gm.FX.Explosion(pos, ExplosionSize.Small, def.explosionColor);
                    gm.Audio.Play(SfxId.EnemyHeavy, 0.6f, 1.4f);
                    Remove(false);
                    return;
                }
            }
            if (def.kind == EnemyKind.Bomb)
            {
                // siege bombs accelerate straight down onto the dome – shoot them first
                vel = new Vector2(Mathf.MoveTowards(vel.x, 0f, dt * 0.6f), Mathf.MoveTowards(vel.y, -5.5f, dt * 2.2f));
                flash = Mathf.Max(flash, Mathf.Repeat(Time.time * 6f, 1f) < 0.25f ? 0.5f : 0f);
                if (Random.value < 0.5f) gm.FX.Trail(pos + Vector2.up * 0.3f, Vector2.up * 2f, 0.2f, 0.3f, new Color(1f, 0.55f, 0.2f, 0.6f));
                transform.rotation = Quaternion.identity;
            }
            pos += vel * dt;
            if (spin != 0f && def.kind != EnemyKind.Bomb) transform.Rotate(0f, 0f, spin * dt);
            var escortShip = gm.Waves.Escort;
            if ((def.kind == EnemyKind.Asteroid || def.kind == EnemyKind.Mine || def.kind == EnemyKind.Bomb) && escortShip != null && escortShip.Absorbs(pos, 0.5f) && gm.State == GameState.Playing)
            {
                escortShip.Hit(def.kind == EnemyKind.Bomb ? 12f : 8f, pos);
                Die(false);
                return;
            }
            if ((def.kind == EnemyKind.Asteroid || def.kind == EnemyKind.Mine || def.kind == EnemyKind.Bomb) && gm.Grid.Covers(pos) && gm.State == GameState.Playing)
            {
                gm.Grid.Impact(pos.x, def.kind == EnemyKind.Bomb ? 1.5f : 0.8f);
                Die(false);
                return;
            }
            if (pos.y < Arena.Bottom - 1.5f || Mathf.Abs(pos.x) > Arena.ViewHalfWidth + 2f) Remove(false);
        }

        Vector2 HoverPoint(float t)
        {
            return new Vector2(eliteCenter + Mathf.Sin(t * 0.75f) * 6.5f, 4.7f + Mathf.Sin(t * 1.5f) * 0.6f);
        }

        void UpdateElite(float dt, GameManager gm)
        {
            eliteTime += dt;
            pos = Vector2.Lerp(pos, HoverPoint(eliteTime), 1f - Mathf.Exp(-dt * 4f));
            FaceDirection(Vector2.down, dt * 5f);
            if (pending != Attack.None || burstLeft > 0) return;
            attackTimer -= dt;
            if (attackTimer > 0f) return;
            if (elitePatterns >= 10)
            {
                state = State.Leaving;
                vel = Vector2.up * 2f;
                return;
            }
            attackTimer = 1.5f / Mathf.Max(0.8f, gm.Waves.FireRate * 0.8f);
            // shuffled pattern bag: every pattern once, in a new order each cycle, never twice in a row
            if (eliteBagIndex >= eliteBag.Length)
            {
                var first = eliteBag[0];
                for (int i = eliteBag.Length - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (eliteBag[i], eliteBag[j]) = (eliteBag[j], eliteBag[i]);
                }
                if (eliteBag[0] == lastSpecial) (eliteBag[0], eliteBag[eliteBag.Length - 1]) = (eliteBag[eliteBag.Length - 1], eliteBag[0]);
                eliteBagIndex = 0;
            }
            var next = eliteBag[eliteBagIndex++];
            lastSpecial = next;
            // reposition between patterns so the elite does not attack from the same spot
            eliteCenter = Mathf.Clamp(eliteCenter + Random.Range(-5f, 5f), -4f, 4f);
            BeginTelegraph(next, next == Attack.EliteLance ? 0.9f : 0.45f);
            elitePatterns++;
        }

        void UpdateTelegraph(float dt, GameManager gm)
        {
            if (pending == Attack.None) return;
            telegraph -= dt;
            float k = 1f - Mathf.Clamp01(telegraph / telegraphDur);
            glow.color = WithAlpha(Color.Lerp(def.glowColor, Color.white, k * 0.5f), 0.35f + k * 0.6f);
            glow.transform.localScale = Vector3.one * (2.2f + k * 1.2f);
            float blink = Mathf.Repeat(Time.time * 12f, 1f) < 0.5f ? 1f : 0.6f;

            if (pending == Attack.Dive)
            {
                // nervous shake + red pulse before the dive
                body.transform.localPosition = (Vector3)(Random.insideUnitCircle * 0.06f * k);
                flash = Mathf.Max(flash, Mathf.Repeat(Time.time * 10f, 1f) < 0.5f ? 0.5f * k : 0f);
            }
            if (pending == Attack.HeavyFan && lines != null)
            {
                for (int i = 0; i < FanCount; i++)
                {
                    if (lines[i] == null) continue;
                    Vector2 d = Rotate(fanDir, (i - (FanCount - 1) * 0.5f) * 16f);
                    FXManager.PlaceLine(lines[i], pos + d * 0.6f, pos + d * 9f, 0.1f + k * 0.08f);
                    lines[i].color = new Color(0.85f, 0.45f, 1f, (0.15f + 0.55f * k) * blink);
                }
            }
            if (pending == Attack.Mortar && lines != null && lines[0] != null)
            {
                FXManager.PlaceLine(lines[0], pos, aimPoint, 0.06f + k * 0.06f);
                lines[0].color = new Color(1f, 0.35f, 0.7f, (0.1f + 0.45f * k) * blink);
            }
            if (pending == Attack.WardenLink && lines != null)
            {
                for (int i = 0; i < linkCount; i++)
                {
                    if (lines[i] == null || linkTargets[i] == null) continue;
                    FXManager.PlaceLine(lines[i], pos, linkTargets[i].Position, 0.05f + k * 0.07f);
                    lines[i].color = new Color(1f, 0.5f, 0.9f, (0.2f + 0.6f * k) * blink);
                }
            }
            if ((pending == Attack.Snipe || pending == Attack.Dive && def.kind == EnemyKind.Breaker && breakerDive) && lines != null && lines[0] != null)
            {
                Vector2 dir = (aimPoint - pos).normalized;
                Vector2 end = pending == Attack.Snipe ? pos + dir * 26f : aimPoint;
                FXManager.PlaceLine(lines[0], pos + dir * 0.5f, end, (pending == Attack.Snipe ? 0.03f : 0.06f) + k * 0.06f);
                lines[0].color = pending == Attack.Snipe ? new Color(1f, 0.2f, 0.25f, (0.15f + 0.75f * k) * blink) : new Color(1f, 0.6f, 0.2f, (0.15f + 0.5f * k) * blink);
            }
            if (pending == Attack.EliteLance && lines != null)
            {
                // two converging warning lines mark the lance corridor
                for (int i = 0; i < 2; i++)
                {
                    if (lines[i] == null) continue;
                    Vector2 off = new Vector2((i == 0 ? -1f : 1f) * Mathf.Lerp(1.4f, 0.45f, k), 0f);
                    Vector2 dir = (aimPoint - pos).normalized;
                    FXManager.PlaceLine(lines[i], pos + off * 0.3f, pos + off + dir * 22f, 0.05f + 0.05f * k);
                    lines[i].color = new Color(1f, 0.3f, 0.4f, (0.2f + 0.6f * k) * blink);
                }
            }

            if (telegraph > 0f) return;
            var a = pending;
            pending = Attack.None;
            body.transform.localPosition = Vector3.zero;
            glow.color = WithAlpha(veteran ? Color.Lerp(def.glowColor, Color.white, 0.35f) : def.glowColor, veteran ? 0.55f : 0.35f);
            glow.transform.localScale = Vector3.one * (veteran ? 2.7f : 2.2f);
            Execute(a, gm);
            ReleaseLines();
        }

        void Execute(Attack a, GameManager gm)
        {
            var db = gm.Database;
            Vector2 toPlayer = gm.Player != null ? (gm.Player.AimPoint - pos).normalized : Vector2.down;
            if (toPlayer.y > -0.2f) toPlayer = new Vector2(toPlayer.x, -0.2f).normalized;
            float speed = def.bulletSpeed * gm.Waves.BulletSpeedMultiplier * (veteran ? 1.12f : 1f);
            switch (a)
            {
                case Attack.Single:
                    Shoot(toPlayer * speed, db.orbViolet, 0.2f, 0.85f);
                    gm.Audio.Play(SfxId.EnemyShoot, 0.5f, 0.7f);
                    break;
                case Attack.AimedPair:
                    for (int s = -1; s <= 1; s += 2)
                        gm.Combat.FireEnemy(pos + new Vector2(0.28f * s, -0.4f), toPlayer * speed, db.boltEnemy, 0.12f, 1f, true);
                    if (veteran) gm.Combat.FireEnemy(pos + new Vector2(0f, -0.5f), toPlayer * speed * 0.85f, db.boltEnemy, 0.12f, 1f, true);
                    gm.FX.MuzzleFlash(pos + Vector2.down * 0.45f, new Color(1f, 0.5f, 0.2f), 0.8f);
                    gm.Audio.Play(SfxId.EnemyShoot, 0.55f, 1.2f);
                    break;
                case Attack.HeavyFan:
                    for (int i = 0; i < FanCount; i++)
                    {
                        Vector2 d = Rotate(fanDir, (i - (FanCount - 1) * 0.5f) * 16f);
                        Shoot(d * 5.2f * gm.Waves.BulletSpeedMultiplier, db.orbViolet, 0.2f, 1f);
                    }
                    gm.FX.Flash(pos + fanDir * 0.6f, 2.4f, new Color(0.8f, 0.4f, 1f), 0.15f);
                    gm.Audio.Play(SfxId.EnemyHeavy, 0.8f);
                    gm.CamRig.AddTrauma(0.08f);
                    break;
                case Attack.Mortar:
                    {
                        // slow heavy shell that bursts into a ring above the target
                        Vector2 d = aimPoint - pos;
                        float flight = Mathf.Clamp(d.magnitude / 4.2f, 0.9f, 2.4f);
                        var p = gm.Combat.FireEnemy(pos + Vector2.down * 0.5f, d / flight, db.orbMagenta, 0.3f, 1.9f);
                        if (p != null)
                        {
                            p.heavy = true;
                            p.splitTime = flight;
                            p.splitCount = veteran ? 10 : 8;
                            p.splitSpeed = 4.2f * gm.Waves.BulletSpeedMultiplier;
                            p.splitSprite = db.orbViolet;
                        }
                        gm.FX.Flash(pos, 2f, new Color(1f, 0.35f, 0.7f), 0.15f);
                        gm.Audio.Play(SfxId.EnemyHeavy, 0.7f, 0.6f);
                    }
                    break;
                case Attack.WardenLink:
                    {
                        int wave = gm.Waves.ThreatWave;
                        float amount = T != null ? T.wardenShield + T.wardenShieldPerWave * wave : 3f;
                        for (int i = 0; i < linkCount; i++)
                        {
                            var e = linkTargets[i];
                            if (e == null || !e.Alive) continue;
                            e.GiveShield(amount);
                            gm.FX.Flash(e.Position, 1.6f, new Color(1f, 0.5f, 0.9f), 0.2f);
                        }
                        GiveShield(amount * 0.5f);
                        gm.Audio.Play(SfxId.ShieldUp, 0.4f, 1.5f);
                        for (int i = 0; i < linkTargets.Length; i++) linkTargets[i] = null;
                        linkCount = 0;
                    }
                    break;
                case Attack.StrafeBurst:
                    burstKind = Attack.StrafeBurst;
                    burstLeft = variant == 1 ? 5 : 3;
                    burstTimer = 0f;
                    break;
                case Attack.Dive:
                    state = State.Diving;
                    diveTime = 0f;
                    // escort missions: every other diver goes for the ark instead of the player
                    diveAtEscort = gm.Waves.Escort != null && Random.value < 0.5f;
                    vel = new Vector2(0f, -3f);
                    gm.Audio.Play(SfxId.KamikazeDive, 0.8f);
                    break;
                case Attack.EliteAimed:
                    burstKind = Attack.EliteAimed;
                    burstLeft = 6;
                    burstTimer = 0f;
                    break;
                case Attack.EliteRing:
                    {
                        int n = 16;
                        float off = Random.Range(0f, 360f / n);
                        for (int i = 0; i < n; i++)
                            Shoot(Rotate(Vector2.down, off + i * 360f / n) * 4.6f * gm.Waves.BulletSpeedMultiplier, db.orbGold, 0.14f);
                        gm.Audio.Play(SfxId.EnemyHeavy, 0.7f, 1.3f);
                        gm.FX.Shockwave(pos, 2.5f, new Color(1f, 0.85f, 0.3f), 0.3f);
                    }
                    break;
                case Attack.EliteSpread:
                    burstKind = Attack.EliteSpread;
                    burstLeft = 3;
                    burstTimer = 0f;
                    break;
                case Attack.LayMines:
                    for (int s = -1; s <= 1; s += 2)
                        gm.Waves.SpawnMine(pos + new Vector2(0.35f * s, -0.5f), new Vector2(0.7f * s, -1.4f));
                    gm.Audio.Play(SfxId.EnemyHeavy, 0.4f, 1.4f);
                    break;
                case Attack.Snipe:
                    {
                        Vector2 dir = (aimPoint - pos).normalized;
                        var p = gm.Combat.FireEnemy(pos + dir * 0.7f, dir * def.bulletSpeed * gm.Waves.BulletSpeedMultiplier, db.boltEnemy, 0.16f, 1.7f, true);
                        if (p != null) p.heavy = true;
                        gm.FX.MuzzleFlash(pos + dir * 0.7f, new Color(1f, 0.3f, 0.3f), 1.2f);
                        gm.Audio.Play(SfxId.BossLaser, 0.4f, 2f);
                    }
                    break;
                case Attack.LaunchDrones:
                    for (int s = -1; s <= 1; s += 2) gm.Waves.SpawnDrone(pos + new Vector2(0.5f * s, -0.4f));
                    gm.FX.Flash(pos + Vector2.down * 0.4f, 1.6f, new Color(0.8f, 0.45f, 1f), 0.12f);
                    gm.Audio.Play(SfxId.EnemyHeavy, 0.45f, 1.2f);
                    break;
                case Attack.EliteLance:
                    {
                        // a fast column of bolts along the telegraphed corridor
                        Vector2 dir = (aimPoint - pos).normalized;
                        for (int i = 0; i < 7; i++)
                            gm.Combat.FireEnemy(pos + dir * (0.6f + i * 0.35f), dir * 13f * gm.Waves.BulletSpeedMultiplier, db.boltEnemy, 0.13f, 1.2f, true);
                        gm.Audio.Play(SfxId.BossLaser, 0.45f, 1.6f);
                        gm.CamRig.AddTrauma(0.1f);
                    }
                    break;
            }
        }

        void UpdateBurst(float dt, GameManager gm)
        {
            if (burstLeft <= 0) return;
            burstTimer -= dt;
            if (burstTimer > 0f) return;
            var db = gm.Database;
            Vector2 toPlayer = gm.Player != null ? (gm.Player.AimPoint - pos).normalized : Vector2.down;
            if (toPlayer.y > -0.2f) toPlayer = new Vector2(toPlayer.x, -0.2f).normalized;
            float m = gm.Waves.BulletSpeedMultiplier;
            switch (burstKind)
            {
                case Attack.StrafeBurst:
                    gm.Combat.FireEnemy(pos + toPlayer * 0.5f, toPlayer * def.bulletSpeed * m, db.boltEnemy, 0.12f, 1f, true);
                    gm.Audio.Play(SfxId.EnemyShoot, 0.5f, 1.2f);
                    burstTimer = 0.16f;
                    break;
                case Attack.EliteAimed:
                    Shoot(toPlayer * 8.5f * m, db.orbGold, 0.14f);
                    gm.Audio.Play(SfxId.EnemyShoot, 0.5f, 1.5f);
                    burstTimer = 0.09f;
                    break;
                case Attack.EliteSpread:
                    for (int i = -2; i <= 2; i++) Shoot(Rotate(toPlayer, i * 14f) * 6.5f * m, db.orbGold, 0.14f);
                    gm.Audio.Play(SfxId.EnemyShoot, 0.6f, 1.1f);
                    burstTimer = 0.35f;
                    break;
            }
            burstLeft--;
            if (burstLeft == 0 && state == State.Strafing) attackTimer = -2f;
        }

        void Shoot(Vector2 v, Sprite sprite, float radius, float scale = 1f)
        {
            GameManager.I.Combat.FireEnemy(pos + v.normalized * 0.45f, v, sprite, radius, scale);
        }

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        void ContactCheck(GameManager gm)
        {
            if (state == State.Formation || state == State.Waiting || state == State.Attached) return;
            var player = gm.Player;
            if (player == null || !player.CanBeHit) return;
            float r = Radius * 0.85f + player.HitRadius;
            if ((player.Position - pos).sqrMagnitude < r * r)
            {
                player.TakeContactHit(pos);
                if (def.kind == EnemyKind.Kamikaze || def.kind == EnemyKind.Breaker || def.kind == EnemyKind.Drone || def.kind == EnemyKind.Asteroid || def.kind == EnemyKind.Mine || def.kind == EnemyKind.Bomb)
                    Die(false);
            }
        }

        void ApplyFlash()
        {
            body.GetPropertyBlock(mpb);
            float tint = chill > 0f ? 0.35f : Marked || DataCourier ? 0.25f + 0.2f * Mathf.Sin(Time.time * 8f) : 0f;
            mpb.SetFloat("_Flash", Mathf.Max(flash, tint));
            mpb.SetColor("_FlashColor", flash > tint ? Color.white : chill > 0f ? new Color(0.55f, 0.85f, 1f) : DataCourier ? new Color(0.3f, 1f, 0.9f) : new Color(1f, 0.8f, 0.3f));
            body.SetPropertyBlock(mpb);
        }

        // ------------------------------------------------------------------ ITarget
        public bool Overlaps(Vector2 p, float r)
        {
            float rr = r + Radius;
            return (p - pos).sqrMagnitude < rr * rr;
        }

        public bool OverlapsColumn(float x, float halfWidth, float yMin, out Vector2 hitPoint)
        {
            float r = Radius;
            hitPoint = new Vector2(x, pos.y - r * 0.6f);
            return Mathf.Abs(x - pos.x) < halfWidth + r && pos.y + r > yMin;
        }

        public void TakeDamage(float amount, Vector2 point, DamageKind kind)
        {
            if (!IsTargetable) return;
            var gm = GameManager.I;
            var up = gm.Upgrades;
            if (kind != DamageKind.Beam || hitsTaken == 0) hitsTaken++;
            if (firstHitTime < 0f) firstHitTime = Time.time;
            sinceDamage = 0f;
            barShow = 3f;

            // card: Executioner – finishing blows on weakened targets
            if (T != null && up.Executioner && hp < maxHp * T.executeThreshold) amount *= T.executeMult;

            // 1) shield
            if (shield > 0.05f)
            {
                float factor = up.Concussive ? 2f : 1f;
                float absorbed = Mathf.Min(shield, amount * factor);
                shield -= absorbed;
                amount -= absorbed / factor;
                shieldFlash = 1f;
                DamageNumbers.Report(this, point, absorbed, false, true);
                if (hitSoundTimer <= 0f)
                {
                    hitSoundTimer = kind == DamageKind.Beam ? 0.12f : 0.05f;
                    gm.Audio.Play(SfxId.ShieldHit, 0.3f, 1.6f);
                }
                if (shield <= 0.05f)
                {
                    shield = 0f;
                    gm.FX.Shockwave(pos, Radius * 4f, Theme.Enemy, 0.25f);
                    gm.FX.Sparks(pos, 8, new Color(1f, 0.75f, 0.95f), 6f);
                    gm.Audio.Play(SfxId.ShieldDown, 0.4f, 1.5f);
                }
                if (amount <= 0.001f) return;
            }

            // 2) armour
            if (armor > 0f && !up.Concussive)
            {
                float before = amount;
                amount = WaveScaling.AfterArmor(amount, armor, kind);
                if (before - amount > before * 0.3f && kind == DamageKind.Bullet && Random.value < 0.5f)
                    gm.FX.Sparks(point, 2, new Color(0.75f, 0.8f, 0.9f), 5f);
            }
            else if (armor > 0f) amount *= 1.25f;

            // 3) hull
            if (chill > 0f) amount *= 1.15f;
            hp -= amount;
            DamageNumbers.Report(this, point, amount, T != null && up.Executioner && hp + amount < maxHp * T.executeThreshold);
            flash = kind == DamageKind.Beam ? Mathf.Max(flash, 0.55f) : 1f;
            if (hitSoundTimer <= 0f)
            {
                hitSoundTimer = kind == DamageKind.Beam ? 0.12f : 0.04f;
                gm.Audio.Play(def.armored ? SfxId.HitArmor : SfxId.HitEnemy, def.armored ? 0.45f : 0.4f);
                if (def.armored) gm.FX.Sparks(point, 3, new Color(1f, 0.85f, 0.6f), 6f);
            }
            if (def.kind == EnemyKind.Elite && !eliteShielded && hp < maxHp * 0.5f && hp > 0f)
            {
                // elite second wind: shields up and calls two drones
                eliteShielded = true;
                GiveShield(maxHp * 0.3f);
                gm.UI.Announce(Loc.T("ELITE SHIELDS UP"), Theme.Enemy, 1.2f);
                for (int i = 0; i < 2; i++) gm.Waves.SpawnDrone(pos + new Vector2(i == 0 ? -0.8f : 0.8f, -0.3f));
            }
            if (hp <= 0f) Die(true);
        }

        public void Die(bool byPlayer)
        {
            if (state == State.Inactive) return;
            var gm = GameManager.I;
            ExplosionSize size = def.explosion;
            gm.FX.Explosion(pos, size, def.explosionColor);
            switch (size)
            {
                case ExplosionSize.Small:
                    gm.Audio.Play(SfxId.ExplodeSmall, 0.7f);
                    gm.CamRig.AddTrauma(0.07f);
                    break;
                case ExplosionSize.Medium:
                    gm.Audio.Play(SfxId.ExplodeMedium, 0.8f);
                    gm.CamRig.AddTrauma(0.16f);
                    break;
                default:
                    gm.Audio.Play(SfxId.ExplodeLarge, 0.9f);
                    gm.CamRig.AddTrauma(0.32f);
                    gm.TimeCtl.HitStop(0.05f);
                    gm.Post.Bloom(0.4f);
                    break;
            }
            if (def.kind == EnemyKind.Elite)
            {
                gm.TimeCtl.HitStop(0.1f);
                gm.FX.Shockwave(pos, 8f, new Color(1f, 0.85f, 0.4f), 0.6f);
            }
            if (byPlayer) BalanceProbe.RecordKill(def.kind, gm.Waves.WaveNumber, firstHitTime >= 0f ? Time.time - firstHitTime : 0f, hitsTaken, veteran);
            gm.Waves.OnEnemyDestroyed(this, byPlayer);
            if (byPlayer)
            {
                gm.Upgrades.OnKill();
                Achievements.OnKill(def.kind);
                gm.Effects?.OnKill(this);
                if (Marked)
                {
                    gm.Score.Stats.bonusCredits += 120;
                    gm.UI.ScorePopupText(pos + Vector2.up * 0.8f, Loc.T("BOUNTY +120 CR"), Theme.Accent2, true);
                    gm.Audio.Play(SfxId.Highscore, 0.6f, 1.3f);
                }
                if (def.kind == EnemyKind.Elite && Prototypes.Equipped(ProtoId.PredatorAI) && gm.Effects != null) gm.Effects.BonusCards++;
            }
            Remove(true);
        }

        /// <summary>Returns the enemy to the pool (via the WaveDirector).</summary>
        public void Remove(bool destroyed)
        {
            if (state == State.Inactive) return;
            ReleaseLines();
            if (registered)
            {
                GameManager.I.Combat.Unregister(this);
                registered = false;
            }
            state = State.Inactive;
            Marked = false;
            DataCourier = false;
            chill = 0f;
            body.transform.localPosition = Vector3.zero;
            if (shieldSr != null)
            {
                shieldSr.enabled = false;
                barBg.enabled = barFill.enabled = barShield.enabled = false;
            }
            for (int i = 0; i < linkTargets.Length; i++) linkTargets[i] = null;
            linkCount = 0;
            GameManager.I.Waves.Despawn(this, destroyed);
        }

        void ReleaseLines()
        {
            if (lines == null) return;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i] != null) GameManager.I.FX.ReleaseLine(lines[i]);
                lines[i] = null;
            }
        }
    }
}
