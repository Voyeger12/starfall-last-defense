using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>Animated neon menu entry. Works with keyboard/gamepad navigation and the mouse.</summary>
    public class NeonButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public Image bg;
        public Text label;
        public Text value;
        public Text[] arrows;
        public Image[] pips;
        public Image focusBar;
        public bool primary;
        /// <summary>When set, the plate rests on this colour and brightens towards it on focus.</summary>
        public Color plate = Color.clear;
        public Action onClick;
        public Action<int> onAdjust;
        public MenuScreen owner;
        public int index;
        public bool enabledItem = true;

        float sel;

        public bool IsOption => onAdjust != null;

        public void OnPointerEnter(PointerEventData e)
        {
            if (owner != null && owner.Interactive) owner.Select(index, true);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (owner == null || !owner.Interactive) return;
            owner.Select(index, false);
            if (IsOption)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var local);
                // left part of the value area decreases, everything else increases
                owner.Adjust(index, local.x > 0f && local.x < 235f ? -1 : 1);
            }
            else owner.Activate(index);
        }

        void Update()
        {
            bool selected = owner != null && owner.SelectedIndex == index && owner.Interactive;
            sel = Mathf.MoveTowards(sel, selected ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            float e = sel * sel * (3f - 2f * sel);
            if (primary)
            {
                // the primary call to action is always filled; focus only brightens it
                bg.color = Color.Lerp(Theme.A(Theme.Accent * 0.82f, 1f), Theme.Accent, e);
                label.color = Theme.OnAccent;
            }
            else
            {
                bg.color = plate.a > 0f
                    ? Color.Lerp(plate, Color.Lerp(plate, Theme.SurfaceHi, 0.55f), e)
                    : Color.Lerp(Theme.A(Theme.Surface, 0.55f), Theme.A(Theme.SurfaceHi, 0.96f), e);
                label.color = enabledItem ? Color.Lerp(Theme.TextDim, Theme.Text, e) : Theme.TextFaint;
            }
            if (focusBar != null)
            {
                focusBar.color = Theme.A(primary ? Theme.Text : Theme.Accent, e);
                focusBar.rectTransform.localScale = new Vector3(1f, Mathf.Lerp(0.4f, 1f, e), 1f);
            }
            if (value != null) value.color = Color.Lerp(Theme.TextDim, Theme.Text, e);
            if (arrows != null)
                foreach (var a in arrows) a.color = Theme.A(Theme.Accent, IsOption ? 0.3f + e * 0.7f : e);
        }
    }

    /// <summary>A screen with a vertical list of <see cref="NeonButton"/>s and fade/slide animations.</summary>
    public class MenuScreen : MonoBehaviour
    {
        public CanvasGroup group;
        public RectTransform content;
        public readonly List<NeonButton> items = new List<NeonButton>();
        public Action onBack;
        public int defaultIndex;
        public float inputDelay;
        public bool navigationLocked;

        int selected;
        int activationFrame;
        float delay;
        float anim;
        bool visible;

        public int SelectedIndex => selected;
        public bool Interactive => visible && anim > 0.6f && delay <= 0f && !navigationLocked;
        public bool Visible => visible;

        public void Show()
        {
            gameObject.SetActive(true);
            visible = true;
            selected = Mathf.Clamp(defaultIndex, 0, Mathf.Max(0, items.Count - 1));
            activationFrame = Time.frameCount;
            delay = inputDelay;
            anim = 0f;
            group.alpha = 0f;
            group.blocksRaycasts = true;
            group.interactable = true;
        }

        public void Hide()
        {
            visible = false;
            group.blocksRaycasts = false;
            group.interactable = false;
            gameObject.SetActive(false);
        }

        public void Select(int i, bool sound)
        {
            if (i == selected || i < 0 || i >= items.Count) return;
            selected = i;
            if (sound) GameManager.I.Audio.Play(SfxId.UiMove);
        }

        public void Activate(int i)
        {
            if (i < 0 || i >= items.Count || !items[i].enabledItem) return;
            var it = items[i];
            if (it.onClick != null)
            {
                GameManager.I.Audio.Play(SfxId.UiSelect);
                it.onClick();
                return;
            }
            if (it.IsOption) Adjust(i, 1);
        }

        public void Adjust(int i, int dir)
        {
            var it = items[i];
            if (!it.IsOption) return;
            it.onAdjust(dir);
            GameManager.I.Audio.Play(SfxId.UiMove, 1f, dir > 0 ? 1.15f : 0.9f);
        }

        void Update()
        {
            if (!visible) return;
            float dt = Time.unscaledDeltaTime;
            anim = Mathf.MoveTowards(anim, 1f, dt * 3.5f);
            float e = 1f - Mathf.Pow(1f - anim, 3f);
            group.alpha = e;
            if (content != null) content.anchoredPosition = new Vector2(0f, (1f - e) * -40f);
            if (delay > 0f) delay -= dt;
            if (!Interactive || Time.frameCount == activationFrame || items.Count == 0) return;

            if (GameInput.UiUp) Move(-1);
            else if (GameInput.UiDown) Move(1);
            else if (GameInput.UiLeft && items[selected].IsOption) Adjust(selected, -1);
            else if (GameInput.UiRight && items[selected].IsOption) Adjust(selected, 1);
            else if (GameInput.UiLeft) Move(-1);
            else if (GameInput.UiRight) Move(1);
            else if (GameInput.UiSubmit) Activate(selected);
            else if (GameInput.UiBack && onBack != null)
            {
                GameManager.I.Audio.Play(SfxId.UiBack);
                onBack();
            }
        }

        void Move(int d)
        {
            int n = items.Count;
            int i = selected;
            for (int k = 0; k < n; k++)
            {
                i = (i + d + n) % n;
                if (items[i].enabledItem) break;
            }
            Select(i, true);
        }
    }
}
