using System;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// Pilot profiles: eight save slots, each with its own credits, ships, perks, achievements, highscores and
    /// tutorial state. The list opens from the main menu (and is the first stop of a fresh install);
    /// a used slot offers play / rename / delete, an empty one goes straight to naming a new pilot.
    /// </summary>
    public partial class UIManager
    {
        class ProfileRow
        {
            public NeonButton button;
            public Text slot, name, stats, played;
            public Image tag;
            public Text tagText;
        }

        MenuScreen profilesScreen, profileActions, profileNameScreen;
        readonly ProfileRow[] profileRows = new ProfileRow[SaveSystem.MaxProfiles];
        Text paTitle, paStats, paPlayed, pnTitle, pnText, pnCaret, pnHint;
        Image pnField, pnBar;
        NeonButton paDelete;
        int profileSlot;
        bool renaming, deleteArmed, nameEntry;
        readonly StringBuilder profileName = new StringBuilder(SaveSystem.MaxProfileName);
        Keyboard nameKeyboard;
        float namePulse;

        void BuildProfiles()
        {
            // --- slot list
            var s = profilesScreen = NewScreen("Profiles", true);
            Title(s, "PILOT PROFILES", 410, 60, Theme.Text);
            var sub = UIFactory.LocText(s.content, "Every profile keeps its own credits, ships, upgrades, achievements and highscores.", 18, Theme.TextDim, TextAnchor.MiddleCenter, false, FontStyle.Normal);
            UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 352), new Vector2(1200, 28));
            for (int i = 0; i < SaveSystem.MaxProfiles; i++)
            {
                int idx = i;
                var rt = UIFactory.Place(UIFactory.Rect("Slot" + i, s.content), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 280 - i * 78), new Vector2(1040, 68));
                var bg = UIFactory.Img(rt, db.uiSolid, Theme.Surface);
                UIFactory.Stretch(bg.rectTransform);
                bg.raycastTarget = true;
                var r = new ProfileRow();
                r.slot = UIFactory.Label(rt, (i + 1).ToString("00"), 22, Theme.TextFaint, TextAnchor.MiddleLeft);
                UIFactory.Place(r.slot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30, 0), new Vector2(60, 40));
                r.name = UIFactory.Label(rt, "", 26, Theme.Text, TextAnchor.MiddleLeft);
                UIFactory.Place(r.name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96, 0), new Vector2(330, 40));
                r.tag = MenuKit.Img(rt, "frame_solid", Theme.A(Theme.Accent, 0.18f), Vector2.zero, new Vector2(110, 28), true);
                UIFactory.Place(r.tag.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(480, 0), new Vector2(110, 28));
                r.tagText = UIFactory.LocText(r.tag.transform, "ACTIVE", 14, Theme.Accent, TextAnchor.MiddleCenter, true);
                UIFactory.Stretch(r.tagText.rectTransform);
                r.stats = UIFactory.Label(rt, "", 19, Theme.TextDim, TextAnchor.MiddleRight, FontStyle.Normal);
                UIFactory.Place(r.stats.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 10), new Vector2(480, 28));
                r.played = UIFactory.Label(rt, "", 14, Theme.TextFaint, TextAnchor.MiddleRight, FontStyle.Normal);
                UIFactory.Place(r.played.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, -14), new Vector2(480, 22));
                var b = rt.gameObject.AddComponent<NeonButton>();
                b.bg = bg;
                b.label = r.name;
                b.focusBar = FocusBar(rt);
                b.owner = s;
                b.index = s.items.Count;
                b.onClick = () => ChooseSlot(idx);
                s.items.Add(b);
                r.button = b;
                profileRows[i] = r;
            }
            AddButton(s, "BACK", new Vector2(0, -400), CloseProfiles, 420);
            s.onBack = CloseProfiles;

            // --- actions for a used slot
            var a = profileActions = NewScreen("ProfileActions", true);
            paTitle = UIFactory.Label(a.content, "", 64, Theme.Text, TextAnchor.MiddleCenter);
            UIFactory.Place(paTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1200, 90));
            UIFactory.Glow(paTitle, Theme.Accent);
            paStats = UIFactory.Label(a.content, "", 22, Theme.TextDim, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIFactory.Place(paStats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 180), new Vector2(1200, 32));
            paPlayed = UIFactory.Label(a.content, "", 16, Theme.TextFaint, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIFactory.Place(paPlayed.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 146), new Vector2(1200, 26));
            AddButton(a, "PLAY AS THIS PILOT", new Vector2(0, 50), PlaySelectedProfile, 520, true);
            AddButton(a, "RENAME", new Vector2(0, -26), () => OpenNameEntry(profileSlot, true), 520);
            AddButton(a, "TRAINING SIMULATION", new Vector2(0, -94), PlayTrainingWithProfile, 520);
            paDelete = AddButton(a, "DELETE PROFILE", new Vector2(0, -162), DeleteSelectedProfile, 520);
            AddButton(a, "BACK", new Vector2(0, -248), BackToProfileList, 420);
            a.onBack = BackToProfileList;

            // --- name entry (typed through the OS keyboard layout like the callsign)
            var n = profileNameScreen = NewScreen("ProfileName", true);
            pnTitle = UIFactory.Label(n.content, "", 56, Theme.Text, TextAnchor.MiddleCenter);
            UIFactory.Place(pnTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1200, 80));
            UIFactory.Glow(pnTitle, Theme.Accent);
            var cap = UIFactory.LocText(n.content, "PILOT NAME", 17, Theme.TextDim, TextAnchor.MiddleLeft, true);
            UIFactory.Place(cap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 86), new Vector2(780, 26));
            pnField = MenuKit.Img(n.content, "frame_solid", Theme.Surface, new Vector2(-110, 40), new Vector2(560, 64), true);
            MenuKit.Img(n.content, "frame_card_line", Theme.A(Theme.Accent, 0.6f), new Vector2(-110, 40), new Vector2(560, 64), true).raycastTarget = false;
            pnBar = UIFactory.Img(pnField.transform, db.uiSolid, Theme.Accent);
            UIFactory.Place(pnBar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2, 0), new Vector2(4, 64));
            pnText = UIFactory.Label(pnField.transform, "", 34, Theme.Text, TextAnchor.MiddleLeft);
            UIFactory.Place(pnText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26, 0), new Vector2(500, 56));
            pnText.horizontalOverflow = HorizontalWrapMode.Overflow;
            pnCaret = UIFactory.Label(pnField.transform, "|", 34, Theme.Accent, TextAnchor.MiddleLeft, FontStyle.Normal);
            UIFactory.Place(pnCaret.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26, 2), new Vector2(30, 56));
            var ok = MenuKit.Img(n.content, "frame_solid", Theme.Accent, new Vector2(282, 40), new Vector2(196, 64), true);
            MenuKit.LocLabel(ok.transform, "CONFIRM", 22, Theme.OnAccent, Vector2.zero, new Vector2(180, 40), TextAnchor.MiddleCenter);
            MenuHotspot.Add(ok, null, () => { if (nameEntry) ConfirmProfileName(); });
            var cancel = MenuKit.Img(n.content, "frame_solid", Theme.Surface, new Vector2(0, -60), new Vector2(300, 54), true);
            MenuKit.LocLabel(cancel.transform, "CANCEL", 22, Theme.Text, Vector2.zero, new Vector2(280, 40), TextAnchor.MiddleCenter);
            MenuHotspot.Add(cancel, null, () => { if (nameEntry) CancelProfileName(); });
            pnHint = UIFactory.Label(n.content, "", 16, Theme.TextFaint, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIFactory.Place(pnHint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(1000, 26));
            n.navigationLocked = true;

            SaveSystem.ProfileChanged += RefreshAll;
        }

        // ------------------------------------------------------------------ list
        public void OpenProfiles()
        {
            HideAllScreens();
            for (int i = 0; i < profileRows.Length; i++)
            {
                var r = profileRows[i];
                bool used = SaveSystem.ProfileUsed(i);
                bool active = SaveSystem.ActiveProfile == i;
                r.name.text = used ? SaveSystem.ProfileName(i) : Loc.T("EMPTY SLOT");
                r.slot.color = active ? Theme.Accent : Theme.TextFaint;
                r.tag.gameObject.SetActive(active);
                r.button.plate = active ? Theme.A(Color.Lerp(Theme.Surface, Theme.Accent, 0.12f), 1f) : Color.clear;
                if (used)
                {
                    var m = SaveSystem.PeekMeta(i);
                    r.stats.text = Loc.F("{0} CREDITS", m.credits.ToString("N0")) + "   ·   " + Loc.F("{0} RUNS", m.runs) + "   ·   " + Loc.F("BEST WAVE {0}", m.highestWave);
                    string lp = SaveSystem.ProfileLastPlayed(i);
                    r.played.text = string.IsNullOrEmpty(lp) ? "" : Loc.T("LAST PLAYED") + "  " + FormatPlayed(lp);
                }
                else
                {
                    r.stats.text = Loc.T("NEW GAME") + "  >";
                    r.played.text = "";
                }
                r.stats.color = used ? Theme.TextDim : Theme.Accent;
                r.stats.rectTransform.anchoredPosition = new Vector2(-30, used ? 10 : 0);
            }
            int first = SaveSystem.HasProfile ? SaveSystem.ActiveProfile : FirstFreeSlot();
            Open(profilesScreen, Mathf.Max(0, first));
        }

        static int FirstFreeSlot()
        {
            for (int i = 0; i < SaveSystem.MaxProfiles; i++) if (!SaveSystem.ProfileUsed(i)) return i;
            return 0;
        }

        static string FormatPlayed(string stamp)
        {
            if (!DateTime.TryParse(stamp, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)) return stamp;
            return d.ToString(Loc.Current == Language.German ? "dd.MM.yyyy  HH:mm" : "yyyy-MM-dd  HH:mm");
        }

        void CloseProfiles()
        {
            profilesScreen.Hide();
            Open(mainMenu, 0);
        }

        void ChooseSlot(int i)
        {
            profileSlot = i;
            if (!SaveSystem.ProfileUsed(i)) { OpenNameEntry(i, false); return; }
            OpenProfileActions();
        }

        // ------------------------------------------------------------------ actions
        void OpenProfileActions()
        {
            HideAllScreens();
            int i = profileSlot;
            var m = SaveSystem.PeekMeta(i);
            paTitle.text = SaveSystem.ProfileName(i);
            int ships = 0;
            foreach (bool b in m.ships) if (b) ships++;
            paStats.text = Loc.F("{0} CREDITS", m.credits.ToString("N0")) + "   ·   " + Loc.F("{0} SHIPS", ships) + "   ·   " + Loc.F("{0} RUNS", m.runs)
                + "   ·   " + Loc.F("BEST WAVE {0}", m.highestWave) + "   ·   " + Loc.T("BEST") + " " + SaveSystem.PeekBest(i).ToString("N0");
            string lp = SaveSystem.ProfileLastPlayed(i);
            paPlayed.text = string.IsNullOrEmpty(lp) ? "" : Loc.T("LAST PLAYED") + "  " + FormatPlayed(lp);
            deleteArmed = false;
            paDelete.label.GetComponent<LocLabel>().Set("DELETE PROFILE");
            paDelete.plate = Color.clear;
            Open(profileActions, 0);
        }

        void BackToProfileList()
        {
            profileActions.Hide();
            OpenProfiles();
        }

        void PlaySelectedProfile()
        {
            if (SaveSystem.ActiveProfile != profileSlot) SaveSystem.LoadProfile(profileSlot);
            GameManager.I.Audio.Play(SfxId.Highscore, 0.8f);
            profileActions.Hide();
            Open(mainMenu, 0);
        }

        void PlayTrainingWithProfile()
        {
            if (SaveSystem.ActiveProfile != profileSlot) SaveSystem.LoadProfile(profileSlot);
            profileActions.Hide();
            GameManager.I.StartTraining();
        }

        void DeleteSelectedProfile()
        {
            if (!deleteArmed)
            {
                // first press arms the button – deleting is permanent
                deleteArmed = true;
                paDelete.label.GetComponent<LocLabel>().Set("PRESS AGAIN TO DELETE");
                paDelete.plate = Theme.A(Theme.Danger * 0.6f, 1f);
                UIShake.Kick(paDelete);
                GameManager.I.Audio.Play(SfxId.UiBack);
                return;
            }
            SaveSystem.DeleteProfile(profileSlot);
            GameManager.I.Audio.Play(SfxId.ShieldDown, 0.8f);
            profileActions.Hide();
            OpenProfiles();
        }

        // ------------------------------------------------------------------ naming
        void OpenNameEntry(int slot, bool rename)
        {
            HideAllScreens();
            profileSlot = slot;
            renaming = rename;
            pnTitle.text = Loc.T(rename ? "RENAME PILOT" : "NEW PILOT") + "  ·  " + Loc.T("SLOT") + " " + (slot + 1);
            profileName.Clear().Append(rename ? SaveSystem.ProfileName(slot) : "");
            pnHint.text = Loc.F("Up to {0} characters – letters, digits, - _ .", SaveSystem.MaxProfileName);
            nameEntry = true;
            BeginNameTyping();
            Open(profileNameScreen, 0);
        }

        void BeginNameTyping()
        {
            EndNameTyping();
            nameKeyboard = Keyboard.current;
            if (nameKeyboard != null) nameKeyboard.onTextInput += OnProfileChar;
        }

        void EndNameTyping()
        {
            if (nameKeyboard != null) nameKeyboard.onTextInput -= OnProfileChar;
            nameKeyboard = null;
        }

        void OnProfileChar(char ch)
        {
            if (!nameEntry || !profileNameScreen.Visible || char.IsControl(ch)) return;
            char up = char.ToUpperInvariant(ch);
            bool ok = char.IsLetterOrDigit(up) || up == '-' || up == '_' || up == '.' || (up == ' ' && profileName.Length > 0);
            if (!ok || profileName.Length >= SaveSystem.MaxProfileName) { namePulse = 1f; return; }
            profileName.Append(up);
            namePulse = 0.6f;
            GameManager.I.Audio.Play(SfxId.UiMove, 0.6f, 1.2f);
        }

        void ConfirmProfileName()
        {
            string name = SaveSystem.CleanName(profileName.ToString());
            if (name.Length == 0) { namePulse = 1f; UIShake.Kick(pnField); GameManager.I.Audio.Play(SfxId.UiBack); return; }
            nameEntry = false;
            EndNameTyping();
            profileNameScreen.Hide();
            GameManager.I.Audio.Play(SfxId.Highscore);
            if (renaming)
            {
                SaveSystem.RenameProfile(profileSlot, name);
                OpenProfileActions();
            }
            else
            {
                SaveSystem.CreateProfile(profileSlot, name);
                PlayerPrefs.SetString("starfall.callsign", name);
                if (AutoTest.Requested && !AutoTest.StoryWanted)
                {
                    // the regular automated test goes on with its menu tour
                    SaveSystem.Meta.storySeen = true;
                    SaveSystem.SaveMeta();
                    Open(mainMenu, 0);
                }
                else GameManager.I.BeginNewGame();   // story → training question → first mission
            }
        }

        void CancelProfileName()
        {
            nameEntry = false;
            EndNameTyping();
            profileNameScreen.Hide();
            GameManager.I.Audio.Play(SfxId.UiBack);
            if (renaming) OpenProfileActions();
            else OpenProfiles();
        }

        void UpdateProfileNameEntry()
        {
            if (!nameEntry || !profileNameScreen.Visible) return;
            var kb = Keyboard.current;
            var gp = Gamepad.current;
            if (kb != nameKeyboard) BeginNameTyping();
            if (kb != null)
            {
                if (kb.backspaceKey.wasPressedThisFrame && profileName.Length > 0)
                {
                    profileName.Length--;
                    GameManager.I.Audio.Play(SfxId.UiMove, 0.6f, 0.9f);
                }
                if (kb.deleteKey.wasPressedThisFrame) profileName.Clear();
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { ConfirmProfileName(); return; }
                if (kb.escapeKey.wasPressedThisFrame) { CancelProfileName(); return; }
            }
            if (gp != null)
            {
                // gamepad: up/down changes the last letter, right adds one, left removes one, A confirms, B cancels
                if (profileName.Length == 0 && (gp.dpad.up.wasPressedThisFrame || gp.dpad.down.wasPressedThisFrame)) profileName.Append('A');
                if (gp.dpad.up.wasPressedThisFrame) CycleName(1);
                if (gp.dpad.down.wasPressedThisFrame) CycleName(-1);
                if (gp.dpad.right.wasPressedThisFrame && profileName.Length < SaveSystem.MaxProfileName) profileName.Append('A');
                if (gp.dpad.left.wasPressedThisFrame && profileName.Length > 0) profileName.Length--;
                if (gp.buttonSouth.wasPressedThisFrame) { ConfirmProfileName(); return; }
                if (gp.buttonEast.wasPressedThisFrame) { CancelProfileName(); return; }
            }
            namePulse = Mathf.MoveTowards(namePulse, 0f, Time.unscaledDeltaTime * 3f);
            pnText.text = profileName.ToString();
            pnCaret.rectTransform.anchoredPosition = new Vector2(26 + pnText.preferredWidth + 2, 2);
            pnCaret.enabled = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f) < 0.6f && profileName.Length < SaveSystem.MaxProfileName;
            pnField.color = Color.Lerp(Theme.Surface, Theme.SurfaceHi, namePulse);
            pnBar.color = profileName.Length >= SaveSystem.MaxProfileName ? Theme.Accent2 : Theme.Accent;
        }

        void CycleName(int d)
        {
            int i = profileName.Length - 1;
            if (i < 0) return;
            char c = profileName[i];
            int n = c >= 'A' && c <= 'Z' ? c - 'A' : 0;
            profileName[i] = (char)('A' + (n + d + 26) % 26);
            GameManager.I.Audio.Play(SfxId.UiMove, 1f, d > 0 ? 1.1f : 0.9f);
        }

        /// <summary>Main menu entries that need a pilot send a fresh install to the profile list first.</summary>
        bool NeedProfile()
        {
            if (SaveSystem.HasProfile) return false;
            mainMenu.Hide();
            OpenProfiles();
            return true;
        }

        // ------------------------------------------------------------------ test hooks
        public void OpenProfilesForTest() => OpenProfiles();
        public void OpenNameEntryForTest(int slot, string name)
        {
            OpenNameEntry(slot, false);
            profileName.Clear().Append(name);
        }
        public void ConfirmProfileNameForTest() { if (nameEntry) ConfirmProfileName(); }
        public void CloseProfilesForTest() => CloseProfiles();
    }
}
