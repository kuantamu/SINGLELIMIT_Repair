using System;
using System.Collections.Generic;
using UnityEngine;

namespace TimelineActionSystem.Animation
{
    public static class AnimationBlendTreeEvaluator
    {
        public static float[] Evaluate(
            AnimationBlendTree tree,
            AnimationParameterController parameters)
        {
            if (tree == null || parameters == null || tree.Children == null)
                return Array.Empty<float>();

            int count = tree.Children.Count;
            var weights = new float[count];

            switch (tree.BlendType)
            {
                case AnimationBlendTreeType.Simple1D:
                    Evaluate1D(tree, parameters, weights);
                    break;
                case AnimationBlendTreeType.SimpleDirectional2D:
                case AnimationBlendTreeType.FreeformDirectional2D:
                case AnimationBlendTreeType.FreeformCartesian2D:
                    Evaluate2D(tree, parameters, weights);
                    break;
                case AnimationBlendTreeType.Direct:
                    EvaluateDirect(tree, parameters, weights);
                    break;
            }

            Normalize(weights);
            return weights;
        }

        private static void Evaluate1D(AnimationBlendTree tree,
            AnimationParameterController parameters, float[] weights)
        {
            if (!parameters.TryGetFloat(tree.ParameterX, out float value)) return;

            var valid = new List<int>();
            for (int i = 0; i < tree.Children.Count; i++)
                if (tree.Children[i] != null && tree.Children[i].IsValid) valid.Add(i);

            valid.Sort((a, b) => tree.Children[a].threshold.CompareTo(tree.Children[b].threshold));
            if (valid.Count == 0) return;
            if (valid.Count == 1) { weights[valid[0]] = 1f; return; }

            if (value <= tree.Children[valid[0]].threshold) { weights[valid[0]] = 1f; return; }
            int last = valid[valid.Count - 1];
            if (value >= tree.Children[last].threshold) { weights[last] = 1f; return; }

            for (int i = 0; i < valid.Count - 1; i++)
            {
                int a = valid[i], b = valid[i + 1];
                float ta = tree.Children[a].threshold, tb = tree.Children[b].threshold;
                if (value < ta || value > tb) continue;
                float t = Mathf.Approximately(ta, tb) ? 0f : Mathf.InverseLerp(ta, tb, value);
                weights[a] = 1f - t;
                weights[b] = t;
                return;
            }
        }

        private static void Evaluate2D(
    AnimationBlendTree tree,
    AnimationParameterController parameters,
    float[] weights)
        {
            bool hasX = parameters.TryGetFloat(
                tree.ParameterX, out float x);

            bool hasY = parameters.TryGetFloat(
                tree.ParameterY, out float y);

            Debug.Log(
                $"[BlendTree] ParameterX: {tree.ParameterX}, " +
                $"取得成功: {hasX}, 値: {x}");

            Debug.Log(
                $"[BlendTree] ParameterY: {tree.ParameterY}, " +
                $"取得成功: {hasY}, 値: {y}");

            for (int i = 0; i < tree.Children.Count; i++)
            {
                var node = tree.Children[i];

                //Debug.Log(
                //    $"[BlendTree] Node {i}: " +
                //    $"IsNull: {node == null}, " +
                //    $"IsValid: {node != null && node.IsValid}, " +
                //    $"Clip: {node?.animationClip?.name}, " +
                //    $"ChildTree: {node?.childBlendTree?.name}");
            }

            if (!hasX || !hasY)
                return;

            Vector2 input = new Vector2(x, y);
            float total = 0f;
            for (int i = 0; i < tree.Children.Count; i++)
            {
                var node = tree.Children[i];
                if (node == null || !node.IsValid) continue;
                Vector2 p = new Vector2(node.threshold, node.positionY);
                float distance = Vector2.Distance(input, p);
                if (distance <= 0.0001f)
                {
                    Array.Clear(weights, 0, weights.Length);
                    weights[i] = 1f;
                    return;
                }
                weights[i] = 1f / distance;
                total += weights[i];
            }
            if (total > 0f)
                for (int i = 0; i < weights.Length; i++) weights[i] /= total;
        }

        private static void EvaluateDirect(AnimationBlendTree tree,
            AnimationParameterController parameters, float[] weights)
        {
            for (int i = 0; i < tree.Children.Count; i++)
            {
                var node = tree.Children[i];
                if (node == null || !node.IsValid ||
                    string.IsNullOrWhiteSpace(node.directParameter)) continue;
                if (parameters.TryGetFloat(node.directParameter, out float value))
                    weights[i] = Mathf.Max(0f, value);
            }
        }

        private static void Normalize(float[] weights)
        {
            float total = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                weights[i] = Mathf.Max(0f, weights[i]);
                total += weights[i];
            }
            if (total <= 0f) return;
            for (int i = 0; i < weights.Length; i++) weights[i] /= total;
        }
    }
}
