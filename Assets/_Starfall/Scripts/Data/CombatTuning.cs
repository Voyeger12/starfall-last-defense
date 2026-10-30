using UnityEngine;

namespace Starfall
{
    /// <summary>Gameplay role of an enemy archetype (drives scaling, UI and director decisions).</summary>
    public enum EnemyRole { Light, Standard, Armored, Support, Elite, Hazard, BossPart }

    /// <summary>
    /// Central, data-driven balance values for combat. One asset (Data/CombatTuning.asset) is created by the
    /// builder; every value can be tuned in the inspector without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "Starfall/Combat Tuning", fileName = "CombatTuning")]
    public class CombatTuning : ScriptableObject
    {
        public static CombatTuning Current { get; set; }

        [Header("Wave scaling (all waves)")]
        [Tooltip("Enemy health growth per wave (linear).")]
        public float hpPerWave = 0.07f;
        [Tooltip("Additional growth per wave after the authored campaign.")]
        public float hpPerWaveEndless = 0.03f;
        [Tooltip("Flat armour added to armoured enemies every 5 waves.")]
        public float armorPerFiveWaves = 0.08f;
        [Tooltip("Boss health growth per wave (bosses scale gentler than the rank and file).")]
        public float bossHpPerWave = 0.035f;

        [Header("Veterans (stronger variants of regular enemies)")]
        public int veteranFromWave = 6;
        public float veteranChance = 0.08f;
        public float veteranChancePerWave = 0.025f;
        public float veteranChanceMax = 0.35f;
        public float veteranHp = 1.5f;
        [Tooltip("Shield granted to veterans as a fraction of their health.")]
        public float veteranShield = 0.35f;
        [Tooltip("Multiplier on veteran attack cooldowns (lower = more aggressive).")]
        public float veteranCooldown = 0.75f;

        [Header("Damage model")]
        [Tooltip("A hit on armour always deals at least this fraction of its damage.")]
        public float armorMinFraction = 0.35f;
        [Tooltip("Beams are continuous, so armour reduces them by a percentage (armour x factor).")]
        public float beamArmorFactor = 0.3f;
        public float shieldRegenDelay = 2.6f;
        [Tooltip("Fraction of the maximum shield restored per second once regenerating.")]
        public float shieldRegenRate = 0.3f;

        [Header("Evasion (light enemies)")]
        public int dodgeFromWave = 3;
        public float dodgeChance = 0.12f;
        public float dodgeChancePerWave = 0.025f;
        public float dodgeChanceMax = 0.4f;
        public float dodgeCooldown = 2.2f;

        [Header("Warden (support)")]
        public float wardenInterval = 6.5f;
        public float wardenRange = 4.8f;
        public int wardenTargets = 3;
        public float wardenShield = 3f;
        public float wardenShieldPerWave = 0.3f;

        [Header("Upgrade cards")]
        public float executeThreshold = 0.3f;
        public float executeMult = 1.8f;
        public float executeBossMult = 1.3f;
        public float ricochetDamage = 0.7f;
        public int arcEvery = 6;
        public float arcDamage = 1.4f;
        public float arcRange = 4.5f;
        public float momentumPerKill = 0.03f;
        public float momentumMax = 0.3f;
        public float glassCannonDamage = 0.4f;
        public float bountyHp = 1.25f;
        public float bountyFire = 1.1f;
        public float bountyScore = 1.5f;
        public float bountyCredits = 1.35f;
        public float lastStandMult = 1.5f;
    }

    /// <summary>Pure functions describing how threat grows with the wave number (used by director, UI and tests).</summary>
    public static class WaveScaling
    {
        static CombatTuning T => CombatTuning.Current;

        public static float HpMult(int wave, int authoredWaves = 10)
        {
            if (T == null) return 1f;
            int w = Mathf.Max(1, wave);
            return 1f + T.hpPerWave * (w - 1) + T.hpPerWaveEndless * Mathf.Max(0, w - authoredWaves);
        }

        public static float BossHpMult(int wave) => T == null ? 1f : 1f + T.bossHpPerWave * (Mathf.Max(1, wave) - 1);

        public static float ArmorBonus(int wave) => T == null ? 0f : T.armorPerFiveWaves * (Mathf.Max(1, wave) / 5);

        public static float VeteranChance(int wave)
        {
            if (T == null) return 0f;
            int from = Mathf.Min(T.veteranFromWave, DailyChallenge.VeteranFromWave);
            if (wave < from) return 0f;
            float c = Mathf.Min(T.veteranChanceMax, T.veteranChance + T.veteranChancePerWave * Mathf.Max(0, wave - T.veteranFromWave));
            return Mathf.Min(0.8f, c * DailyChallenge.VeteranChanceMult * Progression.Difficulty.veterans);
        }

        public static float DodgeChance(int wave)
        {
            if (T == null || wave < T.dodgeFromWave) return 0f;
            return Mathf.Min(T.dodgeChanceMax, T.dodgeChance + T.dodgeChancePerWave * (wave - T.dodgeFromWave));
        }

        /// <summary>Damage a single hit deals after armour (shared by enemies, UI read-outs and the balance report).</summary>
        public static float AfterArmor(float amount, float armor, DamageKind kind)
        {
            if (armor <= 0f || T == null) return amount;
            switch (kind)
            {
                case DamageKind.Beam: return amount * (1f - Mathf.Min(0.6f, armor * T.beamArmorFactor));
                case DamageKind.Nova: return Mathf.Max(amount * T.armorMinFraction, amount - armor * 0.5f);
                default: return Mathf.Max(amount * T.armorMinFraction, amount - armor);
            }
        }
    }
}
