using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>In-game heads-up display: score, combo, hi-score, wave, lives/hull, power-ups, dash and boss bar.</summary>
    public class HUD : MonoBehaviour
    {
        GameDatabase db;
        Text scoreText, comboText, comboSub, hiText, waveText, waveTitle, livesExtra, weaponName, bossName;
        RectTransform gridBlock;
        bool bossAlly, bossMarkerOn = true;
        Image comboBar, comboBarBg, weaponIcon, weaponBar, overdriveBar, shieldBar, dashBar, bossFill, bossTrail, bossMarker;
        RectTransform comboRoot, bossRoot, overdriveRow, shieldRow, weaponRow;
        readonly List<Image> lifeIcons = new List<Image>();
        readonly List<Image> hullPips = new List<Image>();
        float shownScore;
        float comboPunch;
        float bossTrailValue = 1f;
        float bossVisible;
        bool bossActive;
        int lastHull = -1;
        float hullShake;
        Text cityText, surgeText;
        Image cityFill, surgeFill;

        public void Build(GameDatabase database, RectTransform root)
        {
            db = database;
            var rt = root;

            // --- score (top-left)
            var tl = UIFactory.Place(UIFactory.Rect("Score", rt), new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -30), new Vector2(500, 240));
            var sl = UIFactory.LocText(tl, "SCORE", 22, UIFactory.Dim, TextAnchor.UpperLeft);
            UIFactory.Place(sl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(300, 30));
            scoreText = UIFactory.Label(tl, "0", 46, Theme.Text, TextAnchor.UpperLeft);
            UIFactory.Place(scoreText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -24), new Vector2(500, 70));
            UIFactory.Shadow(scoreText);

            comboRoot = UIFactory.Place(UIFactory.Rect("Combo", tl), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -148), new Vector2(400, 80));
            comboText = UIFactory.Label(comboRoot, "x1", 40, UIFactory.Orange, TextAnchor.MiddleLeft);
            UIFactory.Place(comboText.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 8), new Vector2(150, 60));
            UIFactory.Shadow(comboText);
            comboSub = UIFactory.Label(comboRoot, "", 20, UIFactory.Dim, TextAnchor.MiddleLeft);
            UIFactory.Place(comboSub.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(110, 18), new Vector2(250, 30));
            comboBarBg = UIFactory.Img(comboRoot, db.uiBar, Theme.A(Theme.Line, 0.9f), true);
            UIFactory.Place(comboBarBg.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(110, -6), new Vector2(200, 10));
            comboBar = UIFactory.Img(comboRoot, db.uiSolid, UIFactory.Orange);
            UIFactory.Place(comboBar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(110, -6), new Vector2(200, 6));

            // --- hi-score sits right under the score it is compared with
            var hl = UIFactory.LocText(tl, "HI-SCORE", 16, UIFactory.Dim, TextAnchor.UpperLeft);
            UIFactory.Place(hl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -86), new Vector2(300, 24));
            hiText = UIFactory.Label(tl, "0", 24, Theme.Accent2, TextAnchor.UpperLeft);
            UIFactory.Place(hiText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -104), new Vector2(400, 34));
            UIFactory.Shadow(hiText);

            // --- wave (top-right)
            var tr = UIFactory.Place(UIFactory.Rect("Wave", rt), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-48, -30), new Vector2(500, 120));
            var wl = UIFactory.LocText(tr, "WAVE", 22, UIFactory.Dim, TextAnchor.UpperRight);
            UIFactory.Place(wl.rectTransform, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(300, 30));
            waveText = UIFactory.Label(tr, "01", 46, Theme.Text, TextAnchor.UpperRight);
            UIFactory.Place(waveText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -24), new Vector2(300, 70));
            UIFactory.Shadow(waveText);
            waveTitle = UIFactory.Label(tr, "", 20, Theme.TextDim, TextAnchor.UpperRight);
            UIFactory.Place(waveTitle.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -96), new Vector2(500, 30));

            // --- lives & hull (bottom-left)
            var bl = UIFactory.Place(UIFactory.Rect("Lives", rt), new Vector2(0, 0), new Vector2(0, 0), new Vector2(48, 36), new Vector2(500, 110));
            var ll = UIFactory.LocText(bl, "SHIPS", 20, UIFactory.Dim, TextAnchor.LowerLeft);
            UIFactory.Place(ll.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 66), new Vector2(200, 28));
            for (int i = 0; i < 6; i++)
            {
                var icon = UIFactory.Img(bl, db.lifeIcon, Color.white);
                UIFactory.Place(icon.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(i * 46, 40), new Vector2(40, 40));
                lifeIcons.Add(icon);
            }
            livesExtra = UIFactory.Label(bl, "", 26, Color.white, TextAnchor.MiddleLeft);
            UIFactory.Place(livesExtra.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(6 * 46, 40), new Vector2(120, 40));
            var hlb = UIFactory.LocText(bl, "HULL", 20, UIFactory.Dim, TextAnchor.LowerLeft);
            UIFactory.Place(hlb.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(80, 30));
            for (int i = 0; i < 6; i++)
            {
                var pip = UIFactory.Img(bl, db.uiPip, UIFactory.Cyan);
                UIFactory.Place(pip.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(64 + i * 34, 2), new Vector2(28, 28));
                hullPips.Add(pip);
            }

            // --- power-ups & dash (bottom-right)
            var br = UIFactory.Place(UIFactory.Rect("Power", rt), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-48, 36), new Vector2(380, 170));
            weaponRow = UIFactory.Place(UIFactory.Rect("Weapon", br), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 112), new Vector2(380, 56));
            weaponIcon = UIFactory.Img(weaponRow, null, Color.white);
            UIFactory.Place(weaponIcon.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(56, 56));
            weaponName = UIFactory.Label(weaponRow, "PULSE CANNON", 24, Color.white, TextAnchor.MiddleRight);
            UIFactory.Place(weaponName.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-68, 10), new Vector2(300, 30));
            UIFactory.Shadow(weaponName);
            var wbg = UIFactory.Img(weaponRow, db.uiSolid, Theme.A(Theme.Line, 0.9f));
            UIFactory.Place(wbg.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-68, -14), new Vector2(220, 6));
            weaponBar = UIFactory.Img(weaponRow, db.uiSolid, UIFactory.Cyan);
            UIFactory.Place(weaponBar.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-68, -14), new Vector2(220, 6));

            overdriveRow = MakeTimerRow(br, "OVERDRIVE", PowerUpType.Overdrive, 72, out overdriveBar);
            shieldRow = MakeTimerRow(br, "SHIELD", PowerUpType.Shield, 40, out shieldBar);
            var dl = UIFactory.LocText(br, "DASH", 18, UIFactory.Dim, TextAnchor.MiddleRight);
            UIFactory.Place(dl.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-232, 4), new Vector2(80, 24));
            var dbg = UIFactory.Img(br, db.uiSolid, Theme.A(Theme.Line, 0.9f));
            UIFactory.Place(dbg.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 12), new Vector2(220, 8));
            dashBar = UIFactory.Img(br, db.uiSolid, UIFactory.Cyan);
            UIFactory.Place(dashBar.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 12), new Vector2(220, 8));

            // --- AEGIS grid (bottom-center)
            var bc = gridBlock = UIFactory.Place(UIFactory.Rect("Grid", rt), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(560, 74));
            var cl = UIFactory.LocText(bc, "CITY", 18, UIFactory.Dim, TextAnchor.MiddleLeft);
            UIFactory.Place(cl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(160, 26));
            cityText = UIFactory.Label(bc, "100%", 22, Color.white, TextAnchor.MiddleRight);
            UIFactory.Place(cityText.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(160, 26));
            UIFactory.Shadow(cityText);
            var cbg = UIFactory.Img(bc, db.uiSolid, Theme.A(Theme.Line, 0.9f));
            UIFactory.Place(cbg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -30), new Vector2(560, 10));
            cityFill = UIFactory.Img(bc, db.uiSolid, Theme.Success);
            UIFactory.Place(cityFill.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -30), new Vector2(560, 10));
            surgeText = UIFactory.Label(bc, "", 18, UIFactory.Cyan, TextAnchor.MiddleLeft);
            UIFactory.Place(surgeText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -44), new Vector2(560, 24));
            var sbg = UIFactory.Img(bc, db.uiSolid, Theme.A(Theme.Line, 0.9f));
            UIFactory.Place(sbg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -68), new Vector2(560, 6));
            surgeFill = UIFactory.Img(bc, db.uiSolid, UIFactory.Cyan);
            UIFactory.Place(surgeFill.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -68), new Vector2(560, 6));

            // --- boss bar (top-center)
            bossRoot = UIFactory.Place(UIFactory.Rect("Boss", rt), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -118), new Vector2(980, 70));
            bossName = UIFactory.Label(bossRoot, "HARBINGER", 26, Theme.Text, TextAnchor.UpperCenter);
            UIFactory.Place(bossName.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(900, 34));
            UIFactory.Shadow(bossName);
            var frame = UIFactory.Img(bossRoot, MenuKit.S("frame_card_line"), Theme.A(Theme.Enemy, 0.45f), true);
            UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(940, 30));
            bossTrail = UIFactory.Img(bossRoot, db.uiSolid, new Color(1f, 0.9f, 0.9f, 0.8f));
            UIFactory.Place(bossTrail.rectTransform, new Vector2(0.5f, 1), new Vector2(0f, 1), new Vector2(-460, -42), new Vector2(920, 18));
            bossFill = UIFactory.Img(bossRoot, db.uiSolid, Theme.Enemy);
            UIFactory.Place(bossFill.rectTransform, new Vector2(0.5f, 1), new Vector2(0f, 1), new Vector2(-460, -42), new Vector2(920, 18));
            bossMarker = UIFactory.Img(bossRoot, db.uiSolid, new Color(1f, 1f, 1f, 0.85f));
            UIFactory.Place(bossMarker.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-460 + 920 * Boss.PhaseThreshold, -38), new Vector2(4, 26));
            bossRoot.gameObject.SetActive(false);
        }

        RectTransform MakeTimerRow(RectTransform parent, string text, PowerUpType type, float y, out Image bar)
        {
            var vis = db.GetPowerUp(type);
            Color c = vis != null ? vis.color : Color.white;
            var row = UIFactory.Place(UIFactory.Rect(text, parent), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, y), new Vector2(380, 30));
            var icon = UIFactory.Img(row, vis != null ? vis.icon : null, Color.white);
            UIFactory.Place(icon.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(30, 30));
            var l = UIFactory.LocText(row, text, 18, c, TextAnchor.MiddleRight);
            UIFactory.Place(l.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-150, 0), new Vector2(150, 24));
            var bg = UIFactory.Img(row, db.uiSolid, Theme.A(Theme.Line, 0.9f));
            UIFactory.Place(bg.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(100, 6));
            bar = UIFactory.Img(row, db.uiSolid, c);
            UIFactory.Place(bar.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(100, 6));
            row.gameObject.SetActive(false);
            return row;
        }

        public void ResetHud()
        {
            var hull = GameManager.I != null ? GameManager.I.SelectedShip : null;
            var icon = hull != null && hull.sprite != null ? hull.sprite : db.lifeIcon;
            foreach (var li in lifeIcons) { li.sprite = icon; li.preserveAspect = true; }
            shownScore = 0f;
            lastHull = -1;
            bossActive = false;
            bossVisible = 0f;
            bossRoot.gameObject.SetActive(false);
        }

        public void PunchCombo()
        {
            comboPunch = 1f;
        }

        public void ShowBoss(string name, float threshold, bool ally = false)
        {
            bossActive = true;
            bossAlly = ally;
            bossMarkerOn = !ally && threshold > 0f;
            bossMarker.enabled = bossMarkerOn;
            bossName.text = UIFactory.Spaced(name);
            bossTrailValue = 1f;
            bossFill.rectTransform.sizeDelta = new Vector2(920, 18);
            bossRoot.gameObject.SetActive(true);
        }

        public void HideBoss()
        {
            bossActive = false;
        }

        public void SetBossHealth(float v, int phase)
        {
            if (!bossActive) return;
            bossFill.rectTransform.sizeDelta = new Vector2(920 * v, 18);
            bossFill.color = bossAlly ? (v < 0.3f && Mathf.Repeat(Time.time * 3f, 1f) < 0.4f ? Color.white : Theme.Success)
                : phase >= 2 ? Color.Lerp(new Color(1f, 0.35f, 0.15f), new Color(1f, 0.8f, 0.3f), Mathf.PingPong(Time.time * 2f, 1f) * 0.4f) : Theme.Enemy;
            bossTrailValue = Mathf.Max(v, Mathf.MoveTowards(bossTrailValue, v, Time.deltaTime * 0.35f));
            bossTrail.rectTransform.sizeDelta = new Vector2(920 * bossTrailValue, 18);
            bossMarker.enabled = phase < 2 && bossMarkerOn;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            float dt = Time.unscaledDeltaTime;
            var score = gm.Score;
            int target = score.Stats.score;
            shownScore = Mathf.MoveTowards(shownScore, target, Mathf.Max(80f, (target - shownScore) * 8f) * dt);
            if (shownScore > target) shownScore = target;
            scoreText.text = Mathf.RoundToInt(shownScore).ToString("N0");
            hiText.text = Mathf.Max(SaveSystem.BestScore, target).ToString("N0");

            // combo
            comboPunch = Mathf.MoveTowards(comboPunch, 0f, dt * 3f);
            bool combo = score.Combo > 1;
            comboRoot.gameObject.SetActive(combo);
            if (combo)
            {
                comboText.text = "x" + score.Multiplier;
                comboSub.text = score.Combo + " " + Loc.T("CHAIN");
                float k = score.ComboTimer01;
                comboBar.rectTransform.sizeDelta = new Vector2(200 * k, 6);
                comboText.transform.localScale = Vector3.one * (1f + comboPunch * 0.6f);
                Color c = score.Multiplier >= 6 ? Theme.Danger : score.Multiplier >= 4 ? Color.Lerp(Theme.Accent2, Theme.Text, 0.4f) : Theme.Accent2;
                comboText.color = c;
                comboBar.color = c;
            }

            // wave
            waveText.text = gm.Waves.WaveNumber.ToString("00");
            waveTitle.text = gm.Waves.WaveTitle;

            // lives & hull
            var player = gm.Player;
            int lives = gm.Lives;
            int reserve = Mathf.Max(0, lives - 1);
            for (int i = 0; i < lifeIcons.Count; i++) lifeIcons[i].enabled = i < Mathf.Min(reserve, lifeIcons.Count);
            livesExtra.text = reserve > lifeIcons.Count ? "+" + (reserve - lifeIcons.Count) : "";
            int hull = player != null && player.IsAlive ? player.Hull : 0;
            if (lastHull >= 0 && hull < lastHull) hullShake = 1f;
            lastHull = hull;
            hullShake = Mathf.MoveTowards(hullShake, 0f, dt * 2f);
            int maxHull = player != null ? player.MaxHull : 3;
            for (int i = 0; i < hullPips.Count; i++)
            {
                hullPips[i].enabled = i < maxHull;
                bool on = i < hull;
                Color c = hull <= 1 ? Theme.Danger : Theme.Accent;
                if (hull <= 1 && on && Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.3f) c = Color.white;
                hullPips[i].color = on ? c : Theme.A(Theme.Line, 0.9f);
                hullPips[i].rectTransform.anchoredPosition = new Vector2(64 + i * 34, 2) + Random.insideUnitCircle * hullShake * 6f;
            }

            // weapons
            if (player != null)
            {
                var w = player.Weapons;
                PowerUpVisual vis = null;
                string label = Loc.T(player.Ship != null ? ShipArsenal.Profile(player.Ship.weapon).name : "PULSE CANNON");
                Color wc = UIFactory.Cyan;
                if (w.Mode == WeaponMode.Spread) { vis = db.GetPowerUp(PowerUpType.Spread); label = Loc.T("SPREAD SHOT") + "  " + Loc.T("LV") + w.SpreadLevel; }
                else if (w.Mode == WeaponMode.Laser) { vis = db.GetPowerUp(PowerUpType.Laser); label = Loc.T("LASER BEAM"); }
                if (vis != null) wc = vis.color;
                weaponIcon.sprite = vis != null ? vis.icon : db.lifeIcon;
                weaponName.text = label;
                weaponName.color = Color.Lerp(Color.white, wc, 0.4f);
                float k = w.Mode == WeaponMode.Pulse ? 1f : Mathf.Clamp01(w.Weapon01);
                weaponBar.rectTransform.sizeDelta = new Vector2(220 * k, 6);
                weaponBar.color = w.Mode != WeaponMode.Pulse && k < 0.25f && Mathf.Repeat(Time.unscaledTime * 4f, 1f) < 0.5f ? Color.white : wc;

                overdriveRow.gameObject.SetActive(w.OverdriveActive);
                if (w.OverdriveActive) overdriveBar.rectTransform.sizeDelta = new Vector2(100 * Mathf.Clamp01(w.Overdrive01), 6);
                shieldRow.gameObject.SetActive(w.ShieldActive);
                if (w.ShieldActive) shieldBar.rectTransform.sizeDelta = new Vector2(100 * Mathf.Clamp01(w.ShieldTime01), 6);

                float dash = player.DashReady01;
                dashBar.rectTransform.sizeDelta = new Vector2(220 * dash, 8);
                dashBar.color = dash >= 1f ? Theme.Accent : Theme.TextFaint;
            }

            // AEGIS grid (left behind during an away mission)
            var grid = gm.Grid;
            gridBlock.gameObject.SetActive(!grid.OpenSpace);
            float city = grid.City / grid.MaxCity;
            cityText.text = Loc.T("LV") + " " + gm.Colony.Level + "   " + Mathf.CeilToInt(city * 100f) + "%";
            cityFill.rectTransform.sizeDelta = new Vector2(560 * city, 10);
            Color cc = city > 0.6f ? Theme.Success : city > 0.3f ? Theme.Accent2 : Theme.Danger;
            cityFill.color = Color.Lerp(cc, Color.white, grid.CityFlash);
            cityText.color = Color.Lerp(Theme.Text, Theme.Danger, grid.CityFlash);
            surgeFill.rectTransform.sizeDelta = new Vector2(560 * grid.Charge01, 6);

            if (grid.SurgeReady)
            {
                bool blink = Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.6f;
                surgeText.text = Loc.T("SURGE READY") + "   [ " + GameInput.KeyName(Bind.Surge) + " ]";
                surgeText.color = blink ? Color.white : UIFactory.Cyan;
                surgeFill.color = blink ? Color.white : UIFactory.Cyan;
            }
            else
            {
                surgeText.text = Loc.T("AEGIS SURGE") + "   " + Mathf.FloorToInt(grid.Charge01 * 100f) + "%";
                surgeText.color = UIFactory.Dim;
                surgeFill.color = Theme.A(Theme.Accent, 0.7f);
            }

            // boss bar fade
            bossVisible = Mathf.MoveTowards(bossVisible, bossActive ? 1f : 0f, dt * 2.5f);
            if (bossVisible <= 0f && bossRoot.gameObject.activeSelf && !bossActive) bossRoot.gameObject.SetActive(false);
            bossRoot.localScale = new Vector3(1f, Mathf.Lerp(0.2f, 1f, bossVisible), 1f);
        }
    }
}
