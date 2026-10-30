using UnityEngine;

namespace Starfall
{
    /// <summary>Per-run statistics shown on the game over screen.</summary>
    public class RunStats
    {
        public int score;
        public int wavesCleared;
        public int waveReached;
        public int kills;
        public int maxCombo;
        public int shotsFired;
        public int shotsHit;
        public int bossesDefeated;
        public int bonusCredits;   // bounty marks and other flat payouts
        public float time;

        public float Accuracy => shotsFired > 0 ? Mathf.Clamp01((float)shotsHit / shotsFired) : 0f;
    }

    /// <summary>Score, combo chain and multiplier.</summary>
    public class ScoreSystem : MonoBehaviour
    {
        static readonly int[] Thresholds = { 0, 5, 12, 20, 30, 45, 60 };
        static readonly int[] Multipliers = { 1, 2, 3, 4, 5, 6, 8 };

        public const float ComboWindow = 2.4f;

        public RunStats Stats { get; private set; } = new RunStats();
        public int Combo { get; private set; }
        public float ComboTimer { get; private set; }
        public int MultiplierLevel { get; private set; }
        public int Multiplier => Multipliers[MultiplierLevel];

        int nextExtraLife;
        int livesGranted;
        int lifeStep;
        public float ScoreMult { get; private set; } = 1f;
        float Window => ComboWindow + (GameManager.I != null ? GameManager.I.Upgrades.ComboBonus : 0f);

        public void ResetRun(int extraLifeEvery)
        {
            Stats = new RunStats();
            Combo = 0;
            ComboTimer = 0f;
            MultiplierLevel = 0;
            // fewer score lives on harder difficulties (none on Veteran and Nightmare)
            lifeStep = Mathf.RoundToInt(extraLifeEvery * Progression.ScoreLifeGapMult);
            nextExtraLife = Progression.MaxScoreLives > 0 ? lifeStep : 0;
            livesGranted = 0;
            ScoreMult = Progression.Difficulty.score;
        }

        /// <summary>Campaign: the act starts with the score the last act ended on. Score lives count again per act,
        /// measured from this starting score.</summary>
        public void Restore(int score)
        {
            Stats.score = Mathf.Max(0, score);
            if (nextExtraLife > 0) nextExtraLife = Stats.score + lifeStep;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null || gm.State != GameState.Playing) return;
            Stats.time += Time.deltaTime;
            if (Combo > 0)
            {
                ComboTimer -= Time.deltaTime;
                if (ComboTimer <= 0f) BreakCombo(false);
            }
        }

        public void RegisterKill(int baseScore, Vector2 pos, Color color, bool big)
        {
            Combo++;
            Stats.kills++;
            ComboTimer = Window;
            if (Combo > Stats.maxCombo) Stats.maxCombo = Combo;

            int level = 0;
            for (int i = Thresholds.Length - 1; i >= 0; i--)
                if (Combo >= Thresholds[i]) { level = i; break; }
            if (level > MultiplierLevel)
            {
                MultiplierLevel = level;
                GameManager.I.OnMultiplierUp(Multiplier);
            }

            int gained = Mathf.RoundToInt(baseScore * Multiplier * ScoreMult);
            AddRaw(gained);
            GameManager.I.UI.ScorePopup(pos, gained, color, big || Multiplier >= 4);
        }

        /// <summary>Combo continues while the player keeps chaining kills; taking damage breaks it.</summary>
        public void BreakCombo(bool fromDamage)
        {
            if (fromDamage && Prototypes.Equipped(ProtoId.ComboBank) && MultiplierLevel > 0)
            {
                // prototype: the bank keeps most of the chain – two steps down instead of zero
                MultiplierLevel = Mathf.Max(0, MultiplierLevel - 2);
                Combo = Thresholds[MultiplierLevel];
                ComboTimer = Window;
                if (MultiplierLevel == 0) Combo = 0;
                return;
            }
            if (Combo >= 10 && fromDamage) GameManager.I.UI.Announce(Loc.T("CHAIN BROKEN"), new Color(1f, 0.3f, 0.35f), 0.9f);
            Combo = 0;
            MultiplierLevel = 0;
            ComboTimer = 0f;
        }

        /// <summary>Extends the combo timer without a kill (e.g. near misses).</summary>
        public void KeepAlive(float seconds)
        {
            if (Combo > 0) ComboTimer = Mathf.Min(Window, ComboTimer + seconds);
        }

        public float ComboTimer01 => Mathf.Clamp01(ComboTimer / Window);

        /// <summary>Adds score with the difficulty multiplier applied.</summary>
        public void Add(int amount) => AddRaw(Mathf.RoundToInt(amount * ScoreMult * (GameManager.I != null && GameManager.I.Upgrades != null ? GameManager.I.Upgrades.ScoreMult : 1f)));

        void AddRaw(int amount)
        {
            Stats.score += amount;
            if (nextExtraLife > 0 && Stats.score >= nextExtraLife)
            {
                // each further extra life needs a bigger score gap; the difficulty caps how many there are
                livesGranted++;
                nextExtraLife = livesGranted >= Progression.MaxScoreLives ? 0 : nextExtraLife + Mathf.RoundToInt(lifeStep * (1f + 0.5f * livesGranted));
                GameManager.I.OnExtraLife();
            }
        }
    }
}
