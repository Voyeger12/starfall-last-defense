using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Runs the wave sequence: intro banners, formation spawning, fire/dive/strafe directors, wave events,
    /// boss fights, bonuses, loot drops and endless wave generation after the authored campaign.
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        GameDatabase db;
        WaveSet set;
        Pool<Enemy> enemyPool;
        Boss boss;
        readonly Formation formation = new Formation();
        readonly List<Enemy> active = new List<Enemy>(96);
        readonly List<Enemy> candidates = new List<Enemy>(96);
        Coroutine routine;

        WaveDefinition wave;
        float hpMultiplier = 1f;
        float fireTimer, diveTimer, strafeTimer, eventTimer;
        float kamikazeMult = 1f;
        int killsSinceDrop;
        bool fighting;

        public int WaveNumber { get; private set; }
        /// <summary>Wave number that drives enemy scaling. Equal to <see cref="WaveNumber"/>, except in the campaign
        /// where every act restarts lower (the player keeps only a few cards) – see <see cref="Campaign.ThreatWave"/>.</summary>
        public int ThreatWave => Campaign.Active ? Campaign.ThreatWave(WaveNumber) : WaveNumber;
        public int WavesCleared { get; private set; }
        public float FireRate { get; private set; } = 1f;
        public float BulletSpeedMultiplier { get; private set; } = 1f;
        public bool AllowSpecialAttacks => fighting;
        /// <summary>The ark of an escort mission (null outside one).</summary>
        public EscortShip Escort => escort != null && escort.Alive ? escort : null;
        public bool InMission { get; private set; }
        public RelayStation MissionTargetForTest => relay != null && relay.Alive ? relay : null;
        EscortShip escort;
        RelayStation relay;
        public Boss ActiveBoss => boss != null && boss.IsActive ? boss : null;
        public IReadOnlyList<Enemy> ActiveEnemies => active;
        public int RemainingEnemies { get; private set; }
        public string WaveTitle => wave != null ? Loc.T(wave.title) : "";
        string WaveSubtitle => wave == null ? "" : wave.subtitle.StartsWith("#") ? Loc.F("THREAT LEVEL {0}", wave.subtitle.Substring(1)) : Loc.T(wave.subtitle);

        public void Init(GameDatabase database)
        {
            db = database;
            set = db.waveSet;
            var root = new GameObject("Enemies").transform;
            root.SetParent(transform, false);
            enemyPool = new Pool<Enemy>(db.enemyPrefab, root, 70);
            boss = Instantiate(db.bossPrefab, transform);
            boss.name = "Boss";
            boss.Init(db);
        }

        public void BeginRun(int startWave)
        {
            StopAll();
            WaveNumber = startWave - 1;
            WavesCleared = 0;
            killsSinceDrop = 0;
            naniteBonus = 0;
            bountyPending = false;
            routine = StartCoroutine(RunWaves());
        }

        public void StopAll()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            fighting = false;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (i < active.Count) active[i].Remove(false);
            }
            active.Clear();
            formation.Clear();
            if (boss != null) boss.Deactivate();
            RemainingEnemies = 0;
            EndMissionObjects();
        }

        void EndMissionObjects()
        {
            InMission = false;
            mission = null;
            if (escort != null) Destroy(escort.gameObject);
            if (relay != null) Destroy(relay.gameObject);
            foreach (var py in pylons) if (py != null) Destroy(py.gameObject);
            pylons.Clear();
            foreach (var core in GetComponentsInChildren<DataCore>()) Destroy(core.gameObject);
            escort = null;
            relay = null;
        }

        // ------------------------------------------------------------------ wave flow
        IEnumerator RunWaves()
        {
            var gm = GameManager.I;
            yield return new WaitForSeconds(0.6f);
            while (true)
            {
                WaveNumber++;
                if (Endless.Active && Endless.RuleDue(WaveNumber)) yield return EndlessRule(gm);
                wave = GetWave(WaveNumber, out _);
                var diff = Progression.Difficulty;
                // every wave is tougher than the last (see CombatTuning / WaveScaling)
                hpMultiplier = WaveScaling.HpMult(ThreatWave, set != null ? set.waves.Count : 10) * diff.enemyHp * gm.Upgrades.EnemyHpMult * Prototypes.EnemyHpMult;
                FireRate = wave.fireRate * diff.fire * gm.Upgrades.EnemyFireMult;
                kamikazeMult = DailyChallenge.KamikazeIntervalMult;
                BalanceProbe.BeginWave(WaveNumber);
                BulletSpeedMultiplier = (1f + Mathf.Clamp01((ThreatWave - 1) / 20f) * 0.25f) * diff.bulletSpeed;
                if (gm.Upgrades.Level(UpgradeId.DeathWish) > 0) BulletSpeedMultiplier *= 1.15f;
                BulletSpeedMultiplier *= DailyChallenge.BulletSpeedMult;
                bountyPending = Prototypes.Equipped(ProtoId.BountyBoard);
                StartWavePrototypes(gm);
                gm.Effects?.OnWaveStart(WaveNumber);
                if (gm.Upgrades.Overclock || DailyChallenge.Is(DailyModifier.Overdrive)) gm.Player.Weapons.GrantOverdrive(6f);
                if (gm.Upgrades.BulwarkField) gm.Player.Weapons.GrantShieldHits(1, 30f);
                FireRate *= DailyChallenge.EnemyFireMult;
                Achievements.BeginWave();
                if (WaveNumber == 2) Tutorial.Trigger(TutorialHint.Dash);
                if (Campaign.Active && Campaign.LocalWave(WaveNumber) == 1) yield return ActIntro(gm);
                if (Campaign.Active) Radio.Cue(RadioCue.Wave, Campaign.LocalWave(WaveNumber));
                gm.Player.HitThisWave = false;

                if (wave.boss)
                {
                    yield return BossRoutine();
                }
                else
                {
                    gm.UI.WaveBanner(WaveNumber, Loc.T(wave.title), WaveSubtitle);
                    gm.Audio.Play(SfxId.WaveStart, 0.8f);
                    gm.Background.Warp(1.4f, 5f);
                    yield return new WaitForSeconds(1.6f);
                    SpawnFormation();
                    // colony perk: power-ups launched from the colony at the start of the wave
                    for (int d = 0; d < (gm.Grid.OpenSpace ? 0 : gm.Colony.SupplyDrops); d++)
                    {
                        float x = Random.Range(-Arena.HalfWidth + 2f, Arena.HalfWidth - 2f);
                        gm.Combat.SpawnPowerUp(RollPowerUp(false), new Vector2(x, gm.Grid.DomeY(x) + 0.6f));
                    }
                    yield return new WaitForSeconds(1.8f);
                    fighting = true;
                    fireTimer = 1.0f;
                    diveTimer = wave.kamikazeInterval > 0f ? wave.kamikazeInterval * 0.8f : 0f;
                    strafeTimer = wave.strafeInterval > 0f ? wave.strafeInterval * 0.7f : 0f;
                    eventTimer = 0f;
                    if (MeteorWave)
                    {
                        gm.UI.Announce(Loc.T("WARNING: METEOR STORM"), new Color(1f, 0.6f, 0.3f), 2f);
                        gm.Audio.Play(SfxId.Telegraph, 0.8f, 0.6f);
                    }
                    StartCoroutine(EliteSchedule(wave.eliteCount + (Prototypes.Equipped(ProtoId.PredatorAI) ? 1 : 0) + DailyChallenge.ExtraElites + Progression.Difficulty.extraElites));
                    stragglerTime = 0f;
                    while (RemainingEnemies > 0) { UpdateStragglers(Time.deltaTime); yield return null; }
                    fighting = false;
                }

                // wave clear
                BalanceProbe.EndWave(WaveNumber);
                gm.Effects?.OnWaveCleared();
                WavesCleared++;
                gm.Score.Stats.wavesCleared = WavesCleared;
                ClearLeftovers();
                yield return new WaitForSeconds(0.5f);
                int bonus = 500 * WaveNumber;
                bool perfect = !gm.Player.HitThisWave;
                Achievements.OnWaveCleared(WaveNumber, perfect && !wave.boss);
                if (perfect) bonus *= 3;
                gm.Score.Add(bonus);
                gm.UI.WaveCleared(WaveNumber, bonus, perfect);
                gm.Audio.Play(SfxId.WaveClear);
                gm.Grid.OnWaveCleared();
                gm.Colony.OnWaveCleared();
                yield return new WaitForSeconds(2.2f);
                if (Campaign.Active && Campaign.IsLastWave(WaveNumber))
                {
                    // the act boss fell: no depot here – the act-end screen takes over (cards to keep, save, next act)
                    // after the last act the mothership is gone: the ending plays instead
                    routine = null;
                    if (Campaign.IsFinalAct) yield return gm.CampaignVictory();
                    else yield return gm.ActComplete();
                    yield break;
                }
                bool resupply = Campaign.Active && !wave.boss && Campaign.Current.IsResupply(Campaign.LocalWave(WaveNumber));
                if (resupply) Radio.Cue(RadioCue.Resupply);
                if (wave.boss || resupply) yield return gm.SupplyDepot();
                yield return gm.UpgradeChoice();
                // prototype Predator AI: every elite kill earns another pick
                while (gm.Effects != null && gm.Effects.BonusCards > 0 && !gm.RunEnding)
                {
                    gm.Effects.BonusCards--;
                    gm.UI.Announce(Loc.T("PREDATOR BONUS"), Theme.Accent2, 1f);
                    yield return new WaitForSeconds(0.6f);
                    yield return gm.UpgradeChoice();
                }
                if (Campaign.Active && Campaign.Current.mission != null && Campaign.LocalWave(WaveNumber) == Campaign.Current.missionAfter && !gm.RunEnding)
                {
                    yield return AwayMission(gm, Campaign.Current.mission);
                    // a failed mission ends the act: no further wave while the game over plays
                    if (gm.RunEnding) { routine = null; yield break; }
                }
                if (Endless.Active && Endless.MissionAfter(WaveNumber) && !gm.RunEnding)
                {
                    yield return AwayMission(gm, Endless.RandomMission());
                    if (gm.RunEnding) { routine = null; yield break; }
                }
                yield return new WaitForSeconds(0.4f);
            }
        }

        // ------------------------------------------------------------------ away mission
        /// <summary>
        /// The squadron leaves the colony: the dome sinks out of view, the flight corridor opens to full height and the
        /// waves hit harder (more fire, faster shots, more dives, short breaks). Objectives:
        ///   Escort   – the ark must survive every wave.
        ///   Destroy  – the relay is shielded while its escort lives; each cleared wave opens a window.
        ///   Sabotage – three pylons, always open, guarded by the waves; done when all three fall.
        ///   Collect  – glowing couriers drop data cores; waves keep coming until enough are recovered.
        ///   Survive  – waves without breaks until the timer runs out.
        /// Success pays credits and a rare card offer; then back to the dome.
        /// </summary>
        IEnumerator AwayMission(GameManager gm, MissionDef m)
        {
            InMission = true;
            mission = m;
            coresCollected = 0;
            missionFailed = false;
            gm.UI.MissionBanner(Loc.T(m.title), Loc.T(m.objective));
            Radio.Cue(RadioCue.MissionStart);
            gm.Audio.Play(SfxId.WaveStart, 0.9f, 0.8f);
            gm.Grid.SetOpenSpace(true);
            gm.Background.Warp(3f, 8f);
            if (m.theme != BackgroundController.SpaceTheme.Default) gm.Background.SetTheme(m.theme);
            yield return new WaitForSeconds(3.6f);
            var diff = Progression.Difficulty;
            float objectiveHp = WaveScaling.BossHpMult(ThreatWave) * diff.enemyHp * gm.Upgrades.EnemyHpMult * Prototypes.EnemyHpMult;
            switch (m.kind)
            {
                case MissionKind.Escort:
                    escort = EscortShip.Create(transform);
                    gm.UI.ShowBossBar(Loc.T(m.objectName), 0f, true);
                    break;
                case MissionKind.Destroy:
                    relay = RelayStation.Create(transform, objectiveHp);
                    gm.UI.ShowBossBar(Loc.T(m.objectName), 0f);
                    break;
                case MissionKind.Sabotage:
                    pylons.Clear();
                    foreach (float x in new[] { -7.5f, 0f, 7.5f }) pylons.Add(RelayStation.CreatePylon(transform, objectiveHp, x));
                    gm.UI.ShowBossBar(Loc.T(m.objectName), 0f);
                    break;
                case MissionKind.Collect:
                    gm.UI.ShowBossBar(CoreBarName(), 0f, true);
                    break;
                case MissionKind.Survive:
                    gm.UI.ShowBossBar(Loc.T(m.objectName), 0f, true);
                    break;
            }
            surviveLeft = m.duration;
            yield return new WaitForSeconds(1.5f);

            for (int i = 1; i <= m.waves && !gm.RunEnding && !ObjectiveDone(m); i++)
            {
                wave = MissionWave(m, i);
                FireRate = wave.fireRate * diff.fire * gm.Upgrades.EnemyFireMult * DailyChallenge.EnemyFireMult * MissionFireMult;
                BulletSpeedMultiplier = (1f + Mathf.Clamp01((ThreatWave - 1) / 20f) * 0.25f) * diff.bulletSpeed * MissionBulletMult;
                kamikazeMult = 1f;
                if (relay != null) relay.SetShield(true);
                bool endless = m.kind == MissionKind.Collect || m.kind == MissionKind.Survive;
                gm.UI.WaveBanner(i, Loc.T(m.title), endless ? Loc.T("AWAY MISSION") : Loc.F("AWAY MISSION  ·  {0} / {1}", i, m.waves));
                gm.Audio.Play(SfxId.WaveStart, 0.7f, 1.1f);
                // the hangar gauntlet gives no breathing room
                yield return new WaitForSeconds(m.kind == MissionKind.Survive ? 0.6f : 1.2f);
                SpawnFormation();
                if (m.kind == MissionKind.Collect) MarkCouriers(3);
                yield return new WaitForSeconds(m.kind == MissionKind.Survive ? 0.6f : 1.2f);
                fighting = true;
                fireTimer = 0.6f;
                diveTimer = wave.kamikazeInterval * 0.6f;
                strafeTimer = wave.strafeInterval * 0.5f;
                eventTimer = 0f;
                StartCoroutine(EliteSchedule(wave.eliteCount));
                stragglerTime = 0f;
                while (RemainingEnemies > 0 && !gm.RunEnding && !ObjectiveDone(m)) { UpdateStragglers(Time.deltaTime); yield return null; }
                fighting = false;
                if (gm.RunEnding) yield break;
                ClearLeftovers();
                gm.Score.Add(300 * i);
                if (relay != null && relay.Alive)
                {
                    // escort broken: the shield drops for a short window, the last one stays open until the relay falls
                    relay.SetShield(false);
                    float window = i < m.waves ? 11f : float.MaxValue;
                    for (float t = 0f; t < window && relay.Alive && !gm.RunEnding; t += Time.deltaTime) yield return null;
                    if (gm.RunEnding) yield break;
                }
                else if (m.kind != MissionKind.Survive)
                {
                    if (escort != null) escort.Repair(12f);
                    yield return new WaitForSeconds(1.0f);
                }
            }
            // sabotage: once the guards are gone the remaining pylons fight on alone
            while (m.kind == MissionKind.Sabotage && PylonsAlive() > 0 && !gm.RunEnding && !missionFailed) yield return null;
            if (gm.RunEnding) yield break;

            // objective done
            fighting = false;
            for (int i = active.Count - 1; i >= 0; i--) if (i < active.Count) active[i].Die(false);
            gm.Combat.ClearEnemyShots(true);
            if (escort != null) escort.JumpOut();
            gm.UI.HideBossBar();
            if (missionFailed)
            {
                // endless mode: the run goes on, but the mission pays nothing and costs a reserve ship
                gm.Audio.Play(SfxId.GameOver, 0.6f);
                gm.UI.Announce(Loc.T("MISSION FAILED"), Theme.Danger, 2.6f);
                gm.LoseReserveShip();
                yield return new WaitForSeconds(3f);
            }
            else
            {
                Radio.Cue(RadioCue.MissionEnd);
                gm.Audio.Play(SfxId.Highscore);
                gm.UI.Announce(Loc.T("MISSION ACCOMPLISHED"), Theme.Success, 2.6f);
                int act = Campaign.Current != null ? Campaign.Current.number : Mathf.Clamp(1 + WaveNumber / 10, 1, 5);
                gm.Score.Add(4000 * act);
                gm.Score.Stats.bonusCredits += 150 * act;
                yield return new WaitForSeconds(3f);
                yield return gm.UpgradeChoice(1);
                if (gm.RunEnding) yield break;
            }
            gm.UI.Announce(Loc.T("RETURNING TO HAVEN"), Theme.Accent, 2f);
            gm.Grid.SetOpenSpace(false);
            gm.Background.Warp(2.5f, 7f);
            if (m.theme != BackgroundController.SpaceTheme.Default && Campaign.Current != null) gm.Background.SetTheme(Campaign.Current.theme);
            if (m.theme != BackgroundController.SpaceTheme.Default && Endless.Active) gm.Background.SetTheme(Endless.Theme);
            yield return new WaitForSeconds(3f);
            EndMissionObjects();
        }

        MissionDef mission;
        bool missionFailed;

        /// <summary>Endless mode: a lost ark ends the mission, not the run.</summary>
        public void FailMission() => missionFailed = true;

        readonly List<RelayStation> pylons = new List<RelayStation>();
        int coresCollected;
        float surviveLeft;

        bool ObjectiveDone(MissionDef m)
        {
            if (missionFailed) return true;
            switch (m.kind)
            {
                case MissionKind.Destroy: return relay == null || !relay.Alive;
                case MissionKind.Sabotage: return PylonsAlive() == 0;
                case MissionKind.Collect: return coresCollected >= m.target;
                case MissionKind.Survive: return surviveLeft <= 0f;
                default: return false;
            }
        }

        int PylonsAlive()
        {
            int n = 0;
            foreach (var p in pylons) if (p != null && p.Alive) n++;
            return n;
        }

        string CoreBarName() => Loc.T(mission.objectName) + "  " + coresCollected + " / " + mission.target;

        /// <summary>Collect missions: a few ships of the new wave carry a data core.</summary>
        void MarkCouriers(int count)
        {
            for (int k = 0; k < count; k++)
            {
                var e = PickAnyIdleCourierCandidate();
                if (e != null) e.DataCourier = true;
            }
        }

        Enemy PickAnyIdleCourierCandidate()
        {
            int n = 0;
            Enemy pick = null;
            foreach (var e in active)
                if (e.CountsForWave && !e.DataCourier && e.Kind != EnemyKind.Kamikaze && Random.Range(0, ++n) == 0) pick = e;
            return pick;
        }

        public void OnDataCoreCollected()
        {
            var gm = GameManager.I;
            if (mission == null || mission.kind != MissionKind.Collect) return;
            coresCollected++;
            gm.UI.ShowBossBar(CoreBarName(), 0f, true);
            gm.UI.Announce(Loc.F("DATA CORE {0} / {1}", coresCollected, mission.target), new Color(0.4f, 1f, 0.9f), 1.2f);
        }

        /// <summary>Objective bars that have no single owner (pylons, data cores, the hangar timer).</summary>
        void UpdateMissionBar(GameManager gm)
        {
            if (!InMission || mission == null) return;
            switch (mission.kind)
            {
                case MissionKind.Sabotage:
                    {
                        float sum = 0f;
                        foreach (var p in pylons) if (p != null && p.Alive) sum += p.Health01;
                        gm.UI.UpdateBossBar(sum / Mathf.Max(1, pylons.Count), 2);
                    }
                    break;
                case MissionKind.Collect:
                    gm.UI.UpdateBossBar(Mathf.Clamp01(coresCollected / (float)Mathf.Max(1, mission.target)), 1);
                    break;
                case MissionKind.Survive:
                    if (fighting && gm.State == GameState.Playing && !gm.RunEnding) surviveLeft -= Time.deltaTime;
                    gm.UI.UpdateBossBar(Mathf.Clamp01(1f - surviveLeft / Mathf.Max(1f, mission.duration)), 1);
                    break;
            }
        }

        /// <summary>Away missions hit harder than waves over the dome (on top of the difficulty's own fire and tempo).</summary>
        const float MissionFireMult = 1.25f, MissionBulletMult = 1.1f;

        WaveDefinition MissionWave(MissionDef m, int i)
        {
            int extra = Mathf.Max(0, ThreatWave - (set != null ? set.waves.Count : 0)) + Mathf.Min(i, 5);
            var w = GenerateWave(WaveNumber, extra, true, m.meteorChance);
            // own squads instead of the generated rows: fighters and divers first, at most a few heavy ships
            // (warden and destroyer rows shield each other – stacked, they would make a short mission wave a wall)
            w.rows.Clear();
            var sc = db.scout; var a = db.assault; var k = db.kamikaze; var d = db.destroyer; var wd = db.warden;
            var sn = db.sniper; var ca = db.carrier; var br = db.breaker;
            int c = (i - 1) % 4 + 1;   // open-ended missions cycle through four squads
            switch (m.kind)
            {
                case MissionKind.Escort:
                    switch (i)
                    {
                        case 1: w.rows.AddRange(new[] { R(a, 7), R(sc, 9), R(sc, 9) }); break;
                        case 2: w.rows.AddRange(new[] { R(k, 8), R(a, 7), R(sc, 9) }); break;
                        case 3: w.rows.AddRange(new[] { R(a, 8), R(k, 8), R(sc, 9) }); break;
                        case 4: w.rows.AddRange(new[] { R(d, 4, 1.9f), R(a, 8), R(k, 8) }); break;
                        default: w.rows.AddRange(new[] { R(k, 8), R(k, 8), R(a, 8), R(sc, 9) }); break;
                    }
                    break;
                case MissionKind.Destroy:
                    switch (i)
                    {
                        case 1: w.rows.AddRange(new[] { R(a, 7), R(sc, 9), R(sc, 9) }); break;
                        case 2: w.rows.AddRange(new[] { R(d, 4, 1.9f), R(a, 8), R(sc, 9) }); break;
                        case 3: w.rows.AddRange(new[] { R(wd, 2, 3.2f), R(a, 8), R(k, 8) }); break;
                        default: w.rows.AddRange(new[] { R(d, 4, 1.9f), R(k, 8), R(a, 8), R(sc, 9) }); break;
                    }
                    break;
                case MissionKind.Sabotage:
                    switch (i)
                    {
                        case 1: w.rows.AddRange(new[] { R(sn, 3, 2.4f), R(a, 7), R(sc, 9) }); break;
                        case 2: w.rows.AddRange(new[] { R(wd, 2, 3.2f), R(a, 8), R(k, 8) }); break;
                        case 3: w.rows.AddRange(new[] { R(d, 4, 1.9f), R(sn, 3, 2.4f), R(a, 8) }); break;
                        default: w.rows.AddRange(new[] { R(sn, 3, 2.4f), R(k, 8), R(a, 8), R(sc, 9) }); break;
                    }
                    break;
                case MissionKind.Collect:
                    switch (c)
                    {
                        case 1: w.rows.AddRange(new[] { R(a, 8), R(sc, 9), R(sc, 9) }); break;
                        case 2: w.rows.AddRange(new[] { R(ca, 2, 3.5f), R(k, 8), R(a, 7) }); break;
                        case 3: w.rows.AddRange(new[] { R(a, 8), R(k, 8), R(sc, 9) }); break;
                        default: w.rows.AddRange(new[] { R(ca, 2, 3.5f), R(a, 8), R(k, 8), R(sc, 9) }); break;
                    }
                    break;
                default:   // Survive: divers and breakers, back to back
                    switch (c)
                    {
                        case 1: w.rows.AddRange(new[] { R(k, 8), R(k, 8), R(a, 8) }); break;
                        case 2: w.rows.AddRange(new[] { R(br, 4, 1.8f), R(a, 8), R(sc, 9) }); break;
                        case 3: w.rows.AddRange(new[] { R(k, 8), R(a, 8), R(sn, 3, 2.4f) }); break;
                        default: w.rows.AddRange(new[] { R(br, 4, 1.8f), R(k, 8), R(k, 8), R(a, 8) }); break;
                    }
                    break;
            }
            w.title = m.title;
            w.subtitle = "";
            w.kamikazeInterval = (w.kamikazeInterval > 0f ? w.kamikazeInterval : 3.2f) * 0.6f;
            w.strafeInterval = (w.strafeInterval > 0f ? w.strafeInterval : 5f) * 0.7f;
            w.eliteCount = i >= 3 && m.kind != MissionKind.Survive ? 1 : 0;
            return w;
        }

        float stragglerTime;

        /// <summary>
        /// The last one or two ships of a wave do not get to stall it: after 12 s they break formation and attack,
        /// after 30 s they retreat (no score) so the next wave comes.
        /// </summary>
        void UpdateStragglers(float dt)
        {
            if (RemainingEnemies > 2 || RemainingEnemies == 0 || dt <= 0f) { stragglerTime = 0f; return; }
            float before = stragglerTime;
            stragglerTime += dt;
            if (stragglerTime > 12f && Mathf.Floor(before / 4f) != Mathf.Floor(stragglerTime / 4f))
                foreach (var e in active) if (e.CountsForWave && e.InFormationIdle) e.StartDive();
            if (stragglerTime > 30f)
            {
                for (int i = active.Count - 1; i >= 0; i--)
                    if (i < active.Count && active[i].CountsForWave) active[i].Remove(false);
                stragglerTime = 0f;
            }
        }

        void ClearLeftovers()
        {
            // asteroids and drones do not block wave progress; let them burn up
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (i >= active.Count) continue;
                var e = active[i];
                if (!e.CountsForWave) e.Die(false);
            }
            GameManager.I.Combat.ClearEnemyShots(true);
        }

        IEnumerator EliteSchedule(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForSeconds(Random.Range(6f, 12f));
                if (!fighting) yield break;
                var gm = GameManager.I;
                gm.UI.Announce(Loc.T("ELITE CONTACT"), new Color(1f, 0.85f, 0.35f), 1.6f);
                var e = enemyPool.Get();
                active.Add(e);
                RemainingEnemies++;
                e.SpawnElite(db.elite, hpMultiplier);
            }
        }

        IEnumerator BossRoutine()
        {
            var gm = GameManager.I;
            gm.UI.BossWarning();
            gm.Audio.Play(SfxId.BossWarning);
            bool midBoss = Campaign.Active && Campaign.LocalWave(WaveNumber) == Campaign.Current.MidBossAt;
            if (Campaign.Active) Radio.Cue(midBoss ? RadioCue.MidBoss : RadioCue.ActBoss);
            gm.Audio.StopMusic(1.5f);
            gm.CamRig.AddTrauma(0.3f);
            yield return new WaitForSeconds(1.5f);
            gm.Audio.PlayMusic(db.musicBoss, 0.5f);
            boss.Begin(wave.bossLevel, WaveScaling.BossHpMult(ThreatWave) * Progression.Difficulty.enemyHp * gm.Upgrades.EnemyHpMult * Prototypes.EnemyHpMult);
            gm.UI.ShowBossBar(Loc.T(boss.DisplayName), Boss.PhaseThreshold);
            fighting = false;
            Tutorial.Trigger(TutorialHint.Boss);
            while (!boss.Defeated) yield return null;
            Achievements.OnBossDefeated(boss.Type, gm.Player.Hull);
            if (midBoss) Radio.Cue(RadioCue.MidBossDown);
            gm.UI.HideBossBar();
            gm.Score.Stats.bossesDefeated++;
            if (Prototypes.Equipped(ProtoId.MysteryCrate)) gm.GrantRandomCard(0, "MYSTERY CRATE");
            yield return new WaitForSeconds(2.5f);
            gm.Audio.PlayMusic(db.musicCombat, 1.5f);
        }

        void SpawnFormation()
        {
            formation.Build(wave, 6.0f);
            int slot = 0;
            for (int r = 0; r < wave.rows.Count; r++)
            {
                var row = wave.rows[r];
                bool fromLeft = r % 2 == 0;
                // each row is one squad with one look; the look rotates from wave to wave
                int variants = row.enemy.variants != null ? row.enemy.variants.Length : 0;
                int look = variants > 0 ? (WaveNumber * 2 + r + Random.Range(0, 2)) % (variants + 1) : 0;
                for (int c = 0; c < row.count; c++, slot++)
                {
                    var e = enemyPool.Get();
                    active.Add(e);
                    formation.occupants[slot] = e;
                    int order = fromLeft ? c : row.count - 1 - c;
                    Vector2 from = new Vector2(fromLeft ? -Arena.ViewHalfWidth - 1.5f : Arena.ViewHalfWidth + 1.5f, Arena.Top + 1f + Random.Range(-0.5f, 0.5f));
                    e.SpawnInFormation(row.enemy, formation, slot, from, r * 0.45f + order * 0.09f, hpMultiplier, look);
                }
            }
            formation.total = slot;
            RemainingEnemies = slot;
        }

        // ------------------------------------------------------------------ live directors
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var gm = GameManager.I;
            if (gm.State != GameState.Playing && gm.State != GameState.GameOver) return;

            UpdateMissionBar(gm);
            int alive = 0;
            for (int i = 0; i < formation.occupants.Count; i++)
                if (formation.occupants[i] != null) alive++;
            formation.Tick(dt, alive);

            if (!fighting || gm.RunEnding) return;
            bool playerAlive = gm.Player != null && gm.Player.IsAlive;
            if (!playerAlive) return;

            fireTimer -= dt;
            if (fireTimer <= 0f)
            {
                fireTimer = 0.95f / Mathf.Max(0.2f, FireRate) * Random.Range(0.75f, 1.25f);
                PickShooter(gm)?.FireBasic();
            }

            if (wave.kamikazeInterval > 0f)
            {
                diveTimer -= dt;
                if (diveTimer <= 0f)
                {
                    diveTimer = wave.kamikazeInterval * kamikazeMult * Random.Range(0.8f, 1.2f) / Progression.Difficulty.tempo;
                    var k = PickOfKind(EnemyKind.Kamikaze);
                    k?.StartDive();
                }
            }

            if (wave.strafeInterval > 0f)
            {
                strafeTimer -= dt;
                if (strafeTimer <= 0f)
                {
                    strafeTimer = wave.strafeInterval * Random.Range(0.8f, 1.2f) / Progression.Difficulty.tempo;
                    if (ThreatWave >= 8 && Random.value < 0.35f)
                    {
                        // pincer: two fighters flank from opposite sides at once
                        var a1 = PickOfKind(EnemyKind.Assault);
                        if (a1 != null && a1.StartStrafe(-1))
                        {
                            var a2 = PickOfKind(EnemyKind.Assault);
                            a2?.StartStrafe(1);
                            gm.UI.Announce(Loc.T("PINCER"), Theme.Enemy, 0.8f);
                        }
                    }
                    else
                    {
                        var a = PickOfKind(EnemyKind.Assault);
                        int flank = ThreatWave >= 5 && Random.value < 0.4f ? (Random.value < 0.5f ? -1 : 1) : 0;
                        a?.StartStrafe(flank);
                    }
                }
            }

            if (Prototypes.Equipped(ProtoId.Scavenger))
            {
                scavengerTimer -= dt;
                if (scavengerTimer <= 0f)
                {
                    scavengerTimer = Random.Range(3.5f, 6f);
                    SpawnAsteroid();
                }
            }
            if (bountyPending)
            {
                // prototype Bounty Board: mark a random formation enemy once the wave is in place
                var target = PickAnyIdle();
                if (target != null)
                {
                    target.Marked = true;
                    bountyPending = false;
                    GameManager.I.UI.Announce(Loc.T("BOUNTY MARKED"), Theme.Accent2, 1f);
                }
            }
            if (MeteorWave)
            {
                eventTimer -= dt;
                if (eventTimer <= 0f)
                {
                    eventTimer = Random.Range(0.6f, 1.3f);
                    SpawnAsteroid();
                }
            }
        }

        /// <summary>Prefers front-line enemies near the player so shots are readable and purposeful.</summary>
        Enemy PickShooter(GameManager gm)
        {
            if (gm.Combat.enemyShots.Count > 40 + ThreatWave * 3) return null;
            candidates.Clear();
            float px = gm.Player.Position.x;
            float total = 0f;
            for (int i = 0; i < active.Count; i++)
            {
                var e = active[i];
                if (!e.InFormationIdle || e.Kind == EnemyKind.Kamikaze || e.Kind == EnemyKind.Warden
                    || e.Kind == EnemyKind.Sniper || e.Kind == EnemyKind.Carrier || e.Kind == EnemyKind.Breaker) continue;
                if (!IsFrontLine(e)) continue;
                candidates.Add(e);
            }
            if (candidates.Count == 0) return null;
            foreach (var e in candidates) total += 1f / (1f + Mathf.Abs(e.Position.x - px) * 0.35f);
            float r = Random.value * total;
            foreach (var e in candidates)
            {
                r -= 1f / (1f + Mathf.Abs(e.Position.x - px) * 0.35f);
                if (r <= 0f) return e;
            }
            return candidates[candidates.Count - 1];
        }

        bool IsFrontLine(Enemy e)
        {
            Vector2 p = e.Position;
            for (int i = 0; i < active.Count; i++)
            {
                var o = active[i];
                if (o == e || !o.HoldsSlot) continue;
                Vector2 q = o.Position;
                if (q.y < p.y - 0.3f && Mathf.Abs(q.x - p.x) < 0.6f) return false;
            }
            return true;
        }

        Enemy PickOfKind(EnemyKind kind)
        {
            candidates.Clear();
            foreach (var e in active)
                if (e.Kind == kind && e.InFormationIdle) candidates.Add(e);
            return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
        }

        bool bountyPending;
        float scavengerTimer = 4f;

        Enemy PickAnyIdle()
        {
            int n = 0;
            Enemy pick = null;
            foreach (var e in active)
                if (e.InFormationIdle && e.CountsForWave && Random.Range(0, ++n) == 0) pick = e;
            return pick;
        }

        /// <summary>Per-wave prototype effects (surge charge, weapon kit, nanite repairs).</summary>
        void StartWavePrototypes(GameManager gm)
        {
            if (!Prototypes.AnyActive) return;
            if (Prototypes.Equipped(ProtoId.OverchargedSurge)) gm.Grid.SetChargeAtLeast(0.5f);
            if (Prototypes.Equipped(ProtoId.WeaponKit))
                gm.Player.Weapons.Collect(new[] { PowerUpType.Spread, PowerUpType.Laser, PowerUpType.Overdrive }[Random.Range(0, 3)], gm.Player.Position);
            if (Prototypes.Equipped(ProtoId.NaniteHull) && WaveNumber % 3 == 0)
            {
                var pl = gm.Player;
                if (pl.Hull < pl.MaxHull) pl.Collect(PowerUpType.Repair, pl.Position);
                else if (naniteBonus < 2) { naniteBonus++; pl.AddMaxHull(1); }
                gm.UI.Announce(Loc.T("NANITE REPAIR"), Theme.Success, 0.9f);
            }
        }

        int naniteBonus;

        /// <summary>Training simulation: no wave loop, the mission spawns harmless formations itself.</summary>
        public void BeginTraining()
        {
            StopAll();
            WaveNumber = 0;
            WavesCleared = 0;
            hpMultiplier = 0.7f;
            FireRate = 0f;
            BulletSpeedMultiplier = 1f;
        }

        /// <summary>A small formation of scouts that never shoots back.</summary>
        public void SpawnTraining(int count)
        {
            var w = new WaveDefinition { title = "SIMULATION", formationSpeed = 0.8f, fireRate = 0f };
            w.rows.Add(new FormationRow { enemy = db.scout, count = Mathf.Min(count, 5) });
            if (count > 5) w.rows.Add(new FormationRow { enemy = db.scout, count = count - 5 });
            wave = w;
            formation.Clear();
            SpawnFormation();
        }

        public void ClearTraining()
        {
            for (int i = active.Count - 1; i >= 0; i--)
                if (i < active.Count) active[i].Remove(false);
            active.Clear();
            formation.Clear();
            RemainingEnemies = 0;
            GameManager.I.Combat.ClearEnemyShots(true);
        }

        void SpawnAsteroid()
        {
            var e = enemyPool.Get();
            active.Add(e);
            Sprite s = db.asteroidSprites != null && db.asteroidSprites.Length > 0 ? db.asteroidSprites[Random.Range(0, db.asteroidSprites.Length)] : null;
            Vector2 at = new Vector2(Random.Range(-Arena.HalfWidth, Arena.HalfWidth), Arena.Top + 1.2f);
            Vector2 v = new Vector2(Random.Range(-1.2f, 1.2f), -Random.Range(2.5f, 4.5f));
            e.SpawnFree(db.asteroid, at, v, 1f, s);
        }

        public void SpawnDrone(Vector2 at)
        {
            var e = enemyPool.Get();
            active.Add(e);
            e.SpawnDrone(db.drone, at, hpMultiplier);
        }

        /// <summary>Shield generator pod riding on a boss.</summary>
        public Enemy SpawnGenerator(Boss owner, int index, float hpMul)
        {
            var e = enemyPool.Get();
            active.Add(e);
            e.SpawnAttached(db.generator, owner, index, hpMul);
            return e;
        }

        public void SpawnBomb(Vector2 at, Vector2 velocity)
        {
            var e = enemyPool.Get();
            active.Add(e);
            // bombs stay quick to shoot down at any wave – the challenge is reaching them in time
            e.SpawnFree(db.bomb, at, velocity, 1f + 0.02f * ThreatWave);
        }

        /// <summary>Mothership stage 2: an armoured hangar gate that keeps launching fighters.</summary>
        public Enemy SpawnHangarGate(Boss owner, int index, float hpMul)
        {
            var e = enemyPool.Get();
            active.Add(e);
            e.SpawnAttached(db.hangarGate != null ? db.hangarGate : db.sac, owner, index, hpMul);
            return e;
        }

        public Enemy SpawnSac(Boss owner, int index, float hpMul)
        {
            var e = enemyPool.Get();
            active.Add(e);
            e.SpawnAttached(db.sac, owner, index, hpMul);
            return e;
        }

        public void SpawnMine(Vector2 at, Vector2 velocity)
        {
            var e = enemyPool.Get();
            active.Add(e);
            e.SpawnFree(db.mine, at, velocity, hpMultiplier);
        }

        /// <summary>Boss escorts (count for nothing, but fight like regular formation ships).</summary>
        public void SpawnEscort(EnemyDefinition d, Vector2 at)
        {
            var e = enemyPool.Get();
            active.Add(e);
            e.SpawnDrone(d, at, hpMultiplier);
        }

        // ------------------------------------------------------------------ callbacks
        public void OnEnemyDestroyed(Enemy e, bool byPlayer)
        {
            if (!byPlayer) return;
            var gm = GameManager.I;
            var def = e.Definition;
            bool big = def.kind == EnemyKind.Elite || def.kind == EnemyKind.Destroyer || def.kind == EnemyKind.Warden;
            gm.Score.RegisterKill(def.score, e.Position, def.glowColor, big);
            if (e.DataCourier) DataCore.Create(transform, e.Position);

            killsSinceDrop++;
            float chance = def.dropChance * gm.Upgrades.DropMult * DailyChallenge.DropMult * gm.Colony.DropMult + Mathf.Max(0, killsSinceDrop - 18) * 0.02f;
            if (def.kind == EnemyKind.Elite) chance = 1f;
            if (def.kind == EnemyKind.Asteroid && Prototypes.Equipped(ProtoId.Scavenger)) chance = Mathf.Max(chance, 0.5f);
            if (Random.value < chance)
            {
                killsSinceDrop = 0;
                gm.Combat.SpawnPowerUp(RollPowerUp(def.kind == EnemyKind.Elite), e.Position);
            }
        }

        public PowerUpType RollPowerUp(bool rare)
        {
            var player = GameManager.I.Player;
            float repair = player != null && player.Hull < player.MaxHull ? 22f : 5f;
            float nova = rare ? 25f : 3f;
            var grid = GameManager.I.Grid;
            int broken = 0;
            for (int i = 0; i < ShieldGrid.Segments; i++) if (grid.SegmentHp(i) < grid.MaxSegmentHp) broken++;
            float cell = 2f + broken * 3f;
            float[] w = { 26f, 18f, 22f, 16f, repair, nova, cell };
            float sum = 0f;
            foreach (var x in w) sum += x;
            float r = Random.value * sum;
            for (int i = 0; i < w.Length; i++)
            {
                r -= w[i];
                if (r <= 0f) return (PowerUpType)i;
            }
            return PowerUpType.Overdrive;
        }

        public void Despawn(Enemy e, bool destroyed)
        {
            int i = active.IndexOf(e);
            if (i >= 0) active.RemoveAtSwap(i);
            if (e.Slot >= 0 && e.Slot < formation.occupants.Count && formation.occupants[e.Slot] == e) formation.occupants[e.Slot] = null;
            if (e.CountsForWave) RemainingEnemies = Mathf.Max(0, RemainingEnemies - 1);
            enemyPool.Release(e);
        }

        // ------------------------------------------------------------------ wave data
        /// <summary>Meteor waves: the wave's own event, or every normal wave on a Meteor Storm daily.</summary>
        public bool MeteorWaveForTest => MeteorWave;
        bool MeteorWave => wave != null && (wave.waveEvent == WaveEvent.MeteorShower || DailyChallenge.Meteors && !wave.boss);

        WaveDefinition GetWave(int n, out float hpMul)
        {
            hpMul = 1f;
            if (Campaign.Active) return CampaignWave(n);
            if (Endless.Active) return EndlessWave(n);
            if (DailyChallenge.BossEveryOther)
            {
                // boss rush: every second wave is a boss (all five types in turn), the waves between never are
                int authoredCount = set != null ? set.waves.Count : 0;
                if (n % 2 == 0) return new WaveDefinition { title = Boss.TitleFor(n / 2), boss = true, bossLevel = n / 2 };
                if (n <= authoredCount && !set.waves[n - 1].boss) return set.waves[n - 1];
                hpMul = 1f + Mathf.Max(0, n - authoredCount) * (set != null ? set.healthGrowthPerWave : 0.07f);
                return GenerateWave(n, Mathf.Max(0, n - authoredCount), true);
            }
            if (set != null && n <= set.waves.Count) return set.waves[n - 1];
            int authored = set != null ? set.waves.Count : 0;
            int extra = n - authored;
            hpMul = 1f + extra * (set != null ? set.healthGrowthPerWave : 0.07f);
            return GenerateWave(n, extra);
        }

        /// <summary>
        /// Campaign act plan: a mid boss halfway, the act boss on the last wave. Act 1 opens with the authored
        /// introduction waves (one new enemy type after the other); everything else is generated from the threat level.
        /// </summary>
        WaveDefinition CampaignWave(int n)
        {
            var act = Campaign.Current;
            int local = Campaign.LocalWave(n);
            if (local == act.MidBossAt) return new WaveDefinition { title = Boss.TitleFor(act.midBossLevel), boss = true, bossLevel = act.midBossLevel };
            if (local >= act.waves) return new WaveDefinition { title = Boss.TitleFor(act.actBossLevel), boss = true, bossLevel = act.actBossLevel };
            int authoredCount = set != null ? set.waves.Count : 0;
            if (act.number == 1 && set != null)
            {
                int k = 0;
                foreach (var authored in set.waves)
                {
                    if (authored.boss) continue;
                    if (++k == local) return authored;
                }
            }
            var w = GenerateWave(n, Mathf.Max(0, ThreatWave - authoredCount), true, act.meteorChance);
            AddActSpecialists(w, act.number, local);
            return w;
        }

        /// <summary>
        /// Each act brings its own ship into the generated waves: minelayers from act 2, snipers from act 3, carriers
        /// from act 4, dome breakers in act 5. The act's newest type shows up most; earlier ones stay in the mix.
        /// At most two specialist rows per wave, swapped in for a scout row so the wave does not grow.
        /// </summary>
        void AddActSpecialists(WaveDefinition w, int act, int local)
        {
            var kinds = new List<KeyValuePair<FormationRow, float>>();
            void Offer(int fromAct, EnemyDefinition d, int count, float spacing, int fromLocal)
            {
                if (d == null || act < fromAct || local < fromLocal) return;
                float chance = act == fromAct ? 0.5f : 0.25f;
                kinds.Add(new KeyValuePair<FormationRow, float>(R(d, count, spacing), chance));
            }
            Offer(2, db.minelayer, 4, 1.7f, 3);
            Offer(3, db.sniper, 3, 2.4f, 2);
            Offer(4, db.carrier, 2, 3.5f, 2);
            Offer(5, db.breaker, 4, 1.8f, 2);
            int added = 0;
            foreach (var kv in kinds)
            {
                if (added >= 2 || Random.value >= kv.Value) continue;
                int scoutRow = w.rows.FindLastIndex(r => r.enemy == db.scout);
                if (scoutRow >= 0) w.rows.RemoveAt(scoutRow);
                w.rows.Insert(Mathf.Min(1, w.rows.Count), kv.Key);
                added++;
            }
        }

        /// <summary>
        /// Endless mode: every wave generated and a little harder than the campaign's start, the act specialists mixed
        /// in from the first waves (one more type every five waves), every fifth wave a random boss.
        /// </summary>
        WaveDefinition EndlessWave(int n)
        {
            if (Endless.IsBossWave(n))
            {
                int level = Endless.NextBossLevel(n);
                return new WaveDefinition { title = Boss.TitleFor(level), boss = true, bossLevel = level };
            }
            var w = GenerateWave(n, Mathf.Max(0, n - 3), true, Mathf.Min(0.35f, 0.12f + n * 0.004f));
            AddActSpecialists(w, Mathf.Clamp(2 + n / 5, 2, 5), n);
            return w;
        }

        /// <summary>Endless mode: every ten waves a rule from the daily pool joins the run for good, and the scenery changes.</summary>
        IEnumerator EndlessRule(GameManager gm)
        {
            var rule = Endless.AddRule();
            gm.Background.SetTheme(Endless.NextTheme());
            gm.Background.Warp(2.5f, 7f);
            if (rule == null) yield break;
            var m = rule.Value;
            // the same side effects as on a daily with this rule
            if (m == DailyModifier.BountyHunt) gm.ApplyCardById(UpgradeId.Bounty);
            if (m == DailyModifier.Ironclad) gm.ApplyCardById(UpgradeId.Concussive);
            gm.UI.RuleBanner(Loc.T(DailyChallenge.ModifierName(m)), Loc.T(DailyChallenge.ModifierDescription(m)));
            gm.Audio.Play(SfxId.Telegraph, 0.9f, 0.7f);
            yield return new WaitForSeconds(3.4f);
        }

        /// <summary>Act title card at the start of an act: number, name and location.</summary>
        IEnumerator ActIntro(GameManager gm)
        {
            var act = Campaign.Current;
            gm.UI.ActBanner(act.number, Loc.T(act.title), Loc.T(act.location));
            Radio.Cue(RadioCue.ActStart);
            yield return new WaitForSeconds(3.2f);
        }

        static readonly string[] EndlessTitles = { "DEEP STRIKE", "NO RETREAT", "BLACK TIDE", "IRON RAIN", "DARK HORIZON", "LAST LIGHT", "VOID SURGE", "BREAKING POINT", "RED SKY", "HOLD THE LINE" };
        int lastTemplate = -1, lastTemplate2 = -1;

        static FormationRow R(EnemyDefinition d, int count, float spacing = 1f) => new FormationRow { enemy = d, count = count, spacing = spacing };

        WaveDefinition GenerateWave(int n, int extra, bool noBoss = false, float meteorChance = -1f)
        {
            int bossEvery = set != null ? set.bossEvery : 5;
            if (!noBoss && n % bossEvery == 0)
                return new WaveDefinition { title = Boss.TitleFor(n / bossEvery), boss = true, bossLevel = n / bossEvery };

            // squad templates create distinct tactical situations; never the same template twice in a row
            int pick = 0;
            for (int tries = 0; tries < 12; tries++)
            {
                pick = RunRng.Range(0, 6);
                if (pick != lastTemplate && pick != lastTemplate2) break;
            }
            lastTemplate2 = lastTemplate;
            lastTemplate = pick;
            var t = new WaveDefinition
            {
                subtitle = "#" + (extra + 1),
                formationSpeed = Mathf.Min(2.6f, 1.5f + extra * 0.06f),
                fireRate = Mathf.Min(set != null ? set.maxFireRate : 2.2f, 1.35f + extra * (set != null ? set.fireGrowthPerWave : 0.05f)),
                kamikazeInterval = Mathf.Max(1.4f, 3.2f - extra * 0.1f),
                strafeInterval = Mathf.Max(2.5f, 6f - extra * 0.2f),
                eliteCount = n % 3 == 0 ? 1 + extra / 8 : 0,
                waveEvent = Random.value < (meteorChance >= 0f ? meteorChance : 0.2f) ? WaveEvent.MeteorShower : WaveEvent.None
            };
            switch (pick)
            {
                case 0:
                    t.title = "SWARM TIDE";
                    t.rows.AddRange(new[] { R(db.kamikaze, 8), R(db.scout, 9), R(db.scout, 9), R(db.scout, 9) });
                    if (extra > 4) t.rows.Add(R(db.scout, 9));
                    t.kamikazeInterval *= 0.7f;
                    return t;
                case 1:
                    t.title = "SHIELD WALL";
                    t.rows.AddRange(new[] { R(db.warden, 3, 2.6f), R(db.destroyer, 5, 1.75f), R(db.assault, 8), R(db.scout, 9) });
                    return t;
                case 2:
                    t.title = "FLANK ASSAULT";
                    t.rows.AddRange(new[] { R(db.assault, 8), R(db.assault, 8), R(db.scout, 9) });
                    if (extra > 3) t.rows.Add(R(db.kamikaze, 8));
                    t.strafeInterval *= 0.6f;
                    return t;
                case 3:
                    t.title = "SIEGE LINE";
                    t.rows.AddRange(new[] { R(db.destroyer, 5, 1.75f), R(db.warden, 2, 3.2f), R(db.destroyer, 4, 1.9f), R(db.scout, 9) });
                    t.fireRate *= 0.9f;
                    return t;
                case 4:
                    t.title = "BLITZ";
                    t.rows.AddRange(new[] { R(db.kamikaze, 8), R(db.kamikaze, 8), R(db.assault, 7), R(db.scout, 9) });
                    t.kamikazeInterval *= 0.55f;
                    return t;
            }

            var w = new WaveDefinition
            {
                title = EndlessTitles[(n * 7) % EndlessTitles.Length],
                subtitle = "#" + (extra + 1),
                formationSpeed = Mathf.Min(2.6f, 1.5f + extra * 0.06f),
                fireRate = Mathf.Min(set != null ? set.maxFireRate : 2.2f, 1.35f + extra * (set != null ? set.fireGrowthPerWave : 0.05f)),
                kamikazeInterval = Mathf.Max(1.4f, 3.2f - extra * 0.1f),
                strafeInterval = Mathf.Max(2.5f, 6f - extra * 0.2f),
                eliteCount = n % 3 == 0 ? 1 + extra / 8 : 0,
                waveEvent = Random.value < (meteorChance >= 0f ? meteorChance : 0.25f) ? WaveEvent.MeteorShower : WaveEvent.None
            };
            int rows = Mathf.Min(6, 4 + extra / 5);
            bool destroyerRow = false;
            for (int r = 0; r < rows; r++)
            {
                float roll = Random.value;
                EnemyDefinition d;
                int count = 9;
                float spacing = 1f;
                if (r == 0 && !destroyerRow && roll < 0.6f)
                {
                    d = db.destroyer;
                    count = 5;
                    spacing = 1.75f;
                    destroyerRow = true;
                }
                else if (roll < 0.3f) d = db.assault;
                else if (roll < 0.52f) d = db.kamikaze;
                else if (roll < 0.62f && r > 0) { d = db.warden; count = 3; spacing = 2.6f; }
                else d = db.scout;
                if (d == db.assault || d == db.kamikaze) count = 8;
                w.rows.Add(new FormationRow { enemy = d, count = count, spacing = spacing });
            }
            return w;
        }
    }
}
