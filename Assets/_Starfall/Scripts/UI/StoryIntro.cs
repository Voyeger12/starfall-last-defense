using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace Starfall
{
    /// <summary>
    /// The story cinematic of a new game. Sequencing lives in a Timeline asset (Assets/_Starfall/Cinematics/StoryTimeline):
    /// a shot track (<see cref="CinematicShotAsset"/>: shot, caption, camera move, fades) plus music and SFX audio tracks,
    /// so durations and sound placement are edited in the Timeline window. This component only composes the shots.
    ///
    /// Rendering: a virtual camera (x, y, zoom) moves over depth layers – far stars, nebula, sun, planets, carrier,
    /// city, ships, foreground debris – each layer follows the camera by 1/depth (parallax and depth-correct zoom).
    /// Earth is a real rotating globe (Starfall/UIPlanet), Vesta, rocks and the carrier are lit through normal maps
    /// (Starfall/UILit) by a key light that is set per shot.
    /// Esc / gamepad B / Start or the skip button end the cinematic at once (director stopped, audio silenced).
    /// </summary>
    public class StoryIntro : MonoBehaviour
    {
        /// <summary>Shot index while playing (-1 otherwise) – read by the automated test.</summary>
        public static int Shot { get; private set; } = -1;

        class Layer { public RectTransform rt; public float depth; public bool space; }

        class Beam { public RectTransform rt; public Image img; public float life; }

        const float ColonyBase = 150f;
        const float DomeY = -250f;

        GameDatabase db;
        CanvasGroup group;
        PlayableDirector director;
        AudioSource musicSource, sfxSource;
        RectTransform stage, letterTop, letterBottom;
        readonly List<Layer> layers = new List<Layer>();
        readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();

        // scene objects
        RawImage earth, vesta, mothership, sun, sunStreak, shadow;
        Material earthMat, vestaMat, motherMat;
        readonly List<RawImage> rocks = new List<RawImage>();
        readonly List<Material> rockMats = new List<Material>();
        readonly List<RawImage> fgRocks = new List<RawImage>();
        readonly List<RectTransform> dust = new List<RectTransform>();
        Image nebulaA, nebulaB, colony, domeGlow, flash, redTint, cut;
        Text caption, place, title, titleSub, skipLabel;
        // ships live in screen space above the planets and are projected from their own depth (2.5D)
        RectTransform shipRoot;
        readonly List<ShipActor> raiders = new List<ShipActor>();
        readonly List<ShipActor> arks = new List<ShipActor>();
        readonly List<ShipActor> wing = new List<ShipActor>();
        readonly List<ShipActor> allShips = new List<ShipActor>();
        ShipActor hero;
        Vector2 camEff;
        Vector2 keyLight = new Vector2(-0.88f, 0.3f);
        float carrierYaw;
        // Vesta's orbital shipyard: the arks dock here (exodus), the Kryth destroy it (threat)
        Image dock, dockGlowA, dockGlowB, dockGlowC;
        readonly Image[] dockParts = new Image[3];
        readonly float[] bayFlash = new float[3];
        static readonly Vector2[] BayMouth = { new Vector2(0.30f, 0.27f), new Vector2(0.30f, 0.50f), new Vector2(0.30f, 0.73f) };
        static readonly Vector2 DockFull = new Vector2(300f, 520f);
        const float DockDepth = 2.05f;
        Vector2 dockPos;
        float dockScale = 0.9f;
        readonly List<Beam> beams = new List<Beam>();
        readonly List<Image> blasts = new List<Image>();

        // state
        int currentShot = -1;
        float lastT, dt, trauma, skipHover;
        bool skipAll;
        string captionText = "";
        readonly HashSet<int> fired = new HashSet<int>();
        Vector3 cam;

        // ------------------------------------------------------------------ build
        public void Build(GameDatabase database)
        {
            db = database;
            if (db.cinematicTextures != null) foreach (var t in db.cinematicTextures) if (t != null) tex[t.name] = t;
            var rt = (RectTransform)transform;
            group = gameObject.AddComponent<CanvasGroup>();
            var bg = UIFactory.Img(rt, null, new Color(0.004f, 0.006f, 0.016f, 1f));
            UIFactory.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            stage = UIFactory.Stretch(UIFactory.Rect("Stage", rt));

            var rnd = new System.Random(2291);
            // far → near
            var farL = NewLayer("FarStars", 9f);
            for (int i = 0; i < 170; i++)
            {
                float s = (float)(2 + rnd.NextDouble() * 3);
                MenuKit.Img(farL, "glow_soft", new Color(0.8f, 0.88f, 1f, (float)(0.15 + rnd.NextDouble() * 0.5)), new Vector2((float)(rnd.NextDouble() * 4200 - 2100), (float)(rnd.NextDouble() * 1600 - 800)), new Vector2(s, s));
            }
            var nebL = NewLayer("Nebula", 6f);
            nebulaA = MenuKit.Img(nebL, "story_nebula", new Color(0.75f, 0.85f, 1f, 0.7f), new Vector2(-700, 180), new Vector2(2200, 2200));
            nebulaB = MenuKit.Img(nebL, "story_nebula", new Color(1f, 0.7f, 0.95f, 0.4f), new Vector2(1100, -260), new Vector2(1700, 1700));
            nebulaB.rectTransform.localRotation = Quaternion.Euler(0, 0, 140f);
            var nearStars = NewLayer("NearStars", 4.5f);
            for (int i = 0; i < 70; i++)
            {
                float s = (float)(4 + rnd.NextDouble() * 5);
                MenuKit.Img(nearStars, "glow_soft", new Color(0.85f, 0.92f, 1f, (float)(0.45 + rnd.NextDouble() * 0.45)), new Vector2((float)(rnd.NextDouble() * 4200 - 2100), (float)(rnd.NextDouble() * 1600 - 800)), new Vector2(s, s));
            }
            var sunL = NewLayer("Sun", 7f);
            // the sun sits in the upper-left corner of a 16:9 frame (its light falls on Earth from the left)
            sun = Raw(sunL, "sun", null, new Vector2(-860, 300), new Vector2(620, 620));
            sunStreak = Raw(sunL, "sun_streak", null, new Vector2(-860, 300), new Vector2(820, 30));

            var planetL = NewLayer("Planets", 2.2f);
            earthMat = new Material(db.uiPlanetMaterial);
            earthMat.SetTexture("_Surface", T("earth_surface"));
            earthMat.SetTexture("_Surface2", T("earth_surface_burnt"));
            earthMat.SetTexture("_Clouds", T("earth_clouds"));
            earthMat.SetTexture("_Lights", T("earth_lights"));
            earthMat.SetTexture("_Lights2", T("earth_fires"));
            earth = Raw(planetL, null, earthMat, new Vector2(260, -30), new Vector2(820, 820));
            vestaMat = LitMaterial("vesta_n", "vesta_e");
            vesta = Raw(planetL, "vesta", vestaMat, new Vector2(400, 40), new Vector2(600, 600));

            var colonyL = NewLayer("Colony", 1.8f, false);
            colony = MenuKit.Img(colonyL, "colony_bg", Color.white, Vector2.zero, new Vector2(1920, 1080));
            var crt = colony.rectTransform;
            crt.anchorMin = new Vector2(0f, 0f);
            crt.anchorMax = new Vector2(1f, 0f);
            crt.pivot = new Vector2(0.5f, 0f);
            crt.sizeDelta = Vector2.zero;
            crt.anchoredPosition = new Vector2(0f, ColonyBase);
            var fit = colony.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fit.aspectRatio = 16f / 9f;
            domeGlow = MenuKit.Img(colonyL, "glow_soft", Theme.A(Theme.Accent, 0f), new Vector2(0, DomeY - 40), new Vector2(3000, 420));

            var rockL = NewLayer("Rocks", 1.6f);
            for (int i = 0; i < 6; i++)
            {
                var m = LitMaterial("rock" + (i % 4 + 1) + "_n", null);
                rockMats.Add(m);
                rocks.Add(Raw(rockL, "rock" + (i % 4 + 1), m, Vector2.zero, new Vector2(120, 120)));
            }

            var dockL = NewLayer("Dock", DockDepth, false);   // not part of the HAVEN push-in
            dock = MenuKit.Img(dockL, "story_dock", Color.white, Vector2.zero, DockFull);
            for (int i = 0; i < 3; i++) dockParts[i] = MenuKit.Img(dockL, "story_dock_part" + (i + 1), Color.white, Vector2.zero, DockFull);
            dockGlowA = MenuKit.Img(dockL, "glow_soft", Theme.A(Theme.Accent, 0f), Vector2.zero, new Vector2(90, 90));
            dockGlowB = MenuKit.Img(dockL, "glow_soft", Theme.A(Theme.Accent, 0f), Vector2.zero, new Vector2(90, 90));
            dockGlowC = MenuKit.Img(dockL, "glow_soft", Theme.A(Theme.Accent, 0f), Vector2.zero, new Vector2(90, 90));

            var motherL = NewLayer("Carrier", 2.0f);
            motherMat = LitMaterial("mothership_n", "mothership_e");
            mothership = Raw(motherL, "mothership", motherMat, new Vector2(-900, 260), new Vector2(900, 450));

            shipRoot = UIFactory.Stretch(UIFactory.Rect("Ships", stage));
            for (int i = 0; i < 16; i++)
            {
                var b = UIFactory.Img(shipRoot, null, new Color(1f, 0.35f, 0.35f, 0f));
                var brt = b.rectTransform;
                brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
                brt.pivot = new Vector2(0.5f, 0f);
                b.raycastTarget = false;
                beams.Add(new Beam { rt = brt, img = b });
            }
            for (int i = 0; i < 12; i++) blasts.Add(MenuKit.Img(shipRoot, "glow_soft", new Color(1f, 0.6f, 0.3f, 0f), Vector2.zero, new Vector2(160, 160)));
            var ship = db.ships != null && db.ships.Count > 0 ? db.ships[0].sprite : null;
            for (int i = 0; i < 14; i++) raiders.Add(new ShipActor(shipRoot, MenuKit.S("story_raider"), HullClass.Raider, i * 1.7f));
            for (int i = 0; i < 8; i++) arks.Add(new ShipActor(shipRoot, MenuKit.S("story_ark"), HullClass.Ark, 10f + i * 2.3f));
            for (int i = 0; i < 4; i++) wing.Add(new ShipActor(shipRoot, ship, HullClass.Interceptor, 30f + i * 1.3f));
            hero = new ShipActor(shipRoot, ship, HullClass.Interceptor, 40f);
            allShips.AddRange(raiders);
            allShips.AddRange(arks);
            allShips.AddRange(wing);
            allShips.Add(hero);

            var fgL = NewLayer("Foreground", 0.55f);
            for (int i = 0; i < 2; i++) fgRocks.Add(Raw(fgL, "rock_fg" + (i + 1), null, new Vector2(3000, 0), new Vector2(900, 900)));
            for (int i = 0; i < 40; i++)
            {
                var d = Raw(fgL, "dust", null, new Vector2((float)(rnd.NextDouble() * 4000 - 2000), (float)(rnd.NextDouble() * 1400 - 700)), Vector2.one * (float)(5 + rnd.NextDouble() * 12));
                d.color = new Color(0.8f, 0.85f, 1f, (float)(0.08 + rnd.NextDouble() * 0.2));
                dust.Add(d.rectTransform);
            }

            // screen-space overlays (no parallax)
            shadow = Raw(rt, null, null, Vector2.zero, Vector2.zero);
            shadow.texture = VerticalGradient();
            UIFactory.Stretch(shadow.rectTransform);
            shadow.color = new Color(0f, 0f, 0f, 0f);
            shadow.raycastTarget = false;
            redTint = UIFactory.Img(rt, null, new Color(0.55f, 0.04f, 0.05f, 0f));
            UIFactory.Stretch(redTint.rectTransform);
            redTint.raycastTarget = false;
            title = MenuKit.Label(rt, "", 132, Theme.Text, new Vector2(0, 160), new Vector2(1800, 170), TextAnchor.MiddleCenter);
            UIFactory.Glow(title, Theme.Accent, 1f);
            titleSub = MenuKit.Label(rt, "", 26, Theme.Accent2, new Vector2(0, 66), new Vector2(1400, 40), TextAnchor.MiddleCenter);
            var vig = MenuKit.Img(rt, "story_vignette", Color.white, Vector2.zero, new Vector2(1920, 1080));
            UIFactory.Stretch(vig.rectTransform);
            vig.raycastTarget = false;
            flash = UIFactory.Img(rt, null, new Color(1f, 0.9f, 0.8f, 0f));
            UIFactory.Stretch(flash.rectTransform);
            flash.raycastTarget = false;
            cut = UIFactory.Img(rt, null, Color.black);
            UIFactory.Stretch(cut.rectTransform);
            cut.raycastTarget = false;

            // letterbox: bars sized for a 2.35:1 frame (at least 90 px), the caption sits in the lower bar
            letterTop = UIFactory.Img(rt, null, Color.black).rectTransform;
            UIFactory.Place(letterTop, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(8000, 120));
            letterBottom = UIFactory.Img(rt, null, Color.black).rectTransform;
            UIFactory.Place(letterBottom, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(8000, 190));
            place = UIFactory.Label(rt, "", 16, Theme.Accent, TextAnchor.MiddleLeft);
            UIFactory.Place(place.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80, -60), new Vector2(900, 26));
            caption = UIFactory.Label(rt, "", 28, Theme.Text, TextAnchor.UpperCenter, FontStyle.Normal);
            caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            caption.lineSpacing = 1.15f;
            UIFactory.Place(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 34), new Vector2(1300, 120));
            skipLabel = UIFactory.Label(rt, "", 18, Theme.TextDim, TextAnchor.MiddleRight);
            UIFactory.Place(skipLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80, -60), new Vector2(300, 40));
            skipLabel.raycastTarget = true;
            MenuHotspot.Add(skipLabel, () => skipHover = 1f, () => skipAll = true);

            // sequencing: Timeline director with its own (pausable-independent) audio sources
            director = gameObject.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            director.extrapolationMode = DirectorWrapMode.None;
            musicSource = gameObject.AddComponent<AudioSource>();
            sfxSource = gameObject.AddComponent<AudioSource>();
            foreach (var s in new[] { musicSource, sfxSource })
            {
                s.playOnAwake = false;
                s.ignoreListenerPause = true;
                s.spatialBlend = 0f;
            }
            gameObject.SetActive(false);
        }

        Texture2D T(string name) => name != null && tex.TryGetValue(name, out var t) ? t : null;

        Material LitMaterial(string normal, string emission)
        {
            var m = new Material(db.uiLitMaterial);
            if (T(normal) != null) m.SetTexture("_NormalMap", T(normal));
            if (T(emission) != null) m.SetTexture("_Emission", T(emission));
            return m;
        }

        RectTransform NewLayer(string name, float depth, bool space = true)
        {
            var rt = UIFactory.Stretch(UIFactory.Rect(name, stage));
            layers.Add(new Layer { rt = rt, depth = depth, space = space });
            return rt;
        }

        RawImage Raw(Transform parent, string texture, Material mat, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(texture ?? "Raw", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<RawImage>();
            r.texture = T(texture);
            if (mat != null) r.material = mat;
            r.raycastTarget = false;
            UIFactory.Place(r.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            return r;
        }

        static Texture2D VerticalGradient()
        {
            var t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            {
                float k = y / 63f;   // dark at the top, clear below
                t.SetPixel(0, y, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.25f) / 0.75f))));
            }
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ playback
        public IEnumerator Play()
        {
            var timeline = db.storyTimeline as TimelineAsset;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            skipAll = false;
            currentShot = -1;
            skipLabel.text = UIFactory.Spaced(Loc.T("SKIP")) + "  ›";
            group.alpha = 1f;
            cut.color = Color.black;
            var gm = GameManager.I;
            gm.Audio.StopMusic(0.8f);
            float vol = SaveSystem.Settings.music / 10f * 0.9f;
            musicSource.volume = vol;
            sfxSource.volume = SaveSystem.Settings.sfx / 10f * 0.85f;
            if (timeline == null)
            {
                Debug.LogWarning("[Starfall] Story timeline missing – cinematic skipped");
                gameObject.SetActive(false);
                yield break;
            }
            director.playableAsset = timeline;
            shotClips.Clear();
            foreach (var track in timeline.GetOutputTracks())
                if (track is CinematicShotTrack) foreach (var c in track.GetClips()) shotClips.Add(c);
            shotClips.Sort((a, b) => a.start.CompareTo(b.start));
            foreach (var track in timeline.GetOutputTracks())
            {
                if (track is CinematicShotTrack) director.SetGenericBinding(track, this);
                else if (track is AudioTrack) director.SetGenericBinding(track, track.name == "Music" ? musicSource : sfxSource);
            }
            director.time = 0;
            director.Play();
            RenderAt(0.0);   // the first frame is composed before anything is shown
            double end = timeline.duration;
            if (shotClips.Count == 0)
            {
                // a broken timeline must be visible, not a silent black screen
                Debug.LogError("[Starfall] Story timeline has no shot clips – check " + timeline.name);
                skipAll = true;
            }
            Debug.Log("[Starfall] story cinematic: " + shotClips.Count + " shots, " + end.ToString("F1") + " s");
            while (!skipAll && director.state == PlayState.Playing && director.time < end - 0.02)
            {
                var kb = Keyboard.current;
                var gp = Gamepad.current;
                if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (gp != null && (gp.buttonEast.wasPressedThisFrame || gp.startButton.wasPressedThisFrame))) skipAll = true;
                skipHover = Mathf.MoveTowards(skipHover, 0f, Time.unscaledDeltaTime * 2f);
                skipLabel.color = Color.Lerp(Theme.TextDim, Theme.Text, skipHover);
                RenderAt(director.time);
                yield return null;
            }
            if (skipAll)
            {
                // a quick, clean exit: picture to black, then stop everything that sounds
                for (float a = cut.color.a; a < 1f; a += Time.unscaledDeltaTime * 4f)
                {
                    cut.color = new Color(0f, 0f, 0f, a);
                    musicSource.volume = vol * (1f - a);
                    yield return null;
                }
            }
            director.Stop();
            musicSource.Stop();
            sfxSource.Stop();
            Shot = -1;
            currentShot = -1;
            cut.color = Color.black;
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime * 3f) { group.alpha = a; yield return null; }
            group.alpha = 0f;
            gameObject.SetActive(false);
        }

        void Update()
        {
            // letterbox follows the aspect ratio: a 2.35:1 picture, never thinner than 90 px per bar
            var size = ((RectTransform)transform).rect.size;
            float bar = Mathf.Max(90f, (size.y - size.x / 2.35f) * 0.5f);
            letterTop.sizeDelta = new Vector2(8000, bar);
            letterBottom.sizeDelta = new Vector2(8000, Mathf.Max(bar, 170f));
        }

        readonly List<TimelineClip> shotClips = new List<TimelineClip>();

        /// <summary>Renders whichever shot clip covers this timeline time.</summary>
        void RenderAt(double time)
        {
            for (int i = shotClips.Count - 1; i >= 0; i--)
            {
                var c = shotClips[i];
                if (time < c.start) continue;
                if (c.asset is CinematicShotAsset s) RenderShot(s, (float)System.Math.Min(time - c.start, c.duration), (float)c.duration);
                return;
            }
        }

        // ------------------------------------------------------------------ shot rendering
        public void RenderShot(CinematicShotAsset s, float t, float dur)
        {
            int idx = (int)s.shot;
            if (idx != currentShot) EnterShot(s);
            dt = Mathf.Clamp(t - lastT, 0f, 0.1f);
            lastT = t;
            float k = dur > 0f ? Mathf.Clamp01(t / dur) : 0f;
            cam = Vector3.LerpUnclamped(s.cameraFrom, s.cameraTo, s.cameraCurve.Evaluate(k));
            trauma = Mathf.MoveTowards(trauma, 0f, dt * 1.4f);
            ApplyCamera(t);

            float fadeIn = s.fadeIn > 0f ? 1f - Mathf.SmoothStep(0f, 1f, t / s.fadeIn) : 0f;
            float fadeOut = s.fadeOut > 0f ? Mathf.SmoothStep(0f, 1f, (t - (dur - s.fadeOut)) / s.fadeOut) : 0f;
            if (!skipAll) cut.color = new Color(0f, 0f, 0f, Mathf.Max(fadeIn, fadeOut));
            int chars = Mathf.Clamp((int)((t - s.captionDelay) * 34f), 0, captionText.Length);
            caption.text = captionText.Substring(0, chars);
            caption.color = Theme.A(Theme.Text, 1f - fadeOut);

            flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, Mathf.MoveTowards(flash.color.a, 0f, dt * 1.8f));
            foreach (var b in beams)
            {
                b.life -= dt;
                b.img.color = new Color(1f, 0.45f, 0.42f, Mathf.Clamp01(b.life * 4f) * 0.9f);
            }
            foreach (var bl in blasts) bl.color = new Color(bl.color.r, bl.color.g, bl.color.b, Mathf.MoveTowards(bl.color.a, 0f, dt * 1.4f));
            DriftDust(t);

            foreach (var a in allShips) a.touched = false;
            if (t <= 0.0001f || justCut) { lastShipPos.Clear(); camValid = false; justCut = false; }
            switch (s.shot)
            {
                case StoryShot.Establish: Establish(t, k); break;
                case StoryShot.Reveal: Reveal(t, k); break;
                case StoryShot.Impact: Impact(t, k); break;
                case StoryShot.Exodus: Exodus(t, k); break;
                case StoryShot.Haven: Haven(t, k); break;
                case StoryShot.Threat: Threat(t, k); break;
                default: Squadron(t, k); break;
            }
            foreach (var a in allShips) if (!a.touched) a.Hide();
            SortShips();
            if (AutoTest.Requested) CheckContinuity(s.shot, t);
        }

        // ---- test-only continuity check: logs ships or camera that move further in one frame than they plausibly can
        readonly Dictionary<ShipActor, Vector2> lastShipPos = new Dictionary<ShipActor, Vector2>();
        bool justCut;
        Vector3 lastCam;
        bool camValid;
        public static int ContinuityErrors { get; private set; }

        void CheckContinuity(StoryShot shot, float t)
        {
            float frame = Mathf.Max(dt, 1f / 240f);
            if (camValid && (new Vector2(cam.x - lastCam.x, cam.y - lastCam.y).magnitude > 400f * frame + 25f || Mathf.Abs(cam.z - lastCam.z) > 0.02f))
            {
                ContinuityErrors++;
                Debug.Log("[CINE] camera jump in " + shot + " at " + t.ToString("F2") + ": " + lastCam + " -> " + cam);
            }
            lastCam = cam;
            camValid = true;
            for (int i = 0; i < allShips.Count; i++)
            {
                var a = allShips[i];
                if (!a.Visible) { lastShipPos.Remove(a); continue; }
                if (lastShipPos.TryGetValue(a, out var prev))
                {
                    float d = (a.ScreenPos - prev).magnitude;
                    if (d > 2600f * frame + 40f)
                    {
                        ContinuityErrors++;
                        Debug.Log("[CINE] ship jump in " + shot + " at " + t.ToString("F2") + ": " + a.cls.GetHashCode() + " moved " + d.ToString("F0") + " px");
                    }
                }
                lastShipPos[a] = a.ScreenPos;
            }
        }

        void EnterShot(CinematicShotAsset s)
        {
            currentShot = (int)s.shot;
            Shot = currentShot;
            lastT = 0f;
            fired.Clear();
            captionText = string.IsNullOrEmpty(s.caption) ? "" : Loc.T(s.caption);
            place.text = string.IsNullOrEmpty(s.place) ? "" : UIFactory.Spaced(Loc.T(s.place));
            caption.text = "";
            title.text = titleSub.text = "";
            var shot = s.shot;
            bool space = shot <= StoryShot.Exodus || shot == StoryShot.Haven;
            Show(nebulaA, space);
            Show(nebulaB, space);
            Show(sun, shot <= StoryShot.Exodus || shot == StoryShot.Haven);
            Show(sunStreak, shot <= StoryShot.Impact);
            Show(earth, shot <= StoryShot.Impact);
            Show(vesta, shot == StoryShot.Exodus || shot == StoryShot.Haven);
            Show(colony, shot >= StoryShot.Haven);
            Show(domeGlow, shot >= StoryShot.Haven);
            Show(mothership, shot == StoryShot.Reveal || shot == StoryShot.Impact || shot == StoryShot.Threat);
            foreach (var r in rocks) Show(r, shot == StoryShot.Exodus || shot == StoryShot.Haven);
            foreach (var r in fgRocks) Show(r, shot == StoryShot.Exodus);
            bool dockShot = shot == StoryShot.Exodus || shot == StoryShot.Haven || shot == StoryShot.Threat;
            Show(dock, dockShot);
            Show(dockGlowA, dockShot);
            Show(dockGlowB, dockShot);
            Show(dockGlowC, dockShot);
            foreach (var part in dockParts) Show(part, false);
            for (int i = 0; i < 3; i++) bayFlash[i] = 0f;
            // reveal and impact continue the same space, HAVEN continues the exodus – ships carry over;
            // everything else is a real cut and starts clean
            bool continuous = shot == StoryShot.Reveal || shot == StoryShot.Impact || shot == StoryShot.Haven;
            if (!continuous) { foreach (var a in allShips) a.Hide(); justCut = true; }
            dolly = 1f;
            dollyShips = false;
            keyLight = shot >= StoryShot.Haven ? new Vector2(0f, -1f) : new Vector2(-0.88f, 0.3f);
            foreach (var b in beams) b.life = 0f;
            foreach (var bl in blasts) bl.color = Color.clear;
            redTint.color = new Color(0.55f, 0.04f, 0.05f, 0f);
            shadow.color = new Color(0f, 0f, 0f, 0f);
            colony.color = Color.white;
        }

        void ApplyCamera(float t)
        {
            float m = Mathf.Max(0.2f, MenuKit.Motion);
            Vector2 shake = new Vector2(Mathf.PerlinNoise(t * 11f, 3.1f) - 0.5f, Mathf.PerlinNoise(7.7f, t * 11f) - 0.5f) * (trauma * trauma * 46f * m);
            foreach (var l in layers)
            {
                float p = 1f / l.depth;
                Vector2 c = new Vector2(cam.x, cam.y) * m + shake;
                camEff = c;
                l.rt.anchoredPosition = -c * p * (l.depth < 1f ? 1f : 1f);
                // the HAVEN dolly moves the camera through space only – the city plate is not part of that move
                float z = l.space ? cam.z * dolly : cam.z;
                l.rt.localScale = Vector3.one * (1f + (z - 1f) * p);
            }
        }

        void DriftDust(float t)
        {
            float m = Mathf.Max(0.2f, MenuKit.Motion);
            for (int i = 0; i < dust.Count; i++)
            {
                var p = dust[i].anchoredPosition;
                p += new Vector2(-14f - i % 5 * 5f, Mathf.Sin(t * 0.7f + i) * 4f) * dt * m;
                if (p.x < -2100f) p.x += 4200f;
                dust[i].anchoredPosition = p;
            }
        }

        // ------------------------------------------------------------------ helpers
        static void Show(Graphic g, bool on) { if (g.gameObject.activeSelf != on) g.gameObject.SetActive(on); }
        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        static float EaseOut(float x) => 1f - Mathf.Pow(1f - Mathf.Clamp01(x), 3f);
        static float EaseIn(float x) => Mathf.Pow(Mathf.Clamp01(x), 2.4f);

        /// <summary>True once when local time crosses <paramref name="at"/> (cue id must be unique per shot).</summary>
        bool Cue(int id, float t, float at)
        {
            if (t < at || fired.Contains(id)) return false;
            fired.Add(id);
            return true;
        }

        // ---- 2.5D projection: a point at depth z moves with the camera by 1/z and is zoomed like a layer at z
        /// <summary>Extra camera travel towards Vesta in the HAVEN shot (1 = none); applies to space layers and space ships.</summary>
        float dolly = 1f;
        bool dollyShips;
        float ZoomAt(float z) => 1f + ((dollyShips ? cam.z * dolly : cam.z) - 1f) / z;
        Vector2 ScreenOf(Vector2 p, float z) => p * ZoomAt(z) - camEff / z;
        Vector2 ScreenOf(Vector3 w) => ScreenOf(new Vector2(w.x, w.y), w.z);

        /// <summary>Stable per-ship variation in 0..1 (so no two hulls fly the identical manoeuvre).</summary>
        static float H(int i, int salt)
        {
            float v = Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        /// <summary>
        /// Flies a ship along a path with a speed profile. The hull steers for the path tangent a little ahead
        /// (<paramref name="look"/>), so it turns into a curve before the curve – but only as fast as its class allows.
        /// </summary>
        float Run(ShipActor a, FlightPath path, SpeedProfile prof, float t, float t0, float dur, float size, float look,
            bool holdAtEnd = false, float fadeIn = 0f, float fadeOut = 0f, Color? tint = null, float alphaMul = 1f)
        {
            float u = (t - t0) / dur;
            if (u < 0f || (u > 1f && !holdAtEnd)) { a.Hide(); return u; }
            float s = prof.Distance(Mathf.Min(u, 1f));
            Vector3 w = path.At(s);
            a.depth = w.z;
            Vector2 sc = ScreenOf(w);
            Vector2 d = ScreenOf(path.At(Mathf.Min(1f, s + look))) - sc;
            if (d.sqrMagnitude < 4f) d = sc - ScreenOf(path.At(Mathf.Max(0f, s - 0.02f)));
            float want = d.sqrMagnitude > 1f ? Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f : a.Heading;
            float alpha = (fadeIn > 0f ? Smooth(0f, fadeIn, u) : 1f) * (fadeOut > 0f && !holdAtEnd ? 1f - Smooth(1f - fadeOut, 1f, u) : 1f) * alphaMul;
            a.Drive(sc, want, size, alpha, dt, keyLight, ZoomAt(w.z), tint ?? Color.white);
            return u;
        }

        /// <summary>Station keeping: a hull holding position drifts only by a few pixels, steering for a fixed heading.</summary>
        void Hold(ShipActor a, Vector3 w, float heading, float size, float t, float seed, Color? tint = null, float from = -99f, float to = 99f)
        {
            // the drift fades in after arriving and out before leaving, so hand-overs between moves never jump
            float amp = 8f * Smooth(from, from + 1.2f, t) * (1f - Smooth(to - 1.2f, to, t));
            Vector2 drift = new Vector2(Mathf.PerlinNoise(t * 0.35f, seed) - 0.5f, Mathf.PerlinNoise(seed, t * 0.3f) - 0.5f) * amp;
            a.depth = w.z;
            a.Drive(ScreenOf(w) + drift, heading, size, 1f, dt, keyLight, ZoomAt(w.z), tint ?? Color.white);
        }

        /// <summary>Nearer hulls draw over farther ones.</summary>
        void SortShips()
        {
            allShips.Sort((x, y) => y.depth.CompareTo(x.depth));
            int baseIndex = shipRoot.childCount - allShips.Count;
            for (int i = 0; i < allShips.Count; i++) allShips[i].root.SetSiblingIndex(baseIndex + i);
        }

        void FireBeam(Vector2 from, Vector2 to, float width)
        {
            foreach (var b in beams)
            {
                if (b.life > 0f) continue;
                Vector2 d = to - from;
                b.rt.anchoredPosition = from;
                b.rt.sizeDelta = new Vector2(width, d.magnitude);
                b.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
                b.life = 0.4f;
                return;
            }
        }

        void Blast(Vector2 at, float size, Color c, float alpha)
        {
            foreach (var bl in blasts)
            {
                if (bl.color.a > 0.05f) continue;
                bl.rectTransform.anchoredPosition = at;
                bl.rectTransform.sizeDelta = new Vector2(size, size);
                bl.color = new Color(c.r, c.g, c.b, alpha);
                return;
            }
        }

        void SetPlanet(float rot, float burn, float exposure)
        {
            earthMat.SetFloat("_Rotation", rot);
            earthMat.SetFloat("_CloudRotation", rot * 1.35f + 0.11f);
            earthMat.SetFloat("_Burn", burn);
            earthMat.SetFloat("_Exposure", exposure);
            earthMat.SetVector("_LightDir", new Vector4(-0.88f, 0.3f, 0.36f, 0f));   // the sun stands left of frame
        }

        static void SetLight(Material m, Vector3 key, Color keyColor, Vector3 rim, Color rimColor, Color ambient, float angleRad, float emission, float exposure)
        {
            m.SetVector("_LightDir", key);
            m.SetColor("_LightColor", keyColor);
            m.SetVector("_RimDir", rim);
            m.SetColor("_RimColor", rimColor);
            m.SetColor("_Ambient", ambient);
            m.SetFloat("_Angle", angleRad);
            m.SetFloat("_EmissionStrength", emission);
            m.SetFloat("_Exposure", exposure);
        }

        // ------------------------------------------------------------------ S1 · establishing: Earth at peace
        void Establish(float t, float k)
        {
            SetPlanet(0.12f + t * 0.0045f, 0f, Smooth(0f, 2.5f, t) * 0.85f + 0.15f);
            earth.rectTransform.anchoredPosition = new Vector2(260f, -30f);
            earth.rectTransform.sizeDelta = new Vector2(820f, 820f);
            sun.color = new Color(1f, 1f, 1f, 0.9f + 0.05f * Mathf.Sin(t * 0.8f));
            sunStreak.color = new Color(1f, 1f, 1f, 0.09f);
            place.color = Theme.A(Theme.Accent, Smooth(1.0f, 2.0f, t));
            EstablishTraffic(t);
        }

        /// <summary>
        /// Peace time: a freighter leaves orbit below Earth (it is still under way when the carrier arrives) and a
        /// patrol pair overtakes the camera and climbs away over the planet – movement from the first second.
        /// </summary>
        void EstablishTraffic(float t)
        {
            var ark = new FlightPath(new Vector3(1150f, 140f, 2.5f), new Vector3(420f, -330f, 2.15f), new Vector3(-420f, -470f, 1.85f), new Vector3(-1500f, -520f, 1.7f));
            Run(arks[7], ark, Cruise, t, -1.5f, 12.5f, 200f, 0.06f, false, 0f, 0f, new Color(0.95f, 0.97f, 1f));
            for (int i = 0; i < 2; i++)
            {
                var path = new FlightPath(new Vector3(760f + i * 120f, -720f - i * 60f, 0.8f), new Vector3(220f + i * 90f, -230f, 1.3f),
                    new Vector3(-420f + i * 70f, 260f + i * 40f, 2.3f), new Vector3(-1100f + i * 60f, 520f, 3.0f));
                Run(wing[i], path, PatrolProfile, t, 0.35f + i * 0.45f, 6.2f, 165f, 0.05f, false, 0f, 0.1f, new Color(0.9f, 0.95f, 1f));
            }
        }

        static readonly SpeedProfile Cruise = new SpeedProfile(0f, 0f, 1f, 1f);
        static readonly SpeedProfile PatrolProfile = new SpeedProfile(0f, 0f, 1f, 0.75f);

        // ------------------------------------------------------------------ S2 · reveal: the carrier wakes
        // ends well inside a 16:9 frame (left third), clear of the letterbox
        static readonly SpeedProfile CarrierProfile = new SpeedProfile(0f, 0.75f, 1f, 0f);   // coasts in, then a long braking burn
        Vector2 CarrierPos(float t) => Vector2.Lerp(new Vector2(-1400f, 300f), new Vector2(-520f, 150f), CarrierProfile.Distance(t / 6.2f));

        void Reveal(float t, float k)
        {
            SetPlanet(0.12f + (7f + t) * 0.0045f, 0f, 1f);
            sun.color = new Color(1f, 1f, 1f, 0.9f);
            sunStreak.color = new Color(1f, 1f, 1f, 0.08f);
            Vector2 cp = CarrierPos(t);
            mothership.rectTransform.anchoredPosition = cp;
            mothership.rectTransform.sizeDelta = new Vector2(760f, 380f);
            // a carrier this size barely yaws: a slow settle from -14° to -6°
            carrierYaw = Mathf.Lerp(-14f, -6f, Mathf.SmoothStep(0f, 1f, t / 8f));
            mothership.rectTransform.localRotation = Quaternion.Euler(0f, 0f, carrierYaw);
            // a dark silhouette first – then its lights ignite with the first hit (1.6 s) and flare at the second (5.4 s)
            float ignite = Smooth(1.5f, 2.4f, t);
            float flare = Mathf.Exp(-Mathf.Max(0f, t - 5.4f) * 2.5f) * (t > 5.4f ? 1f : 0f);
            SetLight(motherMat, new Vector3(-0.75f, 0.35f, 0.45f), new Color(0.75f, 0.72f, 0.7f), new Vector3(0.6f, -0.3f, -0.4f), new Color(0.5f, 0.15f, 0.25f),
                new Color(0.03f, 0.025f, 0.04f), carrierYaw * Mathf.Deg2Rad, ignite * 0.9f + flare * 1.2f, Mathf.Lerp(0.25f, 1f, Smooth(0f, 3f, t)));
            mothership.color = new Color(1f, 1f, 1f, Smooth(0f, 1.2f, t));
            if (Cue(1, t, 1.6f)) trauma = Mathf.Max(trauma, 0.35f);
            if (Cue(2, t, 5.4f)) trauma = Mathf.Max(trauma, 0.3f);
            // the swarm: three flights of four drop out of the carrier's maw, coast for a moment, turn and burn
            // for their stations around Earth, braking into position (nose flares)
            EstablishTraffic(7f + t);
            Vector3 bay = new Vector3(cp.x + 40f, cp.y - 60f, 2.0f);
            for (int i = 0; i < 12; i++)
            {
                int flight = i / 4, slot = i % 4;
                RaiderLaunchRun(i, bay, t);
            }
        }

        /// <summary>
        /// Raider i's launch from the carrier. The path ends exactly on the station the ship must occupy when it
        /// arrives (stations drift with the orbit from the impact shot on), so the hand-over to patrolling is seamless.
        /// <paramref name="t"/> is reveal-shot time (the impact shot passes 8 + its own time).
        /// </summary>
        float RaiderLaunchT0(int i) => 3.9f + (i / 4) * 0.75f + (i % 4) * 0.16f + H(i, 1) * 0.08f;
        float RaiderLaunchDur(int i) => 3.7f + H(i, 2) * 0.6f - (i / 4) * 0.25f;

        void RaiderLaunchRun(int i, Vector3 bay, float t)
        {
            float t0 = RaiderLaunchT0(i), dur = RaiderLaunchDur(i);
            Run(raiders[i], RaiderLaunchPath(bay, i, Mathf.Max(0f, t0 + dur - 8f)), RaiderLaunch, t, t0, dur, 140f, 0.07f, true, 0.08f);
        }

        static readonly SpeedProfile RaiderLaunch = new SpeedProfile(0.38f, 0.32f, 0.08f, 0f);

        /// <summary>Station of raider i around Earth (flights take neighbouring sectors, each ship its own slot).</summary>
        static Vector3 RaiderStation(int i, float t)
        {
            int flight = i / 4, slot = i % 4;
            // flight 0 takes the upper approach, flight 1 the flank, flight 2 the lower approach – a net around the planet
            float sector = flight == 0 ? 102f : flight == 1 ? 158f : 212f;
            float ang = (sector + slot * 11f + H(i, 3) * 6f) * Mathf.Deg2Rad + t * (0.012f + H(i, 4) * 0.02f);
            float rad = 430f + slot * 22f + H(i, 5) * 70f;
            return new Vector3(260f + Mathf.Cos(ang) * rad, -30f + Mathf.Sin(ang) * rad * 0.82f, 2.2f - 0.16f * flight + H(i, 6) * 0.15f);
        }

        static FlightPath RaiderLaunchPath(Vector3 bay, int i, float arriveAt)
        {
            int flight = i / 4, slot = i % 4;
            // each flight leaves from its own section of the maw and falls clear before it burns
            Vector3 exit = bay + new Vector3((flight - 1) * 110f + (slot - 1.5f) * 34f, 0f, 0f);
            Vector3 drop = exit + new Vector3((slot - 1.5f) * 18f, -100f - slot * 14f - H(i, 7) * 30f, 0f);
            Vector3 station = RaiderStation(i, arriveAt);
            Vector3 mid = Vector3.Lerp(drop, station, 0.5f) + new Vector3(0f, 110f + flight * 55f, -0.25f);
            return new FlightPath(exit, drop, mid, station);
        }

        // ------------------------------------------------------------------ S3 · impact: the fall of Earth
        void Impact(float t, float k)
        {
            float burn = Smooth(3.0f, 7.5f, t);
            SetPlanet(0.12f + (15f + t) * 0.0045f, burn, 1f);
            sun.color = new Color(1f, 1f, 1f, 0.85f);
            sunStreak.color = new Color(1f, 1f, 1f, 0.07f);
            Vector2 cp = CarrierPos(8f) + new Vector2(-t * 4f, t * 1.5f);
            mothership.rectTransform.anchoredPosition = cp;
            mothership.rectTransform.sizeDelta = new Vector2(760f, 380f);
            SetLight(motherMat, new Vector3(-0.75f, 0.35f, 0.45f), new Color(0.75f, 0.72f, 0.7f), new Vector3(0.6f, -0.3f, -0.4f), new Color(0.5f, 0.15f, 0.25f),
                new Color(0.03f, 0.025f, 0.04f), -8f * Mathf.Deg2Rad, 0.9f + burn * 0.3f, 1f);
            const float R = 350f;   // globe radius on its layer
            Vector2 earthC = new Vector2(260f, -30f);
            // strafing runs: each beam belongs to one raider whose run passes closest to the surface at that moment
            float[] beamAt = { 2.8f, 3.4f, 4.1f, 4.9f, 5.8f, 6.6f };
            int[] runner = { 1, 6, 9, 3, 11, 4 };
            var running = new HashSet<int>();
            for (int r = 0; r < beamAt.Length; r++)
            {
                int i = runner[r];
                const float runDur = 3.2f;
                float t0 = beamAt[r] - runDur * 0.42f;
                if (t < t0 || t > t0 + runDur) continue;
                running.Add(i);
                Vector3 st0 = RaiderStation(i, t0), st1 = RaiderStation(i, t0 + runDur);
                float ang = Mathf.Atan2(st0.y - earthC.y, st0.x - earthC.x) - 0.5f;
                Vector3 dive = new Vector3(earthC.x + Mathf.Cos(ang) * R * 0.92f, earthC.y + Mathf.Sin(ang) * R * 0.92f, 2.05f);
                Vector3 pull = new Vector3(earthC.x + Mathf.Cos(ang - 0.6f) * R * 1.25f, earthC.y + Mathf.Sin(ang - 0.6f) * R * 1.3f, 1.95f);
                var path = new FlightPath(st0, dive, pull, st1);
                Run(raiders[i], path, StrafeProfile, t, t0, runDur, 140f, 0.05f, true);
                if (Cue(10 + r, t, beamAt[r]))
                {
                    Vector2 hit = ScreenOf(new Vector2(earthC.x + Mathf.Cos(ang + 0.15f) * R * 0.62f, earthC.y + Mathf.Sin(ang + 0.15f) * R * 0.62f), 2.2f);
                    FireBeam(raiders[i].ScreenPos, hit, 4f);
                    Blast(hit, 150f, new Color(1f, 0.55f, 0.3f), 0.9f);
                }
            }
            // the rest keep station, drifting slowly with the orbit and facing along it;
            // late launchers first finish the approach they began in the reveal
            Vector3 bayNow = new Vector3(CarrierPos(8f).x + 40f, CarrierPos(8f).y - 60f, 2.0f);
            for (int i = 0; i < 12; i++)
            {
                if (running.Contains(i) || (i == 7 || i == 10) && t > 6.2f) continue;
                if (8f + t < RaiderLaunchT0(i) + RaiderLaunchDur(i)) { RaiderLaunchRun(i, bayNow, 8f + t); continue; }
                Vector3 w = RaiderStation(i, t), w2 = RaiderStation(i, t + 0.5f);
                Vector2 dv = ScreenOf(w2) - ScreenOf(w);
                // patrolling the orbit: the motion is the orbit itself, no extra drift (seamless hand-over to the runs)
                a_Patrol(raiders[i], w, Mathf.Atan2(dv.y, dv.x) * Mathf.Rad2Deg - 90f);
            }
            if (Cue(20, t, 3.0f))
            {
                flash.color = new Color(1f, 0.85f, 0.7f, 0.55f);
                trauma = Mathf.Max(trauma, 0.7f);
            }
            // the refugee arks climb out of the burning atmosphere – heavy, long burns, each on its own heading
            float[] launch = { 4.4f, 4.95f, 5.5f, 6.0f, 6.55f, 7.1f };
            Vector3[] lift = { new Vector3(-30f, 210f, 2.15f), new Vector3(-90f, 60f, 2.15f), new Vector3(-60f, -120f, 2.15f), new Vector3(20f, -260f, 2.15f), new Vector3(-10f, 120f, 2.15f), new Vector3(40f, -40f, 2.15f) };
            Vector3[] exit = { new Vector3(-1550f, 420f, 2.4f), new Vector3(-1600f, 140f, 2.0f), new Vector3(-1550f, -160f, 1.8f), new Vector3(-1250f, -760f, 1.25f), new Vector3(-1450f, 640f, 2.8f), new Vector3(-1600f, -420f, 1.6f) };
            for (int i = 0; i < 6; i++)
            {
                Vector3 a0 = lift[i] + new Vector3(earthC.x - R * 0.55f, earthC.y, 0f);
                Vector3 a1 = Vector3.Lerp(a0, exit[i], 0.35f) + new Vector3(0f, (i % 2 == 0 ? 40f : -40f), -0.05f);
                Run(arks[i], new FlightPath(a0, a1, exit[i]), ArkLaunch, t, launch[i], 4.8f + H(i, 9) * 0.7f, 200f, 0.1f, false, 0.14f);
            }
            // two raiders break off to hunt the last arks
            for (int n = 0; n < 2; n++)
            {
                int i = n == 0 ? 7 : 10;
                if (t <= 6.2f) continue;
                Vector3 st = RaiderStation(i, 6.2f + n * 0.35f);
                Vector3 chase = new Vector3(-700f, -150f + n * 120f, 1.7f);
                Vector3 gone = new Vector3(-1650f, -230f + n * 150f, 1.5f);
                Run(raiders[i], new FlightPath(st, st + new Vector3(-60f, 40f, 0f), chase, gone), Pursuit, t, 6.2f + n * 0.35f, 2.6f, 140f, 0.06f, true);
            }
        }

        void a_Patrol(ShipActor a, Vector3 w, float heading)
        {
            a.depth = w.z;
            a.Drive(ScreenOf(w), heading, 140f, 1f, dt, keyLight, ZoomAt(w.z), Color.white);
        }

        static readonly SpeedProfile StrafeProfile = new SpeedProfile(0.3f, 0.35f, 0.1f, 0f);
        static readonly SpeedProfile ArkLaunch = new SpeedProfile(0.7f, 0f, 0f, 1f);
        static readonly SpeedProfile Pursuit = new SpeedProfile(0.22f, 0f, 0f, 1f);

        // ------------------------------------------------------------------ S4 · exodus: through the belt to Vesta
        void Exodus(float t, float k)
        {
            // Vesta approaches: slow at first, then it fills the frame (perspective growth)
            float approach = EaseIn(k) * 0.75f + k * 0.25f;
            float size = Mathf.Lerp(380f, 980f, approach);
            float ang = -6f - t * 1.1f;
            vesta.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(520f, 340f, approach), 50f);
            vesta.rectTransform.sizeDelta = new Vector2(size, size);
            vesta.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang);
            vesta.color = new Color(1f, 1f, 1f, Smooth(0f, 1.2f, t));
            SetLight(vestaMat, new Vector3(-0.78f, 0.45f, 0.42f), new Color(1f, 0.94f, 0.86f), new Vector3(0.7f, -0.25f, -0.35f), new Color(0.12f, 0.18f, 0.3f),
                new Color(0.02f, 0.022f, 0.03f), ang * Mathf.Deg2Rad, 0.55f, 1.05f);
            sun.color = new Color(1f, 1f, 1f, 0.55f);
            UpdateRocks(t, 1f);
            // two dark boulders pass right in front of the lens (with whooshes at 1.8 s / 5.8 s)
            for (int i = 0; i < fgRocks.Count; i++)
            {
                float f = (t - (1.8f + i * 4f)) / 2.2f;
                var r = fgRocks[i];
                r.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(1900f, i == 0 ? -380f : 420f), new Vector2(-1900f, i == 0 ? -240f : 300f), Mathf.Clamp01(f));
                r.rectTransform.localRotation = Quaternion.Euler(0f, 0f, f * 40f * (i == 0 ? 1f : -1f));
                r.color = new Color(1f, 1f, 1f, f > 0f && f < 1f ? 0.95f : 0f);
            }
            PlaceDock(new Vector2(-440f, 40f), 0.9f, 1f);
            for (int i = 0; i < 7; i++) ExodusArk(i, t, 1f);
        }

        void PlaceDock(Vector2 pos, float scale, float alpha)
        {
            dockPos = pos;
            dockScale = scale;
            var size = DockFull * scale;
            dock.rectTransform.anchoredPosition = pos;
            dock.rectTransform.sizeDelta = size;
            dock.color = new Color(0.78f, 0.8f, 0.86f, alpha);
            var glows = new[] { dockGlowA, dockGlowB, dockGlowC };
            for (int i = 0; i < 3; i++)
            {
                bayFlash[i] = Mathf.MoveTowards(bayFlash[i], 0f, dt * 1.2f);
                Vector2 m = BayLocal(i);
                glows[i].rectTransform.anchoredPosition = m;
                glows[i].rectTransform.sizeDelta = Vector2.one * (70f + 90f * bayFlash[i]) * scale;
                glows[i].color = Theme.A(Theme.Accent, (0.12f + 0.75f * bayFlash[i]) * alpha);
            }
        }

        /// <summary>Bay mouth i in the dock layer's coordinates.</summary>
        Vector2 BayLocal(int i)
        {
            var size = DockFull * dockScale;
            return dockPos + new Vector2((BayMouth[i].x - 0.5f) * size.x, (0.5f - BayMouth[i].y) * size.y);
        }

        Vector3 BayWorld(int i, float dx = 0f)
        {
            Vector2 m = BayLocal(i);
            return new Vector3(m.x + dx, m.y, DockDepth);
        }

        void UpdateRocks(float t, float alpha)
        {
            // mid-ground rocks tumble at their own pace
            for (int i = 0; i < rocks.Count; i++)
            {
                var r = rocks[i];
                float rs = 70f + (i * 37) % 90;
                Vector2 p = new Vector2(-900f + i * 330f - t * (18f + i * 6f), 280f - (i * 173) % 560);
                float a = i * 50f + t * (6f + i * 3f) * (i % 2 == 0 ? 1f : -1f);
                r.rectTransform.anchoredPosition = p;
                r.rectTransform.sizeDelta = new Vector2(rs, rs);
                r.rectTransform.localRotation = Quaternion.Euler(0f, 0f, a);
                r.color = new Color(1f, 1f, 1f, Smooth(0f, 1f, t) * alpha);
                SetLight(rockMats[i], new Vector3(-0.78f, 0.45f, 0.42f), new Color(1f, 0.94f, 0.86f), new Vector3(0.7f, -0.25f, -0.35f), new Color(0.12f, 0.18f, 0.3f),
                    new Color(0.02f, 0.022f, 0.03f), a * Mathf.Deg2Rad, 0f, 1f);
            }
        }

        static readonly Vector3[] ExodusStart =
        {
            new Vector3(-1500f, -300f, 1.6f), new Vector3(-1520f, 260f, 1.9f), new Vector3(-1450f, -500f, 1.45f),
            new Vector3(-1600f, 70f, 1.75f), new Vector3(-1560f, -160f, 1.6f), new Vector3(-1650f, 380f, 2.05f),
        };
        /// <summary>
        /// One refugee ark of the exodus: its own lane from the dark into its own bay of the shipyard. Arrivals are
        /// spaced ~0.7 s apart; each ark brakes onto the bay axis, slides into the dark mouth and is gone – the bay flashes.
        /// </summary>
        void ExodusArk(int i, float t, float alphaMul)
        {
            var tint = new Color(0.92f, 0.94f, 1f);
            int bay = i % 3;
            float arrive = i == 6 ? 8.0f : 3.2f + i * 0.72f;
            FlightPath path;
            float dur;
            if (i == 6)
            {
                // a straggler overtakes the camera: huge and close at first, then it shrinks into the depth towards its bay
                path = new FlightPath(new Vector3(-900f, -650f, 0.6f), new Vector3(-460f, -280f, 1.0f), BayWorld(1, -260f) + new Vector3(0f, -40f, -0.15f), BayWorld(1, -110f), BayWorld(1));
                dur = 7.6f;
            }
            else
            {
                Vector3 a = ExodusStart[i];
                Vector3 line = BayWorld(bay, -150f - (i / 3) * 40f);
                Vector3 mid = Vector3.Lerp(a, line, 0.5f) + new Vector3(0f, i % 2 == 0 ? 55f : -55f, 0f);
                path = new FlightPath(a, mid, line, BayWorld(bay));
                dur = 6.2f - (i % 3) * 0.3f + H(i, 18) * 0.4f;
            }
            float u = Run(arks[i], path, DockProfile, t, arrive - dur, dur, 190f, 0.07f, false, 0f, 0.1f, tint, alphaMul);
            if (u >= 0.97f && Cue(60 + i, t, arrive - dur * 0.03f)) bayFlash[bay] = 1f;
        }

        static readonly SpeedProfile DockProfile = new SpeedProfile(0f, 0.5f, 0.85f, 0.05f);
        static readonly SpeedProfile ConvoyProfile = new SpeedProfile(0f, 0.45f, 0.85f, 0.08f);
        static readonly SpeedProfile FlybyProfile = new SpeedProfile(0f, 0.6f, 1f, 0.06f);

        // ------------------------------------------------------------------ S5 · HAVEN: detail push-in, match to the city
        void Haven(float t, float k)
        {
            // close on the basin: keep it centred while the camera pushes in
            float push = EaseIn(Smooth(0f, 3.4f, t));
            float ang = -15.9f - t * 0.6f;
            float blend = Smooth(0f, 1.8f, t);
            // the camera travels towards the basin: near things (ships, boulders) grow fast and leave the frame,
            // the asteroid grows steadily, far stars barely move - a real push-in instead of scaling one picture
            dolly = Mathf.Lerp(1f, 2.6f, push);
            float size = 980f;
            Vector2 basin = new Vector2(0.11f, -0.15f) * size;
            float c = Mathf.Cos(ang * Mathf.Deg2Rad), s = Mathf.Sin(ang * Mathf.Deg2Rad);
            Vector2 rotated = new Vector2(basin.x * c - basin.y * s, basin.x * s + basin.y * c);
            // from the exodus' last pose (centre 340/50) the camera glides onto the basin
            vesta.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(340f, 50f), -rotated, blend);
            vesta.rectTransform.sizeDelta = new Vector2(size, size);
            // what the exodus left in frame stays solid and keeps moving while the camera pushes past it;
            // whatever is still in frame dissolves together with the asteroid into the city (one match dissolve)
            float match = Smooth(2.6f, 3.8f, t);
            UpdateRocks(9f + t, 1f - match);
            // the camera turns onto Vesta: the yard keeps its size and slides out of frame before the push begins
            PlaceDock(new Vector2(Mathf.Lerp(-440f, -1600f, EaseIn(Smooth(0f, 1.8f, t))), 40f), 0.9f, 1f - match);
            dollyShips = true;
            for (int i = 0; i < 7; i++) ExodusArk(i, 9f + t, 1f - match);
            dollyShips = false;
            sun.color = new Color(1f, 1f, 1f, 0.55f * (1f - match));
            vesta.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang);
            vesta.color = new Color(1f, 1f, 1f, 1f - match);
            SetLight(vestaMat, new Vector3(-0.78f, 0.45f, 0.42f), new Color(1f, 0.94f, 0.86f), new Vector3(0.7f, -0.25f, -0.35f), new Color(0.12f, 0.18f, 0.3f),
                new Color(0.02f, 0.022f, 0.03f), ang * Mathf.Deg2Rad, 0.6f + push * 1.4f, 1.05f);
            // the city emerges out of the basin glow
            float lit = match;
            colony.color = new Color(lit, lit, lit, match);
            colony.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.12f, 1.02f, Smooth(2.6f, 9f, t));
            domeGlow.color = Theme.A(Theme.Accent, (0.14f + 0.06f * Mathf.Sin(t * 1.8f)) * match);
            nebulaA.color = new Color(0.75f, 0.85f, 1f, 0.7f * (1f - match));
            nebulaB.color = new Color(1f, 0.7f, 0.95f, 0.4f * (1f - match));
            // the last arks settle into the dome: they come in under way and brake all the way down
            for (int i = 0; i < 4; i++)
            {
                float x0 = -620f + i * 400f + H(i, 12) * 80f;
                float x1 = -380f + i * 230f;
                var path = new FlightPath(new Vector3(x0, 540f, 2.5f), new Vector3(x0 * 0.85f, 160f, 2.1f), new Vector3(x1, DomeY + 70f, 1.85f));
                if (t < 3.0f) continue;   // the exodus arks still own these hulls until they have left the frame
                Run(arks[i], path, SettleProfile, t, 3.4f + i * 0.55f + H(i, 13) * 0.25f, 3.6f, 190f, 0.08f, false, 0.12f, 0.2f, new Color(0.9f, 0.95f, 1f));
            }
            // the title lands on the chime (3.9 s)
            float tt = Smooth(3.9f, 5.0f, t);
            title.text = tt > 0f ? "HAVEN" : "";
            titleSub.text = tt > 0f ? UIFactory.Spaced(Loc.T("THE LAST CITY OF HUMANITY")) : "";
            title.color = Theme.A(Theme.Text, tt * (1f - Smooth(7.6f, 8.6f, t)));
            title.rectTransform.localScale = new Vector3(Mathf.Lerp(1.12f, 1f, tt), 1f, 1f);
            titleSub.color = Theme.A(Theme.Accent2, Smooth(4.6f, 5.4f, t) * (1f - Smooth(7.6f, 8.6f, t)));
        }

        static readonly SpeedProfile SettleProfile = new SpeedProfile(0f, 0.65f, 0.75f, 0f);

        // ------------------------------------------------------------------ S6 · threat: the shadow over HAVEN
        void Threat(float t, float k)
        {
            float dread = Smooth(0.8f, 4.5f, t);
            colony.color = Color.Lerp(new Color(0.85f, 0.9f, 1f), new Color(0.75f, 0.58f, 0.58f), dread);
            colony.rectTransform.localScale = Vector3.one * 1.02f;
            redTint.color = new Color(0.55f, 0.04f, 0.05f, dread * (0.14f + 0.05f * Mathf.Sin(t * 2.2f)));
            // the carrier descends like a building: a long, even braking burn and no rotation at all
            Vector2 mp = new Vector2(Mathf.Sin(t * 0.25f) * 14f, Mathf.Lerp(860f, 250f, CarrierProfile.Distance((t - 0.6f) / 5f)));
            mothership.rectTransform.anchoredPosition = mp;
            mothership.rectTransform.sizeDelta = new Vector2(1100f, 550f);
            mothership.rectTransform.localRotation = Quaternion.identity;
            mothership.color = Color.white;
            float flare = t > 2.2f ? Mathf.Exp(-(t - 2.2f) * 2f) : 0f;
            // lit from below by the city: a cold underglow and a red rim
            SetLight(motherMat, new Vector3(0f, -0.8f, 0.45f), new Color(0.35f, 0.55f, 0.65f), new Vector3(0f, 0.9f, -0.3f), new Color(0.6f, 0.12f, 0.18f),
                new Color(0.02f, 0.015f, 0.025f), 0f, 0.8f + flare * 1.6f, 0.95f);
            shadow.color = new Color(0f, 0f, 0f, 0.55f * Smooth(0.8f, 5.2f, t));
            domeGlow.color = Theme.A(Color.Lerp(Theme.Accent, Theme.Danger, dread), 0.14f + 0.08f * Mathf.Abs(Mathf.Sin(t * 2.4f)));
            if (Cue(30, t, 2.2f)) trauma = Mathf.Max(trauma, 0.3f);
            DestroyDock(t, mp);
            // dives on the dome, impacts synced with the score (4.0, 5.5, 7.0 s)
            float[] hits = { 4.0f, 5.5f, 7.0f };
            float[] hx = { -420f, 300f, -40f };
            Vector3 maw = new Vector3(mp.x, mp.y - 120f, 2.0f);
            // three flights from three directions: the lead hull of each goes in, its wingmen pull out just before
            for (int i = 0; i < 12; i++)
            {
                int f = i / 4, j = i % 4;
                float side = f == 1 ? 1f : -1f;
                Vector3 target = new Vector3(hx[f], DomeY + 10f, 1.8f);
                Vector3 start = f == 1 ? new Vector3(1450f, 330f, 1.6f) : maw + new Vector3(f == 0 ? -70f : 40f, 0f, 0f);
                Vector3 approach = f == 0 ? new Vector3(-760f, 180f, 1.7f) : f == 1 ? new Vector3(760f, 120f, 1.65f) : new Vector3(-20f, 60f, 1.75f);
                Vector3 echelon = new Vector3(-side * j * 70f, j * 55f, j * 0.05f);
                FlightPath path;
                if (j == 0) path = new FlightPath(start, approach, target + new Vector3(side * 60f, 140f, -0.1f), target);
                else
                {
                    Vector3 breakOff = target + new Vector3(-side * (130f + j * 45f), 230f + j * 30f, -0.15f);
                    path = new FlightPath(start + echelon, approach + echelon, breakOff, breakOff + new Vector3(-side * 650f, 420f, -0.1f));
                }
                float dur = 2.6f + H(i, 14) * 0.25f + (j > 0 ? 0.9f : 0f);
                float t0 = hits[f] - (j == 0 ? dur : 2.6f + j * 0.2f);
                Run(raiders[i], path, j == 0 ? SpeedProfile.Dive : PullOut, t, t0, dur, 135f, 0.06f, false, 0.08f, j == 0 ? 0f : 0.12f);
            }
            for (int h = 0; h < 3; h++)
            {
                if (!Cue(40 + h, t, hits[h])) continue;
                Blast(ScreenOf(new Vector2(hx[h], DomeY + 10f), 1.8f), 260f, new Color(1f, 0.55f, 0.35f), 0.95f);
                Blast(ScreenOf(new Vector2(hx[h] + 40f, DomeY + 30f), 1.8f), 140f, new Color(1f, 0.85f, 0.6f), 0.9f);
                flash.color = new Color(1f, 0.55f, 0.4f, 0.16f);
                trauma = Mathf.Max(trauma, 0.45f);
            }
        }

        /// <summary>The shipyard over HAVEN: hit by the carrier's lance (2.6 s), it breaks into three burning pieces (3.0 s).</summary>
        void DestroyDock(float t, Vector2 carrier)
        {
            bool broken = t >= 3.0f;
            PlaceDock(new Vector2(560f, 170f), 0.72f, broken ? 0f : 1f);
            Show(dock, !broken);
            if (Cue(70, t, 2.6f))
            {
                FireBeam(ScreenOf(carrier + new Vector2(60f, -80f), 2.0f), ScreenOf(dockPos, DockDepth), 9f);
                Blast(ScreenOf(dockPos + new Vector2(0f, 20f), DockDepth), 120f, new Color(1f, 0.5f, 0.4f), 0.8f);
            }
            if (Cue(71, t, 3.0f))
            {
                flash.color = new Color(1f, 0.7f, 0.5f, 0.3f);
                trauma = Mathf.Max(trauma, 0.5f);
                Blast(ScreenOf(dockPos, DockDepth), 320f, new Color(1f, 0.6f, 0.3f), 1f);
            }
            if (Cue(72, t, 3.25f)) Blast(ScreenOf(dockPos + new Vector2(0f, 120f), DockDepth), 200f, new Color(1f, 0.75f, 0.45f), 0.9f);
            if (Cue(73, t, 3.6f)) Blast(ScreenOf(dockPos + new Vector2(-10f, -130f), DockDepth), 220f, new Color(1f, 0.55f, 0.3f), 0.9f);
            Vector2[] drift = { new Vector2(-30f, 46f), new Vector2(38f, -6f), new Vector2(-12f, -52f) };
            float[] spin = { 9f, -5f, 13f };
            for (int i = 0; i < 3; i++)
            {
                var part = dockParts[i];
                Show(part, broken && t < 8f);
                if (!broken) continue;
                float e = t - 3.0f;
                part.rectTransform.anchoredPosition = dockPos + drift[i] * e;
                part.rectTransform.sizeDelta = DockFull * dockScale;
                part.rectTransform.localRotation = Quaternion.Euler(0f, 0f, spin[i] * e);
                float burn = Mathf.Clamp01(e / 3f);
                part.color = new Color(1f, Mathf.Lerp(0.8f, 0.45f, burn), Mathf.Lerp(0.75f, 0.35f, burn), 1f - Smooth(2.0f, 4.8f, e));
            }
        }

        static readonly SpeedProfile PullOut = new SpeedProfile(0.3f, 0f, 0.1f, 1f);

        // ------------------------------------------------------------------ S7 · Starfall Squadron: the stand
        void Squadron(float t, float k)
        {
            colony.color = new Color(0.42f, 0.48f, 0.62f, 1f);
            domeGlow.color = Theme.A(Theme.Accent, 0.2f + 0.05f * Mathf.Sin(t * 2f));
            // the lead climbs out of the city and brakes into a hover exactly on the hit (2.0 s);
            // the wing joins from different directions, each braking into its slot; at 7.0 s the formation launches
            Color cool = new Color(0.86f, 0.92f, 1f);
            if (t < 2.0f) Run(hero, new FlightPath(new Vector3(0f, -900f, 1f), new Vector3(0f, -420f, 1f), new Vector3(0f, -110f, 1f)), LeadArrive, t, 0f, 2.0f, 280f, 0.05f, true, 0f, 0f, cool);
            else if (t < 7.0f) Hold(hero, new Vector3(0f, -110f + Climb(t, 2.0f, 7.0f), 1f), 0f, 280f, t, 5f, cool, 2.0f, 7.0f);
            else Run(hero, new FlightPath(new Vector3(0f, -110f + 26f, 1f), new Vector3(0f, 240f, 1.05f), new Vector3(0f, 900f, 1.1f)), SpeedProfile.Launch, t, 7.0f, 1.7f, 280f, 0.05f, true, 0f, 0f, cool);
            Vector3[] slots = { new Vector3(-270f, -205f, 1f), new Vector3(270f, -205f, 1f), new Vector3(-520f, -280f, 1.15f), new Vector3(520f, -280f, 1.15f) };
            Vector3[] entries = { new Vector3(-950f, -900f, 1f), new Vector3(980f, -960f, 1f), new Vector3(-320f, -1050f, 1.4f), new Vector3(360f, -1080f, 1.4f) };
            float[] arrive = { 2.3f, 2.55f, 2.95f, 3.25f };
            for (int i = 0; i < 4; i++)
            {
                var a = wing[i];
                Vector3 slot = slots[i];
                float launchAt = 7.15f + i * 0.13f + H(i, 15) * 0.05f;
                if (t < arrive[i])
                {
                    var path = new FlightPath(entries[i], Vector3.Lerp(entries[i], slot, 0.55f) + new Vector3(-slot.x * 0.25f, 0f, 0f), slot - new Vector3(0f, 150f, 0f), slot);
                    Run(a, path, WingArrive, t, arrive[i] - 2.1f - H(i, 16) * 0.2f, 2.1f + H(i, 16) * 0.2f, 165f, 0.1f, true, 0f, 0f, cool);
                }
                else if (t < launchAt) Hold(a, slot + new Vector3(0f, Climb(t, arrive[i], launchAt), 0f), 0f, 165f, t, 9f + i, cool, arrive[i], launchAt);
                else
                {
                    Vector3 from = slot + new Vector3(0f, 26f, 0f);
                    Run(a, new FlightPath(from, from + new Vector3(0f, 380f, 0.05f), from + new Vector3(slot.x * 0.1f, 1100f, 0.1f)), SpeedProfile.Launch, t, launchAt, 1.6f + H(i, 17) * 0.2f, 165f, 0.05f, true, 0f, 0f, cool);
                }
            }
            if (Cue(50, t, 2.0f))
            {
                flash.color = new Color(0.7f, 0.95f, 1f, 0.22f);
                trauma = Mathf.Max(trauma, 0.4f);
            }
            float tt = Smooth(2.0f, 2.8f, t);
            title.text = tt > 0f ? "STARFALL" : "";
            titleSub.text = tt > 0f ? UIFactory.Spaced(Loc.T("SQUADRON")) : "";
            title.color = Theme.A(Theme.Text, tt);
            title.rectTransform.localScale = new Vector3(Mathf.Lerp(1.15f, 1f, tt), 1f, 1f);
            titleSub.color = Theme.A(Theme.Accent2, Smooth(2.6f, 3.4f, t));
        }

        /// <summary>A slow common climb of the formation while it holds (26 px from arrival to launch).</summary>
        static float Climb(float t, float from, float to) => 26f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        static readonly SpeedProfile LeadArrive = new SpeedProfile(0.3f, 0.45f, 0f, 0f);
        static readonly SpeedProfile WingArrive = new SpeedProfile(0.25f, 0.42f, 0.2f, 0f);
    }
}
