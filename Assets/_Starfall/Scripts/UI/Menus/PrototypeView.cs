using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// Prototypes – "Experimental lab · black market". Four rotating one-run modules on the shelf, one of them
    /// reservable so it survives the next rotation, a paid reroll, and the loadout for the next run (3 slots).
    /// Bought modules are consumed when the run starts; the shelf rotates afterwards (see <see cref="Prototypes"/>).
    /// </summary>
    public class PrototypeView : MonoBehaviour, IOpsView
    {
        class Tile
        {
            public RectTransform root;
            public Image body, border, icon, rule, flash, lockIcon, stamp, plate;
            public Text name, rarity, cost, desc, stampText;
            public float sel;
        }

        static readonly string[] Rarities = { "COMMON", "RARE", "EPIC" };
        static readonly Color[] RarityColors = { Theme.TextDim, Theme.Accent, Theme.Accent2 };
        public static readonly Color Accent = new Color(0.72f, 0.58f, 1f);

        // 0-3 shelf, 4-6 loadout, 7 reroll
        static readonly Vector2[] Slots =
        {
            new Vector2(-735, 128), new Vector2(-455, 128), new Vector2(-175, 128), new Vector2(105, 128),
            new Vector2(-735, -276), new Vector2(-455, -276), new Vector2(-175, -276), new Vector2(105, -276),
        };
        const int Reroll = 7;

        OpsScreen ops;
        GameDatabase db;
        CanvasGroup group;
        RectTransform rt, actionRoot, lockRoot;
        readonly List<Tile> tiles = new List<Tile>();
        Image dIcon, dRing, actionBg, actionGlow, lockBg, continueBg;
        Text dName, dRarity, dDesc, dCost, dBalance, dAfter, dNote, actionLabel, lockLabel, rerollCost, loadoutCount;
        CountingText balanceCounter;
        int selected;
        float hoverAction, hoverLock, hoverContinue;

        public bool Busy => false;

        public void Build(OpsScreen owner)
        {
            ops = owner;
            db = owner.Db;
            rt = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();

            MenuKit.LocLabel(rt, "EXPERIMENTAL LAB · ONE-RUN MODULES", 18, Accent, new Vector2(-590, 405), new Vector2(640, 28), TextAnchor.MiddleLeft, true);
            MenuKit.Header(rt, "TODAY ON THE SHELF", new Vector2(-880, 352), 560, Accent);
            MenuKit.Header(rt, "NEXT RUN LOADOUT", new Vector2(-880, -128), 560, MenuKit.Cyan);
            loadoutCount = MenuKit.Label(rt, "", 18, MenuKit.Muted, new Vector2(140, -128), new Vector2(200, 26), TextAnchor.MiddleRight);
            for (int i = 0; i < Prototypes.Offers; i++) BuildShelfTile(i);
            for (int i = 0; i < Prototypes.Slots; i++) BuildLoadoutTile(i);
            BuildRerollTile();
            BuildTerminal();

            var back = MenuKit.Group(rt, "Back", new Vector2(-320, -450), new Vector2(420, 70));
            continueBg = MenuKit.Img(back, "button_slant", Theme.Surface, Vector2.zero, new Vector2(420, 64));
            MenuKit.LocLabel(back, "BACK", 24, MenuKit.Text, Vector2.zero, new Vector2(380, 40), TextAnchor.MiddleCenter, true);
            MenuHotspot.Add(continueBg, () => hoverContinue = 1f, () => ops.Back());
        }

        Tile NewTile(int index, Vector2 size)
        {
            int idx = index;
            var t = new Tile();
            t.root = MenuKit.Group(rt, "Tile" + index, Slots[index], size);
            t.body = MenuKit.Img(t.root, "frame_solid", Theme.A(Theme.Bg2, 0.96f), Vector2.zero, size, true);
            t.border = MenuKit.Img(t.root, "frame_card_line", Theme.Line, Vector2.zero, size, true);
            t.border.raycastTarget = false;
            t.rule = UIFactory.Img(t.root, db.uiSolid, Theme.Line);
            UIFactory.Place(t.rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -1), new Vector2(size.x - 50, 4));
            t.flash = MenuKit.Img(t.root, "frame_solid", new Color(1f, 1f, 1f, 0f), Vector2.zero, size, true);
            t.flash.raycastTarget = false;
            MenuHotspot.Add(t.body, () => Select(idx, true), () => { Select(idx, false); Primary(); });
            tiles.Add(t);
            return t;
        }

        void BuildShelfTile(int i)
        {
            var t = NewTile(i, new Vector2(260, 372));
            t.rarity = MenuKit.Label(t.root, "", 14, MenuKit.Muted, new Vector2(0, 160), new Vector2(230, 22), TextAnchor.MiddleLeft);
            t.lockIcon = MenuKit.Img(t.root, "icon_lock", MenuKit.Amber, new Vector2(104, 160), new Vector2(22, 22));
            t.plate = MenuKit.Img(t.root, "frame_solid", Theme.A(Theme.Surface, 0.9f), new Vector2(0, 66), new Vector2(124, 124), true);
            t.icon = MenuKit.Img(t.root, null, Color.white, new Vector2(0, 66), new Vector2(92, 92));
            t.icon.preserveAspect = true;
            t.name = MenuKit.Label(t.root, "", 22, Theme.Text, new Vector2(0, -26), new Vector2(236, 30), TextAnchor.MiddleCenter);
            t.desc = MenuKit.Label(t.root, "", 16, MenuKit.Steel, new Vector2(0, -88), new Vector2(226, 84), TextAnchor.UpperCenter, FontStyle.Normal);
            t.desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            var tag = MenuKit.Img(t.root, "frame_solid", Theme.A(Theme.Bg, 0.7f), new Vector2(0, -158), new Vector2(170, 40), true);
            MenuKit.Img(tag.transform, "icon_credit", MenuKit.Gold, new Vector2(-54, 0), new Vector2(24, 24));
            t.cost = MenuKit.Label(tag.transform, "", 22, MenuKit.Gold, new Vector2(14, 0), new Vector2(120, 30), TextAnchor.MiddleCenter);
            t.stamp = MenuKit.Img(t.root, "frame_card_line", MenuKit.Muted, new Vector2(0, 40), new Vector2(190, 60), true);
            t.stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 12f);
            t.stampText = MenuKit.LocLabel(t.stamp.transform, "SOLD OUT", 24, MenuKit.Muted, Vector2.zero, new Vector2(180, 50), TextAnchor.MiddleCenter, true);
        }

        void BuildLoadoutTile(int i)
        {
            var t = NewTile(Prototypes.Offers + i, new Vector2(260, 170));
            t.rarity = MenuKit.Label(t.root, "", 14, MenuKit.Muted, new Vector2(0, 64), new Vector2(230, 22), TextAnchor.MiddleLeft);
            t.plate = MenuKit.Img(t.root, "frame_solid", Theme.A(Theme.Surface, 0.9f), new Vector2(-72, -14), new Vector2(84, 84), true);
            t.icon = MenuKit.Img(t.root, null, Color.white, new Vector2(-72, -14), new Vector2(62, 62));
            t.icon.preserveAspect = true;
            t.name = MenuKit.Label(t.root, "", 19, Theme.Text, new Vector2(52, -6), new Vector2(140, 56), TextAnchor.MiddleLeft);
            t.name.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.desc = MenuKit.Label(t.root, "", 15, MenuKit.Muted, new Vector2(52, -50), new Vector2(140, 22), TextAnchor.MiddleLeft, FontStyle.Normal);
        }

        void BuildRerollTile()
        {
            var t = NewTile(Reroll, new Vector2(260, 170));
            t.rarity = MenuKit.LocLabel(t.root, "SHELF", 14, MenuKit.Muted, new Vector2(0, 64), new Vector2(230, 22), TextAnchor.MiddleLeft, true);
            t.icon = MenuKit.Img(t.root, "icon_reroll", Accent, new Vector2(0, 10), new Vector2(54, 54));
            if (t.icon.sprite == null) t.icon.sprite = MenuKit.S("perk_reroll");
            t.name = MenuKit.LocLabel(t.root, "REROLL", 22, Theme.Text, new Vector2(0, -36), new Vector2(236, 30), TextAnchor.MiddleCenter, true);
            var tag = MenuKit.Group(t.root, "Cost", new Vector2(0, -66), new Vector2(160, 26));
            MenuKit.Img(tag, "icon_credit", MenuKit.Gold, new Vector2(-40, 0), new Vector2(20, 20));
            rerollCost = MenuKit.Label(tag, "", 20, MenuKit.Gold, new Vector2(16, 0), new Vector2(110, 26), TextAnchor.MiddleCenter);
        }

        void BuildTerminal()
        {
            var term = MenuKit.Group(rt, "Terminal", new Vector2(600, -40), new Vector2(600, 800));
            MenuKit.Panel(term, Vector2.zero, new Vector2(600, 800), Theme.Line);
            MenuKit.Header(term, "PROTOTYPE FILE", new Vector2(-280, 360), 520, Accent);

            var ringRoot = MenuKit.Group(term, "Ring", new Vector2(0, 215), new Vector2(240, 240));
            dRing = MenuKit.Img(ringRoot, "holo_ring", MenuKit.WithAlpha(Accent, 0.22f), Vector2.zero, new Vector2(240, 240));
            Ambient.Add(dRing, spin: 6f);
            dIcon = MenuKit.Img(term, null, Color.white, new Vector2(0, 215), new Vector2(128, 128));
            dIcon.preserveAspect = true;
            dRarity = MenuKit.Label(term, "", 16, MenuKit.Muted, new Vector2(0, 76), new Vector2(520, 24), TextAnchor.MiddleCenter);
            dName = MenuKit.Label(term, "", 34, Theme.Text, new Vector2(0, 42), new Vector2(560, 46), TextAnchor.MiddleCenter);
            UIFactory.Shadow(dName);
            dDesc = MenuKit.Label(term, "", 20, MenuKit.Text, new Vector2(0, -30), new Vector2(510, 96), TextAnchor.UpperCenter, FontStyle.Normal);
            dDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            dNote = MenuKit.Label(term, "", 16, MenuKit.Muted, new Vector2(0, -112), new Vector2(520, 44), TextAnchor.MiddleCenter, FontStyle.Normal);
            dNote.horizontalOverflow = HorizontalWrapMode.Wrap;

            float ly = -164;
            string[] labels = { "COST", "BALANCE", "REMAINING" };
            var vals = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                MenuKit.LocLabel(term, labels[i], 18, MenuKit.Muted, new Vector2(-130, ly - i * 34), new Vector2(260, 28), TextAnchor.MiddleLeft, true);
                MenuKit.Img(term, "icon_credit", MenuKit.Gold, new Vector2(110, ly - i * 34), new Vector2(22, 22));
                vals[i] = MenuKit.Label(term, "", 22, Color.white, new Vector2(190, ly - i * 34), new Vector2(140, 28), TextAnchor.MiddleRight);
            }
            dCost = vals[0];
            dBalance = vals[1];
            dAfter = vals[2];
            balanceCounter = dBalance.gameObject.AddComponent<CountingText>();
            balanceCounter.text = dBalance;

            actionRoot = MenuKit.Group(term, "Action", new Vector2(0, -296), new Vector2(480, 84));
            actionGlow = MenuKit.Img(actionRoot, "glow_soft", MenuKit.WithAlpha(Accent, 0.1f), Vector2.zero, new Vector2(560, 130));
            actionBg = MenuKit.Img(actionRoot, "button_slant", Accent, Vector2.zero, new Vector2(480, 78));
            actionLabel = MenuKit.Label(actionRoot, "", 26, Theme.OnAccent, Vector2.zero, new Vector2(420, 44), TextAnchor.MiddleCenter);
            MenuHotspot.Add(actionBg, () => hoverAction = 1f, Primary);

            lockRoot = MenuKit.Group(term, "Reserve", new Vector2(0, -370), new Vector2(480, 56));
            lockBg = MenuKit.Img(lockRoot, "button_slant", Theme.Surface, Vector2.zero, new Vector2(400, 52));
            lockLabel = MenuKit.Label(lockRoot, "", 20, MenuKit.Text, Vector2.zero, new Vector2(380, 34), TextAnchor.MiddleCenter);
            MenuHotspot.Add(lockBg, () => hoverLock = 1f, ToggleLock);
        }

        // ------------------------------------------------------------------ state
        public void OnOpen()
        {
            Prototypes.Validate();
            selected = 0;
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
            if (sound) GameManager.I.Audio.Play(SfxId.UiMove);
            Refresh();
        }

        static ProtoDef LoadoutAt(int i)
        {
            var l = SaveSystem.Meta.protoLoadout;
            return l != null && i >= 0 && i < l.Count ? Prototypes.All[l[i]] : null;
        }

        void Paint(Tile t, ProtoDef d, bool dim)
        {
            Color rc = d != null ? RarityColors[d.rarity] : Theme.Line;
            t.rule.color = d != null && d.rarity > 0 ? rc : Theme.Line;
            t.icon.enabled = d != null;
            if (d != null)
            {
                t.icon.sprite = MenuKit.S(d.icon);
                t.icon.color = dim ? MenuKit.WithAlpha(Color.white, 0.4f) : Color.white;
                t.plate.color = Theme.A(Color.Lerp(Theme.Surface, rc, d.rarity == 0 ? 0f : 0.2f), 0.92f);
            }
            else if (t.plate != null) t.plate.color = Theme.A(Theme.Surface, 0.35f);
        }

        public void Refresh()
        {
            Prototypes.Validate();
            var m = SaveSystem.Meta;
            for (int i = 0; i < Prototypes.Offers; i++)
            {
                var t = tiles[i];
                var d = Prototypes.Offer(i);
                bool afford = d != null && m.credits >= d.Price;
                Paint(t, d, d != null && !afford);
                t.name.text = d != null ? d.Name : "";
                t.desc.text = d != null ? d.Description : "";
                t.rarity.text = d != null ? UIFactory.Spaced(Loc.T(Rarities[d.rarity])) : "";
                t.rarity.color = d != null ? RarityColors[d.rarity] : MenuKit.Muted;
                t.cost.text = d != null ? d.Price.ToString("N0") : "—";
                t.cost.color = d == null ? MenuKit.Muted : afford ? MenuKit.Gold : MenuKit.Bad;
                t.stamp.gameObject.SetActive(d == null);
                t.lockIcon.enabled = d != null && m.marketLocked == i;
            }
            for (int i = 0; i < Prototypes.Slots; i++)
            {
                var t = tiles[Prototypes.Offers + i];
                var d = LoadoutAt(i);
                Paint(t, d, false);
                t.name.text = d != null ? d.Name : Loc.T("EMPTY SLOT");
                t.name.color = d != null ? Theme.Text : MenuKit.Muted;
                t.rarity.text = UIFactory.Spaced(Loc.T("SLOT") + " " + (i + 1));
                t.rarity.color = d != null ? RarityColors[d.rarity] : MenuKit.Muted;
                t.desc.text = d != null ? Loc.T("READY FOR LAUNCH") : "";
            }
            loadoutCount.text = m.protoLoadout.Count + " / " + Prototypes.Slots;
            rerollCost.text = Prototypes.RerollCost.ToString("N0");
            rerollCost.color = m.credits >= Prototypes.RerollCost ? MenuKit.Gold : MenuKit.Bad;
            RefreshTerminal();
        }

        void RefreshTerminal()
        {
            var m = SaveSystem.Meta;
            balanceCounter.Set(m.credits);
            ProtoDef d = null;
            int cost = 0;
            string action, note = "";
            bool enabled = true;
            bool showLock = false;
            if (selected < Prototypes.Offers)
            {
                d = Prototypes.Offer(selected);
                cost = d != null ? d.Price : 0;
                showLock = d != null;
                if (d == null) { action = Loc.T("SOLD OUT"); enabled = false; note = Loc.T("New stock arrives after your next run."); }
                else if (Prototypes.LoadoutFull) { action = Loc.T("LOADOUT FULL"); enabled = false; }
                else if (m.credits < cost) { action = Loc.T("INSUFFICIENT CREDITS"); enabled = false; }
                else action = Loc.T("BUY FOR NEXT RUN");
                if (d != null && m.marketLocked == selected) note = Loc.T("Reserved – stays on the shelf when the stock rotates.");
            }
            else if (selected < Reroll)
            {
                d = LoadoutAt(selected - Prototypes.Offers);
                cost = d != null ? -d.Price : 0;
                if (d == null) { action = Loc.T("EMPTY SLOT"); enabled = false; note = Loc.T("Buy a prototype from the shelf to fill this slot."); }
                else { action = Loc.T("RETURN (FULL REFUND)"); note = Loc.T("Consumed when the next run starts."); }
            }
            else
            {
                cost = Prototypes.RerollCost;
                enabled = m.credits >= cost;
                action = enabled ? Loc.T("REROLL SHELF") : Loc.T("INSUFFICIENT CREDITS");
                note = Loc.T(m.marketLocked >= 0 ? "New offers for every slot except the reserved one. The price rises with every reroll." : "New offers for all slots. The price rises with every reroll.");
            }
            if (DailyChallenge.Active == false && string.IsNullOrEmpty(note)) note = Loc.T("Daily challenges ignore prototypes.");

            dIcon.enabled = true;
            if (d != null)
            {
                dIcon.sprite = MenuKit.S(d.icon);
                dIcon.color = Color.white;
                dName.text = d.Name;
                dDesc.text = d.Description;
                dRarity.text = UIFactory.Spaced(Loc.T(Rarities[d.rarity]) + "  ·  " + Loc.T("ONE RUN"));
                dRarity.color = RarityColors[d.rarity];
            }
            else if (selected == Reroll)
            {
                dIcon.sprite = tiles[Reroll].icon.sprite;
                dIcon.color = Accent;
                dName.text = Loc.T("REROLL");
                dDesc.text = Loc.T("Replace the shelf with fresh prototypes.");
                dRarity.text = UIFactory.Spaced(Loc.T("SHELF"));
                dRarity.color = MenuKit.Muted;
            }
            else
            {
                dIcon.enabled = false;
                dName.text = "—";
                dDesc.text = "";
                dRarity.text = "";
            }
            dNote.text = note;
            bool refund = cost < 0;
            dCost.text = cost == 0 ? "—" : (refund ? "+" : "") + Mathf.Abs(cost).ToString("N0");
            dCost.color = refund ? MenuKit.Good : Color.white;
            int after = m.credits - cost;
            dAfter.text = cost == 0 ? "—" : after.ToString("N0");
            dAfter.color = cost == 0 ? MenuKit.Muted : after >= 0 ? MenuKit.Good : MenuKit.Bad;

            actionLabel.text = action;
            if (!enabled)
            {
                actionBg.color = Theme.Surface;
                actionLabel.color = MenuKit.Muted;
                actionGlow.color = new Color(0, 0, 0, 0);
            }
            else
            {
                Color c = refund ? MenuKit.Cyan : Accent;
                actionBg.color = c;
                actionLabel.color = Theme.OnAccent;
                actionGlow.color = MenuKit.WithAlpha(c, 0.4f);
            }
            lockRoot.gameObject.SetActive(showLock);
            if (showLock) lockLabel.text = Loc.T(m.marketLocked == selected ? "RELEASE RESERVATION" : "RESERVE");
        }

        // ------------------------------------------------------------------ actions
        void Primary()
        {
            var gm = GameManager.I;
            if (selected < Prototypes.Offers)
            {
                if (!Prototypes.Buy(selected)) { Deny(); return; }
                gm.Audio.Play(SfxId.Highscore);
                gm.Audio.Play(SfxId.PowerUp, 0.7f);
                ops.FlashCredits(false);
                MenuKit.SetAlpha(tiles[selected].flash, 0.9f);
                int slot = SaveSystem.Meta.protoLoadout.Count - 1;
                if (slot >= 0) MenuKit.SetAlpha(tiles[Prototypes.Offers + slot].flash, 0.9f);
            }
            else if (selected < Reroll)
            {
                int i = selected - Prototypes.Offers;
                if (LoadoutAt(i) == null) { Deny(); return; }
                Prototypes.Refund(i);
                gm.Audio.Play(SfxId.UiBack, 0.8f, 1.2f);
                ops.FlashCredits(false);
            }
            else
            {
                if (!Prototypes.Reroll()) { Deny(); return; }
                gm.Audio.Play(SfxId.WaveStart, 0.5f, 1.5f);
                ops.FlashCredits(false);
                for (int k = 0; k < Prototypes.Offers; k++)
                {
                    if (k == SaveSystem.Meta.marketLocked) continue;
                    MenuKit.SetAlpha(tiles[k].flash, 0.8f);
                    UIShake.Kick(tiles[k].root, 0.4f);
                }
            }
            ops.Refresh();
        }

        void Deny()
        {
            GameManager.I.Audio.Play(SfxId.UiBack);
            UIShake.Kick(tiles[selected].root);
            UIShake.Kick(actionRoot);
            if (selected == Reroll || selected < Prototypes.Offers) ops.FlashCredits(true);
        }

        void ToggleLock()
        {
            if (selected >= Prototypes.Offers || Prototypes.Offer(selected) == null) return;
            Prototypes.ToggleLock(selected);
            GameManager.I.Audio.Play(SfxId.UiSelect, 0.8f, 1.3f);
            UIShake.Kick(tiles[selected].root, 0.3f);
            Refresh();
        }

        /// <summary>Automated test hook: buys the first affordable offer.</summary>
        public void BuyForTest()
        {
            for (int i = 0; i < Prototypes.Offers; i++)
                if (Prototypes.CanBuy(i)) { selected = i; Primary(); return; }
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
                return;
            }
            if (GameInput.UiSubmit) { Primary(); return; }
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            if ((kb != null && kb.rKey.wasPressedThisFrame) || (gp != null && gp.buttonNorth.wasPressedThisFrame)) ToggleLock();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            float m = MenuKit.Motion;
            int locked = SaveSystem.Meta.marketLocked;
            for (int i = 0; i < tiles.Count; i++)
            {
                var c = tiles[i];
                c.sel = Mathf.MoveTowards(c.sel, i == selected ? 1f : 0f, dt * 6f);
                Color focus = i == Reroll ? Accent : i >= Prototypes.Offers ? MenuKit.Cyan : Accent;
                Color idle = i == locked && i < Prototypes.Offers ? MenuKit.WithAlpha(MenuKit.Amber, 0.7f) : Theme.Line;
                c.border.color = Color.Lerp(idle, focus, c.sel);
                c.body.color = Color.Lerp(Theme.A(Theme.Bg2, 0.96f), Theme.A(Theme.SurfaceHi, 0.97f), c.sel);
                c.root.localScale = Vector3.one * (1f + 0.035f * c.sel);
                c.flash.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(c.flash.color.a, 0f, dt * 2.5f));
                if (i < Prototypes.Offers && c.icon.enabled)
                    c.icon.rectTransform.anchoredPosition = new Vector2(0f, 66f + Mathf.Sin(t * 2f + i) * 4f * c.sel * m);
            }
            hoverAction = Mathf.MoveTowards(hoverAction, 0f, dt * 2f);
            hoverLock = Mathf.MoveTowards(hoverLock, 0f, dt * 2f);
            hoverContinue = Mathf.MoveTowards(hoverContinue, 0f, dt * 2f);
            actionRoot.localScale = Vector3.one * (1f + 0.03f * hoverAction);
            lockBg.color = Color.Lerp(locked == selected ? Theme.A(MenuKit.Amber * 0.45f, 1f) : Theme.Surface, Theme.SurfaceHi, hoverLock);
            continueBg.color = Color.Lerp(Theme.Surface, Theme.SurfaceHi, hoverContinue);
            var g = actionGlow.color;
            if (g.a > 0.01f)
            {
                g.a = 0.25f + 0.15f * Mathf.Sin(t * 2.4f) * m + 0.3f * hoverAction;
                actionGlow.color = g;
            }
        }
    }
}
