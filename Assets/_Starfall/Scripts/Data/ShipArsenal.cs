using UnityEngine;

namespace Starfall
{
    public enum ShipClass { Fighter, Freighter, Battleship }

    /// <summary>Built-in primary weapon of a hull (used whenever no Spread/Laser power-up is active).</summary>
    public enum ShipWeapon { TwinPulse, Needle, Rail, TriCannon, HeavyShell, Broadside }

    public struct WeaponProfile
    {
        public string name;
        public float interval;   // seconds between volleys
        public float damage;     // per projectile
        public int shots;        // projectiles per volley (alternating weapons count as 1)
        public float speed;
        public float muzzleX;    // side muzzle offset as a fraction of the sprite width
        public float angle;      // outward angle of side shots
        public int pierce;
        public float splash;     // explosion radius on impact (0 = none)
        public float scale;
        public bool alternate;   // left/right muzzle alternates each volley
        public Color color;
    }

    /// <summary>Weapon profiles of every hull. Shared by the gameplay code and the hangar read-out.</summary>
    public static class ShipArsenal
    {
        public static WeaponProfile Profile(ShipWeapon w)
        {
            switch (w)
            {
                case ShipWeapon.Needle:
                    return new WeaponProfile { name = "NEEDLE REPEATER", interval = 0.075f, damage = 0.75f, shots = 1, speed = 32f, muzzleX = 0.07f, scale = 0.85f, alternate = true, color = new Color(1f, 0.4f, 0.85f) };
                case ShipWeapon.Rail:
                    return new WeaponProfile { name = "RAILGUN", interval = 0.26f, damage = 2.3f, shots = 1, speed = 42f, pierce = 2, scale = 1.15f, color = new Color(0.75f, 0.55f, 1f) };
                case ShipWeapon.TriCannon:
                    return new WeaponProfile { name = "TRI-CANNON", interval = 0.19f, damage = 0.85f, shots = 3, speed = 25f, muzzleX = 0.42f, scale = 1f, color = new Color(1f, 0.8f, 0.3f) };
                case ShipWeapon.HeavyShell:
                    return new WeaponProfile { name = "HEAVY SHELLS", interval = 0.34f, damage = 3.4f, shots = 1, speed = 19f, splash = 1.15f, scale = 1.35f, color = new Color(0.4f, 0.9f, 1f) };
                case ShipWeapon.Broadside:
                    return new WeaponProfile { name = "BROADSIDE", interval = 0.22f, damage = 1.5f, shots = 2, speed = 26f, muzzleX = 0.3f, angle = 2.5f, scale = 1.1f, color = new Color(1f, 0.5f, 0.25f) };
                default:
                    return new WeaponProfile { name = "TWIN PULSE", interval = 0.12f, damage = 1f, shots = 1, speed = 27f, muzzleX = 0.15f, scale = 1f, alternate = true, color = new Color(0.3f, 0.9f, 1f) };
            }
        }

        public static Sprite Sprite(ShipWeapon w, GameDatabase db)
        {
            switch (w)
            {
                case ShipWeapon.Needle: return db.boltNeedle;
                case ShipWeapon.Rail: return db.boltRail;
                case ShipWeapon.TriCannon: return db.boltCannon;
                case ShipWeapon.HeavyShell: return db.shellHeavy;
                case ShipWeapon.Broadside: return db.boltBroadside;
                default: return db.boltPlayer;
            }
        }

        /// <summary>Approximate sustained damage per second (hangar read-out).</summary>
        public static float Firepower(ShipDefinition s)
        {
            var p = Profile(s.weapon);
            float dps = p.damage * p.shots / p.interval;
            if (p.splash > 0f) dps *= 1.35f;
            if (p.pierce > 0) dps *= 1.2f;
            if (s.innateMissiles) dps += 2.5f / 2.4f * 2f;
            return dps * s.damage * s.fireRate;
        }

        public static string ClassName(ShipClass c) => c == ShipClass.Fighter ? "FIGHTER" : c == ShipClass.Freighter ? "FREIGHTER" : "BATTLESHIP";
    }
}
