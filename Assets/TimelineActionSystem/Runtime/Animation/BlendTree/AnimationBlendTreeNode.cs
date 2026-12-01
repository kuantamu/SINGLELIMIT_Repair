using System;
using UnityEngine;

namespace TimelineActionSystem.Animation
{
    [Serializable]
    public sealed class AnimationBlendTreeNode
    {
        [Tooltip("AnimationClipまたは子AnimationBlendTreeのどちらか一方を設定します。")]
        public AnimationClip animationClip;

        public AnimationBlendTree childBlendTree;

        [Tooltip("1DではThreshold、2Dでは座標Xとして使用します。")]
        public float threshold;

        [Tooltip("2Dブレンドで使用する座標Yです。")]
        public float positionY;

        [Tooltip("Directモードで参照するFloatパラメータ名です。")]
        public string directParameter;

        [Min(0.01f)]
        public float speed = 1f;

        [Tooltip("有効にするとBlend Tree内のAnimationClipをループ再生します。")]
        public bool loop;

        public bool IsValid =>
            (animationClip != null) ^ (childBlendTree != null);
    }
}
