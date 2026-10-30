using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// The campaign ending, played after the mothership falls. Four shots built from the story art, then the credits:
    ///   1. the fall      – the mothership breaks apart in a chain of explosions, debris flies past
    ///   2. the scatter   – Kryth raiders flee past the burning Earth
    ///   3. HAVEN         – the city under Vesta's dome, fireworks
    ///   4. home          – the burnt Earth slowly turns blue again while an ark sets course for it
    ///   credits          – a slow roll on a dark sky, ending on the title and "endless mode unlocked"
    /// Any key skips the current shot; during the credits it speeds the roll up, Esc ends it.
    /// Music: Audio/Music/music_ending.wav (Tools/generate_ending_audio.py).
    /// </summary>
    public class EndingSequence : MonoBehaviour
    {
        /// <summary>Current part ("fall", "scatter", "haven", "home", "credits") – read by the automated test.</summary>
        public static string Stage { get; private set; } = "";

        GameDatabase db;
        CanvasGroup group;
        RectTransform root, shot, creditsRoll;
        Image bg, flash;
        Text subtitle;
        readonly List<Image> fx = new List<Image>();
        readonly List<Vector2> fxVel = new List<Vector2>();
        readonly List<float> fxLife = new List<float>();
        int stageFrame;

        public void Build(GameDatabase database)
        {
            db = database;
            root = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = true;
            bg = UIFactory.Img(root, db.uiSolid, new Color(0.01f, 0.012f, 0.03f, 1f));
            bg.sprite = null;
            UIFactory.Stretch(bg.rectTransform);
            shot = UIFactory.Stretch(UIFactory.Rect("Shot", root));
            subtitle = MenuKit.Label(root, "", 30, Theme.Text, new Vector2(0, -400), new Vector2(1600, 60), TextAnchor.MiddleCenter, FontStyle.Normal);
            UIFactory.Shadow(subtitle);
            flash = UIFactory.Img(root, db.uiSolid, new Color(1f, 1f, 1f, 0f));
            flash.sprite = null;
            UIFactory.Stretch(flash.rectTransform);
            gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ helpers
        Image Pic(string sprite, Vector2 pos, Vector2 size, Color c, Transform parent = null)
        {
            var img = MenuKit.Img(parent != null ? parent : shot, sprite, c, pos, size);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        void ClearShot()
        {
            for (int i = shot.childCount - 1; i >= 0; i--) Destroy(shot.GetChild(i).gameObject);
            fx.Clear();
            fxVel.Clear();
            fxLife.Clear();
            shot.anchoredPosition = Vector2.zero;
        }

        void Burst(Vector2 at, Color c, float size, Vector2 vel, float life)
        {
            var img = Pic("glow_soft", at, new Vector2(size, size), c);
            fx.Add(img);
            fxVel.Add(vel);
            fxLife.Add(life);
        }

        void TickFx(float dt)
        {
            for (int i = fx.Count - 1; i >= 0; i--)
            {
                fxLife[i] -= dt;
                var rt = fx[i].rectTransform;
                rt.anchoredPosition += fxVel[i] * dt;
                var c = fx[i].color;
                c.a = Mathf.Clamp01(fxLife[i] * 1.4f) * 0.9f;
                fx[i].color = c;
                rt.localScale *= 1f + dt * 0.8f;
                if (fxLife[i] <= 0f)
                {
                    Destroy(fx[i].gameObject);
                    fx.RemoveAt(i);
                    fxVel.RemoveAt(i);
                    fxLife.RemoveAt(i);
                }
            }
        }

        bool AnyInput()
        {
            if (Time.frameCount == stageFrame) return false;
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;
            var gp = Gamepad.current;
            return gp != null && (gp.buttonSouth.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame || gp.startButton.wasPressedThisFrame);
        }

        bool EscPressed()
        {
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            return kb != null && kb.escapeKey.wasPressedThisFrame || gp != null && gp.startButton.wasPressedThisFrame;
        }

        void Begin(string stage, string line)
        {
            Stage = stage;
            stageFrame = Time.frameCount;
            ClearShot();
            subtitle.text = Loc.T(line);
            subtitle.color = new Color(1f, 1f, 1f, 0f);
        }

        /// <summary>Runs a shot for <paramref name="dur"/> seconds; <paramref name="tick"/> gets the shot time.</summary>
        IEnumerator Run(float dur, System.Action<float, float> tick)
        {
            float t = 0f;
            while (t < dur)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                if (AnyInput()) break;
                tick(t, dt);
                TickFx(dt);
                float a = Mathf.Clamp01((t - 0.6f) / 0.8f) * Mathf.Clamp01((dur - t) / 0.6f);
                subtitle.color = new Color(1f, 1f, 1f, a);
                group.alpha = 1f;
                yield return null;
            }
        }

        IEnumerator Fade(float to, float dur)
        {
            float from = flash.color.a;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                flash.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / dur));
                yield return null;
            }
            flash.color = new Color(0f, 0f, 0f, to);
        }

        // ------------------------------------------------------------------ playback
        public IEnumerator Play(string pilotName)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            group.alpha = 1f;
            flash.color = new Color(0f, 0f, 0f, 1f);
            var gm = GameManager.I;
            gm.Audio.PlayMusic(db.musicEnding != null ? db.musicEnding : db.musicMenu, 0.2f);

            // 1. the fall
            Begin("fall", "The mothership breaks apart over Vesta.");
            Pic("story_nebula", Vector2.zero, new Vector2(2400, 1350), new Color(0.6f, 0.5f, 0.75f, 0.8f));
            var ship = Pic("story_mothership", new Vector2(0, 60), new Vector2(1500, 900), Color.white);
            StartCoroutine(Fade(0f, 0.6f));
            float nextBoom = 0.2f;
            bool broken = false;
            yield return Run(8f, (t, dt) =>
            {
                nextBoom -= dt;
                if (nextBoom <= 0f && t < 5f)
                {
                    nextBoom = Mathf.Lerp(0.35f, 0.08f, t / 5f);
                    var at = new Vector2(Random.Range(-560f, 560f), Random.Range(-200f, 300f));
                    Burst(at, Random.value < 0.5f ? new Color(1f, 0.55f, 0.25f) : new Color(1f, 0.4f, 0.85f), Random.Range(120f, 300f), Vector2.zero, Random.Range(0.5f, 1f));
                    gm.Audio.Play(Random.value < 0.5f ? SfxId.ExplodeMedium : SfxId.ExplodeLarge, 0.5f);
                }
                shot.anchoredPosition = t < 5.2f ? Random.insideUnitCircle * Mathf.Lerp(2f, 16f, t / 5.2f) : Vector2.zero;
                if (!broken && t >= 5f)
                {
                    broken = true;
                    flash.color = new Color(1f, 1f, 1f, 1f);
                    gm.Audio.Play(SfxId.ExplodeBoss);
                    ship.enabled = false;
                    // the wreck: hull fragments spin away from the core
                    string[] parts = { "story_dock_part1", "story_dock_part2", "story_dock_part3" };
                    for (int k = 0; k < 9; k++)
                    {
                        float ang = k / 9f * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                        var p = Pic(parts[k % 3], new Vector2(0, 60), new Vector2(260, 160), new Color(0.6f, 0.45f, 0.7f));
                        fx.Add(p);
                        fxVel.Add(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(160f, 380f));
                        fxLife.Add(6f);
                    }
                    Burst(new Vector2(0, 60), new Color(1f, 0.85f, 0.6f), 900f, Vector2.zero, 2.5f);
                }
                if (broken) flash.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(flash.color.a, 0f, dt * 0.9f));
            });
            flash.color = new Color(0f, 0f, 0f, 0f);

            // 2. the scatter
            Begin("scatter", "Without its heart the Kryth fleet scatters into the dark.");
            Pic("story_nebula", Vector2.zero, new Vector2(2400, 1350), new Color(0.75f, 0.55f, 0.5f, 0.7f));
            var earth = Pic("story_earth_burning", new Vector2(-380, -260), new Vector2(900, 900), Color.white);
            var raiders = new List<Image>();
            for (int k = 0; k < 9; k++)
                raiders.Add(Pic("story_raider", new Vector2(Random.Range(-700f, 300f), Random.Range(-350f, 250f)), new Vector2(90, 90), Color.white));
            yield return Run(7f, (t, dt) =>
            {
                earth.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 1.5f);
                for (int k = 0; k < raiders.Count; k++)
                {
                    var rt = raiders[k].rectTransform;
                    rt.anchoredPosition += new Vector2(260f + k * 18f, 140f + k * 6f) * dt;
                    rt.localRotation = Quaternion.Euler(0f, 0f, -60f);
                    rt.localScale = Vector3.one * Mathf.Max(0.2f, 1f - t * 0.1f);
                }
            });

            // 3. HAVEN
            Begin("haven", "HAVEN lives. The last city of mankind held.");
            Pic("story_nebula", Vector2.zero, new Vector2(2400, 1350), new Color(0.5f, 0.65f, 0.9f, 0.7f));
            var vesta = Pic("story_vesta", new Vector2(0, -120), new Vector2(1100, 1100), Color.white);
            float nextFirework = 0f;
            yield return Run(7f, (t, dt) =>
            {
                vesta.rectTransform.localScale = Vector3.one * (1f + t * 0.015f);
                nextFirework -= dt;
                if (nextFirework <= 0f)
                {
                    nextFirework = Random.Range(0.25f, 0.6f);
                    var at = new Vector2(Random.Range(-420f, 420f), Random.Range(80f, 380f));
                    var c = Color.HSVToRGB(Random.value, 0.6f, 1f);
                    for (int k = 0; k < 10; k++)
                    {
                        float ang = k / 10f * Mathf.PI * 2f;
                        Burst(at, c, 26f, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 160f, 1.1f);
                    }
                    Burst(at, Color.white, 80f, Vector2.zero, 0.4f);
                }
            });

            // 4. home
            Begin("home", "One day we will go home.");
            Pic("story_nebula", Vector2.zero, new Vector2(2400, 1350), new Color(0.55f, 0.6f, 0.85f, 0.6f));
            var burnt = Pic("story_earth_burning", new Vector2(250, 60), new Vector2(820, 820), Color.white);
            var blue = Pic("story_earth", new Vector2(250, 60), new Vector2(820, 820), new Color(1f, 1f, 1f, 0f));
            var ark = Pic("story_ark", new Vector2(-640, -300), new Vector2(90, 180), Color.white);
            yield return Run(7f, (t, dt) =>
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 6.5f);
                blue.color = new Color(1f, 1f, 1f, k * 0.85f);
                burnt.color = new Color(1f, 1f, 1f, 1f - k * 0.5f);
                var rt = ark.rectTransform;
                rt.anchoredPosition = Vector2.Lerp(new Vector2(-640, -300), new Vector2(120, 0), t / 7f);
                rt.localRotation = Quaternion.Euler(0f, 0f, -58f);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, t / 7f);
            });

            // credits
            yield return Credits(pilotName);
            yield return Fade(1f, 0.8f);
            Stage = "";
            gameObject.SetActive(false);
            flash.color = new Color(0f, 0f, 0f, 0f);
        }

        IEnumerator Credits(string pilotName)
        {
            Begin("credits", "");
            Pic("story_nebula", Vector2.zero, new Vector2(2400, 1350), new Color(0.4f, 0.42f, 0.6f, 0.6f));
            Pic("story_earth", new Vector2(0, -760), new Vector2(1400, 1400), new Color(1f, 1f, 1f, 0.35f));
            creditsRoll = UIFactory.Rect("Roll", shot);
            creditsRoll.anchorMin = creditsRoll.anchorMax = new Vector2(0.5f, 0.5f);
            creditsRoll.sizeDelta = new Vector2(1400, 10);
            float y = 0f;
            void Line(string text, int size, Color c, float gapAfter, FontStyle style = FontStyle.Bold)
            {
                var l = MenuKit.Label(creditsRoll, text, size, c, new Vector2(0, -y), new Vector2(1400, size * 1.6f), TextAnchor.MiddleCenter, style);
                UIFactory.Shadow(l);
                y += size * 1.3f + gapAfter;
            }
            void Pair(string role, string name)
            {
                Line(UIFactory.Spaced(Loc.T(role)), 18, Theme.TextDim, 6f);
                Line(name, 30, Theme.Text, 46f, FontStyle.Normal);
            }
            Line("STARFALL", 120, Theme.Text, 4f);
            Line(UIFactory.Spaced("LAST DEFENSE"), 34, Theme.Accent2, 140f);
            Pair("A GAME BY", "Duncan Lohmann");
            Pair("DESIGN · CODE · ART · MUSIC", "Duncan Lohmann");
            Pair("ALL GRAPHICS, SOUNDS AND MUSIC", Loc.T("procedurally generated – created by Duncan Lohmann"));
            Pair("MADE WITH", "Unity  ·  Universal Render Pipeline");
            Pair("GAME TESTING", "Lydi");
            Pair("SPECIAL THANKS", "Lola  ·  Luna");
            Pair("IN LOVING MEMORY", "Ciel  ·  Cheechy");
            y += 60f;
            Line(UIFactory.Spaced(Loc.T("THE CREW OF HAVEN")), 22, Theme.Accent, 18f);
            Line(Loc.T("CMDR. VARGA  ·  HAVEN"), 26, Theme.Text, 10f, FontStyle.Normal);
            Line(Loc.T("DASH  ·  STARFALL 2"), 26, Theme.Text, 10f, FontStyle.Normal);
            Line(Loc.T("DR. OKAFOR  ·  SCIENCE"), 26, Theme.Text, 60f, FontStyle.Normal);
            Line(UIFactory.Spaced(Loc.T("AND YOU, PILOT")), 22, Theme.Accent, 12f);
            Line(string.IsNullOrEmpty(pilotName) ? "STARFALL 1" : pilotName, 54, Theme.Accent2, 200f);
            Line(Loc.T("THANK YOU FOR PLAYING"), 44, Theme.Text, 40f);
            Line(IntroSequence.Copyright, 18, Theme.TextFaint, 0f, FontStyle.Normal);
            float total = y;

            // the roll: from below the screen until the last line sits in the middle
            float start = -620f, end = total - 40f;
            float pos = start;
            var gm = GameManager.I;
            while (pos < end)
            {
                float dt = Time.unscaledDeltaTime;
                if (EscPressed()) break;
                bool fast = Keyboard.current != null && Keyboard.current.anyKey.isPressed || Mouse.current != null && Mouse.current.leftButton.isPressed;
                pos += dt * (fast ? 520f : 62f);
                creditsRoll.anchoredPosition = new Vector2(0f, pos);
                yield return null;
            }
            gm.Audio.Play(SfxId.Highscore);
            var unlock = MenuKit.Label(root, UIFactory.Spaced(Loc.T("ENDLESS MODE UNLOCKED")), 34, Theme.Accent2, new Vector2(0, -330), new Vector2(1400, 50), TextAnchor.MiddleCenter);
            UIFactory.Glow(unlock, Theme.Accent2, 0.6f);
            for (float t = 0f; t < 3.6f && !EscPressed(); t += Time.unscaledDeltaTime) yield return null;
            Destroy(unlock.gameObject);
        }
    }
}
