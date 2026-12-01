
using UnityEngine.Timeline;

namespace TimelineActionSystem.Animation
{
    /// <summary>
    /// Timeline上に配置されたアニメーションクリップの情報。
    /// 再生処理側が利用するためのデータ。
    /// </summary>
    public sealed class AnimationClipTimelineData
    {
        public AnimationTimelineClip Asset { get; }
        public TimelineClip TimelineClip { get; }

        public int LayerIndex { get; }

        public double Start { get; }
        public double Duration { get; }
        public double End => Start + Duration;

        public double ClipIn { get; }
        public double TimeScale { get; }

        public AnimationClipTimelineData(
            TimelineClip timelineClip,
            AnimationTimelineClip asset)
        {
            TimelineClip = timelineClip;
            Asset = asset;

            LayerIndex = asset.layerIndex;

            Start = timelineClip.start;
            Duration = timelineClip.duration;

            ClipIn = timelineClip.clipIn;
            TimeScale = timelineClip.timeScale;
        }
    }
}
