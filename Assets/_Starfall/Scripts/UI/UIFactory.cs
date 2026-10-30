using UnityEngine;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>Small helpers to build the uGUI hierarchy from code with a consistent style.</summary>
    public static class UIFactory
    {
        // legacy names kept for existing call sites – all mapped to the design tokens
        public static readonly Color Cyan = Theme.Accent;
        public static readonly Color Magenta = Theme.Enemy;
        public static readonly Color Violet = Theme.Enemy;
        public static readonly Color Orange = Theme.Accent2;
        public static readonly Color Dim = Theme.TextDim;
        public static readonly Color Panel = Theme.Line;

        static Font regular, semiBold, bold;

        /// <summary>Registers the bundled game fonts (Saira Semi Condensed, OFL).</summary>
        public static void InitFonts(Font reg, Font semi, Font b)
        {
            regular = reg;
            semiBold = semi;
            bold = b;
        }

        static Font Fallback => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Font Font => semiBold != null ? semiBold : Fallback;

        /// <summary>Type rule: display/headlines Bold, UI labels SemiBold, running text Regular.</summary>
        public static Font FontFor(int size, FontStyle style)
        {
            if (style == FontStyle.Normal) return regular != null ? regular : Font;
            if (size >= 40) return bold != null ? bold : Font;
            return Font;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align, FontStyle style = FontStyle.Bold)
        {
            var rt = Rect("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = FontFor(size, style);
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            // weights come from the font files, never from faux bold
            t.fontStyle = regular != null ? FontStyle.Normal : style;
            t.lineSpacing = 0.95f;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Text LocText(Transform parent, string key, int size, Color color, TextAnchor align, bool spaced = false, FontStyle style = FontStyle.Bold)
        {
            var t = Label(parent, "", size, color, align, style);
            var l = t.gameObject.AddComponent<LocLabel>();
            l.key = key;
            l.spaced = spaced;
            l.Refresh();
            return t;
        }

        public static Image Img(Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = Rect("Image", parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced && sprite != null)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.4f;
            }
            return img;
        }

        /// <summary>Neon text look: soft coloured outline + drop shadow.</summary>
        public static void Glow(Text t, Color c, float strength = 1f)
        {
            // Art direction: no neon halos on type. Emphasis comes from size, weight and contrast;
            // a soft drop shadow keeps large type readable over the scene.
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.55f);
            s.effectDistance = new Vector2(0f, -3f);
        }

        public static void Shadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.7f);
            s.effectDistance = new Vector2(2f, -3f);
        }

        public static string Spaced(string s)
        {
            // light tracking for captions: thin spaces instead of full word spaces
            return string.Join("\u2009", s.ToCharArray());
        }
    }
}

namespace Starfall
{
    /// <summary>Text that follows the current language (key = English text).</summary>
    public class LocLabel : MonoBehaviour
    {
        public string key;
        public bool spaced;
        UnityEngine.UI.Text text;

        void Awake() => text = GetComponent<UnityEngine.UI.Text>();
        void OnEnable() { Loc.Changed += Refresh; Refresh(); }
        void OnDisable() => Loc.Changed -= Refresh;

        public void Set(string newKey)
        {
            key = newKey;
            Refresh();
        }

        public void Refresh()
        {
            if (text == null) text = GetComponent<UnityEngine.UI.Text>();
            string s = Loc.T(key);
            text.text = spaced && text.fontSize <= 22 ? UIFactory.Spaced(s) : s;
        }
    }
}
