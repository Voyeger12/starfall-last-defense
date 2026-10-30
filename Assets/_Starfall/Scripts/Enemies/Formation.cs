using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Classic marching grid: sweeps sideways, steps down at the edges and speeds up as it thins out.
    /// Slots "breathe" slightly for a more organic, modern look.
    /// </summary>
    public class Formation
    {
        public const float RowSpacing = 1.4f;
        public const float ColSpacing = 1.62f;

        public readonly List<Vector2> slots = new List<Vector2>();
        public readonly List<Enemy> occupants = new List<Enemy>();
        public Vector2 origin;
        public float baseSpeed = 1.2f;
        public int total;

        float dir = 1f;
        float targetY;
        float minY;
        float time;

        public void Clear()
        {
            slots.Clear();
            occupants.Clear();
            total = 0;
        }

        public void Build(WaveDefinition wave, float topY)
        {
            Clear();
            int rows = wave.rows.Count;
            for (int r = 0; r < rows; r++)
            {
                var row = wave.rows[r];
                float spacing = ColSpacing * Mathf.Max(0.5f, row.spacing);
                for (int c = 0; c < row.count; c++)
                {
                    float x = (c - (row.count - 1) * 0.5f) * spacing;
                    float y = -r * RowSpacing * (row.enemy != null && row.enemy.kind == EnemyKind.Destroyer ? 1.25f : 1f);
                    slots.Add(new Vector2(x, y));
                    occupants.Add(null);
                }
            }
            float bottomLocal = 0f;
            foreach (var s in slots) bottomLocal = Mathf.Min(bottomLocal, s.y);
            origin = new Vector2(0f, topY);
            targetY = topY;
            minY = 0.2f - bottomLocal;
            minY = Mathf.Min(minY, topY);
            baseSpeed = wave.formationSpeed;
            dir = Random.value < 0.5f ? -1f : 1f;
            time = 0f;
        }

        public Vector2 SlotWorld(int index)
        {
            Vector2 s = slots[index];
            float breathe = 1f + Mathf.Sin(time * 1.3f) * 0.035f;
            return origin + new Vector2(s.x * breathe, s.y + Mathf.Sin(time * 2f + s.x * 0.6f) * 0.06f);
        }

        public void Tick(float dt, int alive)
        {
            time += dt;
            if (total <= 0) return;
            float frac = Mathf.Clamp01((float)alive / total);
            float speed = baseSpeed * (1f + 1.4f * (1f - frac));

            float minX = float.MaxValue, maxX = float.MinValue;
            for (int i = 0; i < occupants.Count; i++)
            {
                var e = occupants[i];
                if (e == null || !e.HoldsSlot) continue;
                minX = Mathf.Min(minX, slots[i].x);
                maxX = Mathf.Max(maxX, slots[i].x);
            }
            if (minX > maxX) return;

            origin.x += dir * speed * dt;
            float edge = Arena.HalfWidth - 0.9f;
            if (dir > 0f && origin.x + maxX * 1.04f > edge)
            {
                dir = -1f;
                StepDown();
            }
            else if (dir < 0f && origin.x + minX * 1.04f < -edge)
            {
                dir = 1f;
                StepDown();
            }
            origin.y = Mathf.MoveTowards(origin.y, targetY, dt * 1.2f);
        }

        void StepDown()
        {
            targetY = Mathf.Max(minY, targetY - 0.32f);
        }
    }
}
