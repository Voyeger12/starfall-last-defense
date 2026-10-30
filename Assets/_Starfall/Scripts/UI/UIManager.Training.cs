using System;
using UnityEngine;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// New-game flow UI: the story intro, the "train first?" question and the training simulation
    /// (objective panel with step counter and a holographic SIMULATION frame).
    /// </summary>
    public partial class UIManager
    {
        public StoryIntro Story { get; private set; }
        public EndingSequence Ending { get; private set; }

        MenuScreen trainingPrompt;
        Action onTrain, onSkipTraining;
        RectTransform objectiveRoot, simFrame;
        CanvasGroup objectiveGroup, simGroup;
        Text objStep, objTitle, objBody, objNote;
        Image objCheck, objBar;
        float objDone, objShow;
        bool objVisible;
        NeonButton pauseSkip;
        Image pauseCard;

        void BuildTraining()
        {
            Story = UIFactory.Stretch(UIFactory.Rect("Story", root)).gameObject.AddComponent<StoryIntro>();
            Story.Build(db);
            Ending = UIFactory.Stretch(UIFactory.Rect("Ending", root)).gameObject.AddComponent<EndingSequence>();
            Ending.Build(db);

            // --- the question after the story
            var s = trainingPrompt = NewScreen("TrainingPrompt", true);
            Title(s, "TRAINING SIMULATION", 230, 64, Theme.Accent);
            var body = UIFactory.LocText(s.content, "Before your first mission you can fly a short simulation: flight, weapons, dash, the dome, the surge, power-ups and upgrade cards. Nothing can be lost there.", 22, Theme.TextDim, TextAnchor.UpperCenter, false, FontStyle.Normal);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(980, 100));
            AddButton(s, "START TRAINING", new Vector2(0, -20), () => { trainingPrompt.Hide(); onTrain?.Invoke(); }, 520, true);
            AddButton(s, "SKIP – START MISSION", new Vector2(0, -100), () => { trainingPrompt.Hide(); onSkipTraining?.Invoke(); }, 520);
            var note = UIFactory.LocText(s.content, "You can fly the training again at any time from your pilot profile.", 16, Theme.TextFaint, TextAnchor.MiddleCenter, false, FontStyle.Normal);
            UIFactory.Place(note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -180), new Vector2(1000, 26));

            // --- objective panel (top centre, under the HUD bars)
            objectiveRoot = UIFactory.Place(UIFactory.Rect("Objective", root), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -205), new Vector2(900, 128));
            objectiveGroup = objectiveRoot.gameObject.AddComponent<CanvasGroup>();
            objectiveGroup.blocksRaycasts = false;
            MenuKit.Img(objectiveRoot, "frame_solid", Theme.A(Theme.Bg2, 0.94f), Vector2.zero, new Vector2(900, 128), true);
            MenuKit.Img(objectiveRoot, "frame_card_line", Theme.A(Theme.Accent, 0.6f), Vector2.zero, new Vector2(900, 128), true);
            objBar = UIFactory.Img(objectiveRoot, db.uiSolid, Theme.Accent);
            UIFactory.Place(objBar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2, 0), new Vector2(4, 128));
            objStep = UIFactory.Label(objectiveRoot, "", 15, Theme.Accent, TextAnchor.UpperLeft);
            UIFactory.Place(objStep.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30, -14), new Vector2(400, 22));
            objTitle = UIFactory.Label(objectiveRoot, "", 24, Theme.Text, TextAnchor.UpperLeft);
            UIFactory.Place(objTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30, -36), new Vector2(760, 30));
            objBody = UIFactory.Label(objectiveRoot, "", 19, Theme.TextDim, TextAnchor.UpperLeft, FontStyle.Normal);
            objBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.Place(objBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30, -70), new Vector2(790, 52));
            objCheck = MenuKit.Img(objectiveRoot, "icon_check", Theme.Success, new Vector2(400, 24), new Vector2(48, 48));
            objNote = UIFactory.Label(root, "", 18, Theme.Accent2, TextAnchor.MiddleCenter, FontStyle.Normal);
            UIFactory.Place(objNote.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -350), new Vector2(1100, 28));
            objectiveGroup.alpha = 0f;
            objNote.color = Color.clear;

            // --- holographic frame: thin cyan border and a caption, so nobody mistakes the sim for the real thing
            simFrame = UIFactory.Stretch(UIFactory.Rect("SimFrame", root));
            simGroup = simFrame.gameObject.AddComponent<CanvasGroup>();
            simGroup.blocksRaycasts = false;
            foreach (var (anchor, size) in new[] { (new Vector2(0.5f, 1f), new Vector2(4000, 3)), (new Vector2(0.5f, 0f), new Vector2(4000, 3)), (new Vector2(0f, 0.5f), new Vector2(3, 3000)), (new Vector2(1f, 0.5f), new Vector2(3, 3000)) })
            {
                var line = UIFactory.Img(simFrame, null, Theme.A(Theme.Accent, 0.55f));
                UIFactory.Place(line.rectTransform, anchor, anchor, Vector2.zero, size);
            }
            var cap = UIFactory.LocText(simFrame, "SIMULATION · TRAINING MISSION", 15, Theme.Accent, TextAnchor.MiddleCenter, true);
            UIFactory.Place(cap.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(800, 24));
            simGroup.alpha = 0f;
            simFrame.gameObject.SetActive(false);

            // pause menu: leave the training early
            pauseSkip = AddButton(pause, "SKIP TRAINING", new Vector2(0, -176), () => GameManager.I.FinishTraining(false), 440);
            pauseSkip.gameObject.SetActive(false);
            pauseSkip.enabledItem = false;
        }

        public void HideMenusForStory()
        {
            HideAllScreens();
            HideBanners();
            hudRoot.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ prompt
        public void AskTraining(Action train, Action skip)
        {
            onTrain = train;
            onSkipTraining = skip;
            HideAllScreens();
            hudRoot.gameObject.SetActive(false);
            Open(trainingPrompt, 0);
        }

        // ------------------------------------------------------------------ simulation
        public void SetSimulation(bool on)
        {
            simFrame.gameObject.SetActive(on);
            simGroup.alpha = on ? 1f : 0f;
            pauseSkip.gameObject.SetActive(on);
            pauseSkip.enabledItem = on;
            if (pauseCard == null) pauseCard = pause.content.GetComponentInChildren<Image>();
            if (pauseCard != null)
            {
                // make room for the extra button
                pauseCard.rectTransform.sizeDelta = new Vector2(560, on ? 520 : 450);
                pauseCard.rectTransform.anchoredPosition = new Vector2(0, on ? 15 : 50);
            }
            if (!on) HideObjective();
        }

        public void ShowObjective(int step, int total, string title, string body)
        {
            objStep.text = UIFactory.Spaced(Loc.F("STEP {0} / {1}", step, total));
            objTitle.text = title;
            objBody.text = body;
            objDone = 0f;
            objShow = 0f;
            objVisible = true;
            objNote.color = Color.clear;
        }

        public void CompleteObjective()
        {
            objDone = 1f;
            Announce(Loc.T("OBJECTIVE COMPLETE"), Theme.Success, 0.9f);
        }

        public void SetObjectiveNote(string text)
        {
            objNote.text = text;
            objNote.color = Theme.Accent2;
        }

        public void HideObjective() => objVisible = false;

        void UpdateTraining(float dt)
        {
            if (objectiveGroup == null) return;
            objShow = Mathf.MoveTowards(objShow, 1f, dt * 4f);
            float target = objVisible ? 1f : 0f;
            objectiveGroup.alpha = Mathf.MoveTowards(objectiveGroup.alpha, target, dt * 3f);
            objectiveRoot.anchoredPosition = new Vector2(0f, -205f + (1f - MenuKit.Ease(objShow)) * 24f * MenuKit.Motion);
            objCheck.enabled = objDone > 0f;
            if (objDone > 0f)
            {
                objCheck.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.6f, Mathf.Max(0f, objDone - 0.7f) / 0.3f);
                objDone = Mathf.MoveTowards(objDone, 0.7f, dt * 2f);
            }
            objBar.color = objDone > 0f ? Theme.Success : Theme.Accent;
            if (objNote.color.a > 0f && !objVisible) objNote.color = Theme.A(Theme.Accent2, Mathf.MoveTowards(objNote.color.a, 0f, dt));
            if (simFrame.gameObject.activeSelf)
                simGroup.alpha = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.2f);
        }

        // ------------------------------------------------------------------ test hooks
        public bool TrainingPromptVisible => trainingPrompt != null && trainingPrompt.Visible;
        public void ChooseTrainingForTest(bool train)
        {
            if (!trainingPrompt.Visible) return;
            trainingPrompt.Hide();
            if (train) onTrain?.Invoke(); else onSkipTraining?.Invoke();
        }
    }
}
