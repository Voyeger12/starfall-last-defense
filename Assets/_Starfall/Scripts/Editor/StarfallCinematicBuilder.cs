using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;

namespace Starfall.EditorTools
{
    /// <summary>
    /// Sets up the story cinematic: import settings of Art/Cinematic, the two UI shaders' materials and the
    /// Timeline asset (shot track + music + SFX). The Timeline is only (re)generated when <see cref="Version"/>
    /// changes, so edits made in the Timeline window survive normal rebuilds.
    /// </summary>
    public static class StarfallCinematicBuilder
    {
        const string Root = "Assets/_Starfall";
        const string TimelinePath = Root + "/Cinematics/StoryTimeline.playable";
        /// <summary>Bump to regenerate the timeline from the defaults below (discards manual edits).</summary>
        public const int Version = 4;

        public static void ConfigureTexture(TextureImporter imp, string name)
        {
            bool normal = name.EndsWith("_n");
            bool equirect = name.StartsWith("earth_");
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = !normal;
            imp.alphaIsTransparency = !normal;
            imp.mipmapEnabled = true;
            imp.wrapModeU = equirect ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.wrapModeV = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 4;
            imp.maxTextureSize = 2048;
            imp.textureCompression = normal ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
        }

        public static void Build(GameDatabase db)
        {
            db.uiPlanetMaterial = Mat("CinePlanet", "Starfall/UIPlanet");
            db.uiLitMaterial = Mat("CineLit", "Starfall/UILit");
            db.cinematicTextures = AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art/Cinematic" })
                .Select(g => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g))).Where(t => t != null).ToArray();

            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath);
            if (timeline == null || db.storyTimelineVersion != Version)
            {
                if (timeline != null) AssetDatabase.DeleteAsset(TimelinePath);
                Directory.CreateDirectory(Path.GetDirectoryName(TimelinePath));
                timeline = ScriptableObject.CreateInstance<TimelineAsset>();
                AssetDatabase.CreateAsset(timeline, TimelinePath);
                Populate(timeline);
                db.storyTimelineVersion = Version;
            }
            db.storyTimeline = timeline;
        }

        static Material Mat(string name, string shader)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var sh = Shader.Find(shader);
            if (sh == null) Debug.LogError("[Starfall] Shader missing: " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            else m.shader = sh;
            EditorUtility.SetDirty(m);
            return m;
        }

        static AudioClip Clip(string sub, string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{sub}/{name}.wav");

        /// <summary>The shot list (see docs/CINEMATIC.md) – times in seconds, camera = (x, y, zoom).</summary>
        static void Populate(TimelineAsset tl)
        {
            var shots = tl.CreateTrack<CinematicShotTrack>(null, "Shots");
            void Shot(StoryShot s, double start, double dur, string caption, string place, Vector3 camFrom, Vector3 camTo, float captionDelay, float fadeIn, float fadeOut, AnimationCurve curve = null)
            {
                var c = shots.CreateClip<CinematicShotAsset>();
                c.start = start;
                c.duration = dur;
                c.displayName = s.ToString();
                var a = (CinematicShotAsset)c.asset;
                a.shot = s;
                a.caption = caption;
                a.place = place;
                a.cameraFrom = camFrom;
                a.cameraTo = camTo;
                a.captionDelay = captionDelay;
                a.fadeIn = fadeIn;
                a.fadeOut = fadeOut;
                if (curve != null) a.cameraCurve = curve;
                EditorUtility.SetDirty(a);
            }
            var slowStart = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(1f, 1f, 1.6f, 1.6f));
            Shot(StoryShot.Establish, 0, 7, "", "SOL SYSTEM  ·  EARTH ORBIT", new Vector3(-140f, 40f, 1f), new Vector3(0f, 0f, 1.07f), 0f, 0.8f, 0f);
            Shot(StoryShot.Reveal, 7, 8, "2291. The Kryth arrived without warning.", "SOL SYSTEM  ·  EARTH ORBIT", new Vector3(0f, 0f, 1.07f), new Vector3(-380f, 70f, 1.12f), 0.8f, 0f, 0f, slowStart);
            Shot(StoryShot.Impact, 15, 9, "In forty days they burned Earth, Mars and every colony in between. Humanity lost its home.", "SOL SYSTEM  ·  EARTH",
                new Vector3(-380f, 70f, 1.12f), new Vector3(170f, -20f, 1.26f), 0.6f, 0f, 0.6f);   // picks up where the reveal ended
            Shot(StoryShot.Exodus, 24, 9, "The last refugee ships fled into the asteroid belt and hid inside Vesta.", "ASTEROID BELT  ·  VESTA",
                new Vector3(-380f, -30f, 1f), new Vector3(160f, 20f, 1.1f), 0.8f, 0.7f, 0f);
            Shot(StoryShot.Haven, 33, 9, "There, in Sector 7, we built HAVEN – the last city of humanity. Two million survivors live beneath the AEGIS dome.", "SECTOR 7  ·  HAVEN",
                new Vector3(160f, 20f, 1.1f), new Vector3(60f, 0f, 1.06f), 4.0f, 0f, 0.5f);   // continues the exodus camera
            Shot(StoryShot.Threat, 42, 8, "Now the Kryth have found us. Their fleets are already descending on the dome.", "SECTOR 7  ·  HAVEN",
                new Vector3(0f, -20f, 1.02f), new Vector3(0f, 30f, 1.08f), 1.0f, 0.3f, 0.35f);
            Shot(StoryShot.Squadron, 50, 10, "You fly with STARFALL SQUADRON, the last interceptor wing of HAVEN. Hold the dome. Protect the city. If HAVEN falls, humanity falls with it.", "STARFALL SQUADRON",
                new Vector3(0f, -40f, 1.06f), new Vector3(0f, 10f, 1.0f), 2.4f, 0.3f, 1.4f);

            var music = tl.CreateTrack<AudioTrack>(null, "Music");
            var score = Clip("Music", "music_story");
            if (score != null)
            {
                var mc = music.CreateClip(score);
                mc.start = 0;
                mc.duration = 60.0;
                mc.displayName = "Score";
            }
            var sfx = tl.CreateTrack<AudioTrack>(null, "SFX");
            void Sfx(string name, double at)
            {
                var c = Clip("SFX", name);
                if (c == null) { Debug.LogWarning("[Starfall] missing " + name); return; }
                var tc = sfx.CreateClip(c);
                tc.start = at;
                tc.displayName = name;
            }
            Sfx("story_whoosh", 11.0);            // the swarm launches
            foreach (var t in new[] { 17.8, 18.4, 19.1, 19.9, 20.8, 21.6 }) Sfx("story_beam", t);
            Sfx("story_rumble", 18.0);            // the first strike
            Sfx("story_whoosh", 25.6);            // boulders pass the lens
            Sfx("story_whoosh", 29.6);
            Sfx("story_rumble", 42.8);            // the shadow arrives
            Sfx("story_beam", 44.6);              // the carrier fires on the shipyard
            Sfx("story_boom", 45.0);              // … and it breaks apart
            Sfx("story_boom", 46.0);
            Sfx("story_boom", 47.5);
            Sfx("story_boom", 49.0);
            Sfx("story_engine", 50.3);            // Starfall launches
            Sfx("story_whoosh", 51.6);
            EditorUtility.SetDirty(tl);
            AssetDatabase.SaveAssets();
        }
    }
}
