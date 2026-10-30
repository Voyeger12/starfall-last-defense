using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// The radio panel on the left edge of the HUD: portrait, speaker and typed line. Lines queue up and play
    /// one after another while the game runs on (game time – the panel freezes with the pause menu).
    /// </summary>
    public partial class UIManager
    {
        RectTransform radioRoot;
        CanvasGroup radioGroup;
        Image radioPortrait, radioBar, radioFrame;
        Text radioName, radioText;
        readonly Queue<KeyValuePair<Speaker, string>> radioQueue = new Queue<KeyValuePair<Speaker, string>>();
        Coroutine radioCo;

        public bool RadioBusy => radioCo != null;
        // above the wave / boss warning bands, below the score block
        const float RadioY = 282f;

        void BuildRadio()
        {
            radioRoot = UIFactory.Place(UIFactory.Rect("Radio", hudRoot), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36, RadioY), new Vector2(660, 136));
            radioRoot.pivot = new Vector2(0f, 0.5f);
            radioRoot.anchoredPosition = new Vector2(36, RadioY);
            radioGroup = radioRoot.gameObject.AddComponent<CanvasGroup>();
            radioGroup.blocksRaycasts = false;
            var plate = UIFactory.Img(radioRoot, db.uiSolid, Theme.A(Theme.Bg2, 0.86f));
            UIFactory.Stretch(plate.rectTransform);
            radioBar = UIFactory.Img(radioRoot, db.uiSolid, Theme.Accent);
            UIFactory.Place(radioBar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2, 0), new Vector2(4, 136));
            radioFrame = UIFactory.Img(radioRoot, db.uiSolid, Theme.Accent);
            UIFactory.Place(radioFrame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10, 0), new Vector2(118, 118));
            radioPortrait = UIFactory.Img(radioRoot, null, Color.white);
            UIFactory.Place(radioPortrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12, 0), new Vector2(114, 114));
            radioName = UIFactory.Label(radioRoot, "", 15, Theme.Accent, TextAnchor.MiddleLeft);
            UIFactory.Place(radioName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(142, -14), new Vector2(500, 24));
            radioText = UIFactory.Label(radioRoot, "", 21, Theme.Text, TextAnchor.UpperLeft, FontStyle.Normal);
            radioText.horizontalOverflow = HorizontalWrapMode.Wrap;
            radioText.lineSpacing = 1.1f;
            UIFactory.Place(radioText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(142, -40), new Vector2(500, 90));
            UIFactory.Shadow(radioText);
            radioRoot.gameObject.SetActive(false);
        }

        /// <summary>Queues a radio line (already localised).</summary>
        public void RadioSay(Speaker who, string text)
        {
            radioQueue.Enqueue(new KeyValuePair<Speaker, string>(who, text));
            if (radioCo == null) radioCo = StartCoroutine(RadioRoutine());
        }

        public void ClearRadio()
        {
            radioQueue.Clear();
            if (radioCo != null) StopCoroutine(radioCo);
            radioCo = null;
            if (radioRoot != null) radioRoot.gameObject.SetActive(false);
        }

        IEnumerator RadioRoutine()
        {
            radioRoot.gameObject.SetActive(true);
            float slide = 0f;
            Speaker? last = null;
            while (radioQueue.Count > 0)
            {
                var line = radioQueue.Dequeue();
                var who = line.Key;
                var tint = Radio.Tint(who);
                if (last != who)
                {
                    GameManager.I.Audio.Play(SfxId.RadioIn, 0.8f);
                    radioPortrait.sprite = MenuKit.S(Radio.Portrait(who));
                    radioName.text = UIFactory.Spaced(Loc.T(Radio.Name(who)));
                    radioName.color = tint;
                    radioBar.color = tint;
                    radioFrame.color = Theme.A(tint, 0.55f);
                }
                last = who;
                string full = line.Value;
                // typed at ~45 characters per second, then held long enough to read
                float hold = Mathf.Clamp(1.4f + full.Length * 0.045f, 3f, 6.5f);
                float t = 0f;
                while (t < hold)
                {
                    float dt = Time.deltaTime;
                    t += dt;
                    slide = Mathf.MoveTowards(slide, 1f, dt * 5f);
                    float e = 1f - Mathf.Pow(1f - slide, 3f);
                    radioGroup.alpha = e;
                    radioRoot.anchoredPosition = new Vector2(Mathf.Lerp(-80f, 36f, e), RadioY);
                    int shown = Mathf.Min(full.Length, Mathf.FloorToInt(t * 45f));
                    radioText.text = full.Substring(0, shown);
                    // a faint flicker on the portrait sells the comm feed
                    radioPortrait.color = new Color(1f, 1f, 1f, 0.88f + 0.12f * Mathf.PerlinNoise(Time.time * 9f, 0.3f));
                    yield return null;
                }
                radioText.text = full;
                if (radioQueue.Count > 0) yield return new WaitForSeconds(0.25f);
            }
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                radioGroup.alpha = 1f - t / 0.35f;
                yield return null;
            }
            radioRoot.gameObject.SetActive(false);
            radioCo = null;
        }
    }
}
