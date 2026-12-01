using System.Collections.Generic;
using UnityEngine;

namespace TimelineActionSystem.Animation
{
    public enum AnimationBlendTreeType
    {
        Simple1D,
        SimpleDirectional2D,
        FreeformDirectional2D,
        FreeformCartesian2D,
        Direct
    }

    [CreateAssetMenu(
        fileName = "NewAnimationBlendTree",
        menuName = "Timeline Action/Animation Blend Tree")]
    public sealed class AnimationBlendTree : ScriptableObject
    {
        [SerializeField] private AnimationBlendTreeType blendType =
            AnimationBlendTreeType.Simple1D;
        [SerializeField] private string parameterX = "Speed";
        [SerializeField] private string parameterY = "Direction";
        [SerializeField] private List<AnimationBlendTreeNode> children =
            new List<AnimationBlendTreeNode>();

        public AnimationBlendTreeType BlendType => blendType;
        public string ParameterX => parameterX;
        public string ParameterY => parameterY;
        public IReadOnlyList<AnimationBlendTreeNode> Children => children;

        private void OnValidate()
        {
            if (children == null) children = new List<AnimationBlendTreeNode>();
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] == null) continue;
                children[i].threshold = Mathf.Max(-1f, children[i].threshold);
            }
        }
    }
}
