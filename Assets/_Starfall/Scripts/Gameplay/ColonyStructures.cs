using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Makes colony development visible: every perk rank adds a structure to the city under the dome
    /// (flak turrets, recharge pylons, bastion walls, surge coils, missile silos, drone bay with flying drones,
    /// supply launcher, trade spire, dome emitters). Purely presentational – reads ranks from ColonyDevelopment.
    /// </summary>
    public class ColonyStructures : MonoBehaviour
    {
        struct Slot
        {
            public CityPerkId perk;
            public int rank;        // appears at this rank
            public float x;         // world x
            public string sprite;
            public float height;    // world height
        }

        // flak positions match the turret muzzles in ColonyDevelopment (-8, 8, 0)
        static readonly Slot[] Slots =
        {
            new Slot { perk = CityPerkId.Flak, rank = 1, x = -8f, sprite = "col_flak", height = 0.8f },
            new Slot { perk = CityPerkId.Flak, rank = 2, x = 8f, sprite = "col_flak", height = 0.8f },
            new Slot { perk = CityPerkId.Flak, rank = 3, x = 0.9f, sprite = "col_flak", height = 0.8f },
            new Slot { perk = CityPerkId.DomePlating, rank = 1, x = -5.5f, sprite = "col_emitter", height = 0.7f },
            new Slot { perk = CityPerkId.DomePlating, rank = 2, x = 5.5f, sprite = "col_emitter", height = 0.7f },
            new Slot { perk = CityPerkId.DomePlating, rank = 3, x = -1.6f, sprite = "col_emitter", height = 0.7f },
            new Slot { perk = CityPerkId.RapidRecharge, rank = 1, x = -10.2f, sprite = "col_pylon", height = 1.3f },
            new Slot { perk = CityPerkId.RapidRecharge, rank = 2, x = 10.2f, sprite = "col_pylon", height = 1.3f },
            new Slot { perk = CityPerkId.Phalanx, rank = 1, x = -3.4f, sprite = "col_bastion", height = 0.5f },
            new Slot { perk = CityPerkId.Phalanx, rank = 1, x = 3.4f, sprite = "col_bastion", height = 0.5f },
            new Slot { perk = CityPerkId.SurgeAmp, rank = 1, x = -6.8f, sprite = "col_coil", height = 1.2f },
            new Slot { perk = CityPerkId.SurgeAmp, rank = 2, x = 6.8f, sprite = "col_coil", height = 1.2f },
            new Slot { perk = CityPerkId.Retaliation, rank = 1, x = -9.1f, sprite = "col_silo", height = 0.75f },
            new Slot { perk = CityPerkId.Retaliation, rank = 1, x = 9.1f, sprite = "col_silo", height = 0.75f },
            new Slot { perk = CityPerkId.RepairDrones, rank = 1, x = -2.6f, sprite = "col_dronebay", height = 0.6f },
            new Slot { perk = CityPerkId.SupplyDrop, rank = 1, x = -4.6f, sprite = "col_launcher", height = 1.1f },
            new Slot { perk = CityPerkId.SupplyDrop, rank = 2, x = 4.6f, sprite = "col_launcher", height = 1.1f },
            new Slot { perk = CityPerkId.TradePost, rank = 1, x = 2.4f, sprite = "col_trade", height = 1.7f },
        };

        GameDatabase db;
        SpriteRenderer city;
        readonly SpriteRenderer[] parts = new SpriteRenderer[Slots.Length];
        readonly float[] built = new float[Slots.Length];
        readonly List<SpriteRenderer> drones = new List<SpriteRenderer>();

        public void Init(GameDatabase database, SpriteRenderer cityRenderer)
        {
            db = database;
            city = cityRenderer;
            for (int i = 0; i < Slots.Length; i++)
            {
                var go = new GameObject("Structure" + i);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Find(Slots[i].sprite);
                sr.sharedMaterial = db.spriteAlpha;
                sr.sortingOrder = -59;
                sr.enabled = false;
                parts[i] = sr;
            }
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("RepairDrone" + i);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Find("col_drone");
                sr.sharedMaterial = db.spriteAlpha;
                sr.sortingOrder = -58;
                sr.enabled = false;
                drones.Add(sr);
            }
        }

        Sprite Find(string name)
        {
            foreach (var s in db.colonySprites) if (s != null && s.name == name) return s;
            return null;
        }

        float GroundY => city.bounds.max.y - city.bounds.size.y * 0.47f;

        void LateUpdate()
        {
            var gm = GameManager.I;
            if (gm == null || gm.Colony == null || city == null) return;
            bool inRun = gm.State == GameState.Playing || gm.State == GameState.Paused || gm.State == GameState.GameOver;
            float ground = GroundY;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < Slots.Length; i++)
            {
                var s = Slots[i];
                bool on = inRun && gm.Colony.Rank(s.perk) >= s.rank && parts[i].sprite != null;
                if (on && built[i] <= 0f)
                {
                    built[i] = 0.001f;
                    // construction flash where the building appears
                    gm.FX.Flash(new Vector2(s.x, ground + s.height * 0.5f), 1.6f, Theme.Accent, 0.3f);
                    gm.FX.Sparks(new Vector2(s.x, ground + 0.1f), 8, Theme.Accent2, 4f);
                }
                if (!on) built[i] = 0f;
                else built[i] = Mathf.Min(1f, built[i] + dt * 1.6f);
                parts[i].enabled = on;
                if (!on) continue;
                float k = built[i];
                float h = s.height / Mathf.Max(0.01f, parts[i].sprite.bounds.size.y);
                parts[i].transform.localScale = new Vector3(h, h * Mathf.SmoothStep(0f, 1f, k), 1f);
                parts[i].transform.position = new Vector3(s.x, ground + s.height * 0.5f * Mathf.SmoothStep(0f, 1f, k) - 0.05f, 0f);
                parts[i].color = Color.Lerp(new Color(0.6f, 1f, 1f), Color.white, k);
            }

            // repair drones fly short loops over the skyline
            int n = inRun ? Mathf.Min(drones.Count, gm.Colony.Rank(CityPerkId.RepairDrones) + (gm.Colony.Rank(CityPerkId.RepairDrones) > 0 ? 1 : 0)) : 0;
            float t = Time.time;
            for (int i = 0; i < drones.Count; i++)
            {
                bool on = i < n && drones[i].sprite != null;
                drones[i].enabled = on;
                if (!on) continue;
                float a = t * (0.6f + i * 0.17f) + i * 1.7f;
                drones[i].transform.position = new Vector3(-2.6f + Mathf.Sin(a) * (3f + i), ground + 1.0f + Mathf.Sin(a * 2.3f) * 0.25f + i * 0.12f, 0f);
                float sc = 0.32f / Mathf.Max(0.01f, drones[i].sprite.bounds.size.x);
                drones[i].transform.localScale = new Vector3(sc * (Mathf.Cos(a) > 0f ? 1f : -1f), sc, 1f);
            }
        }
    }
}
