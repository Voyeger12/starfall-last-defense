using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// Boot intro, played once per launch after Unity's own "Made with Unity" splash:
    ///   1. studio card   – the Starfall Team emblem with a light sweep, "presents", copyright line
    ///   2. health notice – photosensitivity / epilepsy warning (always shown, briefly readable before skipping)
    ///   3. title card    – STARFALL over the live space scene, which then hands over to the main menu
    /// Any key, click or gamepad button skips the current card.
    /// </summary>
    public class IntroSequence : MonoBehaviour
    {
        public const string Copyright = "© 2026 Starfall Team";
        const string SeenKey = "starfall.intro.warning.seen";

        /// <summary>Current card ("studio", "warning", "title") – read by the automated test.</summary>
        public static string Stage { get; private set; } = "";

        GameDatabase db;
        CanvasGroup group;
        Image bg;
        CanvasGroup studio, warning, title;
        RectTransform markRt, sweepRt, nameRt, titleRt;
        Image mark, sweep, progress, warnIcon;
        Text studioName, presents, studioCopy, warnTitle, warnBody, titleText, subtitle, titleCopy;
        int stageFrame;

        public void Build(GameDatabase database)
        {
            db = database;
            var rt = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            bg = UIFactory.Img(rt, db.uiSolid, new Color(0.012f, 0.018f, 0.035f, 1f));
            bg.sprite = null;   // plain quad: the rounded UI sprite would leave the screen corners uncovered
            UIFactory.Stretch(bg.rectTransform);

            // --- studio
            studio = Layer("Studio");
            var s = (RectTransform)studio.transform;
            mark = MenuKit.Img(s, "intro_studio_mark", Color.white, new Vector2(0, 90), new Vector2(340, 340));
            markRt = mark.rectTransform;
            studioName = MenuKit.Label(s, UIFactory.Spaced("STARFALL TEAM"), 40, Theme.Text, new Vector2(0, -122), new Vector2(1000, 56), TextAnchor.MiddleCenter);
            nameRt = studioName.rectTransform;
            sweep = MenuKit.Img(s, "intro_sweep", Theme.A(Theme.Accent, 0.55f), new Vector2(-600, -20), new Vector2(260, 520));
            sweepRt = sweep.rectTransform;
            presents = MenuKit.Label(s, "", 18, Theme.TextDim, new Vector2(0, -176), new Vector2(800, 28), TextAnchor.MiddleCenter, FontStyle.Normal);
            studioCopy = MenuKit.Label(s, Copyright, 15, Theme.TextFaint, new Vector2(0, -470), new Vector2(1000, 24), TextAnchor.MiddleCenter, FontStyle.Normal);

            // --- photosensitivity warning
            warning = Layer("Warning");
            var w = (RectTransform)warning.transform;
            warnIcon = MenuKit.Img(w, "intro_warning", Theme.Accent2, new Vector2(0, 250), new Vector2(110, 110));
            warnTitle = MenuKit.Label(w, "", 34, Theme.Text, new Vector2(0, 150), new Vector2(1400, 50), TextAnchor.MiddleCenter);
            var rule = UIFactory.Img(w, db.uiSolid, Theme.Accent2);
            UIFactory.Place(rule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 112), new Vector2(72, 4));
            warnBody = MenuKit.Label(w, "", 22, Theme.TextDim, new Vector2(0, -80), new Vector2(1120, 360), TextAnchor.UpperCenter, FontStyle.Normal);
            warnBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            warnBody.lineSpacing = 1.15f;
            var track = UIFactory.Img(w, db.uiSolid, Theme.A(Theme.Line, 0.8f));
            UIFactory.Place(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -310), new Vector2(420, 3));
            progress = UIFactory.Img(w, db.uiSolid, Theme.Accent2);
            UIFactory.Place(progress.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-210, -310), new Vector2(0, 3));

            // --- title card
            title = Layer("Title");
            var t = (RectTransform)title.transform;
            titleText = MenuKit.Label(t, "STARFALL", 220, Theme.Text, new Vector2(0, 50), new Vector2(1800, 260), TextAnchor.MiddleCenter);
            UIFactory.Glow(titleText, Theme.Accent, 1f);
            titleRt = titleText.rectTransform;
            subtitle = MenuKit.Label(t, UIFactory.Spaced("LAST DEFENSE"), 44, Theme.Accent2, new Vector2(0, -110), new Vector2(1200, 60), TextAnchor.MiddleCenter);
            titleCopy = MenuKit.Label(t, Copyright, 15, Theme.TextDim, new Vector2(0, -172), new Vector2(1000, 24), TextAnchor.MiddleCenter, FontStyle.Normal);

            gameObject.SetActive(false);
        }

        CanvasGroup Layer(string name)
        {
            var rt = UIFactory.Stretch(UIFactory.Rect(name, transform));
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            return g;
        }

        void ApplyTexts()
        {
            presents.text = UIFactory.Spaced(Loc.T("PRESENTS"));
            warnTitle.text = UIFactory.Spaced(Loc.T("PHOTOSENSITIVITY WARNING"));
            warnBody.text = Loc.T("A very small number of people may experience seizures when exposed to certain visual images, including flashing lights or patterns that appear in video games. Even people with no history of seizures or epilepsy may have an undiagnosed condition.")
                + "\n\n" + Loc.T("Stop playing immediately and consult a doctor if you experience lightheadedness, altered vision, eye or face twitching, jerking or shaking of arms or legs, disorientation, confusion or momentary loss of awareness.")
                + "\n\n" + Loc.T("Screen flashes, camera shake and motion can be reduced at any time under Settings → Accessibility.");
        }

        // ------------------------------------------------------------------ playback
        /// <summary>Studio card and health notice on an opaque background.</summary>
        public IEnumerator PlayFront()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ApplyTexts();
            group.alpha = 1f;
            bg.color = new Color(bg.color.r, bg.color.g, bg.color.b, 1f);
            yield return null;
            yield return StudioCard();
            yield return WarningCard();
        }

        /// <summary>Title over the live scene; <paramref name="handOver"/> opens the menu while the title fades.</summary>
        public IEnumerator PlayTitle(Action handOver)
        {
            Begin("title");
            var gm = GameManager.I;
            gm.Audio.Play(SfxId.WaveStart, 0.6f, 0.8f);
            float t = 0f;
            bool skipped = false;
            while (t < 2.6f)
            {
                t += Time.unscaledDeltaTime;
                // the black curtain lifts and reveals the colony; the wordmark settles in from wide tracking
                float reveal = MenuKit.Ease(Mathf.Clamp01(t / 1.3f));
                SetBgAlpha(1f - reveal);
                float k = MenuKit.Ease(Mathf.Clamp01((t - 0.2f) / 0.9f));
                title.alpha = k;
                titleRt.localScale = new Vector3(Mathf.Lerp(1.22f, 1f, k), 1f, 1f);
                subtitle.color = Theme.A(Theme.Accent2, MenuKit.Ease(Mathf.Clamp01((t - 0.8f) / 0.6f)));
                if (t > 0.5f && AnyInput()) { skipped = true; break; }
                yield return null;
            }
            SetBgAlpha(0f);
            handOver?.Invoke();
            transform.SetAsLastSibling();
            yield return FadeLayer(title, skipped ? 0.25f : 0.6f);
            End();
        }

        IEnumerator StudioCard()
        {
            Begin("studio");
            var gm = GameManager.I;
            gm.Audio.Play(SfxId.ShieldUp, 0.55f, 0.8f);
            float t = 0f;
            const float hold = 3.0f;
            studio.alpha = 1f;
            while (t < hold)
            {
                t += Time.unscaledDeltaTime;
                float k = MenuKit.Ease(Mathf.Clamp01(t / 0.9f));
                MenuKit.SetAlpha(mark, k);
                markRt.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, k);
                float n = MenuKit.Ease(Mathf.Clamp01((t - 0.35f) / 0.8f));
                studioName.color = Theme.A(Theme.Text, n);
                nameRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-140f, -122f, n));
                presents.color = Theme.A(Theme.TextDim, MenuKit.Ease(Mathf.Clamp01((t - 1.0f) / 0.6f)));
                studioCopy.color = Theme.A(Theme.TextFaint, Mathf.Clamp01((t - 1.2f) / 0.6f));
                // a light band passes once over emblem and name
                float sw = Mathf.Clamp01((t - 0.6f) / 1.1f);
                sweepRt.anchoredPosition = new Vector2(Mathf.Lerp(-560f, 560f, sw), -20f);
                MenuKit.SetAlpha(sweep, Mathf.Sin(sw * Mathf.PI) * 0.5f * MenuKit.Motion);
                if (t > 0.4f && AnyInput()) break;
                yield return null;
            }
            yield return FadeLayer(studio, t >= hold ? 0.6f : 0.25f);
            yield return new WaitForSecondsRealtime(0.2f);
        }

        IEnumerator WarningCard()
        {
            Begin("warning");
            // the notice stays up long enough to be read; on later launches it can be skipped sooner
            bool seen = PlayerPrefs.GetInt(SeenKey, 0) == 1;
            float min = seen ? 1.0f : 3.0f, max = 9f;
            float t = 0f;
            while (t < max)
            {
                t += Time.unscaledDeltaTime;
                warning.alpha = MenuKit.Ease(Mathf.Clamp01(t / 0.5f));
                progress.rectTransform.sizeDelta = new Vector2(420f * Mathf.Clamp01(t / max), 3f);
                progress.color = t >= min ? Theme.Accent2 : Theme.A(Theme.Accent2, 0.45f);
                if (t >= min && AnyInput()) break;
                yield return null;
            }
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            yield return FadeLayer(warning, 0.45f);
            yield return new WaitForSecondsRealtime(0.15f);
        }

        IEnumerator FadeLayer(CanvasGroup g, float duration)
        {
            float a0 = g.alpha, t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                g.alpha = Mathf.Lerp(a0, 0f, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            g.alpha = 0f;
        }

        void Begin(string stage)
        {
            Stage = stage;
            stageFrame = Time.frameCount;
        }

        void End()
        {
            Stage = "";
            gameObject.SetActive(false);
        }

        void SetBgAlpha(float a) => bg.color = new Color(bg.color.r, bg.color.g, bg.color.b, a);

        bool AnyInput()
        {
            if (Time.frameCount == stageFrame) return false;
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;
            var gp = Gamepad.current;
            return gp != null && (gp.buttonSouth.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame || gp.startButton.wasPressedThisFrame
                || gp.buttonNorth.wasPressedThisFrame || gp.buttonWest.wasPressedThisFrame);
        }
    }
}
