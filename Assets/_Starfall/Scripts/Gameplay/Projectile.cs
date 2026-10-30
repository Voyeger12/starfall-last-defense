using UnityEngine;

namespace Starfall
{
    public enum Team { Player, Enemy }

    /// <summary>
    /// Pooled bullet. Movement and collision are processed centrally by <see cref="CombatSystem"/>
    /// so there is no per-bullet Update call.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        public SpriteRenderer sr;

        [System.NonSerialized] public Team team;
        [System.NonSerialized] public Vector2 pos;
        [System.NonSerialized] public Vector2 vel;
        [System.NonSerialized] public float accel;
        [System.NonSerialized] public float maxSpeed;
        [System.NonSerialized] public float damage;
        [System.NonSerialized] public float radius;
        [System.NonSerialized] public float age;
        [System.NonSerialized] public bool grazed;
        [System.NonSerialized] public bool align;
        [System.NonSerialized] public Color hitColor;
        [System.NonSerialized] public int pierce;
        [System.NonSerialized] public ITarget lastHit;
        [System.NonSerialized] public bool homing;
        [System.NonSerialized] public bool heavy;
        [System.NonSerialized] public float splash;
        // enemy shells that burst into a ring after splitTime seconds
        [System.NonSerialized] public float splitTime;
        [System.NonSerialized] public int splitCount;
        [System.NonSerialized] public float splitSpeed;
        [System.NonSerialized] public Sprite splitSprite;
        // player shots: remaining ricochets
        [System.NonSerialized] public int bounces;
        [System.NonSerialized] public bool cluster;
        // card flags: weak homing (Heat Seekers) and spawned fragments that must not split again (Splitter)
        [System.NonSerialized] public bool seek;
        [System.NonSerialized] public bool child;

        public void Setup(Team t, Vector2 position, Vector2 velocity, Sprite sprite, Color tint, float scale, float hitRadius, int sortingOrder, bool alignToVelocity, Material material)
        {
            sr.sharedMaterial = material;
            team = t;
            pos = position;
            vel = velocity;
            accel = 0f;
            maxSpeed = 0f;
            radius = hitRadius;
            age = 0f;
            grazed = false;
            align = alignToVelocity;
            pierce = 0;
            lastHit = null;
            homing = false;
            heavy = hitRadius >= 0.18f;
            splash = 0f;
            splitTime = 0f;
            splitCount = 0;
            bounces = 0;
            cluster = false;
            seek = false;
            child = false;
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingOrder = sortingOrder;
            transform.localScale = new Vector3(scale, scale, 1f);
            transform.position = position;
            Orient();
        }

        public void Orient()
        {
            transform.rotation = align && vel.sqrMagnitude > 0.0001f
                ? Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90f)
                : Quaternion.identity;
        }
    }
}
