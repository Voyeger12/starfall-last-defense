using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// Hangar – "Dock 07 · Aegis launch bay". The selected ship floats over the launch pad as the focal point;
    /// the fleet roster sits on the left, the technical readout on the right, threat level and the
    /// contextual launch / unlock action along the bottom.
    /// Uses the existing Progression / SaveSystem data; no gameplay logic lives here.
    /// </summary>
    public class HangarView : MonoBehaviour, IOpsView
    {
        class Tile
        {
            public RectTransform root;
            public Image body, border, accent, thumb, lockIcon;
            public Text name, status;
            public float sel;
            public float baseY;
        }

        class StatRow
        {
            public SegmentBar bar;
            public Text value;
        }

        OpsScreen ops;
        GameDatabase db;
        CanvasGroup group;
        RectTransform rt;

        readonly List<Tile> tiles = new List<Tile>();
        readonly StatRow[] stats = new StatRow[5];
        RectTransform shipRoot, ringRoot, fleetPanel, dataPanel, diffRoot;
        Image ship, shipGlow, padGlow, ring, beam, fleetFocus, diffFocus, contactShadow;
        Text shipName, shipRole, shipStatus, weaponText, traitText, descText, diffMult, diffDesc;
        readonly List<Image> flames = new List<Image>();
        Image[] diffSegs = new Image[4];
        Text[] diffNames = new Text[4];
        Image[] diffLocks = new Image[4];
        Image primaryBg, primaryGlow, primaryCredit;
        Text primaryLabel, primaryCost;
        RectTransform primaryRoot;
        Image backBg;

        int view;          // ship currently shown
        int zone;          // 0 fleet, 1 threat level
        float shipAnim = 1f;
        float shipDir;
        float primaryPulse;
        float hoverPrimary, hoverBack;

        public bool Busy { get; private set; }


        public void Build(OpsScreen owner)
        {
            ops = owner;
            db = owner.Db;
            rt = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();

            MenuKit.LocLabel(rt, "DOCK 07 · AEGIS LAUNCH BAY", 18, MenuKit.Steel, new Vector2(-590, 405), new Vector2(640, 28), TextAnchor.MiddleLeft, true);

            BuildShowcase();
            BuildFleet();
            BuildData();
            BuildThreat();
            BuildActions();
        }

        // ------------------------------------------------------------------ build
        void BuildShowcase()
        {
            // light from the ceiling lamp onto the pad
            beam = MenuKit.Img(rt, "light_beam", new Color(0.7f, 0.85f, 0.95f, 0f), new Vector2(0, 140), new Vector2(620, 820));
            padGlow = MenuKit.Img(rt, "glow_soft", Theme.A(Theme.Accent, 0f), new Vector2(0, -238), new Vector2(980, 230));

            // holo ring lying on the pad: rotating child inside a flattened parent
            ringRoot = MenuKit.Group(rt, "Ring", new Vector2(0, -238), new Vector2(820, 820));
            ringRoot.localScale = new Vector3(1f, 0.19f, 1f);
            ring = MenuKit.Img(ringRoot, "holo_ring", Theme.A(Theme.Accent, 0.3f), Vector2.zero, new Vector2(820, 820));
            Ambient.Add(ring, spin: 4f);

            contactShadow = MenuKit.Img(rt, "glow_soft", new Color(0f, 0f, 0f, 0.75f), new Vector2(0, -232), new Vector2(460, 70));
            shipRoot = MenuKit.Group(rt, "Ship", new Vector2(0, -70), new Vector2(420, 420));
            shipGlow = MenuKit.Img(shipRoot, "glow_soft", Theme.A(Theme.Accent, 0.1f), new Vector2(0, -40), new Vector2(520, 420));
            ship = MenuKit.Img(shipRoot, null, Color.white, Vector2.zero, new Vector2(340, 340));
            ship.sprite = db.lifeIcon;
            ship.preserveAspect = true;
            Ambient.Add(shipRoot, bob: 5f, speed: 1.1f);
            for (int i = 0; i < 4; i++)
            {
                var flame = MenuKit.Img(shipRoot, "glow_soft", new Color(0.4f, 0.85f, 1f, 0.55f), Vector2.zero, new Vector2(40, 50));
                flame.transform.SetAsFirstSibling();
                Ambient.Add(flame, pulse: 0.5f, speed: 6f + i);
                flames.Add(flame);
            }

            shipName = MenuKit.Label(rt, "", 64, Theme.Text, new Vector2(0, 318), new Vector2(900, 80), TextAnchor.MiddleCenter);
            UIFactory.Shadow(shipName);
            shipRole = MenuKit.Label(rt, "", 20, Theme.TextDim, new Vector2(0, 268), new Vector2(900, 30), TextAnchor.MiddleCenter);
            shipStatus = MenuKit.Label(rt, "", 20, MenuKit.Gold, new Vector2(0, -322), new Vector2(700, 30), TextAnchor.MiddleCenter);
            UIFactory.Shadow(shipStatus);
        }

        void BuildFleet()
        {
            fleetPanel = MenuKit.Group(rt, "Fleet", new Vector2(-700, 20), new Vector2(420, 640));
            fleetFocus = MenuKit.Img(fleetPanel, "frame_card_line", MenuKit.WithAlpha(MenuKit.Cyan, 0f), Vector2.zero, new Vector2(436, 656), true);
            MenuKit.Panel(fleetPanel, Vector2.zero, new Vector2(420, 640), new Color(0.45f, 0.65f, 0.85f, 0.9f));
            MenuKit.Header(fleetPanel, "FLEET", new Vector2(-195, 290), 340, MenuKit.Cyan);
            float y = 254f;
            ShipClass? current = null;
            for (int i = 0; i < db.ships.Count; i++)
            {
                int idx = i;
                var def = db.ships[i];
                if (current != def.shipClass)
                {
                    // class headings belong to the group below: more air above, less below
                    if (current != null) y -= 22f;
                    current = def.shipClass;
                    Color cc = ClassColor(def.shipClass);
                    MenuKit.Img(fleetPanel, "seg", cc, new Vector2(-178, y), new Vector2(8, 16));
                    MenuKit.LocLabel(fleetPanel, ShipArsenal.ClassName(def.shipClass), 15, cc, new Vector2(-10, y), new Vector2(320, 22), TextAnchor.MiddleLeft, true);
                    y -= 24f;
                }
                var t = new Tile { baseY = y - 26f };
                t.root = MenuKit.Group(fleetPanel, "Ship" + i, new Vector2(0, t.baseY), new Vector2(370, 56));
                t.body = MenuKit.Img(t.root, "frame_solid", Theme.A(Theme.Bg2, 0.92f), Vector2.zero, new Vector2(370, 56), true);
                t.border = MenuKit.Img(t.root, "frame_card_line", MenuKit.Steel, Vector2.zero, new Vector2(370, 56), true);
                t.accent = MenuKit.Img(t.root, "seg", MenuKit.Cyan, new Vector2(-180, 0), new Vector2(8, 40));
                t.thumb = MenuKit.Img(t.root, null, Color.white, new Vector2(-138, 0), new Vector2(46, 46));
                t.thumb.sprite = def.sprite != null ? def.sprite : db.lifeIcon;
                t.thumb.preserveAspect = true;
                t.name = MenuKit.Label(t.root, def.name, 22, Color.white, new Vector2(-10, 0), new Vector2(170, 30));
                t.status = MenuKit.Label(t.root, "", 17, MenuKit.Muted, new Vector2(110, 0), new Vector2(120, 26), TextAnchor.MiddleRight);
                t.lockIcon = MenuKit.Img(t.root, "icon_lock", MenuKit.Muted, new Vector2(70, 0), new Vector2(20, 20));
                MenuHotspot.Add(t.body, () => { }, () => { zone = 0; ShowShip(idx, idx > view ? 1 : -1, true); });
                tiles.Add(t);
                y -= 60f;
            }
        }

        static Color ClassColor(ShipClass c) => c == ShipClass.Fighter ? MenuKit.Cyan : c == ShipClass.Freighter ? MenuKit.Amber : new Color(1f, 0.45f, 0.45f);

        void BuildData()
        {
            dataPanel = MenuKit.Group(rt, "Data", new Vector2(700, 20), new Vector2(440, 640));
            MenuKit.Panel(dataPanel, Vector2.zero, new Vector2(440, 640), new Color(0.45f, 0.65f, 0.85f, 0.9f));
            MenuKit.Header(dataPanel, "TECHNICAL DATA", new Vector2(-205, 290), 360, MenuKit.Cyan);
            string[] labels = { "HULL", "SPEED", "DASH", "FIREPOWER", "SIZE" };
            string[] icons = { "stat_hull", "stat_speed", "stat_dash", "stat_damage", "icon_threat" };
            for (int i = 0; i < 5; i++)
            {
                float y = 225 - i * 60;
                MenuKit.Img(dataPanel, icons[i], MenuKit.Cyan, new Vector2(-180, y), new Vector2(32, 32));
                MenuKit.LocLabel(dataPanel, labels[i], 17, MenuKit.Muted, new Vector2(-40, y + 14), new Vector2(240, 22), TextAnchor.MiddleLeft, true);
                var bar = SegmentBar.Create(dataPanel, new Vector2(-14, y - 10), 10, new Vector2(20, 14), 4, i == 4 ? MenuKit.Amber : MenuKit.Cyan);
                var val = MenuKit.Label(dataPanel, "", 22, Color.white, new Vector2(150, y - 8), new Vector2(110, 30), TextAnchor.MiddleRight);
                stats[i] = new StatRow { bar = bar, value = val };
            }
            var sep = UIFactory.Img(dataPanel, db.uiFade, new Color(0.5f, 0.8f, 1f, 0.3f));
            UIFactory.Place(sep.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -68), new Vector2(380, 2));
            MenuKit.Img(dataPanel, "stat_rate", MenuKit.Cyan, new Vector2(-180, -98), new Vector2(28, 28));
            weaponText = MenuKit.Label(dataPanel, "", 20, Color.white, new Vector2(20, -98), new Vector2(360, 28));
            traitText = MenuKit.Label(dataPanel, "", 18, MenuKit.Gold, new Vector2(0, -138), new Vector2(380, 50), TextAnchor.UpperLeft);
            traitText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descText = MenuKit.Label(dataPanel, "", 18, MenuKit.Text, new Vector2(0, -222), new Vector2(380, 90), TextAnchor.UpperLeft, FontStyle.Normal);
            descText.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        void BuildThreat()
        {
            diffRoot = MenuKit.Group(rt, "Threat", new Vector2(0, -398), new Vector2(820, 140));
            diffFocus = MenuKit.Img(diffRoot, "frame_card_line", MenuKit.WithAlpha(MenuKit.Cyan, 0f), Vector2.zero, new Vector2(836, 156), true);
            MenuKit.Panel(diffRoot, Vector2.zero, new Vector2(820, 140), new Color(0.45f, 0.65f, 0.85f, 0.9f));
            MenuKit.Img(diffRoot, "icon_threat", Theme.TextDim, new Vector2(-370, 40), new Vector2(22, 22));
            MenuKit.LocLabel(diffRoot, "THREAT LEVEL", 16, Theme.TextDim, new Vector2(-220, 40), new Vector2(260, 24), TextAnchor.MiddleLeft, true);
            diffMult = MenuKit.Label(diffRoot, "", 18, MenuKit.Gold, new Vector2(300, 40), new Vector2(160, 24), TextAnchor.MiddleRight);
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float x = -285 + i * 190;
                diffSegs[i] = MenuKit.Img(diffRoot, "button_slant", Color.white, new Vector2(x, 2), new Vector2(180, 46));
                diffNames[i] = MenuKit.LocLabel(diffSegs[i].transform, Progression.Difficulties[i].name, 18, Color.white, new Vector2(i == 3 ? 12 : 0, 0), new Vector2(150, 40), TextAnchor.MiddleCenter, true);
                diffLocks[i] = MenuKit.Img(diffSegs[i].transform, "icon_lock", MenuKit.Muted, new Vector2(-70, 0), new Vector2(18, 18));
                MenuHotspot.Add(diffSegs[i], null, () => { zone = 1; SetDifficulty(idx); });
            }
            diffDesc = MenuKit.Label(diffRoot, "", 16, MenuKit.Muted, new Vector2(0, -44), new Vector2(780, 22), TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        void BuildActions()
        {
            primaryRoot = MenuKit.Group(rt, "Primary", new Vector2(700, -415), new Vector2(440, 96));
            primaryGlow = MenuKit.Img(primaryRoot, "glow_soft", MenuKit.WithAlpha(MenuKit.Cyan, 0.1f), Vector2.zero, new Vector2(520, 150));
            primaryBg = MenuKit.Img(primaryRoot, "button_slant", MenuKit.Cyan, Vector2.zero, new Vector2(440, 90));
            primaryLabel = MenuKit.Label(primaryRoot, "", 30, Theme.OnAccent, Vector2.zero, new Vector2(380, 50), TextAnchor.MiddleCenter);
            primaryCredit = MenuKit.Img(primaryRoot, "icon_credit", new Color(0.05f, 0.04f, 0.02f), new Vector2(-40, -22), new Vector2(24, 24));
            primaryCost = MenuKit.Label(primaryRoot, "", 20, new Color(0.05f, 0.04f, 0.02f), new Vector2(26, -22), new Vector2(110, 26), TextAnchor.MiddleLeft);
            MenuHotspot.Add(primaryBg, () => hoverPrimary = 1f, Primary);

            var back = MenuKit.Group(rt, "Back", new Vector2(-700, -415), new Vector2(300, 70));
            backBg = MenuKit.Img(back, "button_slant", Theme.Surface, Vector2.zero, new Vector2(300, 64));
            MenuKit.LocLabel(back, "BACK", 24, MenuKit.Text, Vector2.zero, new Vector2(260, 40), TextAnchor.MiddleCenter, true);
            MenuHotspot.Add(backBg, () => hoverBack = 1f, () => ops.Back());
        }

        // ------------------------------------------------------------------ state
        public void OnOpen()
        {
            view = Mathf.Clamp(SaveSystem.Meta.ship, 0, db.ships.Count - 1);
            zone = 0;
            shipAnim = 0f;
            shipDir = 0f;
            Busy = false;
            Refresh();
            ApplyStats(true);
        }

        bool IsLocked(int i) => !SaveSystem.Meta.ships[i];

        /// <summary>Matches the holo ring and pad glow to the scale of the hangar illustration.</summary>
        public void SetPadScale(float s)
        {
            ringRoot.localScale = new Vector3(s, 0.19f * s, 1f);
            padGlow.rectTransform.sizeDelta = new Vector2(980f, 230f) * s;
        }

        public void SetBlend(float alpha, float offset)
        {
            group.alpha = alpha;
            group.blocksRaycasts = alpha > 0.5f;
            rt.anchoredPosition = new Vector2(offset, 0f);
            gameObject.SetActive(alpha > 0.001f);
        }

        void ShowShip(int index, float dir, bool playSound)
        {
            index = (index + db.ships.Count) % db.ships.Count;
            if (index == view && shipAnim >= 1f) return;
            view = index;
            shipDir = dir;
            shipAnim = 0f;
            if (!IsLocked(view))
            {
                SaveSystem.Meta.ship = view;
                SaveSystem.SaveMeta();
                GameManager.I.Player.ApplyShip(db.ships[view]);
            }
            if (playSound) GameManager.I.Audio.Play(SfxId.UiMove, 1f, 0.9f + view * 0.1f);
            Refresh();
            ApplyStats(false);
            ops.Refresh();
        }

        void SetDifficulty(int i)
        {
            bool locked = i == 3 && !SaveSystem.Meta.nightmareUnlocked;
            if (locked)
            {
                UIShake.Kick(diffSegs[i]);
                GameManager.I.Audio.Play(SfxId.UiBack);
                return;
            }
            if (SaveSystem.Meta.difficulty == i) return;
            SaveSystem.Meta.difficulty = i;
            SaveSystem.SaveMeta();
            GameManager.I.Audio.Play(SfxId.UiMove, 1f, 0.85f + i * 0.12f);
            Refresh();
        }

        void Primary()
        {
            var sh = db.ships[view];
            if (IsLocked(view))
            {
                if (Progression.TryBuyShip(view, sh.cost))
                {
                    GameManager.I.Player.ApplyShip(sh);
                    GameManager.I.Audio.Play(SfxId.Highscore);
                    ops.FlashCredits(false);
                    shipAnim = 0f;
                    shipDir = 0f;
                    primaryPulse = 1f;
                    ops.Refresh();
                }
                else
                {
                    GameManager.I.Audio.Play(SfxId.UiBack);
                    UIShake.Kick(primaryRoot);
                    ops.FlashCredits(true);
                }
                return;
            }
            GameManager.I.Audio.Play(SfxId.UiSelect);
            Busy = true;
            ops.Launch();
        }

        public void Refresh()
        {
            var meta = SaveSystem.Meta;
            var sh = db.ships[view];
            bool locked = IsLocked(view);
            shipName.text = sh.name;
            shipRole.text = UIFactory.Spaced(Loc.T(ShipArsenal.ClassName(sh.shipClass)) + "  ·  " + Loc.T(sh.role));
            shipRole.color = ClassColor(sh.shipClass);
            weaponText.text = Loc.T("WEAPON") + ":  " + Loc.T(ShipArsenal.Profile(sh.weapon).name);
            ship.sprite = sh.sprite != null ? sh.sprite : db.lifeIcon;
            LayoutShowcase(sh);
            shipStatus.text = locked ? Loc.T("LOCKED") + "  ·  " + sh.cost.ToString("N0") + " CR" : "";
            traitText.text = Loc.T("SPECIAL") + ":  " + Loc.T(Trait(sh));
            descText.text = Loc.T(sh.description);

            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i];
                bool own = meta.ships[i];
                t.status.text = !own ? db.ships[i].cost.ToString("N0") + " CR" : meta.ship == i ? Loc.T("ACTIVE") : Loc.T("OWNED");
                t.status.color = !own ? (meta.credits >= db.ships[i].cost ? MenuKit.Gold : MenuKit.Bad) : meta.ship == i ? MenuKit.Good : MenuKit.Muted;
                t.lockIcon.enabled = !own;
                t.thumb.color = own ? db.ships[i].tint : new Color(0.22f, 0.27f, 0.36f, 1f);
            }

            int diff = meta.difficulty;
            var d = Progression.Difficulties[diff];
            diffMult.text = Loc.T("SCORE") + "  x" + d.score.ToString("0.##");
            diffDesc.text = Loc.T(d.description) + (!meta.nightmareUnlocked ? "   ·   " + Loc.T("Defeat the Harbinger on VETERAN to unlock.") : "");
            for (int i = 0; i < 4; i++)
            {
                bool lockedD = i == 3 && !meta.nightmareUnlocked;
                diffLocks[i].enabled = lockedD;
            }

            if (locked)
            {
                bool afford = meta.credits >= sh.cost;
                primaryLabel.text = Loc.T("UNLOCK");
                primaryLabel.rectTransform.anchoredPosition = new Vector2(0, 10);
                primaryCost.text = sh.cost.ToString("N0");
                primaryCost.enabled = primaryCredit.enabled = true;
                primaryBg.color = afford ? MenuKit.Amber : new Color(0.45f, 0.2f, 0.2f);
                primaryGlow.color = MenuKit.WithAlpha(afford ? MenuKit.Amber : MenuKit.Bad, 0.35f);
            }
            else
            {
                primaryLabel.text = Loc.T("LAUNCH");
                primaryLabel.rectTransform.anchoredPosition = Vector2.zero;
                primaryCost.enabled = primaryCredit.enabled = false;
                primaryBg.color = MenuKit.Cyan;
                primaryGlow.color = MenuKit.WithAlpha(MenuKit.Cyan, 0.45f);
            }
        }

        static string Trait(ShipDefinition s)
        {
            if (s.startShield) return "Starts with an energy shield.";
            if (s.innateMissiles) return "Built-in seeker missiles.";
            if (s.weapon == ShipWeapon.HeavyShell) return "Shells explode on impact.";
            if (s.magnetBonus > 1.01f) return "Cargo bay: bigger pickup radius, longer power-ups.";
            if (s.weapon == ShipWeapon.Rail) return "Railgun pierces two targets.";
            if (s.weapon == ShipWeapon.Needle) return "Very fast fire rate.";
            return "No special equipment.";
        }

        static float[] Values(ShipDefinition s)
        {
            return new[]
            {
                Mathf.Clamp(s.hull / 6f * 10f, 1f, 10f),
                Mathf.Clamp((s.speed - 8f) / 8f * 10f, 1f, 10f),
                Mathf.Clamp((2f - s.dashCooldown) / 1.4f * 10f, 1f, 10f),
                Mathf.Clamp(ShipArsenal.Firepower(s) / 18f * 10f, 1f, 10f),
                Mathf.Clamp((s.hitRadius - 0.2f) / 0.24f * 10f, 1f, 10f),
            };
        }

        /// <summary>Ship image size and engine glows follow the hull's sprite.</summary>
        void LayoutShowcase(ShipDefinition sh)
        {
            var sprite = ship.sprite;
            float px = sprite != null ? sprite.rect.width : 256f;
            float size = 330f * Mathf.Pow(px / 256f, 0.55f) * Mathf.Lerp(1f, sh.visualScale, 0.5f);
            ship.rectTransform.sizeDelta = new Vector2(size, size);
            var engines = sh.engines != null && sh.engines.Length > 0 ? sh.engines : new[] { new Vector2(0.5f, 0.92f) };
            Color fc = sh.shipClass == ShipClass.Battleship ? new Color(1f, 0.6f, 0.35f, 0.8f) : sh.shipClass == ShipClass.Freighter ? new Color(1f, 0.75f, 0.4f, 0.8f) : new Color(0.4f, 0.85f, 1f, 0.8f);
            for (int i = 0; i < flames.Count; i++)
            {
                bool on = i < engines.Length;
                flames[i].enabled = on;
                if (!on) continue;
                flames[i].rectTransform.anchoredPosition = new Vector2((engines[i].x - 0.5f) * size, (0.5f - engines[i].y) * size - 12f);
                flames[i].rectTransform.sizeDelta = new Vector2(40, 54) * Mathf.Lerp(1f, 1.3f, (size - 330f) / 120f);
                flames[i].color = fc;
            }
        }

        void ApplyStats(bool instant)
        {
            var sh = db.ships[view];
            var v = Values(sh);
            int active = SaveSystem.Meta.ship;
            var a = active != view ? Values(db.ships[active]) : null;
            for (int i = 0; i < 5; i++) stats[i].bar.Set(Mathf.Round(v[i]), a != null ? Mathf.Round(a[i]) : -1f, instant);
            stats[0].value.text = sh.hull.ToString();
            stats[1].value.text = sh.speed.ToString("0.0");
            stats[2].value.text = sh.dashCooldown.ToString("0.00") + " s";
            stats[3].value.text = Mathf.RoundToInt(ShipArsenal.Firepower(sh)).ToString();
            stats[4].value.text = Mathf.RoundToInt(sh.hitRadius * 100f).ToString();
        }

        // ------------------------------------------------------------------ input & animation
        public void HandleInput()
        {
            if (Busy) return;
            if (GameInput.UiUp || GameInput.UiDown)
            {
                zone = 1 - zone;
                GameManager.I.Audio.Play(SfxId.UiMove);
            }
            else if (GameInput.UiLeft || GameInput.UiRight)
            {
                int d = GameInput.UiLeft ? -1 : 1;
                if (zone == 0) ShowShip(view + d, d, true);
                else
                {
                    int max = SaveSystem.Meta.nightmareUnlocked ? 3 : 2;
                    int nd = SaveSystem.Meta.difficulty + d;
                    if (nd > max && max == 2 && d > 0) SetDifficulty(3);
                    else SetDifficulty(Mathf.Clamp(nd, 0, max));
                }
            }
            else if (GameInput.UiSubmit) Primary();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float m = MenuKit.Motion;
            float t = Time.unscaledTime;

            // ship materialises / slides in when switching
            shipAnim = Mathf.MoveTowards(shipAnim, 1f, dt * (m < 0.5f ? 10f : 2.8f));
            float e = MenuKit.Ease(shipAnim);
            bool locked = IsLocked(view);
            Color tint = db.ships[view].tint;
            var flameColor = flames.Count > 0 ? flames[0].color : Color.white;
            ship.color = locked ? Color.Lerp(new Color(0.08f, 0.1f, 0.16f, 0f), new Color(0.15f, 0.2f, 0.3f, 1f), e) : Color.Lerp(new Color(0.6f, 0.9f, 1f, 0f), tint, e);
            ship.rectTransform.anchoredPosition = new Vector2((1f - e) * 120f * shipDir * m, 0f);
            ship.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.86f, 1f, e);
            shipGlow.color = Theme.A(Theme.Accent, locked ? 0.03f : 0.08f + 0.1f * (1f - e));
            ring.color = Theme.A(Theme.Accent, 0.12f * (1f - e));   // the pad is part of the room now; ring only flashes on swap
            // contact shadow tightens when the hull bobs down towards the pad
            float lift = shipRoot.anchoredPosition.y + 70f;
            contactShadow.color = new Color(0f, 0f, 0f, (0.7f - lift * 0.02f) * e);
            contactShadow.rectTransform.localScale = new Vector3(1f + lift * 0.01f, 1f, 1f);

            // fleet tiles
            for (int i = 0; i < tiles.Count; i++)
            {
                var tl = tiles[i];
                tl.sel = Mathf.MoveTowards(tl.sel, i == view ? 1f : 0f, dt * 6f);
                tl.border.color = Color.Lerp(Theme.A(Theme.Line, 0.8f), Theme.A(Theme.Accent, 0.9f), tl.sel);
                tl.body.color = Color.Lerp(Theme.A(Theme.Bg2, 0.92f), Theme.A(Theme.SurfaceHi, 0.96f), tl.sel);
                tl.accent.color = MenuKit.WithAlpha(MenuKit.Cyan, tl.sel);
                tl.root.anchoredPosition = new Vector2(tl.sel * 12f, tl.baseY);
            }

            // focus frames show which zone keyboard input affects
            float fz0 = zone == 0 ? 0.22f : 0f;
            float fz1 = zone == 1 ? 0.22f : 0f;
            MenuKit.SetAlpha(fleetFocus, Mathf.MoveTowards(fleetFocus.color.a, fz0, dt * 4f));
            MenuKit.SetAlpha(diffFocus, Mathf.MoveTowards(diffFocus.color.a, fz1, dt * 4f));

            int diff = SaveSystem.Meta.difficulty;
            for (int i = 0; i < 4; i++)
            {
                bool on = i == diff;
                bool lockedD = i == 3 && !SaveSystem.Meta.nightmareUnlocked;
                Color c = i == 3 ? Theme.Danger : Theme.Accent;
                diffSegs[i].color = on ? c : lockedD ? Theme.A(Theme.Bg2, 0.9f) : Theme.A(Theme.Surface, 0.95f);
                diffNames[i].color = on ? Theme.OnAccent : lockedD ? Theme.TextFaint : Theme.TextDim;
                float s = 1f;
                diffSegs[i].rectTransform.localScale = Vector3.Lerp(diffSegs[i].rectTransform.localScale, new Vector3(s, s, 1f), dt * 10f);
            }

            // primary action breathes, hover brightens
            primaryPulse = Mathf.MoveTowards(primaryPulse, 0f, dt * 2f);
            hoverPrimary = Mathf.MoveTowards(hoverPrimary, 0f, dt * 2f);
            hoverBack = Mathf.MoveTowards(hoverBack, 0f, dt * 2f);
            var gc = primaryGlow.color;
            gc.a = 0.1f + 0.25f * Mathf.Max(primaryPulse, hoverPrimary);
            primaryGlow.color = gc;
            primaryRoot.localScale = Vector3.one * (1f + 0.02f * hoverPrimary + 0.05f * primaryPulse);
            backBg.color = Color.Lerp(Theme.Surface, Theme.SurfaceHi, hoverBack);
        }
    }
}
