using System.Collections;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// SIEGEBREAKER – a heavy bomber that goes for the city instead of the player.
    /// Strength: siege bombs and a drill beam that eat through the dome.
    /// Weakness: park your ship in the drill beam – it blocks the drill, and a blocked drill overheats and
    /// opens a vent (double damage). Bombs can be shot down before they land.
    ///   Phase 1: bomb drops, single drill, flak volleys
    ///   Phase 2: carpet bombing runs, mortar shells, longer drills
    ///   Phase 3 (final assault): twin drills – you can only block one
    /// </summary>
    public partial class Boss
    {
        float blockedTime;
        bool drillHint;

        void SiegebreakerUpdate(float dt) => ExecutorUpdate(dt);   // shares the vent / dash handling

        IEnumerator SiegebreakerPattern(int p, int i)
        {
            if (p == 3)
            {
                switch (i)
                {
                    case 0: return Drill(2, 3.2f);
                    case 1: return CarpetBombing(10);
                    default: return BombDrop(5);
                }
            }
            switch (i)
            {
                case 0: return BombDrop(p == 1 ? 3 : 4);
                case 1: return Drill(1, p == 1 ? 2.6f : 3.4f);
                case 2: return p == 1 ? FlakVolley() : CarpetBombing(8);
                default: return MortarShells();
            }
        }

        IEnumerator BombDrop(int count)
        {
            var gm = GameManager.I;
            gm.Audio.Play(SfxId.Telegraph, 0.8f, 0.6f);
            for (int i = 0; i < count; i++)
            {
                Vector2 bay = World(new Vector2((i % 2 == 0 ? -1f : 1f) * Random.Range(0.8f, 1.4f), -0.4f) * scale);
                gm.Waves.SpawnBomb(bay, new Vector2(Random.Range(-1.2f, 1.2f), -1.2f));
                gm.FX.Flash(bay, 1.4f, new Color(1f, 0.55f, 0.2f), 0.1f);
                yield return Wait(0.35f);
            }
            if (!hintShown)
            {
                hintShown = true;
                gm.UI.Announce(Loc.T("SHOOT THE BOMBS"), Theme.Accent2, 1.6f);
            }
        }

        IEnumerator CarpetBombing(int count)
        {
            var gm = GameManager.I;
            moving = false;
            float from = pos.x < 0f ? -Arena.HalfWidth + 2f : Arena.HalfWidth - 2f;
            float to = -from;
            gm.UI.Announce(Loc.T("CARPET BOMBING"), Theme.Danger, 1.2f);
            float t = 0f, dur = 2.6f / Speed;
            int dropped = 0;
            Vector2 start = pos;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                pos = Vector2.Lerp(start, new Vector2(Mathf.Lerp(from, to, k), baseY + 0.5f), Mathf.Min(1f, t * 3f));
                if (dropped < count && k >= (dropped + 0.5f) / count)
                {
                    gm.Waves.SpawnBomb(World(new Vector2(0f, -0.5f) * scale), new Vector2(0f, -1.5f));
                    dropped++;
                }
                yield return null;
            }
            moving = true;
        }

        IEnumerator FlakVolley()
        {
            var gm = GameManager.I;
            for (int v = 0; v < 3; v++)
            {
                for (int s = 0; s < 2; s++)
                {
                    Vector2 m = World(TurretLocal(s));
                    for (int k = -1; k <= 1; k++)
                        gm.Combat.FireEnemy(m, Rotate(ToPlayer(m), k * 10f) * 8f * Speed, db.orbOrange, 0.13f);
                    gm.FX.MuzzleFlash(m, new Color(1f, 0.55f, 0.2f), 0.8f);
                }
                gm.Audio.Play(SfxId.EnemyShoot, 0.7f, 0.8f);
                yield return Wait(0.5f / Speed);
            }
        }

        IEnumerator MortarShells()
        {
            var gm = GameManager.I;
            yield return Charge(muzzleGlow, new Color(1f, 0.5f, 0.3f), 0.5f);
            for (int i = 0; i < 3; i++)
            {
                Vector2 m = World(MuzzleLocal);
                float px = PlayerX + Random.Range(-3f, 3f);
                Vector2 target = new Vector2(px, GameManager.I.Grid.Y + 2.2f);
                float flight = 1.4f;
                var p = gm.Combat.FireEnemy(m, (target - m) / flight, db.orbMagenta, 0.3f, 1.9f);
                if (p != null)
                {
                    p.heavy = true;
                    p.splitTime = flight;
                    p.splitCount = 9;
                    p.splitSpeed = 4.4f;
                    p.splitSprite = db.orbOrange;
                }
                gm.Audio.Play(SfxId.EnemyHeavy, 0.7f, 0.6f);
                yield return Wait(0.45f);
            }
            FadeGlow(muzzleGlow);
        }

        /// <summary>Drill beam into the dome. The player's ship blocks it (and makes it overheat).</summary>
        IEnumerator Drill(int count, float duration)
        {
            var gm = GameManager.I;
            moving = false;
            float[] xs = new float[2];
            // aim at the healthiest sections near the middle – the city behind them is the target
            xs[0] = Mathf.Clamp(pos.x + Random.Range(-2f, 2f), -Arena.HalfWidth + 1f, Arena.HalfWidth - 1f);
            xs[1] = Mathf.Clamp(-xs[0] * 0.8f + Random.Range(-1f, 1f), -Arena.HalfWidth + 1f, Arena.HalfWidth - 1f);
            for (int c = 0; c < count; c++) warnLines[c] = gm.FX.AcquireLine(new Color(1f, 0.55f, 0.2f, 0.5f), 0.1f);
            gm.Audio.Play(SfxId.BossCharge, 1f, 0.7f);
            if (!drillHint)
            {
                drillHint = true;
                gm.UI.Announce(Loc.T("BLOCK THE DRILL WITH YOUR SHIP"), Theme.Accent2, 2f);
            }
            float t = 0f;
            float top = pos.y - 1.4f * scale;
            while (t < 1.1f)
            {
                t += Time.deltaTime;
                for (int c = 0; c < count; c++)
                {
                    FXManager.PlaceLine(warnLines[c], new Vector2(xs[c], top), new Vector2(xs[c], gm.Grid.DomeY(xs[c])), 0.06f + 0.1f * t);
                    warnLines[c].color = new Color(1f, 0.55f, 0.2f, 0.25f + 0.5f * (Mathf.Repeat(t * 12f, 1f) < 0.5f ? 1f : 0.4f));
                }
                yield return null;
            }
            ClearWarnings();
            gm.Audio.Play(SfxId.BossLaser, 0.9f, 0.7f);
            beamsLive = true;
            for (int c = 0; c < count; c++) beams[c].enabled = true;
            t = 0f;
            blockedTime = 0f;
            var player = gm.Player;
            while (t < duration)
            {
                t += Time.deltaTime;
                for (int c = 0; c < count; c++)
                {
                    float x = xs[c];
                    float end = gm.Grid.DomeY(x);
                    bool blocked = player != null && player.IsAlive && Mathf.Abs(player.Position.x - x) < 0.55f + player.HitRadius && player.Position.y < top;
                    if (blocked)
                    {
                        // the ship's deflector stops the drill – the city is safe, the drill heats up
                        end = player.Position.y + 0.5f;
                        blockedTime += Time.deltaTime;
                        if (Random.value < 0.7f) gm.FX.Sparks(new Vector2(x, end), 2, new Color(1f, 0.7f, 0.3f), 7f);
                        gm.CamRig.AddTrauma(Time.deltaTime * 0.3f);
                    }
                    beamFrom[c] = new Vector2(x, top);
                    beamTo[c] = new Vector2(x, end);
                    FXManager.PlaceLine(beams[c], beamFrom[c], beamTo[c], 0.7f + Mathf.Sin(Time.time * 40f + c) * 0.08f);
                    if (!blocked && Mathf.Abs(x) < Arena.HalfWidth)
                    {
                        gm.Grid.BeamContact(x, Time.deltaTime * 1.2f);
                        if (Random.value < 0.6f) gm.FX.Sparks(new Vector2(x, end), 1, new Color(1f, 0.5f, 0.3f), 8f);
                    }
                }
                if (blockedTime >= 1.2f) break;
                yield return null;
            }
            beamsLive = false;
            foreach (var b in beams) b.enabled = false;
            if (blockedTime >= 1.2f)
            {
                // overheated: the vent opens
                ventTimer = 3f;
                vented = true;
                gm.Audio.Play(SfxId.ShieldDown, 0.9f, 0.6f);
                gm.UI.Announce(Loc.T("DRILL OVERHEATED"), Theme.Accent2, 1.4f);
                yield return Wait(2.5f);
            }
            moving = true;
        }
    }
}
