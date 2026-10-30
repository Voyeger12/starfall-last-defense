using UnityEngine;

namespace Starfall
{
    /// <summary>Falling pickup capsule. Gets pulled towards the player when close.</summary>
    public class PowerUp : MonoBehaviour
    {
        public SpriteRenderer icon;
        public SpriteRenderer glow;

        PowerUpType type;
        Vector2 pos, vel;
        float age;
        Color color;

        public PowerUpType Type => type;

        public void Setup(PowerUpType t, Vector2 position, GameDatabase db)
        {
            type = t;
            pos = position;
            vel = new Vector2(Random.Range(-1.2f, 1.2f), 2.5f);
            age = 0f;
            var vis = db.GetPowerUp(t);
            color = vis != null ? vis.color : Color.white;
            icon.sprite = vis != null ? vis.icon : null;
            glow.color = new Color(color.r, color.g, color.b, 0.55f);
            transform.position = pos;
        }

        public void Tick(float dt, PlayerShip player)
        {
            age += dt;
            // pop upwards, then fall gently
            vel.y = Mathf.MoveTowards(vel.y, -2.3f, dt * 6f);
            vel.x = Mathf.MoveTowards(vel.x, 0f, dt * 1.5f);

            if (player != null && player.IsAlive)
            {
                Vector2 to = player.Position - pos;
                float d = to.magnitude;
                float magnet = 3f * GameManager.I.Upgrades.MagnetMult * (player.Ship != null ? player.Ship.magnetBonus : 1f);
                if (d < magnet)
                {
                    float pull = Mathf.Lerp(26f, 4f, d / magnet);
                    vel += to.normalized * pull * dt;
                }
                if (d < 0.95f)
                {
                    player.Collect(type, pos);
                    GameManager.I.Effects?.OnPowerUpCollected();
                    GameManager.I.Combat.ReleasePowerUp(this);
                    return;
                }
            }

            pos += vel * dt;
            pos.x = Mathf.Clamp(pos.x, -Arena.HalfWidth, Arena.HalfWidth);
            if (pos.y < Arena.Bottom - 1f)
            {
                GameManager.I.Combat.ReleasePowerUp(this);
                return;
            }

            float bob = Mathf.Sin(age * 5f) * 0.06f;
            transform.position = new Vector3(pos.x, pos.y + bob, 0f);
            icon.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(age * 2.2f) * 12f);
            float pulse = 1f + Mathf.Sin(age * 8f) * 0.12f;
            glow.transform.localScale = Vector3.one * 1.7f * pulse;
            // blink before leaving the screen
            bool blink = pos.y < Arena.Bottom + 2.5f && Mathf.Repeat(age * 8f, 1f) < 0.3f;
            icon.color = blink ? new Color(1f, 1f, 1f, 0.4f) : Color.white;
        }
    }
}
