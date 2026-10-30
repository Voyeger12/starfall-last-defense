using System;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public enum SfxId
    {
        ShootPulse, ShootSpread, LaserLoop, Overdrive, EnemyShoot, EnemyHeavy, Telegraph, HitEnemy, HitArmor,
        ExplodeSmall, ExplodeMedium, ExplodeLarge, ExplodeBoss, PlayerHit, PlayerExplode, PowerUp, Repair,
        ShieldUp, ShieldHit, ShieldDown, Nova, Dash, UiMove, UiSelect, UiBack, BossWarning, BossCharge,
        BossLaser, BossRoar, WaveStart, WaveClear, GameOver, KamikazeDive, Combo, Highscore, RadioIn
    }

    public enum PowerUpType { Spread, Laser, Overdrive, Shield, Repair, Nova, GridCell }

    [Serializable]
    public class PlayerTuning
    {
        public int lives = 3;
        public int hullPerLife = 3;
        public float maxSpeed = 13f;
        public float acceleration = 95f;
        public float deceleration = 120f;
        public float hitRadius = 0.28f;
        public float invulnerableTime = 1.6f;
        public float respawnDelay = 1.8f;
        [Header("Dash")]
        public float dashDistance = 4.2f;
        public float dashDuration = 0.14f;
        public float dashCooldown = 1.1f;
        [Header("Extra life every")]
        public int extraLifeScore = 60000;
    }

    [Serializable]
    public class WeaponTuning
    {
        public float pulseInterval = 0.12f;
        public float pulseSpeed = 27f;
        public float pulseDamage = 1f;
        public float spreadInterval = 0.19f;
        public float spreadSpeed = 23f;
        public float spreadDamage = 1f;
        public float spreadDuration = 14f;
        public float laserDps = 24f;
        public float laserDuration = 8f;
        public float laserWidth = 0.42f;
        public float overdriveDuration = 10f;
        public float overdriveFireMultiplier = 0.45f;
        public int shieldHits = 3;
        public float shieldDuration = 20f;
        public float novaDamage = 12f;
    }

    [Serializable]
    public class SfxEntry
    {
        public SfxId id;
        public AudioClip clip;
        [Range(0f, 1.5f)] public float volume = 1f;
        public float pitchJitter = 0.04f;
        public float minInterval = 0.03f;
    }

    [Serializable]
    public class PowerUpVisual
    {
        public PowerUpType type;
        public Sprite icon;
        public Color color = Color.white;
        public string label = "";
    }

    /// <summary>Central data asset: every reference the game needs at runtime.</summary>
    [CreateAssetMenu(menuName = "Starfall/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        [Header("Balancing")]
        public PlayerTuning player = new PlayerTuning();
        public WeaponTuning weapons = new WeaponTuning();
        public WaveSet waveSet;

        [Header("Prefabs")]
        public PlayerShip playerPrefab;
        public Enemy enemyPrefab;
        public Boss bossPrefab;
        public Projectile projectilePrefab;
        public PowerUp powerUpPrefab;

        [Header("Enemies")]
        public EnemyDefinition scout;
        public EnemyDefinition assault;
        public EnemyDefinition destroyer;
        public EnemyDefinition kamikaze;
        public EnemyDefinition elite;
        public EnemyDefinition asteroid;
        public EnemyDefinition drone;
        public EnemyDefinition warden, generator, mine, bomb, sac;
        [Tooltip("Campaign act enemies: minelayer (act 2), sniper (act 3), carrier (act 4), dome breaker (act 5).")]
        public EnemyDefinition minelayer, sniper, carrier, breaker;
        [Tooltip("Finale: hangar gate of the mothership (hatches fighters like a brood sac).")]
        public EnemyDefinition hangarGate;
        [Tooltip("Finale hull: intact, reactor exposed.")]
        public Sprite[] bossMothership;
        public AudioClip musicEnding;
        [Tooltip("Colony structures shown in the city when perks are built (col_*).")]
        public Sprite[] colonySprites;
        public CombatTuning tuning;
        [Tooltip("Boss hulls: [type * 4 + tierIndex * 2 + phaseIndex] (Harbinger, Matriarch, Executor x MK I/II x phase 1/2).")]
        public Sprite[] bossSprites;
        public Sprite[] asteroidSprites;

        [Header("Projectile sprites")]
        public Sprite boltPlayer;
        public Sprite boltSpread;
        public Sprite boltEnemy;
        public Sprite orbOrange;
        public Sprite orbMagenta;
        public Sprite orbViolet;
        public Sprite orbGold;
        public Sprite beamPlayer;
        public Sprite beamBoss;
        public Sprite boltNeedle, boltRail, boltCannon, shellHeavy, boltBroadside;

        [Header("FX sprites / textures")]
        public Sprite glow;
        public Sprite soft;
        public Sprite ring;
        public Sprite line;
        public Sprite flame;
        public Sprite shield;
        public Texture2D texSoft, texGlow, texSpark, texRing, texFlare, texSmoke, texShard;

        [Header("Background")]
        public Texture2D nebulaBase, nebulaWisps, starsFar, starsMid, starsNear;
        public Sprite planetGas, planetMoon;

        [Header("UI")]
        public Sprite uiPanel, uiButton, uiSolid, uiFade, uiPip, uiBar, uiScanline;
        public Sprite lifeIcon;
        public List<PowerUpVisual> powerUps = new List<PowerUpVisual>();

        [Header("AEGIS grid / extras")]
        public Sprite city;
        public Sprite gridSegment;
        public Sprite dome;
        public Sprite orbContrast;
        public Sprite missile;

        [Header("Typography (Saira Semi Condensed, OFL)")]
        public Font fontRegular, fontSemiBold, fontBold;

        [Header("Menus (Fleet Ops)")]
        public List<Sprite> menuSprites = new List<Sprite>();

        [Header("Progression")]
        public List<ShipDefinition> ships = new List<ShipDefinition>();
        public List<UpgradeDefinition> upgrades = new List<UpgradeDefinition>();

        [Header("Boss")]
        public Sprite bossPhase1;
        public Sprite bossPhase2;

        [Header("Materials")]
        public Material spriteAlpha;
        public Material spriteAdditive;
        public Material particleAdditive;
        public Material particleAlpha;
        public Material scrollOpaque;
        public Material scrollAdditive;

        [Header("Audio")]
        public List<SfxEntry> sfx = new List<SfxEntry>();
        public AudioClip musicMenu;
        public AudioClip musicCombat;
        public AudioClip musicBoss;

        [Header("Story cinematic")]
        public UnityEngine.Playables.PlayableAsset storyTimeline;
        public int storyTimelineVersion;
        public Material uiPlanetMaterial, uiLitMaterial;
        public Texture2D[] cinematicTextures;

        public PowerUpVisual GetPowerUp(PowerUpType type)
        {
            foreach (var p in powerUps)
                if (p.type == type) return p;
            return null;
        }
    }
}
