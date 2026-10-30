using System;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public enum AchievementId
    {
        FirstContact, HarbingerDown, MatriarchDown, ExecutorDown, SiegebreakerDown, HiveDown,
        Wave15, Wave25, Untouchable, Ghost, ChainReaction, IronDome, Daredevil, Veteran1000,
        WardenHunter, Architect, FleetAdmiral, DailyDuty, Dedicated, Overcharged, NightmareSlayer
    }

    public struct AchievementDef
    {
        public AchievementId id;
        public string nameEn, nameDe, descEn, descDe;
        public bool hasReward;
        public UpgradeId reward;        // card that is unlocked by this achievement

        public string Name => Loc.Current == Language.German ? nameDe : nameEn;
        public string Description => Loc.Current == Language.German ? descDe : descEn;
        public string Key => id.ToString();
    }

    /// <summary>
    /// Achievements and the cards they unlock. Ids are stable strings (ready for Steam achievement mapping);
    /// progress lives in <see cref="MetaData"/>. Existing progress is credited retroactively.
    /// </summary>
    public static class Achievements
    {
        static AchievementDef A(AchievementId id, string en, string de, string dEn, string dDe) =>
            new AchievementDef { id = id, nameEn = en, nameDe = de, descEn = dEn, descDe = dDe };
        static AchievementDef A(AchievementId id, string en, string de, string dEn, string dDe, UpgradeId reward) =>
            new AchievementDef { id = id, nameEn = en, nameDe = de, descEn = dEn, descDe = dDe, hasReward = true, reward = reward };

        public static readonly AchievementDef[] All =
        {
            A(AchievementId.FirstContact, "FIRST CONTACT", "ERSTKONTAKT", "Clear the first wave.", "Überstehe die erste Welle."),
            A(AchievementId.HarbingerDown, "HARBINGER DOWN", "HARBINGER BESIEGT", "Defeat the Harbinger.", "Besiege den Harbinger.", UpgradeId.Ricochet),
            A(AchievementId.MatriarchDown, "BROOD BREAKER", "BRUTBRECHER", "Defeat the Matriarch.", "Besiege die Matriarch.", UpgradeId.ArcEmitter),
            A(AchievementId.ExecutorDown, "DUELIST", "DUELLANT", "Defeat the Executor.", "Besiege den Executor.", UpgradeId.Executioner),
            A(AchievementId.SiegebreakerDown, "SIEGE LIFTED", "BELAGERUNG GEBROCHEN", "Defeat the Siegebreaker.", "Besiege den Siegebreaker.", UpgradeId.Concussive),
            A(AchievementId.HiveDown, "EXTERMINATOR", "KAMMERJÄGER", "Defeat the Hive Queen.", "Besiege die Hive Queen."),
            A(AchievementId.Wave15, "HOLDING THE LINE", "DIE LINIE HALTEN", "Reach wave 15.", "Erreiche Welle 15.", UpgradeId.LastStand),
            A(AchievementId.Wave25, "UNBROKEN", "UNGEBROCHEN", "Reach wave 25.", "Erreiche Welle 25.", UpgradeId.Bounty),
            A(AchievementId.Untouchable, "UNTOUCHABLE", "UNANTASTBAR", "Clear a wave without being hit.", "Überstehe eine Welle ohne Treffer.", UpgradeId.QuickDash),
            A(AchievementId.Ghost, "GHOST", "GEIST", "Make 10 perfect dodges in one run.", "Schaffe 10 perfekte Ausweichmanöver in einem Run."),
            A(AchievementId.ChainReaction, "CHAIN REACTION", "KETTENREAKTION", "Reach the x8 multiplier.", "Erreiche den x8-Multiplikator.", UpgradeId.Momentum),
            A(AchievementId.IronDome, "IRON DOME", "EISERNE KUPPEL", "Defeat a boss without a single dome breach.", "Besiege einen Boss ohne einen einzigen Kuppelbruch.", UpgradeId.GridReflect),
            A(AchievementId.Daredevil, "DAREDEVIL", "DRAUFGÄNGER", "Defeat a boss with 1 hull left.", "Besiege einen Boss mit nur noch 1 Hülle.", UpgradeId.GlassCannon),
            A(AchievementId.Veteran1000, "VETERAN PILOT", "VETERANENPILOT", "Destroy 1,000 enemies in total.", "Zerstöre insgesamt 1.000 Gegner."),
            A(AchievementId.WardenHunter, "WARDEN HUNTER", "WARDEN-JÄGER", "Destroy 25 Wardens.", "Zerstöre 25 Wardens."),
            A(AchievementId.Architect, "ARCHITECT", "ARCHITEKT", "Build a keystone in the colony.", "Baue ein Schlüsselperk in der Kolonie."),
            A(AchievementId.FleetAdmiral, "FLEET ADMIRAL", "FLOTTENADMIRAL", "Own every ship.", "Besitze jedes Schiff."),
            A(AchievementId.DailyDuty, "DAILY DUTY", "TAGESDIENST", "Finish a daily challenge.", "Schließe eine tägliche Herausforderung ab."),
            A(AchievementId.Dedicated, "DEDICATED", "PFLICHTBEWUSST", "Play the daily challenge 3 days in a row.", "Spiele die tägliche Herausforderung 3 Tage in Folge."),
            A(AchievementId.Overcharged, "OVERCHARGED", "ÜBERLADEN", "Destroy 8 enemies with one AEGIS surge.", "Zerstöre 8 Gegner mit einem AEGIS-Surge."),
            A(AchievementId.NightmareSlayer, "NIGHTMARE SLAYER", "ALBTRAUMJÄGER", "Defeat a boss on Nightmare.", "Besiege einen Boss auf Albtraum."),
        };

        /// <summary>Raised when an achievement unlocks (UI shows a toast).</summary>
        public static event Action<AchievementDef> Unlocked;

        static MetaData M => SaveSystem.Meta;

        public static bool Has(AchievementId id) => M.achievements != null && M.achievements.Contains(id.ToString());

        public static int UnlockedCount
        {
            get { int n = 0; foreach (var a in All) if (Has(a.id)) n++; return n; }
        }

        /// <summary>Cards locked behind an achievement are not offered until it is earned.</summary>
        public static bool CardUnlocked(UpgradeId card)
        {
            foreach (var a in All) if (a.hasReward && a.reward == card) return Has(a.id);
            return true;
        }

        public static AchievementDef? RewardSource(UpgradeId card)
        {
            foreach (var a in All) if (a.hasReward && a.reward == card) return a;
            return null;
        }

        public static void Grant(AchievementId id)
        {
            if (M.achievements == null) M.achievements = new List<string>();
            if (Has(id)) return;
            M.achievements.Add(id.ToString());
            SaveSystem.SaveMeta();
            foreach (var a in All) if (a.id == id) Unlocked?.Invoke(a);
        }

        /// <summary>Credits progress made before achievements existed (silently, no toasts).</summary>
        public static void CreditExisting()
        {
            if (M.achievements == null) M.achievements = new List<string>();
            void Silent(AchievementId id, bool cond) { if (cond && !Has(id)) M.achievements.Add(id.ToString()); }
            Silent(AchievementId.FirstContact, M.runs > 0);
            Silent(AchievementId.HarbingerDown, M.bossKills > 0 || (M.bossTypesBeaten & 1) != 0);
            Silent(AchievementId.Veteran1000, M.totalKills >= 1000);
            Silent(AchievementId.Wave15, M.highestWave >= 15);
            Silent(AchievementId.Wave25, M.highestWave >= 25);
            SaveSystem.SaveMeta();
        }

        // ------------------------------------------------------------------ run tracking
        static int runDodges, runSurgeKills;
        static float surgeTime = -99f;
        static bool breachThisWave;

        public static void BeginRun()
        {
            runDodges = 0;
            breachThisWave = false;
        }

        public static void BeginWave() => breachThisWave = false;
        public static void OnBreach() => breachThisWave = true;

        public static void OnPerfectDodge()
        {
            if (++runDodges >= 10) Grant(AchievementId.Ghost);
        }

        public static void OnSurge()
        {
            surgeTime = Time.time;
            runSurgeKills = 0;
        }

        public static void OnKill(EnemyKind kind)
        {
            M.totalKills++;
            if (kind == EnemyKind.Warden && ++M.wardenKills >= 25) Grant(AchievementId.WardenHunter);
            if (M.totalKills >= 1000) Grant(AchievementId.Veteran1000);
            if (Time.time - surgeTime < 0.8f && ++runSurgeKills >= 8) Grant(AchievementId.Overcharged);
        }

        public static void OnMultiplier(int mult)
        {
            if (mult >= 8) Grant(AchievementId.ChainReaction);
        }

        public static void OnWaveCleared(int wave, bool perfect)
        {
            if (wave >= 1) Grant(AchievementId.FirstContact);
            if (perfect) Grant(AchievementId.Untouchable);
            if (wave > M.highestWave) M.highestWave = wave;
            if (wave >= 15) Grant(AchievementId.Wave15);
            if (wave >= 25) Grant(AchievementId.Wave25);
        }

        public static void OnBossDefeated(BossType type, int hullLeft)
        {
            M.bossTypesBeaten |= 1 << (int)type;
            switch (type)
            {
                case BossType.Harbinger: Grant(AchievementId.HarbingerDown); break;
                case BossType.Matriarch: Grant(AchievementId.MatriarchDown); break;
                case BossType.Executor: Grant(AchievementId.ExecutorDown); break;
                case BossType.Siegebreaker: Grant(AchievementId.SiegebreakerDown); break;
                case BossType.Hive: Grant(AchievementId.HiveDown); break;
            }
            if (!breachThisWave) Grant(AchievementId.IronDome);
            if (hullLeft == 1) Grant(AchievementId.Daredevil);
            if (SaveSystem.Meta.difficulty >= 3 && !DailyChallenge.Active) Grant(AchievementId.NightmareSlayer);
        }

        public static void OnKeystone() => Grant(AchievementId.Architect);

        public static void CheckFleet()
        {
            if (M.ships == null) return;
            int owned = 0;
            foreach (var s in M.ships) if (s) owned++;
            if (GameManager.I != null && owned >= GameManager.I.Database.ships.Count) Grant(AchievementId.FleetAdmiral);
        }
    }
}
