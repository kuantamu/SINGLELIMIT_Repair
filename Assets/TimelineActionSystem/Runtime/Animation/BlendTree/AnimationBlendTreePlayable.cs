using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TimelineActionSystem.Animation
{
    /// <summary>
    /// AnimationBlendTreeアセットをPlayableGraph上に構築し、
    /// パラメータ値に応じて子Playableのウェイトを更新するランタイムクラス。
    /// </summary>
    public sealed class AnimationBlendTreePlayable
    {
        private sealed class NodeRuntime
        {
            public AnimationBlendTreeNode Data;
            public AnimationClipPlayable ClipPlayable;
            public AnimationBlendTreePlayable ChildTree;
            public Playable Playable;
        }

        private readonly PlayableGraph graph;
        private readonly AnimationBlendTree tree;
        private readonly AnimationParameterController parameters;
        private readonly List<NodeRuntime> nodes = new List<NodeRuntime>();
        private AnimationMixerPlayable mixer;

        public Playable RootPlayable => mixer;
        public bool IsValid => mixer.IsValid();
        public AnimationBlendTree Source => tree;

        public AnimationBlendTreePlayable(
            PlayableGraph graph,
            AnimationBlendTree tree,
            AnimationParameterController parameters)
        {
            this.graph = graph;
            this.tree = tree;
            this.parameters = parameters;

            if (!graph.IsValid() || tree == null || parameters == null)
            {
                Debug.LogError("AnimationBlendTreePlayableの初期化に失敗しました。");
                return;
            }

            Build();
        }

        private void Build()
        {
            int count = tree.Children == null ? 0 : tree.Children.Count;
            mixer = AnimationMixerPlayable.Create(graph, Mathf.Max(1, count));

            for (int i = 0; i < count; i++)
            {
                AnimationBlendTreeNode data = tree.Children[i];
                NodeRuntime runtime = new NodeRuntime { Data = data };

                if (data == null || !data.IsValid)
                {
                    nodes.Add(runtime);
                    mixer.SetInputWeight(i, 0f);
                    continue;
                }

                if (data.animationClip != null)
                {
                    runtime.ClipPlayable =
                        AnimationClipPlayable.Create(graph, data.animationClip);
                    runtime.ClipPlayable.SetSpeed(0);
                    runtime.ClipPlayable.SetApplyFootIK(false);
                    runtime.ClipPlayable.SetApplyPlayableIK(false);
                    runtime.Playable = runtime.ClipPlayable;
                }
                else if (data.childBlendTree != null)
                {
                    runtime.ChildTree = new AnimationBlendTreePlayable(
                        graph, data.childBlendTree, parameters);
                    runtime.Playable = runtime.ChildTree.RootPlayable;
                }

                if (runtime.Playable.IsValid())
                    graph.Connect(runtime.Playable, 0, mixer, i);

                nodes.Add(runtime);
                mixer.SetInputWeight(i, 0f);
            }
        }

        /// <summary>
        /// Blend Treeのローカル経過時間を指定して評価する。
        /// </summary>
        public void Evaluate(double localTime)
        {
            if (!IsValid)
            {
                Debug.LogError("BlendTreePlayableが無効です");
                return;
            }

            float[] weights = AnimationBlendTreeEvaluator.Evaluate(tree, parameters);

            //Debug.Log(
            //    $"BlendTree Evaluate: {tree.name}, " +
            //    $"Time: {localTime}, " +
            //    $"Weights: {string.Join(", ", weights)}");

            // 以下は既存処理
            for (int i = 0; i < nodes.Count; i++)
            {
                NodeRuntime node = nodes[i];
                float weight = i < weights.Length ? weights[i] : 0f;
                mixer.SetInputWeight(i, weight);

                if (node.Data == null) continue;

                if (node.ClipPlayable.IsValid())
                {
                    AnimationClip clip = node.Data.animationClip;
                    if (clip == null || clip.length <= 0f) continue;

                    double clipTime = Math.Max(0d, localTime) *
                                      Math.Max(0.01f, node.Data.speed);

                    if (node.Data.loop)
                        clipTime %= clip.length;
                    else
                        clipTime = Math.Min(clipTime, clip.length);
                    node.ClipPlayable.SetTime(clipTime);
                }
                else if (node.ChildTree != null)
                {
                    node.ChildTree.Evaluate(
                        localTime * Math.Max(0.01f, node.Data.speed));
                }
            }
        }

        /// <summary>このツリーと子ツリーが生成したPlayableを破棄する。</summary>
        public void Destroy()
        {
            foreach (var node in nodes)
            {
                if (node.ChildTree != null)
                    node.ChildTree.Destroy();
                else if (node.ClipPlayable.IsValid())
                    node.ClipPlayable.Destroy();
            }
            if (mixer.IsValid()) mixer.Destroy();
        }
    }
}
