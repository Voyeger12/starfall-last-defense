using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// Guided tour of Fleet Ops after the training simulation: Hangar → Supply → Prototypes → Colony → launch.
    /// A coach panel explains each section while its tab is shown and marked; everything else is blocked until
    /// the tour ends (Next / Enter / gamepad A; Esc / B skips the rest).
    /// </summary>
    public class OpsTour : MonoBehaviour
    {
        struct Step { public OpsTab tab; public string title, text; }

        static readonly Step[] Steps =
        {
            new Step { tab = OpsTab.Hangar, title = "HANGAR",
                text = "Your fleet. Pick the ship you launch with – every hull has its own speed, hull strength, dash and weapon. New ships are unlocked here with credits." },
            new Step { tab = OpsTab.Supply, title = "SUPPLY DEPOT",
                text = "Permanent upgrades for credits: hull plating, a starting weapon, rerolls, a credit bonus and reserve ships. They stay forever – and the depot also opens mid-run after every boss." },
            new Step { tab = OpsTab.Prototypes, title = "PROTOTYPES",
                text = "Experimental modules for one run only. The shelf rotates after every run: reserve an offer to keep it, or reroll the shelf for credits. Up to three slots per run." },
            new Step { tab = OpsTab.Colony, title = "COLONY",
                text = "Opens in the depot after every boss: HAVEN levels up and you spend perk points on the city and its dome. Every perk adds a building you can see in the city." },
            new Step { tab = OpsTab.Hangar, title = "READY FOR LAUNCH",
                text = "You earn credits in every run – for score, waves and bosses. Choose your ship and start your first real mission." },
        };

        OpsScreen ops;
        RectTransform panel;
        CanvasGroup group;
        Image blocker, marker, nextBg;
        Text stepText, titleText, bodyText, nextLabel;
        RectTransform[] tabs;
        int step = -1;
        float anim, inputDelay;
        Action onDone;

        public bool Active => step >= 0;
        public int StepIndex => step;

        public void Build(OpsScreen owner, RectTransform root, RectTransform[] tabRects)
        {
            ops = owner;
            tabs = tabRects;
            var rt = UIFactory.Stretch(UIFactory.Rect("Tour", root));
            group = rt.gameObject.AddComponent<CanvasGroup>();
            blocker = UIFactory.Img(rt, null, new Color(0f, 0f, 0f, 0.35f));
            UIFactory.Stretch(blocker.rectTransform);
            blocker.raycastTarget = true;
            marker = MenuKit.Img(rt, "frame_card_line", Theme.Accent2, Vector2.zero, new Vector2(240, 70), true);
            marker.raycastTarget = false;
            var mrt = marker.rectTransform;
            mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 1f);

            panel = UIFactory.Place(UIFactory.Rect("Coach", rt), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(980, 230));
            MenuKit.Img(panel, "frame_solid", Theme.A(Theme.Bg2, 0.97f), Vector2.zero, new Vector2(980, 230), true);
            MenuKit.Img(panel, "frame_card_line", Theme.A(Theme.Accent2, 0.7f), Vector2.zero, new Vector2(980, 230), true);
            var bar = UIFactory.Img(panel, null, Theme.Accent2);
            UIFactory.Place(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2, 0), new Vector2(4, 230));
            stepText = UIFactory.Label(panel, "", 15, Theme.Accent2, TextAnchor.UpperLeft);
            UIFactory.Place(stepText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -20), new Vector2(600, 22));
            titleText = UIFactory.Label(panel, "", 32, Theme.Text, TextAnchor.UpperLeft);
            UIFactory.Place(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -46), new Vector2(700, 42));
            bodyText = UIFactory.Label(panel, "", 21, Theme.TextDim, TextAnchor.UpperLeft, FontStyle.Normal);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.lineSpacing = 1.1f;
            UIFactory.Place(bodyText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -96), new Vector2(660, 120));
            nextBg = MenuKit.Img(panel, "button_slant", Theme.Accent2, new Vector2(330, -60), new Vector2(250, 64));
            nextLabel = MenuKit.Label(nextBg.transform, "", 22, Theme.OnAccent, Vector2.zero, new Vector2(240, 40), TextAnchor.MiddleCenter);
            MenuHotspot.Add(nextBg, null, Next);
            rt.gameObject.SetActive(false);
        }

        public void Begin(Action done)
        {
            onDone = done;
            step = -1;
            gameObject.SetActive(true);
            group.transform.gameObject.SetActive(true);
            Next();
        }

        public void Next()
        {
            if (inputDelay > 0f && step >= 0) return;
            step++;
            if (step >= Steps.Length) { End(); return; }
            var s = Steps[step];
            // the colony tab only exists in the depot – it is marked, not opened
            if (s.tab != OpsTab.Colony) ops.RequestTab((int)s.tab);
            else UIShake.Kick(tabs[(int)OpsTab.Colony]);
            stepText.text = UIFactory.Spaced(Loc.F("FLEET OPS  ·  {0} / {1}", step + 1, Steps.Length));
            titleText.text = Loc.T(s.title);
            bodyText.text = Loc.T(s.text);
            bool last = step == Steps.Length - 1;
            nextLabel.text = Loc.T(last ? "LAUNCH MISSION" : "NEXT");
            nextBg.color = last ? Theme.Accent : Theme.Accent2;
            anim = 0f;
            inputDelay = 0.35f;
            GameManager.I.Audio.Play(SfxId.UiSelect, 0.7f, 1.1f + step * 0.05f);
        }

        void End()
        {
            bool launch = step >= Steps.Length;
            step = -1;
            group.gameObject.SetActive(false);
            var done = onDone;
            onDone = null;
            if (launch) done?.Invoke();
        }

        /// <summary>Esc / B: leave the tour and stay in Fleet Ops (no launch).</summary>
        public void Skip()
        {
            step = -1;
            group.gameObject.SetActive(false);
            onDone = null;
        }

        public void HandleInput()
        {
            if (inputDelay > 0f) return;
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            if (GameInput.UiSubmit) { Next(); return; }
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (gp != null && gp.buttonEast.wasPressedThisFrame)) Skip();
        }

        void Update()
        {
            if (!Active) return;
            float dt = Time.unscaledDeltaTime;
            inputDelay -= dt;
            anim = Mathf.MoveTowards(anim, 1f, dt * 4f);
            group.alpha = MenuKit.Ease(anim);
            panel.anchoredPosition = new Vector2(0f, 150f - (1f - MenuKit.Ease(anim)) * 30f * MenuKit.Motion);
            // the marker sits on the explained tab in the top bar
            var tab = tabs[(int)Steps[step].tab];
            var parentRt = (RectTransform)marker.rectTransform.parent;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, RectTransformUtility.WorldToScreenPoint(null, tab.position), null, out local);
            marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            marker.rectTransform.anchoredPosition = local;
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
            marker.color = Theme.A(Theme.Accent2, pulse);
        }

        public void NextForTest() => Next();
    }
}
