using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TimelineActionSystem.Animation
{
    public sealed class AnimationTimelineClip : PlayableAsset, ITimelineClipAsset
    {
        [Header("アニメーション")]
        [Tooltip("従来方式。Blend Treeを使わない場合に設定します。")]
        public AnimationClip animationClip;

        [Tooltip("設定すると専用Blend Treeアセットを使用します。animationClipより優先されます。")]
        public AnimationBlendTree blendTree;

        [Header("配置レイヤー")]
        [Min(0)] public int layerIndex = 0;

        [Header("再生設定")]
        public AnimationClipSettings settings = new AnimationClipSettings();

        public override double duration
        {
            get
            {
                if (blendTree != null) return 1.0;
                if (animationClip == null) return 1.0;

                float fps = Mathf.Max(1f, animationClip.frameRate);

                int start = Mathf.Clamp(
                    settings.startFrame,
                    0,
                    Mathf.RoundToInt(animationClip.length * fps));

                int end = Mathf.Clamp(
                    settings.endFrame,
                    start,
                    Mathf.RoundToInt(animationClip.length * fps));

                double clipDuration = (end - start) / fps;

                return clipDuration / Mathf.Max(0.01f, settings.speed);
            }
        }

        private void OnValidate()
        {
            UpdateFrameRange();
        }

        public void UpdateFrameRange()
        {
            if (animationClip == null)
                return;

            float fps = Mathf.Max(1f, animationClip.frameRate);

            int maxFrame = Mathf.Max(
                0,
                Mathf.RoundToInt(animationClip.length * fps));

            settings.startFrame = Mathf.Clamp(
                settings.startFrame,
                0,
                maxFrame);

            if (settings.autoEndFrame)
            {
                settings.endFrame = maxFrame;
            }
            else
            {
                settings.endFrame = Mathf.Clamp(
                    settings.endFrame,
                    settings.startFrame,
                    maxFrame);
            }
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            // 実際の再生PlayableはAnimationPlayerが構築する。
            if (blendTree != null || animationClip == null) return Playable.Null;
            return Playable.Null;
        }

        public ClipCaps clipCaps => ClipCaps.Blending | ClipCaps.ClipIn | ClipCaps.SpeedMultiplier;
    }
}
