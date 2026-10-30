using UnityEngine.Timeline;

namespace Starfall
{
    /// <summary>Timeline track holding the story shots (one file per serialized type, as Unity requires).</summary>
    [TrackColor(0.85f, 0.35f, 0.35f)]
    [TrackClipType(typeof(CinematicShotAsset))]
    [TrackBindingType(typeof(StoryIntro))]
    public class CinematicShotTrack : TrackAsset { }
}
