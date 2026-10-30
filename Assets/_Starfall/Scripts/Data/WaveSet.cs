using System;
using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    [Serializable]
    public class FormationRow
    {
        public EnemyDefinition enemy;
        public int count = 8;
        [Tooltip("Horizontal spacing multiplier for this row.")]
        public float spacing = 1f;
    }

    public enum WaveEvent { None, MeteorShower, Ambush }

    [Serializable]
    public class WaveDefinition
    {
        public string title = "WAVE";
        public string subtitle = "";
        [Tooltip("Rows from top to bottom.")]
        public List<FormationRow> rows = new List<FormationRow>();
        public float formationSpeed = 1.2f;
        public float fireRate = 1f;
        [Tooltip("Seconds between kamikaze dives (0 = none).")]
        public float kamikazeInterval = 0f;
        [Tooltip("Seconds between assault fighter strafing runs (0 = none).")]
        public float strafeInterval = 0f;
        public int eliteCount;
        public WaveEvent waveEvent = WaveEvent.None;
        public bool boss;
        public int bossLevel = 1;
    }

    /// <summary>Authored campaign waves; after the last one the WaveDirector generates endless waves.</summary>
    [CreateAssetMenu(menuName = "Starfall/Wave Set", fileName = "WaveSet")]
    public class WaveSet : ScriptableObject
    {
        public List<WaveDefinition> waves = new List<WaveDefinition>();
        [Header("Endless scaling (after authored waves)")]
        public float healthGrowthPerWave = 0.07f;
        public float fireGrowthPerWave = 0.05f;
        public float maxFireRate = 2.2f;
        public int bossEvery = 5;
    }
}
