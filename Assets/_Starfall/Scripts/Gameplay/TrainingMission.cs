using System.Collections;
using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Training simulation before the first real mission. A short, guided run in a holographic sim:
    /// fly, shoot drones, dash through fire, guard the dome with your ship, fire the AEGIS surge,
    /// grab a power-up and pick an upgrade card. Nothing can be lost here – hits only flicker the hull
    /// and the city takes no damage. Can be skipped from the pause menu.
    /// </summary>
    public class TrainingMission : MonoBehaviour
    {
        const int Steps = 7;
        int blocked, dashes;
        bool wasDashing;
        float stepTime;

        static string K(Bind b) => GameInput.KeyName(b);

        /// <summary>Hit absorbed by the ship during the sim (counts for the "guard the dome" step).</summary>
        public void OnShipHit() => blocked++;

        public IEnumerator Run()
        {
            var gm = GameManager.I;
            yield return new WaitForSeconds(1.2f);
            gm.UI.Announce(Loc.T("TRAINING SIMULATION"), Theme.Accent, 1.6f);
            yield return new WaitForSeconds(1.8f);

            // 1 · flight
            Objective(1, "FLIGHT CONTROL", Loc.F("Fly with {0} {1} {2} {3}. Cover some distance.", K(Bind.Left), K(Bind.Right), K(Bind.Up), K(Bind.Down)));
            float travelled = 0f;
            Vector2 last = gm.Player.Position;
            while (travelled < 18f && !TimedOut(30f))
            {
                travelled += (gm.Player.Position - last).magnitude;
                last = gm.Player.Position;
                yield return null;
            }
            yield return Done();

            // 2 · weapons
            Objective(2, "WEAPONS", Loc.F("Hold {0} to fire. Destroy the training drones.", K(Bind.Fire)));
            gm.Waves.SpawnTraining(6);
            yield return new WaitForSeconds(1.5f);
            while (gm.Waves.RemainingEnemies > 0 && !TimedOut(40f)) yield return null;
            gm.Waves.ClearTraining();
            yield return Done();

            // 3 · dash
            Objective(3, "DASH", Loc.F("Press {0} to dash – you cannot be hit while dashing. Dash through 3 volleys.", K(Bind.Dash)));
            dashes = 0;
            wasDashing = false;
            float volley = 0.5f;
            while (dashes < 3 && !TimedOut(35f))
            {
                bool d = gm.Player.IsDashing;
                if (d && !wasDashing) dashes++;
                wasDashing = d;
                volley -= Time.deltaTime;
                if (volley <= 0f)
                {
                    volley = 1.4f;
                    Volley(gm);
                }
                yield return null;
            }
            yield return Done();

            // 4 · the dome
            Objective(4, "THE AEGIS DOME", Loc.T("Shots you miss hit the dome above HAVEN. Fly into the falling fire and block 6 shots with your ship."));
            blocked = 0;
            float rain = 0.6f;
            float lane = Random.Range(-6f, 6f);
            while (blocked < 6 && !TimedOut(40f))
            {
                rain -= Time.deltaTime;
                if (rain <= 0f)
                {
                    rain = 0.45f;
                    if (Random.value < 0.15f) lane = Mathf.Clamp(lane + Random.Range(-5f, 5f), -9f, 9f);
                    Vector2 from = new Vector2(lane + Random.Range(-0.8f, 0.8f), Arena.Top - 0.5f);
                    gm.Combat.FireEnemy(from, Vector2.down * 6.5f, gm.Database.orbMagenta, 0.15f);
                }
                yield return null;
            }
            gm.UI.SetObjectiveNote(Loc.T("Broken dome sections recharge once they are not hit for a moment."));
            yield return Done();

            // 5 · surge
            Objective(5, "AEGIS SURGE", Loc.F("Every hit on the dome charges the surge. It is full – press {0} to fire it.", K(Bind.Surge)));
            gm.Waves.SpawnTraining(8);
            yield return new WaitForSeconds(1.6f);
            gm.Grid.SetChargeAtLeast(1f);
            while (gm.Grid.SurgeReady && !TimedOut(30f)) yield return null;
            if (gm.Grid.SurgeReady) gm.Grid.TrySurge();
            yield return new WaitForSeconds(1.2f);
            while (gm.Waves.RemainingEnemies > 0 && !TimedOut(50f)) yield return null;
            gm.Waves.ClearTraining();
            yield return Done();

            // 6 · power-ups
            Objective(6, "POWER-UPS", Loc.T("Destroyed enemies drop power-ups. Fly into it to collect it."));
            float x = Mathf.Clamp(-gm.Player.Position.x, -8f, 8f);
            gm.Combat.SpawnPowerUp(PowerUpType.Spread, new Vector2(x, Arena.PlayerMaxY + 3f));
            while (gm.Combat.powerUps.Count > 0 && !TimedOut(25f)) yield return null;
            yield return Done();

            // 7 · cards
            Objective(7, "UPGRADE CARDS", Loc.T("After every wave you choose one upgrade card. Cards change how you fight for the rest of the run."));
            yield return new WaitForSeconds(1.8f);
            yield return gm.UpgradeChoice();
            yield return Done();

            gm.UI.HideObjective();
            gm.UI.Announce(Loc.T("SIMULATION COMPLETE"), Theme.Success, 2f);
            gm.Audio.Play(SfxId.Highscore);
            yield return new WaitForSeconds(2.4f);
            gm.FinishTraining(true);
        }

        void Objective(int step, string title, string body)
        {
            stepTime = 0f;
            GameManager.I.UI.ShowObjective(step, Steps, Loc.T(title), body);
            GameManager.I.Audio.Play(SfxId.UiSelect, 0.7f, 1.2f);
        }

        IEnumerator Done()
        {
            var gm = GameManager.I;
            gm.UI.CompleteObjective();
            gm.Audio.Play(SfxId.Combo, 0.7f, 1.3f);
            yield return new WaitForSeconds(1.4f);
        }

        /// <summary>Steps never get stuck in the automated test; a real pilot always gets there.</summary>
        bool TimedOut(float seconds)
        {
            stepTime += Time.deltaTime;
            return AutoTest.Requested && stepTime > seconds;
        }

        void Volley(GameManager gm)
        {
            // a slow fan aimed at the ship – readable, but impossible to sit out
            Vector2 p = gm.Player.Position;
            Vector2 from = new Vector2(Mathf.Clamp(p.x + Random.Range(-4f, 4f), -10f, 10f), Arena.Top - 0.5f);
            Vector2 aim = (p - from).normalized;
            for (int k = -2; k <= 2; k++)
            {
                float a = k * 7f * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(aim.x * Mathf.Cos(a) - aim.y * Mathf.Sin(a), aim.x * Mathf.Sin(a) + aim.y * Mathf.Cos(a));
                gm.Combat.FireEnemy(from, dir * 8f, gm.Database.orbOrange, 0.14f);
            }
            gm.Audio.Play(SfxId.EnemyShoot, 0.5f, 0.9f);
        }
    }
}
