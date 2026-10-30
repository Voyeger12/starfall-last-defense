using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Starfall
{
    public enum OpsMode { Menu, PreFlight, Depot }

    public enum OpsTab { Hangar = 0, Supply = 1, Prototypes = 2, Colony = 3 }

    /// <summary>A section of the Fleet Ops screen.</summary>
    public interface IOpsView
    {
        void Build(OpsScreen owner);
        void OnOpen();
        void Refresh();
        void SetBlend(float alpha, float offset);
        void HandleInput();
        bool Busy { get; }
    }

    /// <summary>
    /// "Fleet Ops" – the shared shell of the Hangar, the Supply terminal and the Colony command:
    /// illustrated backgrounds, top bar with section tabs and credit chip, and the camera-pan transition
    /// between the sections. Each section is its own view with its own character.
    /// </summary>
    public class OpsScreen : MonoBehaviour
    {
        class Section
        {
            public IOpsView view;
            public RectTransform bg;
            public Image bgImg;
            public Image tab, tabLock, badge, under;
            public Text tabText, badgeText;
            public Color color;
            public float blend;
            public Func<OpsMode, bool> available;
        }

        GameDatabase db;
        CanvasGroup group;
        RectTransform content, shell;
        HangarView hangar;
        SupplyView supply;
        PrototypeView lab;
        ColonyView colony;
        readonly List<Section> sections = new List<Section>();
        CountingText credits;
        Image creditChip;
        float creditFlash;
        Color creditFlashColor;
        readonly List<RectTransform> dust = new List<RectTransform>();

        float anim;
        int active;
        float inputDelay;
        int openFrame;
        bool visible;
        OpsTour tour;
        public bool TourActive => tour != null && tour.Active;
        public int TourStep => tour != null ? tour.StepIndex : -1;
        public void TourNextForTest() => tour?.NextForTest();

        /// <summary>Guided tour of every section (after the training); <paramref name="launch"/> runs on its last step.</summary>
        public void StartTour(Action launch) => tour.Begin(launch);

        public OpsMode Mode { get; private set; }
        public bool Visible => visible;
        public OpsTab ActiveTab => (OpsTab)active;
        public Action onBack;
        public Action onLaunch;
        public Action onDepotDone;
        public GameDatabase Db => db;

        public void Build(GameDatabase database, RectTransform parent)
        {
            db = database;
            var root = UIFactory.Stretch(UIFactory.Rect("FleetOps", parent));
            shell = root;
            transform.SetParent(root, false);
            group = root.gameObject.AddComponent<CanvasGroup>();

            var bgRoot = UIFactory.Stretch(UIFactory.Rect("Backgrounds", root));
            var black = UIFactory.Img(bgRoot, db.uiSolid, new Color(0.01f, 0.015f, 0.03f, 1f));
            UIFactory.Stretch(black.rectTransform);
            black.raycastTarget = true;

            content = UIFactory.Stretch(UIFactory.Rect("Content", root));
            hangar = UIFactory.Stretch(UIFactory.Rect("Hangar", content)).gameObject.AddComponent<HangarView>();
            supply = UIFactory.Stretch(UIFactory.Rect("Supply", content)).gameObject.AddComponent<SupplyView>();
            lab = UIFactory.Stretch(UIFactory.Rect("Prototypes", content)).gameObject.AddComponent<PrototypeView>();
            colony = UIFactory.Stretch(UIFactory.Rect("Colony", content)).gameObject.AddComponent<ColonyView>();

            AddSection(hangar, bgRoot, "hangar_bg", MenuKit.Cyan, m => m != OpsMode.Depot);
            AddSection(supply, bgRoot, "supply_bg", MenuKit.Amber, m => true);
            // prototypes are bought for the next run only – not during a mission
            AddSection(lab, bgRoot, "supply_bg", PrototypeView.Accent, m => m != OpsMode.Depot);
            AddSection(colony, bgRoot, "colony_bg", ColonyView.Accent, m => m == OpsMode.Depot);

            for (int i = 0; i < 0; i++)
            {
                var mote = MenuKit.Img(bgRoot, "glow_soft", new Color(0.7f, 0.85f, 1f, UnityEngine.Random.Range(0.08f, 0.25f)),
                    new Vector2(UnityEngine.Random.Range(-1100f, 1100f), UnityEngine.Random.Range(-560f, 560f)), Vector2.one * UnityEngine.Random.Range(6f, 16f));
                dust.Add(mote.rectTransform);
            }
            var topShade = UIFactory.Img(bgRoot, db.uiSolid, new Color(0f, 0.01f, 0.03f, 0.72f));
            UIFactory.Place(topShade.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(4000, 96));
            var botShade = UIFactory.Img(bgRoot, db.uiSolid, new Color(0f, 0.01f, 0.03f, 0.6f));
            UIFactory.Place(botShade.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(4000, 64));

            foreach (var s in sections) s.view.Build(this);
            BuildTopBar(root);
            var tourRt = UIFactory.Stretch(UIFactory.Rect("TourHost", root));
            tour = tourRt.gameObject.AddComponent<OpsTour>();
            tour.Build(this, tourRt, sections.ConvertAll(x => x.tab.rectTransform).ToArray());

            root.gameObject.SetActive(false);
            Loc.Changed += Refresh;
        }

        void OnDestroy() => Loc.Changed -= Refresh;

        void AddSection(IOpsView view, RectTransform bgRoot, string bg, Color color, Func<OpsMode, bool> available)
        {
            var img = UIFactory.Img(bgRoot, MenuKit.S(bg), Color.white);
            UIFactory.Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
            sections.Add(new Section { view = view, bg = img.rectTransform, bgImg = img, color = color, available = available });
        }

        void BuildTopBar(RectTransform root)
        {
            var bar = UIFactory.Place(UIFactory.Rect("TopBar", root), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, 0), new Vector2(1920, 96));
            var line = UIFactory.Img(bar, db.uiFade, Theme.A(Theme.Line, 1f));
            UIFactory.Place(line.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1900, 2));

            MenuKit.Label(bar, "STARFALL", 26, MenuKit.Text, new Vector2(-790, 8), new Vector2(300, 34), TextAnchor.MiddleLeft);
            MenuKit.Label(bar, UIFactory.Spaced("FLEET OPS"), 16, MenuKit.Muted, new Vector2(-790, -18), new Vector2(300, 24), TextAnchor.MiddleLeft);

            string[] keys = { "HANGAR", "SUPPLY", "PROTOTYPES", "COLONY" };
            for (int i = 0; i < sections.Count; i++)
            {
                int idx = i;
                var s = sections[i];
                s.tab = MenuKit.Img(bar, null, new Color(1f, 1f, 1f, 0.001f), new Vector2(-380 + i * 236, 0), new Vector2(226, 64), false, "Tab" + keys[i]);
                s.tabText = MenuKit.LocLabel(s.tab.transform, keys[i], 24, Color.white, new Vector2(0, 2), new Vector2(210, 40), TextAnchor.MiddleCenter, false);
                s.under = MenuKit.Img(s.tab.transform, null, Color.white, new Vector2(0, -30), new Vector2(150, 4));
                s.under.sprite = db.uiSolid;
                s.tabLock = MenuKit.Img(s.tab.transform, "icon_lock", MenuKit.Muted, new Vector2(-92, 2), new Vector2(20, 20));
                s.badge = MenuKit.Img(s.tab.transform, "frame_solid", MenuKit.Good, new Vector2(96, 14), new Vector2(26, 26), true);
                s.badgeText = MenuKit.Label(s.badge.transform, "", 18, new Color(0.02f, 0.08f, 0.04f), Vector2.zero, new Vector2(40, 30), TextAnchor.MiddleCenter);
                MenuHotspot.Add(s.tab, null, () => RequestTab(idx));
            }

            // credits read like the main menu: caption + amber value, no chip
            creditChip = MenuKit.Img(bar, "frame_solid", Color.clear, new Vector2(780, 0), new Vector2(300, 58), true, "Credits");
            MenuKit.Img(creditChip.transform, "icon_credit", MenuKit.Gold, new Vector2(-30, 0), new Vector2(30, 30));
            MenuKit.LocLabel(creditChip.transform, "CREDITS", 15, MenuKit.Muted, new Vector2(-120, 0), new Vector2(140, 24), TextAnchor.MiddleRight, true);
            var ct = MenuKit.Label(creditChip.transform, "0", 30, MenuKit.Gold, new Vector2(90, 0), new Vector2(200, 36), TextAnchor.MiddleLeft);
            credits = ct.gameObject.AddComponent<CountingText>();
            credits.text = ct;
        }

        // ------------------------------------------------------------------ open / close
        public void Open(OpsMode mode, OpsTab tab)
        {
            Mode = mode;
            transform.parent.gameObject.SetActive(true);
            visible = true;
            anim = 0f;
            openFrame = Time.frameCount;
            inputDelay = 0.35f;
            active = (int)tab;
            for (int i = 0; i < sections.Count; i++) sections[i].blend = i == active ? 1f : 0f;
            credits.Set(SaveSystem.Meta.credits, true);
            foreach (var s in sections) s.view.OnOpen();
            Refresh();
            ApplyTabVisuals();
            group.blocksRaycasts = true;
            GameManager.I.Audio.Play(SfxId.WaveStart, 0.35f, 1.6f);
        }

        public void Close()
        {
            visible = false;
            group.blocksRaycasts = false;
            transform.parent.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            if (!visible) return;
            credits.Set(SaveSystem.Meta.credits);
            foreach (var s in sections) s.view.Refresh();
        }

        public void FlashCredits(bool bad)
        {
            creditFlash = 1f;
            creditFlashColor = bad ? MenuKit.Bad : MenuKit.Good;
            if (bad) UIShake.Kick(creditChip);
        }

        public void RequestTab(int index)
        {
            if (index == active || index < 0 || index >= sections.Count) return;
            if (!sections[index].available(Mode))
            {
                // hangar is closed mid-mission, colony command only exists during a mission
                UIShake.Kick(sections[index].tab);
                GameManager.I.Audio.Play(SfxId.UiBack);
                return;
            }
            active = index;
            GameManager.I.Audio.Play(SfxId.UiSelect, 0.8f, 0.95f + index * 0.08f);
        }

        void StepTab(int dir)
        {
            for (int k = 1; k < sections.Count; k++)
            {
                int i = active + dir * k;
                if (i < 0 || i >= sections.Count) break;
                if (sections[i].available(Mode)) { RequestTab(i); return; }
            }
            GameManager.I.Audio.Play(SfxId.UiBack);
        }

        public void RequisitionForTest() => supply.RequisitionForTest();
        public void ColonyBuyForTest() => colony.BuyForTest();
        public void PrototypeBuyForTest() => lab.BuyForTest();

        public void Back()
        {
            GameManager.I.Audio.Play(SfxId.UiBack);
            if (Mode == OpsMode.Depot) onDepotDone?.Invoke();
            else onBack?.Invoke();
        }

        public void Launch()
        {
            inputDelay = 2f;
            onLaunch?.Invoke();
        }

        // ------------------------------------------------------------------ update
        void Update()
        {
            if (!visible) return;
            float dt = Time.unscaledDeltaTime;
            float m = MenuKit.Motion;
            FitBackgrounds();
            anim = Mathf.MoveTowards(anim, 1f, dt * 3.2f);
            group.alpha = MenuKit.Ease(anim);
            for (int i = 0; i < sections.Count; i++)
                sections[i].blend = Mathf.MoveTowards(sections[i].blend, i == active ? 1f : 0f, dt * (m < 0.5f ? 12f : 2.6f));
            ApplyTabVisuals();

            creditFlash = Mathf.MoveTowards(creditFlash, 0f, dt * 2.5f);
            creditChip.color = MenuKit.WithAlpha(creditFlashColor * 0.5f, 0.6f * creditFlash);

            for (int i = 0; i < dust.Count; i++)
            {
                var d = dust[i];
                Vector2 p = d.anchoredPosition + new Vector2(Mathf.Sin(Time.unscaledTime * 0.3f + i) * 6f, 14f + i % 5 * 4f) * dt * m;
                if (p.y > 580f) p = new Vector2(UnityEngine.Random.Range(-1100f, 1100f), -580f);
                d.anchoredPosition = p;
            }

            if (inputDelay > 0f) { inputDelay -= dt; return; }
            if (Time.frameCount == openFrame) return;
            foreach (var s in sections) if (s.view.Busy) return;
            if (TourActive) { tour.HandleInput(); return; }   // the tour owns input while it runs

            var kb = Keyboard.current;
            var gp = Gamepad.current;
            if ((kb != null && kb.qKey.wasPressedThisFrame) || (gp != null && gp.leftShoulder.wasPressedThisFrame)) { StepTab(-1); return; }
            if ((kb != null && (kb.eKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)) || (gp != null && gp.rightShoulder.wasPressedThisFrame)) { StepTab(1); return; }
            if (GameInput.UiBack) { Back(); return; }
            sections[active].view.HandleInput();
        }

        /// <summary>
        /// Cover the screen with the illustrations. The hangar art is anchored at its launch pad so the
        /// pad stays exactly under the holo ring on every aspect ratio (16:9, 21:9, 16:10 …).
        /// </summary>
        void FitBackgrounds()
        {
            var size = shell.rect.size;
            float s = Mathf.Max(size.x / 1920f, size.y / 1080f, 1f);
            var full = new Vector2(1920f * s, 1080f * s);
            for (int i = 0; i < sections.Count; i++)
            {
                var bg = sections[i].bg;
                bool pad = i == (int)OpsTab.Hangar;
                bg.pivot = pad ? new Vector2(0.5f, 0.28f) : new Vector2(0.5f, 0.5f);
                bg.anchoredPosition = pad ? new Vector2(0f, -237.6f) : Vector2.zero;
                bg.sizeDelta = full;
            }
            hangar.SetPadScale(s);
        }

        void ApplyTabVisuals()
        {
            float m = MenuKit.Motion;
            float t = Time.unscaledTime;
            for (int i = 0; i < sections.Count; i++)
            {
                var s = sections[i];
                float k = MenuKit.Ease(s.blend);
                float side = i < active ? -1f : 1f;
                // supply/colony backdrops are busy illustrations – keep them in the background
                float lum = i == (int)OpsTab.Hangar ? 1f : i == (int)OpsTab.Colony ? 0.9f : i == (int)OpsTab.Prototypes ? 0.42f : 0.6f;
                // the lab reuses the depot art, cooled down to violet
                s.bgImg.color = i == (int)OpsTab.Prototypes ? new Color(lum * 0.85f, lum * 0.8f, lum * 1.25f, k) : new Color(lum, lum, lum * 1.04f, k);
                s.bg.localScale = Vector3.one * (1.05f - 0.05f * k * m);
                s.view.SetBlend(k, (1f - k) * 220f * side * m);

                bool avail = s.available(Mode);
                bool on = i == active;
                s.tabText.color = !avail ? Theme.TextFaint : Color.Lerp(Theme.TextDim, Theme.Text, k);
                s.under.color = Theme.A(s.color, k);
                s.under.rectTransform.localScale = new Vector3(Mathf.Lerp(0.3f, 1f, k), 1f, 1f);
                s.tabLock.enabled = !avail;

                int badge = i == (int)OpsTab.Colony && Mode == OpsMode.Depot ? GameManager.I.Colony.Points : 0;
                s.badge.enabled = badge > 0;
                s.badgeText.text = badge > 0 ? badge.ToString() : "";
                if (badge > 0) s.badge.rectTransform.localScale = Vector3.one;
            }
        }
    }
}
