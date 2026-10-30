using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Optional floating damage numbers (Settings → Accessibility, off by default).
    /// Hits on the same target are summed for a short moment so fast weapons and beams stay readable.
    /// </summary>
    public static class DamageNumbers
    {
        const float Window = 0.14f;

        struct Pending
        {
            public float sum, timer;
            public Vector2 pos;
            public bool crit, shield;
        }

        static readonly Dictionary<object, Pending> pending = new Dictionary<object, Pending>();
        static readonly List<object> done = new List<object>();

        public static void Report(object target, Vector2 at, float amount, bool crit, bool shield = false)
        {
            if (!SaveSystem.Settings.damageNumbers || amount <= 0f) return;
            pending.TryGetValue(target, out var p);
            if (p.timer <= 0f) p.timer = Window;
            p.sum += amount;
            p.pos = at;
            p.crit |= crit;
            p.shield = shield && !p.crit;
            pending[target] = p;
        }

        public static void Tick(float dt, UIManager ui)
        {
            if (pending.Count == 0) return;
            done.Clear();
            var keys = new List<object>(pending.Keys);
            foreach (var k in keys)
            {
                var p = pending[k];
                p.timer -= dt;
                if (p.timer > 0f) { pending[k] = p; continue; }
                string txt = p.sum >= 10f ? Mathf.RoundToInt(p.sum).ToString() : p.sum.ToString(p.sum >= 1f ? "0.#" : "0.##");
                Color c = p.crit ? Theme.Accent2 : p.shield ? new Color(0.95f, 0.8f, 1f) : Theme.Text;
                ui.DamagePopup(p.pos + new Vector2(Random.Range(-0.25f, 0.25f), 0.35f), txt, c, p.crit);
                done.Add(k);
            }
            foreach (var k in done) pending.Remove(k);
        }

        public static void Clear() => pending.Clear();
    }
}
