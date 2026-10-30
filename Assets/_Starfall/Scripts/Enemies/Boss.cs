using System.Collections;
using UnityEngine;

namespace Starfall
{
    public enum BossType { Harbinger, Matriarch, Executor, Siegebreaker, Hive, Mothership }

    /// <summary>
    /// Boss encounters. One component, three archetypes with their own mechanics (see the partial files):
    ///   HARBINGER  (Boss.Harbinger.cs) – mothership; armour breaks in phase 2 exposing a critical core.
    ///   MATRIARCH  (Boss.Matriarch.cs) – shielded carrier; shoot its generator pods to open damage windows.
    ///   EXECUTOR   (Boss.Executor.cs)  – duelist; telegraphed lances, punish the vent window, dash through sweeps.
    /// Bosses rotate every boss wave (level 1 → Harbinger, 2 → Matriarch, 3 → Executor, 4 → Harbinger MK II …).
    /// Every boss has three phases; attack patterns come from shuffled bags so the order never repeats exactly.
    /// </summary>
    public partial class Boss : MonoBehaviour, ITarget
    {
        public const float PhaseThreshold = 0.55f;
        const float Phase3Threshold = 0.2f;

        public SpriteRenderer hull;
        public SpriteRenderer coreGlow;
        public SpriteRenderer muzzleGlow;
        public SpriteRenderer[] turretGlows;
        public SpriteRenderer[] beams;

        // local hit circles (x, y, radius) roughly covering the hull silhouette (scaled by the archetype)
        // every archetype has its own silhouette, so its own hit shape and weapon anchors
        static readonly Vector3[] HarbingerCircles =
        {
            new Vector3(0f, 0.3f, 1.25f), new Vector3(1.55f, 0.55f, 0.95f), new Vector3(-1.55f, 0.55f, 0.95f),
            new Vector3(2.65f, 0.45f, 0.6f), new Vector3(-2.65f, 0.45f, 0.6f), new Vector3(0f, -1.05f, 0.6f),
            new Vector3(2.14f, -0.2f, 0.45f), new Vector3(-2.14f, -0.2f, 0.45f)
        };
        static readonly Vector3[] MatriarchCircles =
        {
            new Vector3(0f, 0.15f, 1.3f), new Vector3(1.75f, 0.05f, 0.95f), new Vector3(-1.75f, 0.05f, 0.95f),
            new Vector3(2.65f, 0f, 0.55f), new Vector3(-2.65f, 0f, 0.55f), new Vector3(0f, -0.75f, 0.8f)
        };
        static readonly Vector3[] SiegebreakerCircles =
        {
            new Vector3(0f, 0.2f, 1.05f), new Vector3(1.8f, 0.1f, 0.8f), new Vector3(-1.8f, 0.1f, 0.8f),
            new Vector3(2.9f, 0.05f, 0.45f), new Vector3(-2.9f, 0.05f, 0.45f), new Vector3(0f, -1.3f, 0.4f)
        };
        static readonly Vector3[] HiveCircles =
        {
            new Vector3(0f, 0.25f, 1.35f), new Vector3(1.6f, 0.15f, 0.85f), new Vector3(-1.6f, 0.15f, 0.85f), new Vector3(0f, -0.9f, 0.6f)
        };
        static readonly Vector3[] ExecutorCircles =
        {
            new Vector3(0f, 0.35f, 0.75f), new Vector3(0f, -0.55f, 0.6f), new Vector3(0f, -1.25f, 0.35f),
            new Vector3(1.1f, 0.55f, 0.45f), new Vector3(-1.1f, 0.55f, 0.45f), new Vector3(2.0f, 1.05f, 0.35f), new Vector3(-2.0f, 1.05f, 0.35f)
        };
        Vector3[] HitCircles => type == BossType.Matriarch ? MatriarchCircles : type == BossType.Executor ? ExecutorCircles
            : type == BossType.Siegebreaker ? SiegebreakerCircles : type == BossType.Hive ? HiveCircles
            : type == BossType.Mothership ? MothershipCircles : HarbingerCircles;
        static readonly Vector2 CoreLocalBase = new Vector2(0f, 0.22f);
        static readonly Vector2 MuzzleLocalBase = new Vector2(0f, -1.6f);
        static readonly Vector2[] HarbingerTurrets = { new Vector2(-2.14f, -1.05f), new Vector2(2.14f, -1.05f) };
        static readonly Vector2[] MatriarchTurrets = { new Vector2(-2.14f, -0.7f), new Vector2(2.14f, -0.7f) };
        static readonly Vector2[] ExecutorTurrets = { new Vector2(-2.3f, 1.2f), new Vector2(2.3f, 1.2f) };
        static readonly Vector2[] SiegebreakerTurrets = { new Vector2(-1.28f, -0.4f), new Vector2(1.28f, -0.4f) };
        static readonly Vector2[] HiveTurrets = { new Vector2(-0.6f, -1.0f), new Vector2(0.6f, -1.0f) };
        Vector2[] TurretLocalBase => type == BossType.Matriarch ? MatriarchTurrets : type == BossType.Executor ? ExecutorTurrets
            : type == BossType.Siegebreaker ? SiegebreakerTurrets : type == BossType.Hive ? HiveTurrets
            : type == BossType.Mothership ? MothershipTurrets : HarbingerTurrets;

        /// <summary>Hull sprite for the current archetype, tier and phase (falls back to the Harbinger art).</summary>
        Sprite HullSprite(int forPhase)
        {
            if (type == BossType.Mothership && db.bossMothership != null && db.bossMothership.Length >= 2)
                return db.bossMothership[forPhase >= 3 ? 1 : 0];
            int idx = (int)type * 4 + Mathf.Min(1, tier - 1) * 2 + (forPhase >= 2 ? 1 : 0);
            if (db.bossSprites != null && idx < db.bossSprites.Length && db.bossSprites[idx] != null) return db.bossSprites[idx];
            return forPhase >= 2 ? db.bossPhase2 : db.bossPhase1;
        }

        GameDatabase db;
        MaterialPropertyBlock mpb;
        float hp, maxHp;
        int level = 1;
        int tier = 1;
        BossType type;
        int phase;
        bool invulnerable = true;
        bool registered;
        float flash;
        float hitSoundTimer;
        float time;
        float baseY = 3.5f;
        float swayAmp = 6f, swaySpeed = 0.42f;
        bool moving;
        Vector2 pos;
        Coroutine brain;
        SpriteRenderer[] warnLines = new SpriteRenderer[4];
        bool beamsLive;
        Vector2[] beamFrom = new Vector2[2], beamTo = new Vector2[2];
        float scale = 1f;
        Vector3 hullBaseScale;
        Color tint = Color.white;
        SpriteRenderer bubble;
        bool hintShown;

        public bool IsActive { get; private set; }
        public bool Defeated { get; private set; }
        public float Health01 => type == BossType.Mothership ? MotherHealth01 : maxHp > 0f ? Mathf.Clamp01(hp / maxHp) : 0f;
        public BossType Type => type;
        public string DisplayName => TitleFor(level);
        public int Phase => phase;
        public bool BeamsLive => beamsLive;

        public bool IsTargetable => IsActive && !invulnerable;
        public Vector2 Position => pos;

        float Speed => (1f + (tier - 1) * 0.12f + (phase >= 3 ? 0.15f : 0f)) * (1f + (Progression.Difficulty.tempo - 1f) * 0.5f);

        Vector2 CoreLocal => CoreLocalBase * scale;
        Vector2 MuzzleLocal => MuzzleLocalBase * scale;
        Vector2 TurretLocal(int i) => TurretLocalBase[i] * scale;

        public const int BossTypes = 5;
        public static BossType TypeFor(int bossLevel) => bossLevel == MothershipLevel ? BossType.Mothership : (BossType)((Mathf.Max(1, bossLevel) - 1) % BossTypes);

        public static string TitleFor(int bossLevel)
        {
            if (bossLevel == MothershipLevel) return "THE MOTHERSHIP";
            int t = (Mathf.Max(1, bossLevel) - 1) / BossTypes + 1;
            string[] names = { "HARBINGER", "MATRIARCH", "EXECUTOR", "SIEGEBREAKER", "HIVE QUEEN" };
            string n = names[(int)TypeFor(bossLevel)];
            return t > 1 ? n + "  MK " + ToRoman(t) : n;
        }

        public void Init(GameDatabase database)
        {
            db = database;
            mpb = new MaterialPropertyBlock();
            hullBaseScale = hull.transform.localScale;
            var bgo = new GameObject("ShieldBubble");
            bgo.transform.SetParent(transform, false);
            bubble = bgo.AddComponent<SpriteRenderer>();
            bubble.sprite = db.shield;
            bubble.sharedMaterial = db.spriteAdditive;
            bubble.sortingOrder = 2;
            bubble.enabled = false;
            gameObject.SetActive(false);
        }

        public void Begin(int bossLevel, float hpMultiplier)
        {
            level = Mathf.Max(1, bossLevel);
            type = TypeFor(level);
            tier = type == BossType.Mothership ? 1 : (level - 1) / BossTypes + 1;
            baseY = 3.5f;
            motherStage = 0;
            motherArmored = false;
            ventClock = 0f;
            float baseHp;
            switch (type)
            {
                case BossType.Matriarch: baseHp = 240f; scale = 1.08f; swayAmp = 4.5f; swaySpeed = 0.32f; break;
                case BossType.Executor: baseHp = 280f; scale = 1f; swayAmp = 0f; swaySpeed = 0f; break;
                case BossType.Siegebreaker: baseHp = 260f; scale = 1f; swayAmp = 7f; swaySpeed = 0.25f; baseY = 4.1f; break;
                case BossType.Hive: baseHp = 260f; scale = 1f; swayAmp = 4f; swaySpeed = 0.35f; break;
                // the finale: huge and slow; its hit points only count in the reactor stage (the parts come first)
                case BossType.Mothership: baseHp = 520f; scale = 1.7f; swayAmp = 2f; swaySpeed = 0.15f; baseY = 3.5f; break;
                default: baseHp = 270f; scale = 1f; swayAmp = 6f; swaySpeed = 0.42f; break;
            }
            // tiers beyond MK II reuse the MK II hull with a shifted hue so every encounter still looks new
            tint = tier <= 2 ? Color.white : Color.HSVToRGB(Mathf.Repeat(0.08f * (tier - 2), 1f), 0.25f, 1f);
            maxHp = baseHp * (1f + (tier - 1) * 0.6f) * hpMultiplier;
            hp = maxHp;
            phase = 1;
            Defeated = false;
            IsActive = true;
            invulnerable = true;
            moving = false;
            shielded = false;
            vented = false;
            ventTimer = 0f;
            hintShown = false;
            drillHint = false;
            pods.Clear();
            time = 0f;
            hull.sprite = HullSprite(1);
            hull.color = tint;
            hull.transform.localScale = hullBaseScale * scale;
            coreGlow.transform.localPosition = CoreLocal;
            muzzleGlow.transform.localPosition = MuzzleLocal;
            for (int i = 0; i < turretGlows.Length; i++) turretGlows[i].transform.localPosition = TurretLocal(i);
            coreGlow.color = new Color(0.9f, 0.3f, 1f, 0.5f);
            foreach (var b in beams) b.enabled = false;
            foreach (var t in turretGlows) t.color = new Color(1f, 0.3f, 0.8f, 0f);
            muzzleGlow.color = new Color(1f, 0.3f, 0.8f, 0f);
            bubble.enabled = false;
            pos = new Vector2(0f, Arena.Top + 3.5f);
            transform.position = pos;
            transform.rotation = Quaternion.identity;
            gameObject.SetActive(true);
            if (!registered)
            {
                GameManager.I.Combat.Register(this);
                registered = true;
            }
            brain = StartCoroutine(Brain());
        }

        public void Deactivate()
        {
            if (brain != null) StopCoroutine(brain);
            brain = null;
            StopAllCoroutines();
            ClearWarnings();
            beamsLive = false;
            if (beams != null) foreach (var b in beams) b.enabled = false;
            if (registered && GameManager.I != null)
            {
                GameManager.I.Combat.Unregister(this);
                registered = false;
            }
            IsActive = false;
            gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ brain
        IEnumerator Brain()
        {
            var gm = GameManager.I;
            // dramatic entrance
            float t = 0f;
            Vector2 start = pos;
            Vector2 end = new Vector2(0f, baseY);
            while (t < 1f)
            {
                t += Time.deltaTime / 3.2f;
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
                pos = Vector2.Lerp(start, end, e);
                if (Random.value < 0.3f) gm.CamRig.AddTrauma(0.03f);
                yield return null;
            }
            gm.Audio.Play(SfxId.BossRoar, 0.8f, 1.1f);
            gm.CamRig.AddTrauma(0.45f);
            gm.Post.Chroma(0.5f);
            invulnerable = false;
            moving = true;
            if (type == BossType.Matriarch) MatriarchOnArrive();
            if (type == BossType.Hive) HiveOnArrive();
            if (type == BossType.Mothership) MothershipOnArrive();
            if (type == BossType.Executor) gm.UI.Announce(Loc.T("WATCH THE LANCE · STRIKE THE VENT"), Theme.Accent2, 2.2f);
            yield return Wait(0.8f);
            yield return PhaseLoop(1);
        }

        IEnumerator PhaseLoop(int p)
        {
            var bag = new PatternBag();
            while (true)
            {
                int pattern = bag.Next(PatternCount(p));
                yield return RunPattern(p, pattern);
                yield return Wait((p == 1 ? 1.1f : p == 2 ? 0.85f : 0.6f) / Speed);
            }
        }

        int PatternCount(int p)
        {
            switch (type)
            {
                case BossType.Matriarch: return p == 1 ? 4 : p == 2 ? 5 : 3;
                case BossType.Executor: return p == 1 ? 3 : p == 2 ? 4 : 3;
                case BossType.Siegebreaker: return p == 3 ? 3 : 4;
                case BossType.Hive: return p == 3 ? 3 : 4;
                case BossType.Mothership: return 4;
                default: return p == 1 ? 3 : p == 2 ? 4 : 3;
            }
        }

        IEnumerator RunPattern(int p, int i)
        {
            switch (type)
            {
                case BossType.Matriarch: return MatriarchPattern(p, i);
                case BossType.Executor: return ExecutorPattern(p, i);
                case BossType.Siegebreaker: return SiegebreakerPattern(p, i);
                case BossType.Hive: return HivePattern(p, i);
                case BossType.Mothership: return MothershipPattern(p, i);
                default: return HarbingerPattern(p, i);
            }
        }

        /// <summary>Shuffled pattern order: every pattern once per cycle and never the same one twice in a row.</summary>
        class PatternBag
        {
            int[] order = new int[0];
            int index, last = -1;

            public int Next(int count)
            {
                if (order.Length != count || index >= order.Length)
                {
                    if (order.Length != count) order = new int[count];
                    for (int i = 0; i < count; i++) order[i] = i;
                    for (int i = count - 1; i > 0; i--)
                    {
                        int j = Random.Range(0, i + 1);
                        (order[i], order[j]) = (order[j], order[i]);
                    }
                    if (count > 1 && order[0] == last) (order[0], order[count - 1]) = (order[count - 1], order[0]);
                    index = 0;
                }
                last = order[index++];
                return last;
            }
        }

        static IEnumerator Wait(float s)
        {
            float t = 0f;
            while (t < s)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }

        Vector2 World(Vector2 local) => pos + local;

        Vector2 ToPlayer(Vector2 from)
        {
            var p = GameManager.I.Player;
            Vector2 d = p != null ? p.AimPoint - from : Vector2.down;
            if (d.y > -0.3f) d.y = -0.3f;
            return d.normalized;
        }

        float PlayerX => GameManager.I.Player != null ? GameManager.I.Player.AimPoint.x : 0f;

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        IEnumerator Charge(SpriteRenderer glowSr, Color c, float duration, bool sound = true)
        {
            var gm = GameManager.I;
            if (sound) gm.Audio.Play(SfxId.BossCharge, 0.8f);
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                glowSr.color = new Color(c.r, c.g, c.b, k * 0.9f);
                glowSr.transform.localScale = Vector3.one * (0.6f + k * 1.4f + Mathf.Sin(t * 40f) * 0.1f * k);
                if (Random.value < 0.5f) gm.FX.Embers((Vector2)glowSr.transform.position + Random.insideUnitCircle * 1.2f, 1, c, -3f, 0.1f);
                yield return null;
            }
        }

        void FadeGlow(SpriteRenderer sr)
        {
            var c = sr.color;
            c.a = 0f;
            sr.color = c;
        }

        void ClearWarnings()
        {
            var gm = GameManager.I;
            for (int i = 0; i < warnLines.Length; i++)
            {
                if (warnLines[i] != null && gm != null) gm.FX.ReleaseLine(warnLines[i]);
                warnLines[i] = null;
            }
        }

        // ------------------------------------------------------------------ phases
        void EnterPhase(int p)
        {
            if (brain != null) StopCoroutine(brain);
            ClearWarnings();
            beamsLive = false;
            foreach (var b in beams) b.enabled = false;
            foreach (var g in turretGlows) FadeGlow(g);
            FadeGlow(muzzleGlow);
            brain = StartCoroutine(PhaseRoutine(p));
            if (p > 1 && Prototypes.Equipped(ProtoId.ChronoCore)) GameManager.I.Effects?.StartBulletTime(4f);
        }

        IEnumerator PhaseRoutine(int p)
        {
            if (p == 2) yield return PhaseTwoTransition();
            else yield return PhaseThreeTransition();
            yield return PhaseLoop(p);
        }

        IEnumerator PhaseTwoTransition()
        {
            var gm = GameManager.I;
            invulnerable = true;
            moving = false;
            gm.Combat.ClearEnemyShots(true);
            gm.Audio.Play(SfxId.BossRoar);
            gm.UI.Announce(Loc.F("{0} ENRAGED", DisplayName), new Color(1f, 0.3f, 0.3f), 2.2f);
            float t = 0f;
            float next = 0f;
            while (t < 2.4f)
            {
                t += Time.deltaTime;
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = 0.22f;
                    Vector2 p = pos + new Vector2(Random.Range(-2.6f, 2.6f), Random.Range(-1f, 1.2f)) * scale;
                    gm.FX.Explosion(p, ExplosionSize.Medium, new Color(1f, 0.45f, 0.3f));
                    gm.Audio.Play(SfxId.ExplodeMedium, 0.7f);
                }
                transform.position = pos + Random.insideUnitCircle * 0.08f;
                gm.CamRig.AddTrauma(Time.deltaTime * 0.6f);
                yield return null;
            }
            hull.sprite = HullSprite(2);
            coreGlow.color = new Color(1f, 0.35f, 0.15f, 0.8f);
            gm.FX.MegaExplosion(World(CoreLocal), new Color(1f, 0.4f, 0.25f));
            gm.Audio.Play(SfxId.ExplodeLarge);
            gm.UI.FlashScreen(Color.white, 0.5f, 0.4f);
            gm.CamRig.AddTrauma(0.8f);
            gm.Post.Chroma(1f);
            gm.Post.Bloom(0.8f);
            gm.TimeCtl.HitStop(0.12f);
            gm.Combat.SpawnPowerUp(gm.Player.Hull < gm.Player.MaxHull ? PowerUpType.Repair : PowerUpType.Shield, pos + Vector2.down * 1.5f);
            phase = 2;
            if (type == BossType.Harbinger) { swayAmp = 7.5f; swaySpeed = 0.62f; }
            if (type == BossType.Matriarch) MatriarchOnPhase2();
            if (type == BossType.Hive) HiveOnPhase2();
            yield return Wait(0.9f);
            invulnerable = false;
            moving = true;
        }

        IEnumerator PhaseThreeTransition()
        {
            var gm = GameManager.I;
            phase = 3;
            gm.Audio.Play(SfxId.BossRoar, 1f, 1.25f);
            gm.CamRig.AddTrauma(0.6f);
            gm.Post.Chroma(0.8f);
            string[] msgs = { "CORE OVERLOAD", "LAST BROOD", "FINAL VERDICT", "FINAL ASSAULT", "FRENZY" };
            string msg = msgs[(int)type];
            gm.UI.Announce(Loc.T(msg), new Color(1f, 0.3f, 0.3f), 2f);
            if (type == BossType.Harbinger) { swayAmp = 8.5f; swaySpeed = 0.8f; }
            if (type == BossType.Matriarch) MatriarchOnPhase3();
            if (type == BossType.Hive) HiveOnPhase3();
            coreGlow.color = new Color(1f, 0.25f, 0.2f, 0.95f);
            yield return Wait(0.8f);
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            if (!IsActive) return;
            float dt = Time.deltaTime;
            if (moving && swayAmp > 0f)
            {
                time += dt;
                float x = Mathf.Sin(time * swaySpeed) * swayAmp;
                float y = baseY + Mathf.Sin(time * swaySpeed * 1.7f) * 0.3f;
                pos = Vector2.Lerp(pos, new Vector2(x, y), 1f - Mathf.Exp(-dt * 3f));
            }
            if (!Defeated) transform.position = pos;

            flash = Mathf.MoveTowards(flash, 0f, dt * 14f);
            hitSoundTimer -= dt;
            hull.GetPropertyBlock(mpb);
            mpb.SetFloat("_Flash", flash * 0.28f);
            mpb.SetColor("_FlashColor", vented ? new Color(1f, 0.8f, 0.4f) : Color.white);
            hull.SetPropertyBlock(mpb);

            float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.06f;
            if (phase >= 2 && coreGlow.color.a > 0.7f && !vented) coreGlow.transform.localScale = Vector3.one * 1.2f * pulse;

            if (type == BossType.Matriarch) MatriarchUpdate(dt);
            if (type == BossType.Executor) ExecutorUpdate(dt);
            if (type == BossType.Siegebreaker) SiegebreakerUpdate(dt);
            if (type == BossType.Hive) HiveUpdate(dt);
            if (type == BossType.Mothership) MothershipUpdate(dt);
            UpdateBubble(dt);

            GameManager.I.UI.UpdateBossBar(Health01, phase);
        }

        // ------------------------------------------------------------------ ITarget
        public bool Overlaps(Vector2 p, float r)
        {
            Vector2 local = p - pos;
            // the barrier sits on the hull only, so shots from below still reach the generator pods first
            for (int i = 0; i < HitCircles.Length; i++)
            {
                var c = HitCircles[i];
                float rr = c.z * scale + r;
                if ((local - new Vector2(c.x, c.y) * scale).sqrMagnitude < rr * rr) return true;
            }
            return false;
        }

        public bool OverlapsColumn(float x, float halfWidth, float yMin, out Vector2 hitPoint)
        {
            float lowest = float.MaxValue;
            bool any = false;
            for (int i = 0; i < HitCircles.Length; i++)
            {
                var c = HitCircles[i];
                float cz = c.z * scale;
                float cx = pos.x + c.x * scale;
                float dx = Mathf.Abs(x - cx);
                if (dx > halfWidth + cz) continue;
                float m = Mathf.Max(0f, dx - halfWidth);
                float h = Mathf.Sqrt(Mathf.Max(0f, cz * cz - m * m));
                float bottom = pos.y + c.y * scale - h;
                if (bottom < lowest) lowest = bottom;
                any = true;
            }
            hitPoint = new Vector2(x, lowest);
            return any && lowest > yMin;
        }

        public void TakeDamage(float amount, Vector2 point, DamageKind kind)
        {
            if (!IsTargetable) return;
            var gm = GameManager.I;
            if (shielded)
            {
                // the Matriarch's barrier absorbs everything – the generators are the way in
                if (hitSoundTimer <= 0f)
                {
                    hitSoundTimer = 0.08f;
                    gm.Audio.Play(SfxId.ShieldHit, 0.35f, 0.8f);
                }
                bubbleFlash = 1f;
                if (kind != DamageKind.Beam || Random.value < 0.15f) gm.FX.Sparks(point, 2, new Color(1f, 0.6f, 0.95f), 5f);
                if (!hintShown)
                {
                    hintShown = true;
                    gm.UI.Announce(Loc.T("DESTROY THE GENERATORS"), Theme.Accent2, 1.8f);
                }
                return;
            }
            if (motherArmored)
            {
                // stage 2: the hull armour holds – the hangar gates are the target
                if (hitSoundTimer <= 0f)
                {
                    hitSoundTimer = 0.1f;
                    gm.Audio.Play(SfxId.HitArmor, 0.3f, 0.6f);
                }
                if (kind != DamageKind.Beam || Random.value < 0.15f) gm.FX.Sparks(point, 2, new Color(1f, 0.8f, 0.5f), 5f);
                return;
            }
            bool crit = vented || (type == BossType.Harbinger && phase >= 2 && (point - World(CoreLocal)).sqrMagnitude < 0.9f * 0.9f * scale * scale);
            // the sealed reactor shrugs off most fire – wait for it to open
            if (type == BossType.Mothership && !vented) amount *= 0.25f;
            if (crit)
            {
                amount *= 2f;
                if (kind != DamageKind.Beam || Random.value < 0.2f) gm.FX.Sparks(point, 3, new Color(1f, 0.8f, 0.3f), 9f);
            }
            var tu = CombatTuning.Current;
            if (tu != null && gm.Upgrades.Executioner && hp < maxHp * tu.executeThreshold) amount *= tu.executeBossMult;
            // the hive queen is protected by her brood
            if (type == BossType.Hive && PodsAlive() > 0) amount *= 0.5f;
            if (gm.UI != null && SaveSystem.Settings.damageNumbers) DamageNumbers.Report(this, point, amount, crit);
            hp -= amount;
            flash = kind == DamageKind.Beam ? Mathf.Max(flash, 0.5f) : 1f;
            if (hitSoundTimer <= 0f)
            {
                hitSoundTimer = kind == DamageKind.Beam ? 0.12f : 0.05f;
                gm.Audio.Play(SfxId.HitArmor, crit ? 0.55f : 0.35f, crit ? 1.3f : 0.8f);
            }
            float threshold = type == BossType.Matriarch || type == BossType.Hive ? 0.5f : PhaseThreshold;
            if (type == BossType.Mothership)
            {
                // stages are driven by its parts; hit points only fall in the reactor stage
                if (hp <= 0f && !Defeated) { hp = 0f; StartCoroutine(DeathSequence()); }
            }
            else if (phase == 1 && hp <= maxHp * threshold)
            {
                hp = maxHp * threshold;
                invulnerable = true;
                EnterPhase(2);
            }
            else if (phase == 2 && hp <= maxHp * Phase3Threshold && hp > 0f)
            {
                EnterPhase(3);
            }
            else if (hp <= 0f && !Defeated)
            {
                hp = 0f;
                StartCoroutine(DeathSequence());
            }
        }

        IEnumerator DeathSequence()
        {
            var gm = GameManager.I;
            Defeated = false;
            invulnerable = true;
            moving = false;
            shielded = false;
            vented = false;
            if (brain != null) StopCoroutine(brain);
            brain = null;
            ClearWarnings();
            beamsLive = false;
            foreach (var b in beams) b.enabled = false;
            KillPods();
            gm.Combat.ClearEnemyShots(true);
            gm.Audio.Play(SfxId.BossRoar, 1f, 0.8f);
            gm.TimeCtl.SlowMotion(0.35f, 1.0f);
            gm.UI.HideBossBar();

            float t = 0f, next = 0f;
            while (t < 3.2f)
            {
                t += Time.deltaTime;
                next -= Time.deltaTime;
                if (next <= 0f)
                {
                    next = Mathf.Lerp(0.28f, 0.08f, t / 3.2f);
                    Vector2 p = pos + new Vector2(Random.Range(-2.9f, 2.9f), Random.Range(-1.2f, 1.3f)) * scale;
                    gm.FX.Explosion(p, Random.value < 0.3f ? ExplosionSize.Large : ExplosionSize.Medium, Random.value < 0.5f ? new Color(1f, 0.4f, 0.8f) : new Color(1f, 0.55f, 0.25f));
                    gm.Audio.Play(Random.value < 0.5f ? SfxId.ExplodeMedium : SfxId.ExplodeLarge, 0.7f);
                    gm.CamRig.AddTrauma(0.12f);
                }
                transform.position = pos + Random.insideUnitCircle * 0.12f * (t / 3.2f) + Vector2.down * t * 0.25f;
                hull.color = Color.Lerp(tint, new Color(1f, 0.6f, 0.5f), t / 3.2f);
                yield return null;
            }

            Vector2 center = World(CoreLocal);
            gm.TimeCtl.HitStop(0.2f);
            gm.FX.MegaExplosion(center, new Color(1f, 0.45f, 0.8f));
            gm.FX.MegaExplosion(center + new Vector2(-2f, 0.3f), new Color(1f, 0.55f, 0.25f));
            gm.FX.MegaExplosion(center + new Vector2(2f, 0.3f), new Color(0.8f, 0.4f, 1f));
            gm.Audio.Play(SfxId.ExplodeBoss);
            gm.UI.FlashScreen(Color.white, 0.6f, 0.75f);
            gm.CamRig.AddTrauma(1f);
            gm.CamRig.Punch(1f);
            gm.Post.Bloom(1f);
            gm.Post.Chroma(1f);
            gm.Post.Lens(1f);
            gm.Background.FlashNebula(1f);

            int reward = 15000 * level;
            gm.Score.Add(reward);
            gm.Score.KeepAlive(ScoreSystem.ComboWindow);
            gm.UI.ScorePopupText(center, "+" + reward.ToString("N0"), new Color(1f, 0.85f, 0.4f), true);
            gm.UI.Announce(Loc.F("{0} DESTROYED", DisplayName), new Color(1f, 0.85f, 0.4f), 2.6f);
            for (int i = 0; i < 3; i++)
                gm.Combat.SpawnPowerUp(i == 0 ? PowerUpType.Nova : gm.Waves.RollPowerUp(false), center + new Vector2((i - 1) * 1.6f, 0f));

            hull.color = tint;
            Defeated = true;
            if (registered)
            {
                gm.Combat.Unregister(this);
                registered = false;
            }
            IsActive = false;
            gameObject.SetActive(false);
        }

        static string ToRoman(int n)
        {
            string[] r = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
            return n >= 1 && n <= r.Length ? r[n - 1] : n.ToString();
        }
    }
}
