using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// Shared design system of the Fleet Ops menus (Hangar + Supply): palette, sprites, motion settings
    /// and small builder helpers. Views only compose these pieces; they never talk to game logic directly
    /// except through the existing Progression / SaveSystem / GameManager APIs.
    /// </summary>
    public static class MenuKit
    {
        // ---- palette ----------------------------------------------------------------
        public static readonly Color Ink = Theme.A(Theme.Bg2, 0.9f);
        public static readonly Color Steel = Theme.TextDim;
        public static readonly Color Text = Theme.Text;
        public static readonly Color Muted = Theme.TextFaint;
        public static readonly Color Cyan = Theme.Accent;
        public static readonly Color Amber = Theme.Accent2;
        public static readonly Color Good = Theme.Success;
        public static readonly Color Bad = Theme.Danger;
        public static readonly Color Gold = Theme.Accent2;

        static GameDatabase db;
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        public static void Init(GameDatabase database)
        {
            db = database;
            sprites.Clear();
            if (db.menuSprites != null)
                foreach (var s in db.menuSprites)
                    if (s != null) sprites[s.name] = s;
        }

        public static Sprite S(string name) => name != null && sprites.TryGetValue(name, out var s) ? s : null;

        // ---- motion -----------------------------------------------------------------
        /// <summary>1 for full animation, small value when the player prefers reduced motion.</summary>
        public static float Motion => ReducedMotion ? 0.1f : 1f;

        public static bool ReducedMotion
        {
            get
            {
                int v = SaveSystem.Settings.reducedMotion;
                return v < 0 ? SystemPrefersReducedMotion() : v == 1;
            }
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SystemParametersInfo(uint action, uint param, ref bool value, uint winIni);
#endif
        static int systemReduced = -1;

        /// <summary>Windows "Show animations in Windows" setting (SPI_GETCLIENTAREAANIMATION).</summary>
        public static bool SystemPrefersReducedMotion()
        {
            if (systemReduced >= 0) return systemReduced == 1;
            systemReduced = 0;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try
            {
                bool anim = true;
                if (SystemParametersInfo(0x1042, 0, ref anim, 0)) systemReduced = anim ? 0 : 1;
            }
            catch (Exception) { systemReduced = 0; }
#endif
            return systemReduced == 1;
        }

        public static float Ease(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);

        // ---- builders -----------------------------------------------------------------
        public static Image Img(Transform parent, string sprite, Color color, Vector2 pos, Vector2 size, bool sliced = false, string name = null)
        {
            var sp = S(sprite);
            // sprites that define 9-slice borders are always drawn sliced so they keep their shape
            if (sp != null && sp.border != Vector4.zero) sliced = true;
            var img = UIFactory.Img(parent, sp, color, sliced);
            img.name = name ?? sprite ?? "Image";
            if (sliced) img.pixelsPerUnitMultiplier = 1f;
            UIFactory.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Bold)
        {
            var t = UIFactory.Label(parent, text, size, color, align, style);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
            return t;
        }

        public static Text LocLabel(Transform parent, string key, int size, Color color, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleLeft, bool spaced = false)
        {
            var t = UIFactory.LocText(parent, key, size, color, align, spaced);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
            return t;
        }

        public static RectTransform Group(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            return UIFactory.Place(UIFactory.Rect(name, parent), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        }

        /// <summary>Tech panel: translucent body + bright chamfered border with corner brackets.</summary>
        public static Image Panel(Transform parent, Vector2 pos, Vector2 size, Color border)
        {
            // calm surface: opaque plate + hairline border (the border colour argument is ignored on purpose:
            // containers never glow, only focus does)
            Img(parent, "frame_solid", Theme.A(Theme.Bg2, 0.94f), pos, size, true, "Backing");
            var p = Img(parent, "frame_card_line", Theme.A(Theme.Line, 1f), pos, size, true, "Panel");
            return p;
        }

        /// <summary>Section header: small accent bar + spaced caption + hairline.</summary>
        public static Text Header(Transform parent, string key, Vector2 pos, float width, Color accent)
        {
            Img(parent, "seg", accent, pos + new Vector2(8, 0), new Vector2(12, 22));
            var t = LocLabel(parent, key, 20, accent, pos + new Vector2(width * 0.5f + 26, 0), new Vector2(width, 30), TextAnchor.MiddleLeft, true);
            var line = UIFactory.Img(parent, db.uiFade, new Color(accent.r, accent.g, accent.b, 0.35f));
            UIFactory.Place(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), pos + new Vector2(26, -20), new Vector2(width, 2));
            return t;
        }

        /// <summary>Keyboard hint: keycap with a short key name.</summary>
        public static RectTransform KeyCap(Transform parent, string key, Vector2 pos, Color color)
        {
            float w = Mathf.Max(44, 18 + key.Length * 13);
            var g = Group(parent, "Key_" + key, pos, new Vector2(w, 40));
            var cap = UIFactory.Img(g, S("keycap"), new Color(color.r, color.g, color.b, 0.8f), true);
            cap.pixelsPerUnitMultiplier = 1f;
            UIFactory.Stretch(cap.rectTransform);
            var t = UIFactory.Label(g, key, 18, color, TextAnchor.MiddleCenter);
            UIFactory.Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(0, 2);
            return g;
        }

        public static void SetAlpha(Graphic g, float a)
        {
            var c = g.color;
            c.a = a;
            g.color = c;
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }

    /// <summary>Pointer target used by the Fleet Ops views (hover + click, keyboard handled by the view).</summary>
    public class MenuHotspot : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public Action onHover;
        public Action onClick;
        public Func<bool> enabledCheck;

        public void OnPointerEnter(PointerEventData e)
        {
            if (enabledCheck == null || enabledCheck()) onHover?.Invoke();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (enabledCheck == null || enabledCheck()) onClick?.Invoke();
        }

        public static MenuHotspot Add(Graphic target, Action hover, Action click, Func<bool> enabled = null)
        {
            target.raycastTarget = true;
            var h = target.gameObject.AddComponent<MenuHotspot>();
            h.onHover = hover;
            h.onClick = click;
            h.enabledCheck = enabled;
            return h;
        }
    }

    /// <summary>Animated segmented bar (stats, levels). Supports a comparison value shown as gain/loss.</summary>
    public class SegmentBar : MonoBehaviour
    {
        Image[] segs;
        float shown, target, compare = -1f;
        Color color;

        public static SegmentBar Create(Transform parent, Vector2 pos, int count, Vector2 segSize, float gap, Color color)
        {
            var g = MenuKit.Group(parent, "Bar", pos, new Vector2(count * (segSize.x + gap), segSize.y));
            var bar = g.gameObject.AddComponent<SegmentBar>();
            bar.color = color;
            bar.segs = new Image[count];
            for (int i = 0; i < count; i++)
            {
                float x = -g.sizeDelta.x * 0.5f + segSize.x * 0.5f + i * (segSize.x + gap);
                bar.segs[i] = MenuKit.Img(g, "seg", Color.white, new Vector2(x, 0), segSize);
            }
            return bar;
        }

        /// <summary>Values in segments (0..count). compareTo < 0 disables the comparison colouring.</summary>
        public void Set(float value, float compareTo = -1f, bool instant = false)
        {
            target = value;
            compare = compareTo;
            if (instant) shown = value;
        }

        void Update()
        {
            float speed = 22f * Mathf.Max(0.3f, MenuKit.Motion);
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * speed);
            for (int i = 0; i < segs.Length; i++)
            {
                bool on = i < Mathf.Round(shown);
                Color c;
                if (compare >= 0f && i >= Mathf.Min(target, compare) && i < Mathf.Max(target, compare))
                    c = target > compare ? (on ? MenuKit.Good : MenuKit.WithAlpha(MenuKit.Good, 0.2f)) : MenuKit.WithAlpha(MenuKit.Bad, 0.45f);
                else
                    c = on ? color : new Color(1f, 1f, 1f, 0.09f);
                segs[i].color = c;
            }
        }
    }

    /// <summary>Animated number (credits, balances).</summary>
    public class CountingText : MonoBehaviour
    {
        public Text text;
        public string prefix = "";
        float shown;
        int target;
        bool init;

        public void Set(int value, bool instant = false)
        {
            target = value;
            if (instant || !init)
            {
                shown = value;
                init = true;
            }
        }

        void Update()
        {
            float step = Mathf.Max(30f, Mathf.Abs(target - shown) * 7f) * Time.unscaledDeltaTime;
            shown = Mathf.MoveTowards(shown, target, step);
            text.text = prefix + Mathf.RoundToInt(shown).ToString("N0");
        }
    }

    /// <summary>Short positional shake for "not possible" feedback.</summary>
    public class UIShake : MonoBehaviour
    {
        RectTransform rt;
        Vector2 basePos;
        float t;

        public static void Kick(Component target, float strength = 1f)
        {
            var s = target.GetComponent<UIShake>() ?? target.gameObject.AddComponent<UIShake>();
            if (s.t <= 0f)
            {
                s.rt = (RectTransform)target.transform;
                s.basePos = s.rt.anchoredPosition;
            }
            s.t = 0.35f * strength;
        }

        void Update()
        {
            if (t <= 0f) return;
            t -= Time.unscaledDeltaTime;
            float k = Mathf.Max(0f, t) / 0.35f;
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(Time.unscaledTime * 70f) * 12f * k * Mathf.Max(0.3f, MenuKit.Motion), 0f);
            if (t <= 0f) rt.anchoredPosition = basePos;
        }
    }

    /// <summary>Slow idle motion for decorative elements (bob, spin, pulse). Respects reduced motion.</summary>
    public class Ambient : MonoBehaviour
    {
        public float bob, bobSpeed = 1f, spin, pulse, pulseSpeed = 1f, baseAlpha = 1f, phase;
        RectTransform rt;
        Vector2 basePos;
        Graphic g;

        public static Ambient Add(Component c, float bob = 0f, float spin = 0f, float pulse = 0f, float speed = 1f)
        {
            var a = c.gameObject.AddComponent<Ambient>();
            a.bob = bob;
            a.spin = spin;
            a.pulse = pulse;
            a.bobSpeed = speed;
            a.pulseSpeed = speed;
            a.phase = UnityEngine.Random.value * 10f;
            return a;
        }

        void Start()
        {
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            g = GetComponent<Graphic>();
            if (g != null) baseAlpha = g.color.a;
        }

        public void Rebase()
        {
            if (rt != null) basePos = rt.anchoredPosition;
        }

        void Update()
        {
            float m = MenuKit.Motion;
            float t = Time.unscaledTime + phase;
            if (bob != 0f) rt.anchoredPosition = basePos + new Vector2(0f, Mathf.Sin(t * bobSpeed) * bob * m);
            if (spin != 0f) rt.Rotate(0f, 0f, spin * m * Time.unscaledDeltaTime);
            if (pulse != 0f && g != null) MenuKit.SetAlpha(g, baseAlpha * (1f - pulse * 0.5f * (1f + Mathf.Sin(t * pulseSpeed * 2f)) * Mathf.Max(0.2f, m)));
        }
    }
}
