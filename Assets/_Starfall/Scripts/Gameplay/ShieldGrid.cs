using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// The AEGIS grid – STARFALL's signature mechanic. Ten shield segments protect the city below the player.
    /// Every enemy shot the player lets through is absorbed by a segment and charges the AEGIS SURGE;
    /// broken segments let fire through to the city (second life bar). The surge turns stored energy into
    /// lances fired from every intact segment, so a healthy grid is also the player's strongest weapon.
    /// </summary>
    /// <summary>Read-only snapshot of one segment for the presentation layer (<see cref="DomeView"/>).</summary>
    public struct SegmentState
    {
        public float hp01;       // 0 = breached
        public float regen01;    // progress of the next recharge point (0 when not recharging)
        public float flash;      // recent damage/repair highlight
        public float impactX;    // world x of the last impact on this segment
        public float impactAge;  // seconds since that impact
        public float breachAge;  // seconds since the segment collapsed
    }

    public class ShieldGrid : MonoBehaviour
    {
        public const int Segments = 10;
        public const float BaseCity = 130f;
        /// <summary>Maximum city integrity – grows with the colony level.</summary>
        public float MaxCity { get; private set; } = BaseCity;

        GameDatabase db;
        float[] hp = new float[Segments];
        float[] flash = new float[Segments];
        SpriteRenderer[] lances = new SpriteRenderer[Segments];
        DomeView view;
        readonly float[] impactX = new float[Segments];
        readonly float[] impactAge = new float[Segments];
        readonly float[] breachAge = new float[Segments];
        SpriteRenderer city;
        int maxHp = 3;
        float regenTimer;
        float surgeTimer;
        float hitSoundTimer;
        float cityFlash;
        bool running;

        public float City { get; private set; } = BaseCity;
        public float Charge01 { get; private set; }
        public bool SurgeReady => !OpenSpace && Charge01 >= 1f;

        /// <summary>Away mission: the colony and its dome stay behind – nothing is covered, no surge.</summary>
        public bool OpenSpace { get; private set; }
        float openBlend;

        public void SetOpenSpace(bool open) => OpenSpace = open;
        public int MaxSegmentHp => maxHp;
        public float SegmentHp(int i) => hp[i];

        /// <summary>Centre of the weakest dome section (dome breakers aim for it).</summary>
        public float WeakestSegmentX()
        {
            int best = 0;
            for (int i = 1; i < Segments; i++)
                if (hp[i] < hp[best] || hp[i] == hp[best] && Random.value < 0.3f) best = i;
            return -Arena.HalfWidth + SegWidth * (best + 0.5f);
        }
        // the shield is a dome (half ellipse) over the colony
        // The dome spans the whole screen: its foot sits just outside the visible edges, the apex height is
        // fixed (Bottom + 2.75) so the playfield does not change between aspect ratios.
        public const float DomeBase = 0.2f, DomeHeight = 2.55f;
        public static float DomeRadius => Arena.ViewHalfWidth + 0.4f;
        /// <summary>Apex of the dome.</summary>
        public float Y => Arena.Bottom + DomeBase + DomeHeight;

        /// <summary>Height of the dome surface at x (below the screen outside the dome).</summary>
        public float DomeY(float x)
        {
            float k = x / DomeRadius;
            if (k * k >= 1f) return Arena.Bottom - 3f;
            return Arena.Bottom + DomeBase + DomeHeight * Mathf.Sqrt(1f - k * k);
        }

        /// <summary>True when a point is inside the shield dome.</summary>
        public bool Covers(Vector2 p) => !OpenSpace && p.y < DomeY(p.x);

        public float CityFlash => cityFlash;
        public bool Running => running;

        /// <summary>World x-range a segment represents. The outer segments reach to the dome's feet.</summary>
        public void SegmentRange(int i, out float x0, out float x1)
        {
            x0 = i == 0 ? -DomeRadius : -Arena.HalfWidth + SegWidth * i;
            x1 = i == Segments - 1 ? DomeRadius : -Arena.HalfWidth + SegWidth * (i + 1);
        }

        public SegmentState GetSegmentState(int i)
        {
            float threshold = hp[i] <= 0f ? 6f : 3.2f;
            var gm = GameManager.I;
            float mult = gm != null && gm.Colony != null ? gm.Colony.RechargeMult : 1f;
            bool recharging = running && hp[i] < maxHp && sinceHit[i] >= 2.5f;
            return new SegmentState
            {
                hp01 = Mathf.Clamp01(hp[i] / maxHp),
                regen01 = recharging ? Mathf.Clamp01(recharge[i] * mult / threshold) : 0f,
                flash = flash[i],
                impactX = impactX[i],
                impactAge = impactAge[i],
                breachAge = breachAge[i],
            };
        }

        void MarkImpact(int i, float x)
        {
            impactX[i] = x;
            impactAge[i] = 0f;
        }
        static float SegWidth => Arena.HalfWidth * 2f / Segments;

        public void Init(GameDatabase database)
        {
            db = database;
            var cgo = new GameObject("City");
            cgo.transform.SetParent(transform, false);
            city = cgo.AddComponent<SpriteRenderer>();
            city.sprite = db.city;
            city.sharedMaterial = db.spriteAlpha;
            city.sortingOrder = -60;

            var vgo = new GameObject("DomeView");
            vgo.transform.SetParent(transform, false);
            view = vgo.AddComponent<DomeView>();
            for (int i = 0; i < Segments; i++)
            {
                lances[i] = MakeSR("Lance" + i, db.beamPlayer, 17);
                lances[i].enabled = false;
                impactAge[i] = breachAge[i] = 99f;
            }
            view.Init(this, db);
            var sgo = new GameObject("ColonyStructures");
            sgo.transform.SetParent(transform, false);
            sgo.AddComponent<ColonyStructures>().Init(db, city);
            Layout();
            ResetFull(3);
        }

        SpriteRenderer MakeSR(string n, Sprite s, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sharedMaterial = db.spriteAdditive;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Positions the city and segments for the current camera fit.</summary>
        public void Layout()
        {
            // the colony asteroid is exactly as wide as the shield grid so every building is covered
            var size = db.city.bounds.size;
            float sx = (Arena.HalfWidth * 2f + 0.6f) / size.x;
            float sy = sx * 0.85f;
            city.transform.localScale = new Vector3(sx, sy, 1f);
            city.transform.position = new Vector3(0f, Arena.Bottom - 0.8f + size.y * sy * 0.5f, 0f);
            // the dome itself is drawn per segment by the DomeView
            if (view != null) view.Rebuild();
        }

        public void ResetFull(int segmentHp)
        {
            OpenSpace = false;
            openBlend = 0f;
            Arena.OpenBlend = 0f;
            transform.localPosition = Vector3.zero;
            maxHp = Mathf.Max(1, segmentHp);
            for (int i = 0; i < Segments; i++)
            {
                hp[i] = maxHp;
                flash[i] = 0f;
            }
            MaxCity = BaseCity;
            City = MaxCity;
            Charge01 = 0f;
            regenTimer = 0f;
            surgeTimer = 0f;
            foreach (var l in lances) l.enabled = false;
        }

        /// <summary>Automated test hook (-autotest-city-god): the city takes no damage.</summary>
        public static bool TestInvulnerable;

        public void BeginRun(int segmentHp)
        {
            secondChanceUsed = false;
            bastionUsed = false;
            ResetFull(segmentHp);
            running = true;
        }

        public void StopRun()
        {
            running = false;
            foreach (var l in lances) l.enabled = false;
        }

        public static int SegmentAt(float x) => Mathf.Clamp(Mathf.FloorToInt((x + Arena.HalfWidth) / SegWidth), 0, Segments - 1);

        // ------------------------------------------------------------------ damage
        /// <summary>An enemy shot reached the grid line. Returns true when a segment absorbed it.</summary>
        public bool Absorb(Vector2 p, bool heavy)
        {
            if (!running) return true;
            var gm = GameManager.I;
            int i = SegmentAt(p.x);
            if (hp[i] > 0f)
            {
                hp[i] = Mathf.Max(0f, hp[i] - (heavy ? 1f : 0.5f));
                flash[i] = 1f;
                sinceHit[i] = 0f;
                MarkImpact(i, p.x);
                AddCharge(heavy ? 0.06f : 0.04f);
                gm.Effects?.OnDomeAbsorb();
                Tutorial.Trigger(TutorialHint.Dome);
                gm.FX.Hit(new Vector2(p.x, DomeY(p.x)), new Color(0.4f, 1f, 1f), Vector2.up, 0.9f);
                if (hitSoundTimer <= 0f)
                {
                    hitSoundTimer = 0.06f;
                    gm.Audio.Play(SfxId.ShieldHit, 0.35f, 1.3f);
                }
                if (Random.value < gm.Upgrades.ReflectChance)
                    gm.Combat.FirePlayer(new Vector2(p.x, DomeY(p.x) + 0.3f), Vector2.up * 20f, 1f * gm.Upgrades.DamageMult, db.boltPlayer, new Color(0.4f, 1f, 1f), 1f, false);
                if (hp[i] <= 0f) { hp[i] = 0f; Breach(i); }
                return true;
            }
            HitCity(p.x, heavy ? 2f : 1f, 0);
            return false;
        }

        /// <summary>A kamikaze, drone or asteroid crashed into the grid.</summary>
        public void Impact(float x, float strength)
        {
            if (!running) return;
            int i = SegmentAt(x);
            var gm = GameManager.I;
            gm.FX.Explosion(new Vector2(x, DomeY(x)), ExplosionSize.Medium, new Color(0.5f, 0.9f, 1f));
            gm.CamRig.AddTrauma(0.2f);
            MarkImpact(i, x);
            if (hp[i] > 0f)
            {
                hp[i] = Mathf.Max(0f, hp[i] - 1.25f);   // crashes: four to six per section depending on difficulty
                flash[i] = 1f;
                sinceHit[i] = 0f;
                AddCharge(0.08f);
                if (hp[i] <= 0f) Breach(i);
            }
            else HitCity(x, 6f * strength, 1);
        }

        /// <summary>Continuous damage (boss beams sweeping across the grid).</summary>
        public void BeamContact(float x, float dt)
        {
            if (!running) return;
            int i = SegmentAt(x);
            flash[i] = Mathf.Max(flash[i], 0.6f);
            MarkImpact(i, x);
            beamAccum[i] += dt;
            sinceHit[i] = 0f;
            if (beamAccum[i] >= 0.45f)
            {
                beamAccum[i] = 0f;
                if (hp[i] > 0f)
                {
                    hp[i] = Mathf.Max(0f, hp[i] - 1f);
                    AddCharge(0.03f);
                    if (hp[i] <= 0f) Breach(i);
                }
                else HitCity(x, 1.5f, 2);
            }
        }

        readonly float[] beamAccum = new float[Segments];
        readonly float[] sinceHit = new float[Segments];
        readonly float[] recharge = new float[Segments];

        void Breach(int i)
        {
            var gm = GameManager.I;
            float x = -Arena.HalfWidth + SegWidth * (i + 0.5f);
            breachAge[i] = 0f;
            Achievements.OnBreach();
            Tutorial.Trigger(TutorialHint.Breach);
            gm.FX.Explosion(new Vector2(x, DomeY(x)), ExplosionSize.Small, Theme.Danger);
            // the section shatters along its whole width
            SegmentRange(i, out float x0, out float x1);
            for (int k = 0; k < 6; k++)
            {
                float sx = Mathf.Lerp(Mathf.Max(x0, -Arena.ViewHalfWidth), Mathf.Min(x1, Arena.ViewHalfWidth), (k + 0.5f) / 6f);
                gm.FX.Sparks(new Vector2(sx, DomeY(sx)), 4, k % 2 == 0 ? Theme.Danger : Theme.Accent, 6f);
            }
            gm.CamRig.AddTrauma(0.15f);
            gm.Audio.Play(SfxId.ShieldDown, 0.8f);
            gm.UI.Announce(Loc.T("GRID BREACH"), new Color(1f, 0.6f, 0.3f), 0.9f);
        }

        /// <summary>Automated balance probe: city damage by source (0 shots, 1 crashes and debris, 2 beams).</summary>
        public static readonly float[] TestCityDamage = new float[3];

        void HitCity(float x, float amount, int source)
        {
            var gm = GameManager.I;
            if (gm.InSimulation) { gm.FX.Embers(new Vector2(x, Arena.Bottom + 0.8f), 4, Theme.Accent, 2f, 0.3f); return; }
            float before = City;
            if (TestInvulnerable) return;
            City = Mathf.Max(0f, City - amount * Progression.Difficulty.cityDamage * gm.Colony.CityDamageMult * DailyChallenge.CityDamageMult);
            TestCityDamage[source] += before - City;
            if (City > 0f && City < MaxCity * 0.35f) Radio.Cue(RadioCue.CityCritical);
            cityFlash = 1f;
            Vector2 at = new Vector2(x, Arena.Bottom + Random.Range(0.3f, 1.2f));
            gm.FX.Explosion(at, ExplosionSize.Small, new Color(1f, 0.55f, 0.2f));
            gm.FX.Embers(at, 6, new Color(1f, 0.6f, 0.3f), 2f, 0.4f);
            gm.Audio.Play(SfxId.ExplodeSmall, 0.7f, 0.8f);
            gm.CamRig.AddTrauma(0.12f);
            gm.UI.FlashScreen(new Color(1f, 0.3f, 0.1f), 0.08f, 0.2f);
            if (before > 30f && City <= 30f) gm.UI.Announce(Loc.T("CITY CRITICAL"), new Color(1f, 0.3f, 0.3f), 1.6f);
            CheckFall(before);
        }

        bool secondChanceUsed;

        void CheckFall(float before)
        {
            if (City > 0f || before <= 0f) return;
            var gm = GameManager.I;
            if (Prototypes.Equipped(ProtoId.SecondChance) && !secondChanceUsed)
            {
                // prototype: emergency crews pull the city back from the brink once
                secondChanceUsed = true;
                City = MaxCity * 0.3f;
                RepairSegments(1);
                gm.FX.Shockwave(new Vector2(0f, Arena.Bottom + 1f), 30f, Theme.Success, 0.8f);
                gm.Audio.Play(SfxId.Repair);
                gm.UI.Announce(Loc.T("SECOND CHANCE"), Theme.Success, 1.8f);
                return;
            }
            if (gm.Colony.Bastion && !bastionUsed)
            {
                // colony capstone: the bastion holds once per run
                bastionUsed = true;
                City = MaxCity * 0.4f;
                RepairSegments(Segments);
                gm.FX.Shockwave(new Vector2(0f, Arena.Bottom + 1f), 34f, Theme.Accent, 0.9f);
                gm.Audio.Play(SfxId.ShieldUp);
                gm.UI.Announce(Loc.T("AEGIS BASTION"), Theme.Accent, 1.8f);
                return;
            }
            gm.OnCityDestroyed();
        }

        bool bastionUsed;

        /// <summary>Self-inflicted city damage (Blood Pact, Overload Reactor) – never kills the city outright.</summary>
        public void DrainCity(float amount)
        {
            if (!running) return;
            City = Mathf.Max(1f, City - amount);
            cityFlash = 1f;
        }

        /// <summary>Surge charge from card effects (respects the usual multipliers).</summary>
        public void AddChargeExternal(float amount) { if (running) AddCharge(amount); }

        public void SetChargeAtLeast(float v) { if (running) Charge01 = Mathf.Max(Charge01, v); }

        void AddCharge(float amount)
        {
            bool was = SurgeReady;
            Charge01 = Mathf.Min(1f, Charge01 + amount * GameManager.I.Upgrades.GridChargeMult * DailyChallenge.SurgeChargeMult * GameManager.I.Colony.ChargeMult);
            if (!was && SurgeReady)
            {
                Tutorial.Trigger(TutorialHint.Surge);
                GameManager.I.Audio.Play(SfxId.Combo, 0.9f, 0.7f);
                GameManager.I.UI.Announce(Loc.T("SURGE READY") + "  [" + GameInput.KeyName(Bind.Surge) + "]", new Color(0.4f, 1f, 1f), 1.3f);
            }
        }

        public void RepairSegments(int amount)
        {
            for (int i = 0; i < Segments; i++)
            {
                if (hp[i] < maxHp) flash[i] = 1f;
                hp[i] = Mathf.Min(maxHp, Mathf.Floor(hp[i]) + amount);
            }
        }

        /// <summary>Permanently raises the shield capacity of every segment (hangar perk bought mid-run).</summary>
        public void AddMaxHp(int amount)
        {
            maxHp += amount;
            for (int i = 0; i < Segments; i++) { hp[i] += amount; flash[i] = 1f; }
        }

        float lanceScale = 1f;

        /// <summary>Colony level-up: more maximum integrity, granted immediately.</summary>
        public void RaiseMaxCity(float amount)
        {
            MaxCity += amount;
            City = Mathf.Min(MaxCity, City + amount);
        }

        public void RepairCity(float amount)
        {
            City = Mathf.Min(MaxCity, City + amount);
        }

        public void OnWaveCleared()
        {
            RepairSegments(1);
            RepairCity(3f);
            GameManager.I.Audio.Play(SfxId.ShieldUp, 0.6f, 1.2f);
        }

        // ------------------------------------------------------------------ surge
        public bool TrySurge()
        {
            if (!running || !SurgeReady) return false;
            var gm = GameManager.I;
            Charge01 = 0f;
            surgeTimer = 0.55f;
            // card Overload Reactor: the surge charges far faster, but every discharge burns the city a little
            if (gm.Upgrades.Level(UpgradeId.OverloadReactor) > 0) DrainCity(MaxCity * 0.06f);
            Achievements.OnSurge();
            gm.Audio.Play(SfxId.BossLaser, 0.9f, 1.4f);
            gm.Audio.Play(SfxId.Nova, 0.7f, 1.2f);
            gm.CamRig.AddTrauma(0.5f);
            gm.CamRig.Punch(0.6f);
            gm.Post.Bloom(0.8f);
            gm.Post.Chroma(0.5f);
            gm.UI.Announce(Loc.T("AEGIS SURGE!"), new Color(0.5f, 1f, 1f), 1.0f);
            if (gm.Upgrades.SurgeLink) gm.Player.Weapons.GrantOverdrive(5f);
            float lanceHalf = SegWidth * 0.45f * gm.Colony.SurgeWidthMult;
            lanceScale = gm.Colony.SurgeWidthMult;
            for (int i = 0; i < Segments; i++)
            {
                if (hp[i] <= 0f) continue;
                float x = -Arena.HalfWidth + SegWidth * (i + 0.5f);
                gm.Combat.ColumnBlast(x, lanceHalf, DomeY(x), 16f * gm.Upgrades.DamageMult * gm.Colony.SurgeDamageMult);
                gm.FX.Flash(new Vector2(x, DomeY(x)), 2.5f, new Color(0.5f, 1f, 1f), 0.25f);
                gm.FX.Sparks(new Vector2(x, DomeY(x) + 0.3f), 6, new Color(0.6f, 1f, 1f), 9f);
                lances[i].enabled = true;
            }
            if (gm.Colony.Retaliation)
            {
                for (int m = 0; m < 12; m++)
                {
                    float x = Random.Range(-Arena.HalfWidth + 1f, Arena.HalfWidth - 1f);
                    gm.Combat.FireMissile(new Vector2(x, DomeY(x) + 0.2f), new Vector2(Random.Range(-4f, 4f), Random.Range(8f, 12f)), 3f * gm.Upgrades.DamageMult);
                }
            }
            return true;
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            // away mission: the colony sinks out of view as the squadron leaves, and rises again on return
            float target = OpenSpace ? 1f : 0f;
            if (openBlend != target)
            {
                openBlend = Mathf.MoveTowards(openBlend, target, Time.deltaTime * 0.45f);
                float e = openBlend * openBlend * (3f - 2f * openBlend);
                Arena.OpenBlend = e;
                transform.localPosition = new Vector3(0f, -e * 9f, 0f);
            }

            float dt = Time.deltaTime;
            float t = Time.time;
            hitSoundTimer -= Time.unscaledDeltaTime;
            cityFlash = Mathf.MoveTowards(cityFlash, 0f, dt * 3f);
            city.color = Color.Lerp(Color.white, new Color(1f, 0.6f, 0.5f), cityFlash) * Mathf.Lerp(0.7f, 1.15f, City / MaxCity);

            var gm = GameManager.I;
            if (running && gm != null && gm.State == GameState.Playing)
            {
                // shields recover on their own once they have not been hit for a moment,
                // so protecting a weakened segment (with your own ship) pays off
                for (int i = 0; i < Segments; i++)
                {
                    sinceHit[i] += dt;
                    if (hp[i] >= maxHp || sinceHit[i] < 2.5f) { recharge[i] = 0f; continue; }
                    recharge[i] += dt;
                    if (recharge[i] * (hp[i] <= 0f ? gm.Colony.RechargeMult * gm.Colony.ReformMult : gm.Colony.RechargeMult) >= (hp[i] <= 0f ? 6f : 3.2f))
                    {
                        bool wasDown = hp[i] <= 0f;
                        recharge[i] = 0f;
                        hp[i] = Mathf.Min(maxHp, Mathf.Floor(hp[i]) + 1f);
                        flash[i] = 0.8f;
                        if (wasDown)
                        {
                            // a breached section comes back online
                            float rx = -Arena.HalfWidth + SegWidth * (i + 0.5f);
                            gm.FX.Flash(new Vector2(rx, DomeY(rx)), 2.2f, Theme.Accent, 0.2f);
                            gm.Audio.Play(SfxId.ShieldUp, 0.45f, 1.4f);
                        }
                    }
                }
                float regen = gm.Upgrades.GridRegenInterval;
                if (regen > 0f)
                {
                    regenTimer += dt;
                    if (regenTimer >= regen)
                    {
                        regenTimer = 0f;
                        // repair the weakest segment first
                        int w = 0;
                        for (int i = 1; i < Segments; i++) if (hp[i] < hp[w]) w = i;
                        if (hp[w] < maxHp) { hp[w] = Mathf.Min(maxHp, Mathf.Floor(hp[w]) + 1f); flash[w] = 1f; }
                    }
                }
            }

            for (int i = 0; i < Segments; i++)
            {
                flash[i] = Mathf.MoveTowards(flash[i], 0f, dt * 4f);
                impactAge[i] += dt;
                breachAge[i] += dt;
                // breached sections keep sparking at their torn edges
                if (hp[i] <= 0f && running && gm != null && Random.value < dt * 2f)
                {
                    SegmentRange(i, out float x0, out float x1);
                    float ex = Random.value < 0.5f ? Mathf.Max(x0, -Arena.ViewHalfWidth) : Mathf.Min(x1, Arena.ViewHalfWidth);
                    gm.FX.Sparks(new Vector2(ex, DomeY(ex)), 2, Theme.Danger, 3f);
                }
            }

            if (surgeTimer > 0f)
            {
                surgeTimer -= dt;
                float k = Mathf.Clamp01(surgeTimer / 0.55f);
                float top = Arena.Top + 1f;
                for (int i = 0; i < Segments; i++)
                {
                    if (!lances[i].enabled) continue;
                    float x = -Arena.HalfWidth + SegWidth * (i + 0.5f);
                    float y0 = DomeY(x);
                    lances[i].transform.position = new Vector3(x, (y0 + top) * 0.5f, 0f);
                    lances[i].transform.localScale = new Vector3(SegWidth * 0.55f * lanceScale * k * (0.9f + 0.2f * Random.value), top - y0, 1f);
                    lances[i].color = new Color(0.6f, 1f, 1f, k);
                    if (surgeTimer <= 0f) lances[i].enabled = false;
                }
            }
        }
    }
}
