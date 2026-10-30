using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Starfall
{
    /// <summary>The shots of the story cinematic (each one is composed in <see cref="StoryIntro"/>).</summary>
    public enum StoryShot { Establish, Reveal, Impact, Exodus, Haven, Threat, Squadron }

    /// <summary>
    /// One shot on the cinematic Timeline: what is shown, the caption, and the virtual camera move.
    /// Duration and position are the clip's own on the timeline, so editing the Timeline window re-times the film.
    /// Camera values are (x, y, zoom) in reference pixels of the focal plane.
    /// </summary>
    [Serializable]
    public class CinematicShotAsset : PlayableAsset, ITimelineClipAsset
    {
        public StoryShot shot;
        [Tooltip("English caption (Loc key); empty = no caption")]
        [TextArea] public string caption = "";
        [Tooltip("Location line in the upper letterbox bar (Loc key)")]
        public string place = "";
        [Tooltip("Seconds into the shot before the caption starts typing")]
        public float captionDelay = 0.6f;
        public Vector3 cameraFrom = new Vector3(0f, 0f, 1f);
        public Vector3 cameraTo = new Vector3(0f, 0f, 1.05f);
        public AnimationCurve cameraCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Tooltip("Fade from black at the start / to black at the end of the shot (seconds)")]
        public float fadeIn = 0.6f, fadeOut = 0.45f;

        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var p = ScriptPlayable<CinematicShotBehaviour>.Create(graph);
            p.GetBehaviour().shot = this;
            return p;
        }
    }

    /// <summary>
    /// Placeholder behaviour: the shots are rendered by <see cref="StoryIntro"/>, which reads the active clip from
    /// the director's time every frame (robust in builds and independent of binding / evaluation order).
    /// </summary>
    public class CinematicShotBehaviour : PlayableBehaviour
    {
        public CinematicShotAsset shot;
    }
}
