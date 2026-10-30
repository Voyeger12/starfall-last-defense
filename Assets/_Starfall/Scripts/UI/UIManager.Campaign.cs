using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>Campaign screens: the act overview behind START GAME and the act-complete screen (cards to keep).</summary>
    public partial class UIManager
    {
        MenuScreen campaignScreen, actScreen;
        Text campKicker, campTitle, campLocation, campInfo;
        NeonButton campStart, campNew;
        LocLabel campStartLabel, campNewLabel;
        bool campNewArmed;

        Text actDoneTitle, actDoneSub, actDoneStats, actDoneCount, actDoneKept;
        const int ActSlots = 12;
        readonly NeonButton[] actSlot = new NeonButton[ActSlots];
        readonly Text[] actSlotMark = new Text[ActSlots];
        readonly List<UpgradeDefinition> actChoices = new List<UpgradeDefinition>();
        readonly List<UpgradeDefinition> actKeep = new List<UpgradeDefinition>();
        int actKeepMax;
        NeonButton actNext;
        Action<List<UpgradeDefinition>, bool> onActDone;

        // ------------------------------------------------------------------ campaign overview
        void BuildCampaign()
        {
            var s = campaignScreen = NewScreen("Campaign", true);
            Title(s, "CAMPAIGN", 360, 60, Theme.Text);
            MenuKit.Panel(s.content, new Vector2(0, 96), new Vector2(940, 360), Theme.Line);
            campKicker = UIFactory.Label(s.content, "", 18, Theme.TextDim, TextAnchor.MiddleCenter);
            UIFactory.Place(campKicker.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 238), new Vector2(880, 28));
            campTitle = UIFactory.Label(s.content, "", 52, Theme.Text, TextAnchor.MiddleCenter);
            UIFactory.Place(campTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 184), new Vector2(880, 70));
            UIFactory.Glow(campTitle, Theme.Accent, 0.6f);
            campLocation = UIFactory.Label(s.content, "", 22, Theme.Accent, TextAnchor.MiddleCenter);
            UIFactory.Place(campLocation.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 134), new Vector2(880, 32));
            campInfo = UIFactory.Label(s.content, "", 20, Theme.Text, TextAnchor.UpperCenter, FontStyle.Normal);
            campInfo.horizontalOverflow = HorizontalWrapMode.Wrap;
            campInfo.lineSpacing = 1.3f;
            UIFactory.Place(campInfo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, 94), new Vector2(820, 110));
            var note = UIFactory.LocText(s.content, "The campaign is saved at the start of every act. If you fall, the act starts over.", 16, Theme.TextDim, TextAnchor.MiddleCenter, false, FontStyle.Normal);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.Place(note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(820, 44));

            campStart = AddButton(s, "CONTINUE", new Vector2(0, -156), LaunchCampaign, 440, true);
            campStartLabel = campStart.label.GetComponent<LocLabel>();
            campNew = AddButton(s, "NEW CAMPAIGN", new Vector2(0, -226), () =>
            {
                if (!campNewArmed)
                {
                    campNewArmed = true;
                    campNewLabel.Set("PRESS AGAIN TO CONFIRM");
                    return;
                }
                Campaign.StartNew();
                RefreshCampaign();
                campaignScreen.Select(0, false);
            }, 420);
            campNewLabel = campNew.label.GetComponent<LocLabel>();
            AddButton(s, "BACK", new Vector2(0, -290), CloseCampaign, 420);
            s.onBack = CloseCampaign;
            refreshers.Add(RefreshCampaign);
        }

        public void OpenCampaign()
        {
            mainMenu.Hide();
            RefreshCampaign();
            Open(campaignScreen, 0);
        }

        void RefreshCampaign()
        {
            campNewArmed = false;
            campNewLabel.Set("NEW CAMPAIGN");
            var save = Campaign.Snapshot;
            if (Campaign.CaughtUp)
            {
                campKicker.text = UIFactory.Spaced(Loc.T("CAMPAIGN COMPLETE"));
                campTitle.text = Loc.T("HAVEN IS SAVED");
                campLocation.text = Loc.T("The mothership has fallen. Start a new campaign or try the endless mode.");
                campInfo.text = Loc.T("SCORE") + "  " + save.score.ToString("N0");
                campStart.enabledItem = false;
                campStartLabel.Set("CONTINUE");
                campNew.enabledItem = true;
                campaignScreen.defaultIndex = 1;
                return;
            }
            int number = Campaign.Started ? save.act : 1;
            var act = Campaign.Get(number);
            campKicker.text = UIFactory.Spaced(Loc.F("ACT {0} OF {1}", number, Campaign.PlannedActs));
            campTitle.text = Loc.T(act.title);
            campLocation.text = Loc.T(act.location);
            if (Campaign.Started && (number > 1 || save.score > 0))
                campInfo.text = Loc.T("SCORE") + "  " + save.score.ToString("N0") + "    ·    " + Loc.F("COLONY LEVEL {0}", save.colonyLevel)
                    + "\n" + Loc.T("KEPT CARDS") + ":  " + KeptCardNames();
            else
                campInfo.text = Loc.F("{0} waves, a mid boss and an act boss.", act.waves);
            campStart.enabledItem = true;
            campStartLabel.Set(Campaign.Started && (number > 1 || save.score > 0) ? "CONTINUE" : "START");
            campNew.enabledItem = Campaign.Started;
            campaignScreen.defaultIndex = 0;
        }

        string KeptCardNames()
        {
            var names = new List<string>();
            foreach (var u in db.upgrades)
            {
                if (u == null) continue;
                int lvl = GameManager.KeptLevel(u.id);
                if (lvl > 0) names.Add(lvl > 1 ? u.Name + " " + lvl : u.Name);
            }
            return names.Count > 0 ? string.Join(", ", names) : "–";
        }

        void LaunchCampaign()
        {
            if (Campaign.CaughtUp) return;
            var gm = GameManager.I;
            gm.Mode = RunMode.Campaign;
            if (!Campaign.Started) Campaign.StartNew();
            // a pilot that never saw the story (created, then quit) starts with the new-game flow
            if (!SaveSystem.Meta.storySeen && SaveSystem.Meta.runs == 0) { campaignScreen.Hide(); gm.BeginNewGame(); }
            else OpenHangar(OpsMode.PreFlight, campaignScreen);
        }

        void CloseCampaign()
        {
            campaignScreen.Hide();
            Open(mainMenu, 0);
        }

        /// <summary>Between two acts the hangar opens straight away; BACK leads to the campaign overview.</summary>
        public void OpenPreflight()
        {
            HideAllScreens();
            HideBanners();
            hudRoot.gameObject.SetActive(false);
            RefreshCampaign();
            OpenHangar(OpsMode.PreFlight, campaignScreen);
        }

        /// <summary>Act title card in the HUD: reuses the wave banner with act number, name and location.</summary>
        public void ActBanner(int number, string title, string location)
        {
            waveNumber.text = Loc.F("ACT {0}", number);
            waveTitleText.text = UIFactory.Spaced(title);
            waveSubtitle.text = location;
            if (waveCo != null) StopCoroutine(waveCo);
            waveCo = StartCoroutine(BannerRoutine(waveBanner, 3.2f, true));
        }

        /// <summary>Away mission title card: the wave banner with "AWAY MISSION", the mission name and its objective.</summary>
        /// <summary>Endless mode: a new rule joins the run.</summary>
        public void RuleBanner(string rule, string description)
        {
            waveNumber.text = Loc.T("NEW RULE");
            waveTitleText.text = UIFactory.Spaced(rule);
            waveSubtitle.text = description;
            if (waveCo != null) StopCoroutine(waveCo);
            waveCo = StartCoroutine(BannerRoutine(waveBanner, 3.2f, true));
        }

        public void MissionBanner(string title, string objective)
        {
            waveNumber.text = Loc.T("AWAY MISSION");
            waveTitleText.text = UIFactory.Spaced(title);
            waveSubtitle.text = objective;
            if (waveCo != null) StopCoroutine(waveCo);
            waveCo = StartCoroutine(BannerRoutine(waveBanner, 3.6f, true));
        }

        // ------------------------------------------------------------------ act complete
        void BuildActComplete()
        {
            var s = actScreen = NewScreen("ActComplete", true);
            // the frozen battle stays faintly visible – the card list sits on its own plate
            var plate = UIFactory.Img(s.content, db.uiSolid, Theme.A(Theme.Bg, 0.9f));
            UIFactory.Stretch(plate.rectTransform);
            MenuKit.Panel(s.content, new Vector2(0, 52), new Vector2(1000, 420), Theme.Line);
            actDoneTitle = UIFactory.Label(s.content, "", 60, Theme.Text, TextAnchor.MiddleCenter);
            UIFactory.Place(actDoneTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 392), new Vector2(1600, 84));
            UIFactory.Glow(actDoneTitle, Theme.Accent2);
            actDoneSub = UIFactory.Label(s.content, "", 24, Theme.Accent2, TextAnchor.MiddleCenter);
            UIFactory.Place(actDoneSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 334), new Vector2(1200, 34));
            actDoneStats = UIFactory.Label(s.content, "", 20, Theme.Text, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIFactory.Place(actDoneStats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 290), new Vector2(1200, 30));
            var cap = UIFactory.LocText(s.content, "CHOOSE THE CARDS YOU KEEP FOR THE CAMPAIGN", 16, Theme.TextDim, TextAnchor.MiddleLeft, true);
            UIFactory.Place(cap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-460, 234), new Vector2(760, 26));
            actDoneCount = UIFactory.Label(s.content, "", 18, Theme.Accent2, TextAnchor.MiddleRight);
            UIFactory.Place(actDoneCount.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(460, 234), new Vector2(300, 26));
            for (int i = 0; i < ActSlots; i++)
            {
                int slot = i;
                var b = AddButton(s, "", new Vector2(i % 2 == 0 ? -232 : 232, 190 - (i / 2) * 60), () => ToggleKeep(slot), 450, false, true);
                var ll = b.label.GetComponent<LocLabel>();
                if (ll != null) Destroy(ll);
                b.label.fontSize = 21;
                var mark = UIFactory.Label(b.transform, "", 15, Theme.Accent2, TextAnchor.MiddleRight);
                UIFactory.Stretch(mark.rectTransform);
                mark.rectTransform.offsetMax = new Vector2(-20f, 0f);
                actSlot[i] = b;
                actSlotMark[i] = mark;
            }
            actDoneKept = UIFactory.Label(s.content, "", 16, Theme.TextDim, TextAnchor.MiddleCenter, FontStyle.Normal);
            actDoneKept.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.Place(actDoneKept.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -196), new Vector2(1100, 30));
            actNext = AddButton(s, "SAVE & NEXT ACT", new Vector2(-250, -272), () => FinishAct(true), 460, true);
            AddButton(s, "SAVE & MAIN MENU", new Vector2(250, -272), () => FinishAct(false), 460);
            s.inputDelay = 0.8f;
        }

        public void ShowActComplete(Campaign.Act act, RunStats stats, int colonyLevel, List<UpgradeDefinition> choices, int keepMax, Action<List<UpgradeDefinition>, bool> done)
        {
            HideAllScreens();
            HideBanners();
            hudRoot.gameObject.SetActive(false);
            onActDone = done;
            actKeepMax = keepMax;
            actKeep.Clear();
            actChoices.Clear();
            // the strongest picks first: rarity, then level
            var sorted = new List<UpgradeDefinition>(choices);
            sorted.Sort((a, b) => b.rarity != a.rarity ? b.rarity.CompareTo(a.rarity) : GameManager.I.Upgrades.Level(b.id).CompareTo(GameManager.I.Upgrades.Level(a.id)));
            for (int i = 0; i < sorted.Count && i < ActSlots; i++) actChoices.Add(sorted[i]);

            actDoneTitle.text = Loc.F("ACT {0} COMPLETE", act.number);
            actDoneSub.text = UIFactory.Spaced(Loc.T(act.title));
            actDoneStats.text = Loc.T("SCORE") + "  " + stats.score.ToString("N0") + "    ·    " + Loc.F("COLONY LEVEL {0}", colonyLevel)
                + "    ·    " + Loc.T("KILLS") + "  " + stats.kills;
            actDoneKept.text = Loc.T("ALREADY KEPT") + ":  " + KeptCardNames();
            bool more = Campaign.Get(act.number + 1) != null;
            actNext.enabledItem = more;
            actNext.label.GetComponent<LocLabel>().Set(more ? "SAVE & NEXT ACT" : "TO BE CONTINUED");
            RefreshActSlots();
            Open(actScreen, actChoices.Count > 0 ? 0 : more ? ActSlots : ActSlots + 1);
        }

        void ToggleKeep(int slot)
        {
            if (slot >= actChoices.Count) return;
            var u = actChoices[slot];
            if (actKeep.Contains(u)) actKeep.Remove(u);
            else if (actKeep.Count < actKeepMax) actKeep.Add(u);
            else
            {
                // full: the oldest pick makes room
                actKeep.RemoveAt(0);
                actKeep.Add(u);
            }
            RefreshActSlots();
        }

        void RefreshActSlots()
        {
            var up = GameManager.I.Upgrades;
            for (int i = 0; i < ActSlots; i++)
            {
                bool has = i < actChoices.Count;
                actSlot[i].gameObject.SetActive(has);
                actSlot[i].enabledItem = has;
                if (!has) continue;
                var u = actChoices[i];
                bool kept = actKeep.Contains(u);
                int lvl = up.Level(u.id);
                actSlot[i].label.text = u.Name + (lvl > 1 ? "  " + lvl : "");
                actSlot[i].plate = kept ? Theme.A(Theme.Accent2, 0.32f) : Color.clear;
                actSlotMark[i].text = kept ? Loc.T("KEEP") : Loc.T(Rarities[Mathf.Clamp(u.rarity, 0, 2)]);
                actSlotMark[i].color = kept ? Theme.Accent2 : RarityColors[Mathf.Clamp(u.rarity, 0, 2)];
            }
            actDoneCount.text = actChoices.Count == 0 ? Loc.T("NO NEW CARDS") : actKeep.Count + " / " + actKeepMax;
        }

        void FinishAct(bool next)
        {
            actScreen.Hide();
            var cb = onActDone;
            onActDone = null;
            cb?.Invoke(new List<UpgradeDefinition>(actKeep), next);
        }

        // ------------------------------------------------------------------ test hooks
        public bool ActCompleteVisible => actScreen != null && actScreen.Visible && actScreen.Interactive;

        /// <summary>Automated test: keeps the first cards on the list and moves on.</summary>
        public void ActCompleteForTest(bool next)
        {
            // the test pilot never carries cards that burn the city (a human would weigh that trade)
            for (int i = 0; i < actChoices.Count && actKeep.Count < actKeepMax; i++)
                if (actChoices[i].id != UpgradeId.BloodPact && actChoices[i].id != UpgradeId.OverloadReactor) actKeep.Add(actChoices[i]);
            RefreshActSlots();
            FinishAct(next);
        }

        public void LaunchFromHangarForTest() => ops.Launch();
        public void LaunchCampaignForTest() => LaunchCampaign();
        public bool HangarOpen => ops != null && ops.Visible;
    }
}
