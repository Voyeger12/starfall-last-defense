using UnityEngine;

namespace Starfall
{
    public enum EnemyKind { Scout, Assault, Destroyer, Kamikaze, Elite, Asteroid, Drone, Warden, Generator, Mine, Bomb, Sac,
        // campaign acts 2–5
        Minelayer, Sniper, Carrier, Breaker }
    public enum ExplosionSize { Small, Medium, Large }

    /// <summary>Data for one enemy archetype. Behaviour is selected by <see cref="kind"/>.</summary>
    [CreateAssetMenu(menuName = "Starfall/Enemy Definition", fileName = "Enemy_")]
    public class EnemyDefinition : ScriptableObject
    {
        [Header("Identity")]
        public EnemyKind kind;
        public string displayName = "Enemy";
        public Sprite sprite;
        [Tooltip("Alternative silhouettes; formation rows pick one so squads look different from wave to wave.")]
        public Sprite[] variants;
        [Tooltip("Heavier plated look used for veterans.")]
        public Sprite veteranSprite;
        public float scale = 1f;
        public Color glowColor = Color.magenta;
        public Color explosionColor = new Color(1f, 0.5f, 0.2f);
        public ExplosionSize explosion = ExplosionSize.Small;

        [Header("Stats")]
        public float maxHealth = 1f;
        public int score = 100;
        public float hitRadius = 0.35f;
        public bool armored;
        [Tooltip("Combat role – drives scaling, health bars and director decisions.")]
        public EnemyRole role = EnemyRole.Standard;
        [Tooltip("Flat damage reduction per hit (see WaveScaling.AfterArmor).")]
        public float armor;
        [Tooltip("Regenerating shield points at wave 1 (scaled like health).")]
        public float shield;
        [Tooltip("Light enemies can sidestep incoming fire.")]
        public bool evasive;

        [Header("Attack")]
        [Tooltip("Seconds between own attacks (randomised in range). 0 = only fires when the fire director picks it.")]
        public Vector2 attackCooldown = new Vector2(3f, 6f);
        public float bulletSpeed = 6f;
        public float telegraphTime = 0.35f;

        [Header("Loot")]
        [Range(0f, 1f)] public float dropChance = 0.04f;
    }
}
