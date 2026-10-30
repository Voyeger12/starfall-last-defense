using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// Builds and runs the whole interface. This part holds the canvas, overlays, banners, popups and
    /// shared widget builders; the individual screens live in UIManager.Screens.cs.
    /// Resolution independent via CanvasScaler; every text is localised through <see cref="Loc"/>.
    /// </summary>
    public partial class UIManager : MonoBehaviour
    {
        GameDatabase db;
        RectTransform root, hudRoot, popupRoot, bannerRoot, screenRoot;
        CanvasGroup hudGroup;
        HUD hud;
        Image flashImage, fadeImage;
        float flashAlpha, flashDecay;
        Color flashColor;
        CanvasScaler scaler;
        int lastW, lastH;
        readonly List<Action> refreshers = new List<Action>();

        // banners
        CanvasGroup waveBanner, clearBanner, warningBanner;
        Text waveNumber, waveTitleText, waveSubtitle, clearBonus, warningText, announceText;
        GameObject clearPerfect;
        Image warningBand;
        Coroutine waveCo, clearCo, warningCo, announceCo;

        // popups
        class Popup { public Text text; public float age, life; public Vector2 start; public bool big; }
        readonly List<Popup> popups = new List<Popup>();
        int popupNext;

        // tutorial hints and achievement toasts
        CanvasGroup hintGroup, toastGroup;
        Text hintTitle, hintBody, toastName, toastReward;
        readonly Queue<KeyValuePair<string, string>> hintQueue = new Queue<KeyValuePair<string, string>>();
        readonly Queue<AchievementDef> toastQueue = new Queue<AchievementDef>();
        float hintTimer, toastTimer;

        public void Init(GameDatabase database)
        {
            db = database;
            UIFactory.InitFonts(db.fontRegular, db.fontSemiBold, db.fontBold);
            MenuKit.Init(db);
            EnsureEventSystem();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.layer = 5;
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.6f;
            canvasGo.AddComponent<GraphicRaycaster>();
            root = (RectTransform)canvasGo.transform;

            hudRoot = UIFactory.Stretch(UIFactory.Rect("HUDRoot", root));
            hudGroup = hudRoot.gameObject.AddComponent<CanvasGroup>();
            hudGroup.blocksRaycasts = false;
            hud = hudRoot.gameObject.AddComponent<HUD>();
            hud.Build(db, hudRoot);
            hudRoot.gameObject.SetActive(false);

            popupRoot = UIFactory.Stretch(UIFactory.Rect("Popups", root));
            bannerRoot = UIFactory.Stretch(UIFactory.Rect("Banners", root));
            screenRoot = UIFactory.Stretch(UIFactory.Rect("Screens", root));


            flashImage = UIFactory.Img(root, db.uiSolid, new Color(1, 1, 1, 0));
            UIFactory.Stretch(flashImage.rectTransform);
            fadeImage = UIFactory.Img(root, db.uiSolid, Color.black);
            fadeImage.sprite = null;   // full-screen quad without the rounded corners of the UI sprite
            UIFactory.Stretch(fadeImage.rectTransform);
            fadeImage.raycastTarget = true;
            Intro = UIFactory.Stretch(UIFactory.Rect("Intro", root)).gameObject.AddComponent<IntroSequence>();
            Intro.Build(db);

            BuildBanners();
            BuildPopups();
            BuildHintsAndToasts();
            BuildScreens();

            Loc.Changed += RefreshAll;
        }

        void OnDestroy() => Loc.Changed -= RefreshAll;

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        void RefreshAll()
        {
            foreach (var r in refreshers) r();
        }

        // ------------------------------------------------------------------ widget builders
        MenuScreen NewScreen(string name, bool dim)
        {
            var rt = UIFactory.Stretch(UIFactory.Rect(name, screenRoot));
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            if (dim)
            {
                var d = UIFactory.Img(rt, db.uiSolid, Theme.A(Theme.Bg, 0.82f));
                UIFactory.Stretch(d.rectTransform);
                d.raycastTarget = true;
            }
            var content = UIFactory.Stretch(UIFactory.Rect("Content", rt));
            var s = rt.gameObject.AddComponent<MenuScreen>();
            s.group = group;
            s.content = content;
            rt.gameObject.SetActive(false);
            return s;
        }

        Image FocusBar(RectTransform rt)
        {
            var bar = UIFactory.Img(rt, db.uiSolid, Color.clear);
            UIFactory.Place(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(4f, 0f));
            bar.rectTransform.anchorMin = new Vector2(0f, 0f);
            bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            bar.rectTransform.sizeDelta = new Vector2(4f, 0f);
            bar.rectTransform.anchoredPosition = new Vector2(2f, 0f);
            return bar;
        }

        /// <summary>Menu button: flat plate, focus = brighter plate + accent bar; primary = filled accent.</summary>
        NeonButton AddButton(MenuScreen s, string key, Vector2 pos, Action onClick, float width = 520f, bool primary = false, bool leftAligned = false)
        {
            var rt = UIFactory.Place(UIFactory.Rect(key, s.content), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(width, primary ? 66 : 58));
            var bg = UIFactory.Img(rt, db.uiSolid, Theme.Surface);
            UIFactory.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            var label = UIFactory.LocText(rt, key, primary ? 28 : 25, Theme.Text, leftAligned ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, false);
            UIFactory.Stretch(label.rectTransform);
            if (leftAligned) label.rectTransform.offsetMin = new Vector2(30f, 0f);
            var b = rt.gameObject.AddComponent<NeonButton>();
            b.bg = bg;
            b.label = label;
            b.primary = primary;
            b.focusBar = FocusBar(rt);
            b.onClick = onClick;
            b.owner = s;
            b.index = s.items.Count;
            s.items.Add(b);
            return b;
        }

        /// <summary>Settings-style row: label left, value (or pips) right. Left/right adjust, Enter clicks.</summary>
        NeonButton AddOption(MenuScreen s, string key, Vector2 pos, Func<string> value, Func<int> pipValue, Action<int> adjust, Action click = null)
        {
            var rt = UIFactory.Place(UIFactory.Rect(key, s.content), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(880, 56));
            var bg = UIFactory.Img(rt, db.uiSolid, Theme.Surface);
            UIFactory.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            var label = UIFactory.LocText(rt, key, 23, Theme.Text, TextAnchor.MiddleLeft, true);
            UIFactory.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34, 0), new Vector2(430, 50));
            Text[] arrows;
            if (adjust != null)
            {
                var aL = UIFactory.Label(rt, "<", 28, UIFactory.Cyan, TextAnchor.MiddleCenter);
                UIFactory.Place(aL.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(60, 0), new Vector2(40, 50));
                var aR = UIFactory.Label(rt, ">", 28, UIFactory.Cyan, TextAnchor.MiddleCenter);
                UIFactory.Place(aR.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400, 0), new Vector2(40, 50));
                arrows = new[] { aL, aR };
            }
            else
            {
                var aR = UIFactory.Label(rt, ">", 26, UIFactory.Cyan, TextAnchor.MiddleCenter);
                UIFactory.Place(aR.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400, 0), new Vector2(40, 50));
                arrows = new[] { aR };
            }
            var val = UIFactory.Label(rt, "", 23, Color.white, TextAnchor.MiddleCenter);
            UIFactory.Place(val.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(230, 0), new Vector2(300, 50));
            Image[] pips = null;
            if (pipValue != null)
            {
                pips = new Image[10];
                for (int i = 0; i < 10; i++)
                {
                    pips[i] = UIFactory.Img(rt, db.uiSolid, Color.white);
                    UIFactory.Place(pips[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(113 + i * 26, 0), new Vector2(18, 26));
                }
            }
            var b = rt.gameObject.AddComponent<NeonButton>();
            b.bg = bg;
            b.label = label;
            b.value = val;
            b.arrows = arrows;
            b.pips = pips;
            b.focusBar = FocusBar(rt);
            b.owner = s;
            b.index = s.items.Count;
            b.onClick = click;
            Action refresh = () =>
            {
                val.text = pipValue != null || value == null ? "" : value();
                if (pips != null)
                {
                    int v = pipValue();
                    for (int i = 0; i < pips.Length; i++) pips[i].color = i < v ? Theme.Accent : Theme.Line;
                }
            };
            if (adjust != null)
            {
                b.onAdjust = d =>
                {
                    adjust(d);
                    SaveSystem.SaveSettings();
                    RefreshAll();
                };
            }
            refreshers.Add(refresh);
            s.items.Add(b);
            return b;
        }

        Text Title(MenuScreen s, string key, float y, int size, Color glow)
        {
            var t = UIFactory.LocText(s.content, key, size, Theme.Text, TextAnchor.MiddleCenter, false);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(1700, size * 1.4f));
            UIFactory.Glow(t, glow);
            return t;
        }

        Image Decor(Transform parent, float y, float width, Color c)
        {
            if (width < 1500f)
            {
                var mark = UIFactory.Img(parent, db.uiSolid, Theme.A(c, 0.9f));
                UIFactory.Place(mark.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(72, 3));
                return mark;
            }
            var line = UIFactory.Img(parent, db.uiFade, c);
            UIFactory.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(width, 3));
            return line;
        }

        // ------------------------------------------------------------------ banners
        void BuildBanners()
        {
            waveBanner = Group("WaveBanner");
            var band = UIFactory.Img(waveBanner.transform, db.uiFade, new Color(0.1f, 0.3f, 0.6f, 0.35f));
            UIFactory.Place(band.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(2200, 260));
            waveNumber = UIFactory.Label(waveBanner.transform, "", 120, Color.white, TextAnchor.MiddleCenter);
            UIFactory.Place(waveNumber.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(1600, 150));
            UIFactory.Glow(waveNumber, UIFactory.Cyan, 1.2f);
            waveTitleText = UIFactory.Label(waveBanner.transform, "", 40, UIFactory.Cyan, TextAnchor.MiddleCenter);
            UIFactory.Place(waveTitleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(1600, 60));
            UIFactory.Shadow(waveTitleText);
            waveSubtitle = UIFactory.Label(waveBanner.transform, "", 24, UIFactory.Magenta, TextAnchor.MiddleCenter);
            UIFactory.Place(waveSubtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -56), new Vector2(1600, 40));
            UIFactory.Shadow(waveSubtitle);
            Decor(waveBanner.transform, -90, 900, new Color(0.4f, 0.9f, 1f, 0.8f));

            clearBanner = Group("ClearBanner");
            var clearTitle = UIFactory.LocText(clearBanner.transform, "WAVE CLEAR", 72, Color.white, TextAnchor.MiddleCenter, true);
            UIFactory.Place(clearTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1600, 100));
            UIFactory.Glow(clearTitle, new Color(0.4f, 1f, 0.7f));
            clearBonus = UIFactory.Label(clearBanner.transform, "", 36, new Color(1f, 0.85f, 0.5f), TextAnchor.MiddleCenter);
            UIFactory.Place(clearBonus.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1600, 50));
            UIFactory.Shadow(clearBonus);
            var perfect = UIFactory.LocText(clearBanner.transform, "PERFECT  —  NO DAMAGE  x3", 26, UIFactory.Cyan, TextAnchor.MiddleCenter, true);
            UIFactory.Place(perfect.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1600, 40));
            UIFactory.Shadow(perfect);
            clearPerfect = perfect.gameObject;

            warningBanner = Group("Warning");
            warningBand = UIFactory.Img(warningBanner.transform, db.uiFade, new Color(1f, 0.1f, 0.2f, 0.45f));
            UIFactory.Place(warningBand.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(2400, 230));
            Decor(warningBanner.transform, 150, 1800, new Color(1f, 0.3f, 0.35f, 1f));
            Decor(warningBanner.transform, -70, 1800, new Color(1f, 0.3f, 0.35f, 1f));
            warningText = UIFactory.LocText(warningBanner.transform, "WARNING", 120, Color.white, TextAnchor.MiddleCenter, true);
            UIFactory.Place(warningText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1800, 150));
            UIFactory.Glow(warningText, new Color(1f, 0.2f, 0.3f), 1.4f);
            var warningSub = UIFactory.LocText(warningBanner.transform, "MASSIVE ENERGY SIGNATURE DETECTED", 28, new Color(1f, 0.7f, 0.7f), TextAnchor.MiddleCenter);
            UIFactory.Place(warningSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(1600, 40));

            announceText = UIFactory.Label(bannerRoot, "", 44, Color.white, TextAnchor.MiddleCenter);
            UIFactory.Place(announceText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(1600, 70));
            UIFactory.Glow(announceText, Color.white, 0.6f);
            announceText.gameObject.SetActive(false);
        }

        CanvasGroup Group(string name)
        {
            var rt = UIFactory.Stretch(UIFactory.Rect(name, bannerRoot));
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            g.blocksRaycasts = false;
            rt.gameObject.SetActive(false);
            return g;
        }

        void BuildPopups()
        {
            for (int i = 0; i < 64; i++)
            {
                var t = UIFactory.Label(popupRoot, "", 26, Color.white, TextAnchor.MiddleCenter);
                UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 50));
                UIFactory.Shadow(t);
                t.gameObject.SetActive(false);
                popups.Add(new Popup { text = t });
            }
        }

        void HideBanners()
        {
            foreach (var g in new[] { waveBanner, clearBanner, warningBanner })
            {
                g.alpha = 0f;
                g.gameObject.SetActive(false);
            }
            if (waveCo != null) StopCoroutine(waveCo);
            if (clearCo != null) StopCoroutine(clearCo);
            if (warningCo != null) StopCoroutine(warningCo);
            if (announceCo != null) StopCoroutine(announceCo);
            announceText.gameObject.SetActive(false);
            foreach (var p in popups) p.text.gameObject.SetActive(false);
        }

        public void WaveBanner(int number, string title, string subtitle)
        {
            waveNumber.text = Loc.T("WAVE") + " " + number.ToString("00");
            waveTitleText.text = UIFactory.Spaced(title);
            waveSubtitle.text = subtitle;
            if (waveCo != null) StopCoroutine(waveCo);
            waveCo = StartCoroutine(BannerRoutine(waveBanner, 2.6f, true));
        }

        public void WaveCleared(int number, int bonus, bool perfect)
        {
            clearBonus.text = Loc.T("BONUS") + "  +" + bonus.ToString("N0");
            clearPerfect.SetActive(perfect);
            if (clearCo != null) StopCoroutine(clearCo);
            clearCo = StartCoroutine(BannerRoutine(clearBanner, 2.2f, false));
        }

        public void BossWarning()
        {
            if (warningCo != null) StopCoroutine(warningCo);
            warningCo = StartCoroutine(WarningRoutine());
        }

        IEnumerator BannerRoutine(CanvasGroup g, float duration, bool scaleIn)
        {
            g.gameObject.SetActive(true);
            var rt = (RectTransform)g.transform;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                g.alpha = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((duration - t) / 0.45f);
                float s = scaleIn ? Mathf.Lerp(1.25f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.35f), 3f)) : 1f;
                rt.localScale = new Vector3(s, s, 1f);
                rt.anchoredPosition = new Vector2(0f, scaleIn ? 0f : Mathf.Lerp(-30f, 0f, Mathf.Clamp01(t / 0.3f)));
                yield return null;
            }
            g.alpha = 0f;
            g.gameObject.SetActive(false);
        }

        IEnumerator WarningRoutine()
        {
            var g = warningBanner;
            g.gameObject.SetActive(true);
            float t = 0f;
            const float dur = 3.4f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                g.alpha = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((dur - t) / 0.4f);
                bool blink = Mathf.Repeat(t * 2.5f, 1f) < 0.6f;
                warningText.color = blink ? Color.white : new Color(1f, 0.4f, 0.45f);
                warningBand.color = new Color(1f, 0.1f, 0.2f, 0.25f + 0.25f * Mathf.Abs(Mathf.Sin(t * 5f)));
                ((RectTransform)g.transform).localScale = new Vector3(1f, Mathf.Lerp(0f, 1f, Mathf.Clamp01(t / 0.25f)), 1f);
                yield return null;
            }
            g.alpha = 0f;
            g.gameObject.SetActive(false);
        }

        /// <summary>Short centred message. Pass already localised text.</summary>
        public void Announce(string text, Color color, float duration)
        {
            if (announceCo != null) StopCoroutine(announceCo);
            announceCo = StartCoroutine(AnnounceRoutine(text, color, duration));
        }

        IEnumerator AnnounceRoutine(string text, Color color, float duration)
        {
            announceText.gameObject.SetActive(true);
            announceText.text = text;
            var rt = announceText.rectTransform;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float pop = 1f + 0.35f * Mathf.Exp(-t * 12f);
                rt.localScale = new Vector3(pop, pop, 1f);
                Color c = color;
                c.a = Mathf.Clamp01((duration - t) / 0.35f);
                announceText.color = c;
                yield return null;
            }
            announceText.gameObject.SetActive(false);
        }

        public void ComboBurst(int multiplier)
        {
            hud.PunchCombo();
            if (multiplier >= 3) Announce(Loc.F("x{0} MULTIPLIER", multiplier), multiplier >= 6 ? UIFactory.Magenta : new Color(1f, 0.8f, 0.3f), 0.9f);
        }

        public void ShowBossBar(string name, float threshold, bool ally = false) => hud.ShowBoss(name, threshold, ally);
        public void HideBossBar() { if (hud != null) hud.HideBoss(); }
        public void UpdateBossBar(float v, int phase) => hud.SetBossHealth(v, phase);

        // ------------------------------------------------------------------ popups & flashes
        public void ScorePopup(Vector2 world, int amount, Color color, bool big)
        {
            ScorePopupText(world, "+" + amount.ToString("N0"), Color.Lerp(color, Color.white, 0.45f), big);
        }

        /// <summary>Small floating damage number (optional, see DamageNumbers).</summary>
        public void DamagePopup(Vector2 world, string text, Color color, bool crit)
        {
            ScorePopupText(world, text, color, false);
            var p = popups[(popupNext - 1 + popups.Count) % popups.Count];
            p.text.fontSize = crit ? 26 : 19;
            p.life = crit ? 0.75f : 0.55f;
        }

        // ------------------------------------------------------------------ hints & toasts
        void BuildHintsAndToasts()
        {
            var h = UIFactory.Place(UIFactory.Rect("Hint", root), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -232), new Vector2(860, 104));
            hintGroup = h.gameObject.AddComponent<CanvasGroup>();
            hintGroup.blocksRaycasts = false;
            MenuKit.Img(h, "frame_solid", Theme.A(Theme.Bg2, 0.94f), Vector2.zero, new Vector2(860, 104), true);
            MenuKit.Img(h, "frame_card_line", Theme.Line, Vector2.zero, new Vector2(860, 104), true);
            var bar = UIFactory.Img(h, db.uiSolid, Theme.Accent);
            UIFactory.Place(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2, 0), new Vector2(4, 104));
            hintTitle = UIFactory.Label(h, "", 16, Theme.Accent, TextAnchor.UpperLeft);
            UIFactory.Place(hintTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30, -14), new Vector2(800, 24));
            hintBody = UIFactory.Label(h, "", 21, Theme.Text, TextAnchor.UpperLeft, FontStyle.Normal);
            hintBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.Place(hintBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30, -40), new Vector2(800, 60));
            hintGroup.alpha = 0f;

            var t = UIFactory.Place(UIFactory.Rect("Toast", root), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40, -190), new Vector2(440, 100));
            toastGroup = t.gameObject.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            MenuKit.Img(t, "frame_solid", Theme.A(Theme.Bg2, 0.96f), Vector2.zero, new Vector2(440, 100), true);
            MenuKit.Img(t, "frame_card_line", Theme.A(Theme.Accent2, 0.7f), Vector2.zero, new Vector2(440, 100), true);
            var tb = UIFactory.Img(t, db.uiSolid, Theme.Accent2);
            UIFactory.Place(tb.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2, 0), new Vector2(4, 100));
            var cap = UIFactory.LocText(t, "ACHIEVEMENT UNLOCKED", 15, Theme.Accent2, TextAnchor.UpperLeft, true);
            UIFactory.Place(cap.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26, -12), new Vector2(400, 22));
            toastName = UIFactory.Label(t, "", 24, Theme.Text, TextAnchor.UpperLeft);
            UIFactory.Place(toastName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26, -34), new Vector2(400, 32));
            toastReward = UIFactory.Label(t, "", 16, Theme.TextDim, TextAnchor.UpperLeft, FontStyle.Normal);
            UIFactory.Place(toastReward.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26, -68), new Vector2(400, 24));
            toastGroup.alpha = 0f;
            Achievements.Unlocked += a => toastQueue.Enqueue(a);
        }

        public void ShowHint(string title, string text)
        {
            foreach (var q in hintQueue) if (q.Value == text) return;
            hintQueue.Enqueue(new KeyValuePair<string, string>(title, text));
        }

        void UpdateHintsAndToasts(float dt)
        {
            if (hintTimer <= 0f && hintQueue.Count > 0)
            {
                var h = hintQueue.Dequeue();
                hintTitle.text = UIFactory.Spaced(h.Key);
                hintBody.text = h.Value;
                hintTimer = 7f;
                GameManager.I.Audio.Play(SfxId.UiMove, 0.6f, 1.3f);
            }
            if (hintTimer > 0f) hintTimer -= dt;
            float ha = hintTimer > 0f ? Mathf.Clamp01(Mathf.Min(7f - hintTimer, hintTimer) * 3f) : 0f;
            hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, ha, dt * 6f);
            hintGroup.transform.localScale = Vector3.one * (0.97f + 0.03f * hintGroup.alpha);

            if (toastTimer <= 0f && toastQueue.Count > 0)
            {
                var a = toastQueue.Dequeue();
                toastName.text = a.Name;
                if (a.hasReward)
                {
                    var card = db.upgrades.Find(u => u != null && u.id == a.reward);
                    toastReward.text = Loc.T("NEW CARD") + ": " + (card != null ? card.Name : a.reward.ToString());
                }
                else toastReward.text = a.Description;
                toastTimer = 4.5f;
                GameManager.I.Audio.Play(SfxId.Highscore, 0.6f, 1.2f);
            }
            if (toastTimer > 0f) toastTimer -= dt;
            float ta = toastTimer > 0f ? Mathf.Clamp01(Mathf.Min(4.5f - toastTimer, toastTimer) * 3f) : 0f;
            toastGroup.alpha = ta;
            ((RectTransform)toastGroup.transform).anchoredPosition = new Vector2(-40f + (1f - ta) * 60f, -190f);
        }

        public void ScorePopupText(Vector2 world, string text, Color color, bool big)
        {
            var cam = GameManager.I.MainCamera;
            Vector2 screen = cam.WorldToScreenPoint(world);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(popupRoot, screen, null, out var local)) return;
            var p = popups[popupNext];
            popupNext = (popupNext + 1) % popups.Count;
            p.text.gameObject.SetActive(true);
            p.text.text = text;
            p.text.color = color;
            p.text.fontSize = big ? 38 : 26;
            p.start = local;
            p.age = 0f;
            p.life = big ? 1.3f : 0.8f;
            p.big = big;
        }

        public void FlashScreen(Color color, float alpha, float duration)
        {
            if (!SaveSystem.Settings.flashes) alpha *= 0.25f;
            if (alpha < flashAlpha) return;
            flashColor = color;
            flashAlpha = alpha;
            flashDecay = alpha / Mathf.Max(0.05f, duration);
        }

        public IntroSequence Intro { get; private set; }

        /// <summary>Sets the black curtain without animation (the boot intro lifts it itself).</summary>
        public void SetFade(float alpha)
        {
            fadeImage.color = new Color(0f, 0f, 0.01f, alpha);
            fadeImage.raycastTarget = alpha > 0.5f;
        }

        public IEnumerator Fade(float target, float duration)
        {
            float start = fadeImage.color.a;
            fadeImage.raycastTarget = true;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
                fadeImage.color = new Color(0f, 0f, 0.01f, Mathf.Lerp(start, target, k));
                yield return null;
            }
            fadeImage.color = new Color(0f, 0f, 0.01f, target);
            fadeImage.raycastTarget = target > 0.5f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Screen.width != lastW || Screen.height != lastH)
            {
                // wide screens fit by height, narrow screens by width, so layouts never overflow
                lastW = Screen.width;
                lastH = Screen.height;
                scaler.matchWidthOrHeight = (float)lastW / Mathf.Max(1, lastH) >= 16f / 9f ? 1f : 0f;
            }
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, flashDecay * dt);
            DamageNumbers.Tick(dt, this);
            UpdateHintsAndToasts(dt);
            flashImage.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha);

            foreach (var p in popups)
            {
                if (!p.text.gameObject.activeSelf) continue;
                p.age += Time.deltaTime > 0f ? dt : 0f;
                float k = p.age / p.life;
                if (k >= 1f)
                {
                    p.text.gameObject.SetActive(false);
                    continue;
                }
                float rise = (1f - Mathf.Pow(1f - k, 2f)) * (p.big ? 90f : 60f);
                p.text.rectTransform.anchoredPosition = p.start + new Vector2(0f, rise);
                float s = 1f + 0.4f * Mathf.Exp(-p.age * 14f);
                p.text.rectTransform.localScale = new Vector3(s, s, 1f);
                var c = p.text.color;
                c.a = Mathf.Clamp01((1f - k) * 3f);
                p.text.color = c;
            }
            UpdateScreens();
        }
    }
}
