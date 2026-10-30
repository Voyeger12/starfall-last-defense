using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// Supply – "Logistics terminal · Depot 07". The permanent perks are supply modules stored in a rack;
    /// the requisition terminal on the right shows the selected module, its effect (current → next),
    /// cost and the balance after purchase. In the mid-run depot a status report of the colony is shown.
    /// Purchases go through <see cref="Progression.TryBuyPerk"/> and <see cref="GameManager.OnPerkBoughtInRun"/>.
    /// </summary>
    public class SupplyView : MonoBehaviour, IOpsView
    {
        class Card
        {
            public RectTransform root;
            public Image body, border, icon, flash, costIcon, stamp;
            public Image[] leds;
            public Text name, code, cost, stampText;
            public Vector2 pos;
            public float sel;
        }

        class Spark
        {
            public RectTransform rt;
            public Image img;
            public Vector2 vel;
            public float life;
        }

        OpsScreen ops;
        GameDatabase db;
        CanvasGroup group;
        RectTransform rt, terminal, statusRoot, actionRoot;
        readonly List<Card> cards = new List<Card>();
        readonly List<Spark> sparks = new List<Spark>();
        Image dIcon, dRing, actionBg, actionGlow, dStamp, continueBg;
        Text dName, dCode, dDesc, dEffectLabel, dCur, dNext, dCost, dBalance, dAfter, dNote, actionLabel, dStampText, cityText, gridText, shipsText;
        CountingText balanceCounter;
        int selected;
        float stampAnim, hoverAction, hoverContinue;

        public bool Busy => false;

        static readonly string[] Icons = { "perk_hull", "perk_arsenal", "perk_reroll", "perk_credit", "perk_ship" };
        static readonly Color[] Accents =
        {
            Theme.Accent, Theme.Accent2, Theme.Accent, Theme.Accent2, Theme.Success
        };
        static readonly Vector2[] Slots = { new Vector2(-640, 120), new Vector2(-320, 120), new Vector2(0, 120), new Vector2(-480, -225), new Vector2(-160, -225) };

        public void Build(OpsScreen owner)
        {
            ops = owner;
            db = owner.Db;
            rt = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();

            MenuKit.LocLabel(rt, "LOGISTICS TERMINAL · DEPOT 07", 18, MenuKit.Amber, new Vector2(-590, 405), new Vector2(640, 28), TextAnchor.MiddleLeft, true);
            BuildStatus();
            for (int i = 0; i < Progression.Perks.Length; i++) BuildCard(i);
            BuildTerminal();
            BuildContinue();
            for (int i = 0; i < 24; i++)
            {
                var img = MenuKit.Img(rt, "glow_soft", MenuKit.Amber, Vector2.zero, new Vector2(14, 14));
                img.enabled = false;
                sparks.Add(new Spark { rt = img.rectTransform, img = img });
            }
        }

        // ------------------------------------------------------------------ build
        void BuildStatus()
        {
            statusRoot = MenuKit.Group(rt, "Status", new Vector2(-320, 352), new Vector2(940, 54));
            MenuKit.Img(statusRoot, "frame_solid", Theme.A(Theme.Bg2, 0.92f), Vector2.zero, new Vector2(940, 54), true);
            MenuKit.LocLabel(statusRoot, "STATUS REPORT", 16, MenuKit.Amber, new Vector2(-330, 0), new Vector2(240, 26), TextAnchor.MiddleLeft, true);
            MenuKit.Img(statusRoot, "icon_city", MenuKit.Good, new Vector2(-150, 0), new Vector2(30, 30));
            cityText = MenuKit.Label(statusRoot, "", 22, Color.white, new Vector2(-50, 0), new Vector2(160, 30));
            MenuKit.Img(statusRoot, "icon_grid", MenuKit.Cyan, new Vector2(80, 0), new Vector2(30, 30));
            gridText = MenuKit.Label(statusRoot, "", 22, Color.white, new Vector2(180, 0), new Vector2(160, 30));
            MenuKit.Img(statusRoot, "icon_ship", MenuKit.Text, new Vector2(310, 0), new Vector2(30, 30));
            shipsText = MenuKit.Label(statusRoot, "", 22, Color.white, new Vector2(400, 0), new Vector2(120, 30));
        }

        void BuildCard(int i)
        {
            int idx = i;
            var c = new Card { pos = Slots[i] };
            c.root = MenuKit.Group(rt, "Module" + i, Slots[i], new Vector2(296, 330));
            c.body = MenuKit.Img(c.root, "frame_solid", Theme.A(Theme.Bg2, 0.96f), Vector2.zero, new Vector2(296, 330), true);
                        c.border = MenuKit.Img(c.root, "frame_card_line", Theme.Line, Vector2.zero, new Vector2(296, 330), true);
            c.code = MenuKit.Label(c.root, "MOD-0" + (i + 1), 15, MenuKit.Muted, new Vector2(-70, 145), new Vector2(150, 22));
            MenuKit.Img(c.root, "frame_solid", Theme.A(Theme.Surface, 0.9f), new Vector2(0, 50), new Vector2(150, 150), true);
            c.icon = MenuKit.Img(c.root, Icons[i], Accents[i], new Vector2(0, 50), new Vector2(104, 104));
            c.name = MenuKit.LocLabel(c.root, Progression.Perks[i].name, 23, Theme.Text, new Vector2(0, -42), new Vector2(276, 30), TextAnchor.MiddleCenter, true);
            int max = Progression.Perks[i].MaxLevel;
            c.leds = new Image[max];
            for (int k = 0; k < max; k++)
                c.leds[k] = MenuKit.Img(c.root, "seg", Color.white, new Vector2((k - (max - 1) * 0.5f) * 34, -80), new Vector2(26, 14));
            var tag = MenuKit.Img(c.root, "frame_solid", Theme.A(Theme.Bg, 0.7f), new Vector2(0, -130), new Vector2(200, 44), true);
            c.costIcon = MenuKit.Img(tag.transform, "icon_credit", MenuKit.Gold, new Vector2(-62, 0), new Vector2(26, 26));
            c.cost = MenuKit.Label(tag.transform, "", 24, MenuKit.Gold, new Vector2(18, 0), new Vector2(140, 32), TextAnchor.MiddleCenter);
            c.stamp = MenuKit.Img(c.root, "frame_card_line", MenuKit.Good, new Vector2(0, 50), new Vector2(190, 60), true);
            c.stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 12f);
            c.stampText = MenuKit.LocLabel(c.stamp.transform, "MAXED", 28, MenuKit.Good, Vector2.zero, new Vector2(180, 50), TextAnchor.MiddleCenter, true);
            c.flash = MenuKit.Img(c.root, "frame_solid", new Color(1f, 1f, 1f, 0f), Vector2.zero, new Vector2(296, 330), true);
            MenuHotspot.Add(c.body, () => Select(idx, true), () => { Select(idx, false); Requisition(); });
            cards.Add(c);
        }

        void BuildTerminal()
        {
            terminal = MenuKit.Group(rt, "Terminal", new Vector2(600, -40), new Vector2(600, 800));
            MenuKit.Panel(terminal, Vector2.zero, new Vector2(600, 800), Theme.Line);
            MenuKit.Header(terminal, "REQUISITION", new Vector2(-280, 360), 520, MenuKit.Amber);
            dCode = MenuKit.Label(terminal, "", 16, MenuKit.Muted, new Vector2(150, 362), new Vector2(240, 24), TextAnchor.MiddleRight);

            var ringRoot = MenuKit.Group(terminal, "Ring", new Vector2(0, 205), new Vector2(260, 260));
            dRing = MenuKit.Img(ringRoot, "holo_ring", MenuKit.WithAlpha(MenuKit.Amber, 0.22f), Vector2.zero, new Vector2(260, 260));
            Ambient.Add(dRing, spin: -5f);
            
            dIcon = MenuKit.Img(terminal, Icons[0], Theme.Accent2, new Vector2(0, 205), new Vector2(132, 132));
            dStamp = MenuKit.Img(terminal, "frame_card_line", MenuKit.Good, new Vector2(0, 205), new Vector2(300, 74), true);
            dStampText = MenuKit.LocLabel(dStamp.transform, "REQUISITIONED", 30, MenuKit.Good, Vector2.zero, new Vector2(290, 60), TextAnchor.MiddleCenter, true);

            dName = MenuKit.Label(terminal, "", 34, Theme.Text, new Vector2(0, 52), new Vector2(560, 46), TextAnchor.MiddleCenter);
            UIFactory.Shadow(dName);
            dDesc = MenuKit.Label(terminal, "", 20, MenuKit.Text, new Vector2(0, 0), new Vector2(520, 56), TextAnchor.UpperCenter, FontStyle.Normal);
            dDesc.horizontalOverflow = HorizontalWrapMode.Wrap;

            // effect box: current → next
            MenuKit.Img(terminal, "frame_solid", Theme.A(Theme.Bg, 0.6f), new Vector2(0, -88), new Vector2(520, 96), true);
            dEffectLabel = MenuKit.Label(terminal, "", 15, MenuKit.Muted, new Vector2(0, -56), new Vector2(500, 22), TextAnchor.MiddleCenter);
            MenuKit.LocLabel(terminal, "CURRENT", 14, MenuKit.Muted, new Vector2(-140, -78), new Vector2(200, 20), TextAnchor.MiddleCenter, true);
            MenuKit.LocLabel(terminal, "AFTER PURCHASE", 14, MenuKit.Muted, new Vector2(140, -78), new Vector2(200, 20), TextAnchor.MiddleCenter, true);
            dCur = MenuKit.Label(terminal, "", 32, MenuKit.Text, new Vector2(-140, -108), new Vector2(200, 40), TextAnchor.MiddleCenter);
            MenuKit.Img(terminal, "stat_speed", MenuKit.Amber, new Vector2(0, -108), new Vector2(36, 36));
            dNext = MenuKit.Label(terminal, "", 32, MenuKit.Good, new Vector2(140, -108), new Vector2(200, 40), TextAnchor.MiddleCenter);
            dNote = MenuKit.Label(terminal, "", 16, MenuKit.Muted, new Vector2(0, -154), new Vector2(520, 22), TextAnchor.MiddleCenter, FontStyle.Normal);

            // ledger
            float ly = -196;
            string[] labels = { "COST", "BALANCE", "REMAINING" };
            Text[] vals = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                MenuKit.LocLabel(terminal, labels[i], 18, MenuKit.Muted, new Vector2(-130, ly - i * 34), new Vector2(260, 28), TextAnchor.MiddleLeft, true);
                MenuKit.Img(terminal, "icon_credit", MenuKit.Gold, new Vector2(110, ly - i * 34), new Vector2(22, 22));
                vals[i] = MenuKit.Label(terminal, "", 22, Color.white, new Vector2(190, ly - i * 34), new Vector2(140, 28), TextAnchor.MiddleRight);
            }
            dCost = vals[0];
            dBalance = vals[1];
            dAfter = vals[2];
            balanceCounter = dBalance.gameObject.AddComponent<CountingText>();
            balanceCounter.text = dBalance;
            var sep = UIFactory.Img(terminal, db.uiFade, MenuKit.WithAlpha(MenuKit.Amber, 0.35f));
            UIFactory.Place(sep.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, ly - 52), new Vector2(480, 2));

            actionRoot = MenuKit.Group(terminal, "Action", new Vector2(0, -330), new Vector2(480, 90));
            actionGlow = MenuKit.Img(actionRoot, "glow_soft", MenuKit.WithAlpha(MenuKit.Amber, 0.1f), Vector2.zero, new Vector2(560, 140));
            actionBg = MenuKit.Img(actionRoot, "button_slant", MenuKit.Amber, Vector2.zero, new Vector2(480, 84));
            actionLabel = MenuKit.Label(actionRoot, "", 26, Theme.OnAccent, Vector2.zero, new Vector2(420, 44), TextAnchor.MiddleCenter);
            MenuHotspot.Add(actionBg, () => hoverAction = 1f, Requisition);
        }

        void BuildContinue()
        {
            var back = MenuKit.Group(rt, "Continue", new Vector2(-320, -450), new Vector2(420, 70));
            continueBg = MenuKit.Img(back, "button_slant", Theme.Surface, Vector2.zero, new Vector2(420, 64));
            var label = MenuKit.LocLabel(back, "BACK", 24, MenuKit.Text, Vector2.zero, new Vector2(380, 40), TextAnchor.MiddleCenter, true);
            continueLabel = label.GetComponent<LocLabel>();
            MenuHotspot.Add(continueBg, () => hoverContinue = 1f, () => ops.Back());
        }

        LocLabel continueLabel;

        // ------------------------------------------------------------------ state
        public void OnOpen()
        {
            selected = 0;
            stampAnim = 0f;
            bool depot = ops.Mode == OpsMode.Depot;
            statusRoot.gameObject.SetActive(depot);
            continueLabel.Set(depot ? "CONTINUE MISSION" : "BACK");
            balanceCounter.Set(SaveSystem.Meta.credits, true);
            Refresh();
        }

        public void SetBlend(float alpha, float offset)
        {
            group.alpha = alpha;
            group.blocksRaycasts = alpha > 0.5f;
            rt.anchoredPosition = new Vector2(offset, 0f);
            gameObject.SetActive(alpha > 0.001f);
        }

        void Select(int i, bool sound)
        {
            if (i == selected) return;
            selected = i;
            stampAnim = 0f;
            if (sound) GameManager.I.Audio.Play(SfxId.UiMove);
            Refresh();
        }

        static string EffectLabel(int perk)
        {
            switch (perk)
            {
                case 0: return "SHIP HULL BONUS";
                case 1: return "STARTING WEAPON";
                case 2: return "REROLLS PER RUN";
                case 3: return "CREDIT BONUS";
                default: return "SHIPS AT START";
            }
        }

        string EffectValue(int perk, int lvl)
        {
            switch (perk)
            {
                case 0: return "+" + lvl;
                case 1: return Loc.T(lvl > 0 ? "ON" : "OFF");
                case 2: return lvl.ToString();
                case 3: return "+" + lvl * 10 + "%";
                default: return (db.player.lives + lvl).ToString();
            }
        }

        public void Refresh()
        {
            var meta = SaveSystem.Meta;
            bool depot = ops.Mode == OpsMode.Depot;
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                var p = Progression.Perks[i];
                int lvl = Progression.Perk(i);
                bool maxed = lvl >= p.MaxLevel;
                int cost = maxed ? 0 : p.costs[lvl];
                bool afford = !maxed && meta.credits >= cost;
                for (int k = 0; k < c.leds.Length; k++) c.leds[k].color = k < lvl ? Accents[i] : Theme.Line;
                c.cost.text = maxed ? "—" : cost.ToString("N0");
                c.cost.color = maxed ? MenuKit.Muted : afford ? MenuKit.Gold : MenuKit.Bad;
                c.costIcon.enabled = !maxed;
                c.stamp.gameObject.SetActive(maxed);
                c.icon.color = maxed ? MenuKit.WithAlpha(Accents[i], 0.45f) : afford ? Accents[i] : MenuKit.WithAlpha(Accents[i], 0.6f);
            }

            var sp = Progression.Perks[selected];
            int sl = Progression.Perk(selected);
            bool smax = sl >= sp.MaxLevel;
            int scost = smax ? 0 : sp.costs[sl];
            bool safford = !smax && meta.credits >= scost;
            dIcon.sprite = MenuKit.S(Icons[selected]);
            dIcon.color = Accents[selected];
            dName.text = Loc.T(sp.name);
            dCode.text = "MOD-0" + (selected + 1) + "  ·  " + Loc.T("LV") + " " + sl + "/" + sp.MaxLevel;
            dDesc.text = Loc.T(sp.description);
            dEffectLabel.text = UIFactory.Spaced(Loc.T(EffectLabel(selected)));
            dCur.text = EffectValue(selected, sl);
            dNext.text = smax ? "—" : EffectValue(selected, sl + 1);
            dNote.text = Loc.T(depot && selected != Progression.PerkCredits ? "Takes effect immediately." : depot ? "Applies to all future credits." : "PERMANENT UPGRADE");
            dCost.text = smax ? "—" : scost.ToString("N0");
            balanceCounter.Set(meta.credits);
            int after = meta.credits - scost;
            dAfter.text = smax ? "—" : after.ToString("N0");
            dAfter.color = smax ? MenuKit.Muted : after >= 0 ? MenuKit.Good : MenuKit.Bad;

            if (smax)
            {
                actionLabel.text = Loc.T("MAX LEVEL");
                actionBg.color = Theme.Surface;
                actionLabel.color = MenuKit.Muted;
                actionGlow.color = new Color(0, 0, 0, 0);
            }
            else if (!safford)
            {
                actionLabel.text = Loc.T("INSUFFICIENT CREDITS");
                actionBg.color = Theme.A(Theme.Danger * 0.55f, 1f);
                actionLabel.color = Theme.Text;
                actionGlow.color = MenuKit.WithAlpha(MenuKit.Bad, 0.25f);
            }
            else
            {
                actionLabel.text = Loc.T("REQUISITION");
                actionBg.color = MenuKit.Amber;
                actionLabel.color = Theme.OnAccent;
                actionGlow.color = MenuKit.WithAlpha(MenuKit.Amber, 0.4f);
            }

            if (depot)
            {
                var gm = GameManager.I;
                cityText.text = Mathf.CeilToInt(gm.Grid.City) + "%";
                cityText.color = gm.Grid.City > 60 ? MenuKit.Good : gm.Grid.City > 30 ? MenuKit.Gold : MenuKit.Bad;
                int intact = 0;
                for (int i = 0; i < ShieldGrid.Segments; i++) if (gm.Grid.SegmentHp(i) > 0f) intact++;
                gridText.text = intact + " / " + ShieldGrid.Segments;
                shipsText.text = gm.Lives.ToString();
            }
        }

        /// <summary>Automated test hook: requisitions the selected module.</summary>
        public void RequisitionForTest() => Requisition();

        void Requisition()
        {
            int i = selected;
            var p = Progression.Perks[i];
            int lvl = Progression.Perk(i);
            var c = cards[i];
            if (lvl >= p.MaxLevel)
            {
                GameManager.I.Audio.Play(SfxId.UiBack);
                UIShake.Kick(c.root);
                return;
            }
            if (!Progression.TryBuyPerk(i))
            {
                GameManager.I.Audio.Play(SfxId.UiBack);
                UIShake.Kick(c.root);
                UIShake.Kick(actionRoot);
                ops.FlashCredits(true);
                return;
            }
            if (ops.Mode == OpsMode.Depot) GameManager.I.OnPerkBoughtInRun(i);
            GameManager.I.Audio.Play(SfxId.Highscore);
            GameManager.I.Audio.Play(SfxId.PowerUp, 0.7f);
            ops.FlashCredits(false);
            MenuKit.SetAlpha(c.flash, 0.9f);
            stampAnim = 1f;
            Burst(c.root.anchoredPosition + new Vector2(0, 50), Accents[i]);
            ops.Refresh();
        }

        void Burst(Vector2 at, Color color)
        {
            int n = MenuKit.ReducedMotion ? 6 : sparks.Count;
            for (int k = 0; k < n; k++)
            {
                var s = sparks[k];
                float a = k / (float)n * Mathf.PI * 2f + Random.value * 0.3f;
                s.rt.anchoredPosition = at;
                s.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(220f, 520f) * Mathf.Max(0.3f, MenuKit.Motion);
                s.life = 1f;
                s.img.color = Color.Lerp(color, Color.white, 0.4f);
                s.img.enabled = true;
            }
        }

        // ------------------------------------------------------------------ input & animation
        public void HandleInput()
        {
            Vector2 dir = Vector2.zero;
            if (GameInput.UiLeft) dir = Vector2.left;
            else if (GameInput.UiRight) dir = Vector2.right;
            else if (GameInput.UiUp) dir = Vector2.up;
            else if (GameInput.UiDown) dir = Vector2.down;
            if (dir != Vector2.zero)
            {
                int best = -1;
                float bestScore = float.MaxValue;
                for (int i = 0; i < Slots.Length; i++)
                {
                    if (i == selected) continue;
                    Vector2 d = Slots[i] - Slots[selected];
                    float along = Vector2.Dot(d, dir);
                    if (along <= 1f) continue;
                    float score = along + Mathf.Abs(Vector2.Dot(d, new Vector2(-dir.y, dir.x))) * 2f;
                    if (score < bestScore) { bestScore = score; best = i; }
                }
                if (best >= 0) Select(best, true);
            }
            else if (GameInput.UiSubmit) Requisition();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            float m = MenuKit.Motion;
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                c.sel = Mathf.MoveTowards(c.sel, i == selected ? 1f : 0f, dt * 6f);
                c.border.color = Color.Lerp(Theme.Line, Accents[i], c.sel);
                c.body.color = Color.Lerp(Theme.A(Theme.Bg2, 0.96f), Theme.A(Theme.SurfaceHi, 0.97f), c.sel);
                c.root.localScale = Vector3.one * (1f + 0.04f * c.sel);
                c.icon.rectTransform.anchoredPosition = new Vector2(0f, 50f + Mathf.Sin(t * 2f + i) * 4f * c.sel * m);
                c.flash.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(c.flash.color.a, 0f, dt * 2.5f));
            }

            stampAnim = Mathf.MoveTowards(stampAnim, 0f, dt * 0.6f);
            dStamp.gameObject.SetActive(stampAnim > 0f);
            if (stampAnim > 0f)
            {
                float k = 1f - stampAnim;
                float s = Mathf.Lerp(1.6f, 1f, MenuKit.Ease(Mathf.Clamp01(k * 5f)));
                dStamp.rectTransform.localScale = Vector3.one * s;
                dStamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -10f);
                float a = Mathf.Clamp01(stampAnim * 3f);
                MenuKit.SetAlpha(dStamp, a);
                MenuKit.SetAlpha(dStampText, a);
            }
            MenuKit.SetAlpha(dIcon, stampAnim > 0f ? 0.35f : 1f);

            hoverAction = Mathf.MoveTowards(hoverAction, 0f, dt * 2f);
            hoverContinue = Mathf.MoveTowards(hoverContinue, 0f, dt * 2f);
            actionRoot.localScale = Vector3.one * (1f + 0.03f * hoverAction);
            continueBg.color = Color.Lerp(Theme.Surface, Theme.SurfaceHi, hoverContinue);
            var g = actionGlow.color;
            if (g.a > 0.01f)
            {
                g.a = 0.25f + 0.15f * Mathf.Sin(t * 2.4f) * m + 0.3f * hoverAction;
                actionGlow.color = g;
            }

            foreach (var s in sparks)
            {
                if (!s.img.enabled) continue;
                s.life -= dt * 1.6f;
                s.vel *= 1f - dt * 3f;
                s.rt.anchoredPosition += s.vel * dt;
                MenuKit.SetAlpha(s.img, Mathf.Clamp01(s.life));
                if (s.life <= 0f) s.img.enabled = false;
            }
        }
    }
}
