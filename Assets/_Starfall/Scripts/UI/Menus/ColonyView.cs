using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// Colony command – "Kolonie Aegis · Kommandozentrale". Shows the colony level and spends perk points
    /// in the three-branch perk tree (Bulwark / Arsenal / Logistics). Only reachable in the mid-run depot.
    /// The rules live in <see cref="ColonyDevelopment"/>; this view only presents them.
    /// </summary>
    public class ColonyView : MonoBehaviour, IOpsView
    {
        public static readonly Color Accent = Theme.Success;

        class Node
        {
            public CityPerkDef def;
            public RectTransform root;
            public Image body, border, icon, flash, lockIcon;
            public Image[] pips;
            public Text name, state;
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
        RectTransform rt, detail, actionRoot;
        readonly List<Node> nodes = new List<Node>();
        readonly List<Image> links = new List<Image>();
        readonly List<(Node from, Node to, Image img)> linkPairs = new List<(Node, Node, Image)>();
        readonly Text[] branchSpent = new Text[3];
        readonly List<Spark> sparks = new List<Spark>();
        Text levelText, nextText, pointsText, integrityText, dName, dBranch, dDesc, dEffect, dCur, dNext, dStatus, actionLabel;
        Image integrityFill, dIcon, actionBg, actionGlow, continueBg;
        int selected;
        float hoverAction, hoverContinue, statusFlash;

        public bool Busy => false;

        static readonly float[] ColumnX = { -640f, -260f, 120f };
        // base and advanced tiers hold two half-width perks side by side; keystone and capstone are full width
        static readonly float[] TierY = { 168f, 28f, -112f, -252f };
        const float HalfW = 166f, HalfH = 118f, FullW = 340f, FullH = 104f, SubX = 87f;

        static bool Wide(CityPerkDef d) => d.tier >= 2;
        static Vector2 NodePos(CityPerkDef d) =>
            new Vector2(ColumnX[(int)d.branch] + (Wide(d) ? 0f : d.slot == 0 ? -SubX : SubX), TierY[d.tier]);
        static float NodeH(CityPerkDef d) => Wide(d) ? FullH : HalfH;

        /// <summary>Perks a node hangs from in the tree (advanced → its base perk, keystone → both advanced, capstone → keystone).</summary>
        static System.Collections.Generic.IEnumerable<CityPerkDef> Parents(CityPerkDef d)
        {
            foreach (var p in CityPerks.All)
            {
                if (p.branch != d.branch || p.tier != d.tier - 1) continue;
                if (d.tier == 1 && p.slot != d.slot) continue;
                yield return p;
            }
        }

        public void Build(OpsScreen owner)
        {
            ops = owner;
            db = owner.Db;
            rt = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();

            MenuKit.LocLabel(rt, "COLONY AEGIS · COMMAND CENTRE", 18, Accent, new Vector2(-590, 405), new Vector2(640, 28), TextAnchor.MiddleLeft, true);
            BuildTree();
            BuildDetail();
            var back = MenuKit.Group(rt, "Continue", new Vector2(-260, -440), new Vector2(420, 70));
            continueBg = MenuKit.Img(back, "button_slant", Theme.Surface, Vector2.zero, new Vector2(420, 64));
            MenuKit.LocLabel(back, "CONTINUE MISSION", 24, MenuKit.Text, Vector2.zero, new Vector2(380, 40), TextAnchor.MiddleCenter, true);
            MenuHotspot.Add(continueBg, () => hoverContinue = 1f, () => ops.Back());
            for (int i = 0; i < 20; i++)
            {
                var img = MenuKit.Img(rt, "glow_soft", Accent, Vector2.zero, new Vector2(14, 14));
                img.enabled = false;
                sparks.Add(new Spark { rt = img.rectTransform, img = img });
            }
        }

        void BuildTree()
        {
            // branch headers
            for (int b = 0; b < 3; b++)
            {
                var br = (CityBranch)b;
                Color c = CityPerks.BranchColor(br);
                var head = MenuKit.Group(rt, "Branch" + b, new Vector2(ColumnX[b], 300), new Vector2(340, 70));
                MenuKit.Img(head, "frame_solid", Theme.A(Theme.Bg2, 0.9f), Vector2.zero, new Vector2(340, 70), true);
                MenuKit.Img(head, CityPerks.BranchIcon(br), c, new Vector2(-132, 0), new Vector2(46, 46));
                MenuKit.LocLabel(head, CityPerks.BranchName(br), 24, c, new Vector2(10, 10), new Vector2(240, 30), TextAnchor.MiddleLeft, true);
                MenuKit.LocLabel(head, CityPerks.BranchTagline(br), 14, MenuKit.Muted, new Vector2(10, -16), new Vector2(240, 20), TextAnchor.MiddleLeft, true);
                branchSpent[b] = MenuKit.Label(head, "", 18, c, new Vector2(130, 10), new Vector2(80, 24), TextAnchor.MiddleRight);
            }

            // links first so they sit behind the nodes
            var pending = new System.Collections.Generic.List<(CityPerkDef from, CityPerkDef to, Image img)>();
            foreach (var def in CityPerks.All)
            {
                foreach (var parent in Parents(def))
                {
                    Vector2 a = NodePos(parent), b = NodePos(def);
                    float x = a.x;
                    float top = a.y - NodeH(parent) * 0.5f, bottom = b.y + NodeH(def) * 0.5f;
                    var link = UIFactory.Img(rt, db.uiSolid, Color.white);
                    UIFactory.Place(link.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, (top + bottom) * 0.5f), new Vector2(6, Mathf.Max(4f, top - bottom)));
                    links.Add(link);
                    pending.Add((parent, def, link));
                }
            }

            foreach (var def in CityPerks.All)
            {
                bool wide = Wide(def);
                var size = wide ? new Vector2(FullW, FullH) : new Vector2(HalfW, HalfH);
                var n = new Node { def = def, pos = NodePos(def) };
                int idx = nodes.Count;
                n.root = MenuKit.Group(rt, "Perk" + def.id, n.pos, size);
                n.body = MenuKit.Img(n.root, "frame_solid", Theme.A(Theme.Bg2, 0.96f), Vector2.zero, size, true);
                n.border = MenuKit.Img(n.root, "frame_card_line", Theme.Line, Vector2.zero, size, true);
                Color bc = CityPerks.BranchColor(def.branch);
                if (wide)
                {
                    // keystone: accent bar; capstone: brighter, double bar
                    MenuKit.Img(n.root, "frame_solid", MenuKit.WithAlpha(bc, def.tier == 3 ? 0.6f : 0.35f), new Vector2(0, -FullH * 0.5f - 2), new Vector2(FullW, 4), true);
                    if (def.tier == 3) MenuKit.Img(n.root, "frame_solid", MenuKit.WithAlpha(bc, 0.6f), new Vector2(0, FullH * 0.5f + 2), new Vector2(FullW, 4), true);
                    n.icon = MenuKit.Img(n.root, def.icon, bc, new Vector2(-122, 4), new Vector2(72, 72));
                    n.name = MenuKit.LocLabel(n.root, def.name, 20, Color.white, new Vector2(48, 24), new Vector2(230, 26), TextAnchor.MiddleLeft);
                    n.state = MenuKit.Label(n.root, "", 14, MenuKit.Muted, new Vector2(48, 0), new Vector2(230, 22));
                    n.pips = new Image[def.maxRank];
                    for (int k = 0; k < def.maxRank; k++)
                        n.pips[k] = MenuKit.Img(n.root, "seg", Color.white, new Vector2(-50 + k * 30, -30), new Vector2(22, 14));
                    n.lockIcon = MenuKit.Img(n.root, "icon_lock", MenuKit.Muted, new Vector2(150, -34), new Vector2(20, 20));
                }
                else
                {
                    n.icon = MenuKit.Img(n.root, def.icon, bc, new Vector2(0, 24), new Vector2(50, 50));
                    n.name = MenuKit.LocLabel(n.root, def.name, 15, Color.white, new Vector2(0, -12), new Vector2(158, 22), TextAnchor.MiddleCenter);
                    n.state = MenuKit.Label(n.root, "", 12, MenuKit.Muted, new Vector2(0, -32), new Vector2(158, 18), TextAnchor.MiddleCenter);
                    n.pips = new Image[def.maxRank];
                    float x0 = -(def.maxRank - 1) * 11f;
                    for (int k = 0; k < def.maxRank; k++)
                        n.pips[k] = MenuKit.Img(n.root, "seg", Color.white, new Vector2(x0 + k * 22, -49), new Vector2(16, 9));
                    n.lockIcon = MenuKit.Img(n.root, "icon_lock", MenuKit.Muted, new Vector2(66, 44), new Vector2(18, 18));
                }
                n.flash = MenuKit.Img(n.root, "frame_solid", new Color(1f, 1f, 1f, 0f), Vector2.zero, size, true);
                MenuHotspot.Add(n.body, () => Select(idx, true), () => { Select(idx, false); Buy(); });
                nodes.Add(n);
            }
            foreach (var (from, to, img) in pending)
                linkPairs.Add((nodes.Find(x => x.def.id == from.id), nodes.Find(x => x.def.id == to.id), img));
        }

        void BuildDetail()
        {
            detail = MenuKit.Group(rt, "Detail", new Vector2(640, -20), new Vector2(540, 820));
            MenuKit.Panel(detail, Vector2.zero, new Vector2(540, 820), Theme.Line);
            MenuKit.Header(detail, "COLONY LEVEL", new Vector2(-250, 370), 470, Accent);
            levelText = MenuKit.Label(detail, "", 84, Theme.Text, new Vector2(-150, 290), new Vector2(200, 100), TextAnchor.MiddleCenter);
            UIFactory.Shadow(levelText);
            pointsText = MenuKit.Label(detail, "", 24, Accent, new Vector2(110, 312), new Vector2(280, 32), TextAnchor.MiddleLeft);
            nextText = MenuKit.Label(detail, "", 16, MenuKit.Muted, new Vector2(110, 280), new Vector2(280, 24), TextAnchor.MiddleLeft);
            MenuKit.Img(detail, "icon_city", Accent, new Vector2(-226, 222), new Vector2(26, 26));
            integrityText = MenuKit.Label(detail, "", 17, MenuKit.Text, new Vector2(20, 222), new Vector2(430, 24), TextAnchor.MiddleLeft);
            var ibg = UIFactory.Img(detail, db.uiSolid, Theme.Line);
            UIFactory.Place(ibg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-240, 196), new Vector2(480, 8));
            integrityFill = UIFactory.Img(detail, db.uiSolid, Accent);
            UIFactory.Place(integrityFill.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-240, 196), new Vector2(480, 8));
            var sep = UIFactory.Img(detail, db.uiFade, MenuKit.WithAlpha(Accent, 0.35f));
            UIFactory.Place(sep.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 168), new Vector2(480, 2));

            MenuKit.Img(detail, "frame_solid", Theme.A(Theme.Surface, 0.9f), new Vector2(0, 90), new Vector2(150, 150), true);
            dIcon = MenuKit.Img(detail, null, Color.white, new Vector2(0, 90), new Vector2(108, 108));
            dName = MenuKit.Label(detail, "", 30, Theme.Text, new Vector2(0, 10), new Vector2(500, 40), TextAnchor.MiddleCenter);
            dBranch = MenuKit.Label(detail, "", 16, MenuKit.Muted, new Vector2(0, -20), new Vector2(500, 22), TextAnchor.MiddleCenter);
            dDesc = MenuKit.Label(detail, "", 19, MenuKit.Text, new Vector2(0, -66), new Vector2(470, 66), TextAnchor.UpperCenter, FontStyle.Normal);
            dDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            MenuKit.Img(detail, "frame_solid", Theme.A(Theme.Bg, 0.6f), new Vector2(0, -156), new Vector2(470, 90), true);
            dEffect = MenuKit.Label(detail, "", 14, MenuKit.Muted, new Vector2(0, -126), new Vector2(450, 20), TextAnchor.MiddleCenter);
            dCur = MenuKit.Label(detail, "", 30, MenuKit.Text, new Vector2(-120, -166), new Vector2(180, 40), TextAnchor.MiddleCenter);
            MenuKit.Img(detail, "stat_speed", Accent, new Vector2(0, -166), new Vector2(32, 32));
            dNext = MenuKit.Label(detail, "", 30, MenuKit.Good, new Vector2(120, -166), new Vector2(180, 40), TextAnchor.MiddleCenter);
            dStatus = MenuKit.Label(detail, "", 17, MenuKit.Muted, new Vector2(0, -228), new Vector2(480, 44), TextAnchor.MiddleCenter, FontStyle.Normal);
            dStatus.horizontalOverflow = HorizontalWrapMode.Wrap;

            actionRoot = MenuKit.Group(detail, "Action", new Vector2(0, -322), new Vector2(460, 86));
            actionGlow = MenuKit.Img(actionRoot, "glow_soft", MenuKit.WithAlpha(Accent, 0.1f), Vector2.zero, new Vector2(540, 130));
            actionBg = MenuKit.Img(actionRoot, "button_slant", Accent, Vector2.zero, new Vector2(460, 80));
            actionLabel = MenuKit.Label(actionRoot, "", 26, Theme.OnAccent, Vector2.zero, new Vector2(420, 44), TextAnchor.MiddleCenter);
            MenuHotspot.Add(actionBg, () => hoverAction = 1f, Buy);
        }

        // ------------------------------------------------------------------ state
        public void OnOpen()
        {
            // start on the first perk that can be bought
            selected = 0;
            var c = GameManager.I.Colony;
            for (int i = 0; i < nodes.Count; i++) if (c.CanBuy(nodes[i].def)) { selected = i; break; }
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
            if (sound) GameManager.I.Audio.Play(SfxId.UiMove);
            Refresh();
        }

        public void Refresh()
        {
            var gm = GameManager.I;
            var col = gm.Colony;
            levelText.text = col.Level.ToString();
            pointsText.text = col.Points + "  " + Loc.T(col.Points == 1 ? "PERK POINT" : "PERK POINTS");
            pointsText.color = col.Points > 0 ? MenuKit.Good : MenuKit.Muted;
            nextText.text = Loc.F("NEXT LEVEL: WAVE {0}", col.NextLevelWave(gm.Waves.WaveNumber));
            integrityText.text = Loc.T("CITY") + "   " + Mathf.CeilToInt(gm.Grid.City) + " / " + Mathf.CeilToInt(gm.Grid.MaxCity);
            integrityFill.rectTransform.sizeDelta = new Vector2(480f * Mathf.Clamp01(gm.Grid.City / gm.Grid.MaxCity), 8f);

            for (int b = 0; b < 3; b++) branchSpent[b].text = col.SpentIn((CityBranch)b) + " P";

            foreach (var n in nodes)
            {
                int rank = col.Rank(n.def.id);
                bool unlocked = col.Unlocked(n.def);
                bool maxed = col.Maxed(n.def);
                Color bc = CityPerks.BranchColor(n.def.branch);
                for (int k = 0; k < n.pips.Length; k++) n.pips[k].color = k < rank ? bc : Theme.Line;
                n.icon.color = unlocked ? bc : Theme.TextFaint;
                n.lockIcon.enabled = !unlocked;
                n.state.text = maxed ? Loc.T("MAXED") : !unlocked ? Loc.T(ColonyDevelopment.LockReason(n.def))
                    : Loc.T("LV") + " " + rank + "/" + n.def.maxRank + "  ·  " + col.NextCost(n.def) + " P";
                n.state.color = maxed ? MenuKit.Good : unlocked ? MenuKit.Text : MenuKit.Muted;
                n.name.color = unlocked ? Color.white : MenuKit.Muted;
            }
            foreach (var (from, to, img) in linkPairs)
                img.color = col.Unlocked(to.def) ? MenuKit.WithAlpha(CityPerks.BranchColor(to.def.branch), 0.7f) : Theme.Line;

            var d = nodes[selected].def;
            int r = col.Rank(d.id);
            bool smax = col.Maxed(d);
            bool sunl = col.Unlocked(d);
            dIcon.sprite = MenuKit.S(d.icon);
            dIcon.color = CityPerks.BranchColor(d.branch);
            dName.text = Loc.T(d.name);
            dBranch.text = UIFactory.Spaced(Loc.T(CityPerks.BranchName(d.branch))) + "   ·   " + Loc.T(d.tier == 0 ? "BASE" : d.tier == 1 ? "ADVANCED" : d.tier == 2 ? "KEYSTONE" : "CAPSTONE");
            dBranch.color = CityPerks.BranchColor(d.branch);
            dDesc.text = Loc.T(d.description);
            dEffect.text = UIFactory.Spaced(Loc.T(d.effect));
            dCur.text = col.EffectValue(d.id, r);
            dNext.text = smax ? "—" : col.EffectValue(d.id, r + 1);

            string status;
            if (smax) { status = Loc.T("MAX LEVEL"); SetAction("MAX LEVEL", Theme.Surface, Theme.TextFaint, 0f); }
            else if (!sunl) { status = Loc.T(ColonyDevelopment.LockReason(d)); SetAction("LOCKED", Theme.Surface, Theme.TextFaint, 0f); }
            else if (col.Points < col.NextCost(d))
            {
                status = Loc.F("Needs {0} perk points. Points come with every colony level (bosses and supply runs).", col.NextCost(d));
                SetAction(col.Points <= 0 ? "NO PERK POINTS" : "NOT ENOUGH POINTS", Theme.A(Theme.Danger * 0.55f, 1f), Theme.Text, 0f);
            }
            else { status = Loc.F("Costs {0} perk points. Takes effect immediately.", col.NextCost(d)); SetAction("DEVELOP", Accent, Theme.OnAccent, 0.1f); }
            dStatus.text = status;
        }

        void SetAction(string key, Color bg, Color fg, float glow)
        {
            actionLabel.text = Loc.T(key);
            actionBg.color = bg;
            actionLabel.color = fg;
            actionGlow.color = MenuKit.WithAlpha(bg, glow);
        }

        void Buy()
        {
            var n = nodes[selected];
            var col = GameManager.I.Colony;
            if (!col.Buy(n.def))
            {
                GameManager.I.Audio.Play(SfxId.UiBack);
                UIShake.Kick(n.root);
                UIShake.Kick(actionRoot);
                statusFlash = 1f;
                return;
            }
            GameManager.I.Audio.Play(SfxId.Highscore);
            GameManager.I.Audio.Play(SfxId.ShieldUp, 0.6f, 1.2f);
            MenuKit.SetAlpha(n.flash, 0.9f);
            Burst(n.pos, CityPerks.BranchColor(n.def.branch));
            ops.Refresh();
        }

        /// <summary>Automated test: buys the first affordable perk (the parked mouse cursor may hover a locked one).</summary>
        public void BuyForTest()
        {
            var c = GameManager.I.Colony;
            for (int i = 0; i < nodes.Count; i++) if (c.CanBuy(nodes[i].def)) { selected = i; break; }
            Buy();
        }

        void Burst(Vector2 at, Color color)
        {
            int count = MenuKit.ReducedMotion ? 6 : sparks.Count;
            for (int k = 0; k < count; k++)
            {
                var s = sparks[k];
                float a = k / (float)count * Mathf.PI * 2f;
                s.rt.anchoredPosition = at;
                s.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(200f, 480f) * Mathf.Max(0.3f, MenuKit.Motion);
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
                Vector2 from = nodes[selected].pos;
                for (int i = 0; i < nodes.Count; i++)
                {
                    if (i == selected) continue;
                    Vector2 d = nodes[i].pos - from;
                    float along = Vector2.Dot(d, dir);
                    if (along <= 1f) continue;
                    float score = along + Mathf.Abs(Vector2.Dot(d, new Vector2(-dir.y, dir.x))) * 2f;
                    if (score < bestScore) { bestScore = score; best = i; }
                }
                if (best >= 0) Select(best, true);
            }
            else if (GameInput.UiSubmit) Buy();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            float m = MenuKit.Motion;
            var col = GameManager.I.Colony;
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                n.sel = Mathf.MoveTowards(n.sel, i == selected ? 1f : 0f, dt * 6f);
                Color bc = CityPerks.BranchColor(n.def.branch);
                bool buyable = col.CanBuy(n.def);
                float pulse = buyable ? 0.25f + 0.2f * Mathf.Sin(t * 3f + i) * m : 0f;
                n.border.color = Color.Lerp(MenuKit.WithAlpha(bc, 0.35f + pulse), bc, n.sel);
                n.body.color = Color.Lerp(Theme.A(Theme.Bg2, 0.96f), Theme.A(Theme.SurfaceHi, 0.97f), n.sel);
                n.border.color = Color.Lerp(Theme.Line, bc, n.sel);
                n.root.localScale = Vector3.one * (1f + 0.04f * n.sel);
                n.flash.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(n.flash.color.a, 0f, dt * 2.5f));
            }
            statusFlash = Mathf.MoveTowards(statusFlash, 0f, dt * 2f);
            dStatus.color = Color.Lerp(MenuKit.Muted, MenuKit.Bad, statusFlash);

            hoverAction = Mathf.MoveTowards(hoverAction, 0f, dt * 2f);
            hoverContinue = Mathf.MoveTowards(hoverContinue, 0f, dt * 2f);
            actionRoot.localScale = Vector3.one * (1f + 0.03f * hoverAction);
            continueBg.color = Color.Lerp(Theme.Surface, Theme.SurfaceHi, hoverContinue);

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
