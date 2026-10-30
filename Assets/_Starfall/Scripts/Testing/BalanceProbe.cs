using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Balance telemetry. Records real time-to-kill and hits-to-kill per enemy kind and wave (enabled by the
    /// auto test) and prints a theoretical hits-to-kill table across waves and weapons so balance changes can
    /// be checked without playing.
    /// </summary>
    public static class BalanceProbe
    {
        public static bool Enabled;

        struct Acc
        {
            public int n, oneShots, veterans;
            public float ttk, hits, ttkMax;
        }

        static readonly Dictionary<EnemyKind, Acc> wave = new Dictionary<EnemyKind, Acc>();
        static float waveStart;

        public static void BeginWave(int w)
        {
            wave.Clear();
            waveStart = Time.time;
        }

        public static void RecordKill(EnemyKind kind, int w, float ttk, int hits, bool veteran)
        {
            if (!Enabled) return;
            wave.TryGetValue(kind, out var a);
            a.n++;
            a.ttk += ttk;
            a.hits += hits;
            a.ttkMax = Mathf.Max(a.ttkMax, ttk);
            if (hits <= 1) a.oneShots++;
            if (veteran) a.veterans++;
            wave[kind] = a;
        }

        public static void EndWave(int w)
        {
            if (!Enabled) return;
            var sb = new StringBuilder();
            sb.Append("[BALANCE] wave ").Append(w).Append(" duration ").Append((Time.time - waveStart).ToString("F1")).Append("s");
            foreach (var kv in wave)
            {
                var a = kv.Value;
                if (a.n == 0) continue;
                sb.Append(" | ").Append(kv.Key).Append(" n=").Append(a.n)
                  .Append(" ttk=").Append((a.ttk / a.n).ToString("F2")).Append("s(max ").Append(a.ttkMax.ToString("F1")).Append(")")
                  .Append(" hits=").Append((a.hits / a.n).ToString("F1"))
                  .Append(" oneshot=").Append(Mathf.RoundToInt(100f * a.oneShots / a.n)).Append("%");
                if (a.veterans > 0) sb.Append(" vet=").Append(a.veterans);
            }
            Debug.Log(sb.ToString());
        }

        /// <summary>Theoretical hits needed to destroy each enemy (shield + armour + health) for several builds.</summary>
        public static void LogTheory(GameDatabase db)
        {
            var defs = new[] { db.scout, db.kamikaze, db.assault, db.destroyer, db.warden, db.elite };
            var weapons = new[] { ShipWeapon.TwinPulse, ShipWeapon.Needle, ShipWeapon.Rail, ShipWeapon.HeavyShell, ShipWeapon.Broadside };
            int[] waves = { 1, 5, 10, 15, 20, 30 };
            var sb = new StringBuilder("[BALANCE] theoretical hits-to-kill (base hull weapon / with +36% damage from 3x HEAVY ROUNDS / glass cannon + full momentum)\n");
            foreach (int w in waves)
            {
                sb.Append("  wave ").Append(w).Append(" hp x").Append(WaveScaling.HpMult(w).ToString("F2")).Append(":");
                foreach (var d in defs)
                {
                    if (d == null) continue;
                    float hp = Mathf.Round(d.maxHealth * WaveScaling.HpMult(w));
                    float armor = d.armor > 0f ? d.armor + WaveScaling.ArmorBonus(w) : 0f;
                    float shield = d.shield * WaveScaling.HpMult(w);
                    sb.Append("  ").Append(d.kind).Append("[");
                    for (int i = 0; i < weapons.Length; i++)
                    {
                        float dmg = ShipArsenal.Profile(weapons[i]).damage;
                        sb.Append(i > 0 ? "/" : "").Append(Hits(hp, shield, armor, dmg));
                    }
                    var t = CombatTuning.Current;
                    float strong = t != null ? 1.36f * (1f + t.glassCannonDamage) * (1f + t.momentumMax) : 2.4f;
                    sb.Append(" | ").Append(Hits(hp, shield, armor, 1.36f)).Append(" | ").Append(Hits(hp, shield, armor, strong)).Append("]");
                }
                sb.Append("\n");
            }
            Debug.Log(sb.ToString());
        }

        static int Hits(float hp, float shield, float armor, float dmg)
        {
            int n = 0;
            while (shield > 0f && n < 999) { shield -= dmg; n++; }
            float per = WaveScaling.AfterArmor(dmg, armor, DamageKind.Bullet);
            if (shield < 0f) hp += shield < -dmg ? 0f : shield; // overflow from the last shield hit
            if (per <= 0f) return 999;
            return n + Mathf.Max(0, Mathf.CeilToInt(hp / per));
        }
    }
}
