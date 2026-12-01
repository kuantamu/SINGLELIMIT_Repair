using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TimelineActionSystem.Animation
{
    /// <summary>AnimationTrackを指定時刻で評価するランタイムプレイヤー。</summary>
    public sealed class AnimationPlayer
    {
        private sealed class ClipRuntime
        {
            public AnimationClipTimelineData Data;
            public AnimationClipPlayable Playable;
            public AnimationBlendTreePlayable BlendTreePlayable;
            public Playable RootPlayable;
            public float AutoBlendIn;
            public float AutoBlendOut;
            public float SpeedMultiplier = 1f;
            public float? WeightOverride;
        }

        private sealed class LayerRuntime
        {
            public AnimationLayerData Data;
            public AnimationMixerPlayable Mixer;
            public readonly List<ClipRuntime> Clips = new();
            public int OriginalIndex;
        }

        private readonly PlayableGraph graph;
        private readonly List<LayerRuntime> layers = new();
        private readonly AnimationParameterController parameters;
        private AnimationLayerMixerPlayable rootPlayable;
        private double duration;
        private double previousTime = double.NaN;

        public Playable RootPlayable => rootPlayable;
        public bool IsValid => rootPlayable.IsValid();
        public double Duration => duration;
        public int ClipCount { get; private set; }
        public AnimationParameterController Parameters => parameters;

        public AnimationPlayer(PlayableGraph graph, AnimationTrack track)
        {
            this.graph = graph;
            parameters = new AnimationParameterController(track?.Parameters);
            if (!graph.IsValid() || track == null)
            {
                Debug.LogError("AnimationPlayerの初期化に失敗しました。");
                return;
            }
            Build(track);
        }

        private void Build(AnimationTrack track)
        {
            var sourceLayers = track.Layers;
            var ordered = new List<int>();
            for (int i = 0; i < sourceLayers.Count; i++) ordered.Add(i);
            ordered.Sort((a, b) =>
            {
                int p = sourceLayers[a].priority.CompareTo(sourceLayers[b].priority);
                return p != 0 ? p : a.CompareTo(b);
            });

            foreach (int index in ordered)
                layers.Add(new LayerRuntime { Data = sourceLayers[index], OriginalIndex = index });

            foreach (var data in track.GetAnimationClipData())
            {
                var layer = layers.Find(x => x.OriginalIndex == data.LayerIndex);
                if (layer == null || (data.Asset.blendTree == null && data.Asset.animationClip == null)) continue;
                layer.Clips.Add(new ClipRuntime { Data = data });
                duration = Math.Max(duration, data.End);
                ClipCount++;
            }

            foreach (var layer in layers)
            {
                layer.Clips.Sort((a, b) => a.Data.Start.CompareTo(b.Data.Start));
                CalculateAutoBlend(layer);
            }
            BuildGraph();
        }

        private static void CalculateAutoBlend(LayerRuntime layer)
        {
            foreach (var current in layer.Clips)
            foreach (var other in layer.Clips)
            {
                if (ReferenceEquals(current, other)) continue;
                if (other.Data.Start < current.Data.Start && other.Data.End > current.Data.Start)
                    current.AutoBlendIn = Mathf.Max(current.AutoBlendIn,
                        (float)(Math.Min(current.Data.End, other.Data.End) - current.Data.Start));
                if (other.Data.Start > current.Data.Start && other.Data.Start < current.Data.End)
                    current.AutoBlendOut = Mathf.Max(current.AutoBlendOut,
                        (float)(current.Data.End - other.Data.Start));
            }
        }

        private void BuildGraph()
        {
            if (layers.Count == 0) return;
            rootPlayable = AnimationLayerMixerPlayable.Create(graph, layers.Count);
            for (int li = 0; li < layers.Count; li++)
            {
                var layer = layers[li];
                layer.Mixer = AnimationMixerPlayable.Create(graph, Mathf.Max(1, layer.Clips.Count));
                for (int i = 0; i < layer.Clips.Count; i++)
                {
                    var c = layer.Clips[i];
                    if (c.Data.Asset.blendTree != null)
                    {
                        c.BlendTreePlayable = new AnimationBlendTreePlayable(
                            graph, c.Data.Asset.blendTree, parameters);
                        c.RootPlayable = c.BlendTreePlayable.RootPlayable;
                    }
                    else
                    {
                        c.Playable = AnimationClipPlayable.Create(graph, c.Data.Asset.animationClip);
                        c.Playable.SetSpeed(0);
                        c.Playable.SetApplyFootIK(false);
                        c.Playable.SetApplyPlayableIK(false);
                        c.RootPlayable = c.Playable;
                    }
                    if (c.RootPlayable.IsValid()) graph.Connect(c.RootPlayable, 0, layer.Mixer, i);
                    layer.Mixer.SetInputWeight(i, 0);
                }
                graph.Connect(layer.Mixer, 0, rootPlayable, li);
                if (li > 0)
                    rootPlayable.SetLayerAdditive((uint)li, layer.Data.blendMode == LayerBlendMode.Additive);
                if (layer.Data.avatarMask != null)
                    rootPlayable.SetLayerMaskFromAvatarMask((uint)li, layer.Data.avatarMask);
                rootPlayable.SetInputWeight(li, layer.Data.weight);
            }
        }

        public void Evaluate(double timelineTime)
        {
            float dt = double.IsNaN(previousTime) ? 0f :
                Mathf.Abs((float)(timelineTime - previousTime));
            Evaluate(timelineTime, dt);
        }

        public void Evaluate(double timelineTime, float deltaTime)
        {
            if (!IsValid) return;
#if UNITY_EDITOR
            // Debug.Log($"[TAS Preview] AnimationPlayer.Evaluate Time={timelineTime:F4}, Delta={deltaTime:F4}, ClipCount={ClipCount}, RootValid={rootPlayable.IsValid()}");
#endif
            parameters.Update(Mathf.Max(0f, deltaTime));
            previousTime = timelineTime;

            foreach (var layer in layers)
            {
                float total = 0f;
                var weights = new float[layer.Clips.Count];
                for (int i = 0; i < layer.Clips.Count; i++)
                {
                    var clipRuntime = layer.Clips[i];
                    weights[i] = EvaluateClip(clipRuntime, timelineTime);
                    if (clipRuntime.BlendTreePlayable != null && timelineTime >= clipRuntime.Data.Start && timelineTime < clipRuntime.Data.End)
                    {
                        double elapsed = timelineTime - clipRuntime.Data.Start;
                        double treeTime = clipRuntime.Data.ClipIn + elapsed * clipRuntime.Data.TimeScale *
                            Mathf.Max(0.01f, clipRuntime.Data.Asset.settings.speed) *
                            Mathf.Max(0.01f, clipRuntime.SpeedMultiplier);
                        clipRuntime.BlendTreePlayable.Evaluate(treeTime);
                    }
                    total += weights[i];
                }
                float normalize = total > 1f ? 1f / total : 1f;
                for (int i = 0; i < weights.Length; i++)
                    layer.Mixer.SetInputWeight(i, Mathf.Clamp01(weights[i] * normalize));

                float layerWeight = layer.Data.weight;
                if (layer.Data.weightMode == LayerWeightMode.Curve && layer.Data.weightCurve != null)
                {
                    float t = duration > 0 ? Mathf.Clamp01((float)(timelineTime / duration)) : 0f;
                    layerWeight *= layer.Data.weightCurve.Evaluate(t);
                }
                int outputIndex = layers.IndexOf(layer);
                rootPlayable.SetInputWeight(outputIndex, Mathf.Clamp01(layerWeight));
            }
        }

        private static float EvaluateClip(ClipRuntime c, double time)
        {
            var d = c.Data;
            var s = d.Asset.settings;
            var anim = d.Asset.animationClip;
            if (time < d.Start || time >= d.End) return 0f;
            if (d.Asset.blendTree != null)
                return EvaluateTimelineWeight(c, time);
            if (anim == null || anim.length <= 0) return 0f;

            double rate =
    d.TimeScale *
    Mathf.Max(0.01f, s.speed) *
    Mathf.Max(0.01f, c.SpeedMultiplier);

            double elapsed = time - d.Start;

            float fps = Mathf.Max(1f, anim.frameRate);

            double rangeStart = 0d;
            double rangeEnd = anim.length;

            // TimelineのClipInを考慮する
            double sourceStart = rangeStart + d.ClipIn;

            // 再生範囲を超えないようにする
            sourceStart = Math.Min(sourceStart, rangeEnd);

            double availableLength = Math.Max(
                0d,
                rangeEnd - sourceStart);

            double raw = sourceStart + elapsed * rate;
            double local;
            float completion = 1f;

            if (availableLength <= 0d)
            {
                local = sourceStart;
            }
            else if (s.endMode == AnimationClipEndMode.Loop)
            {
                local = sourceStart +
                    (raw - sourceStart) % availableLength;
            }
            else
            {
                local = Math.Min(raw, rangeEnd);

                if (s.completionMode == AnimationClipCompletionMode.FadeOut &&
                    s.fadeOutDuration > 0f &&
                    rate > 0)
                {
                    double doneAt =
                        d.Start + availableLength / rate;

                    completion = 1f - Mathf.Clamp01(
                        (float)((time - doneAt) / s.fadeOutDuration));
                }
            }

            c.Playable.SetTime(Math.Max(0d, local));
#if UNITY_EDITOR
            //Debug.Log($"[TAS Preview] ClipEvaluate Timeline={time:F4}, Clip={d.Asset.name}, SourceTime={local:F4}, PlayableValid={c.Playable.IsValid()}");
#endif

            float weight = c.WeightOverride.HasValue ? Mathf.Clamp01(c.WeightOverride.Value) :
                s.weightMode == AnimationClipWeightMode.Manual ? Mathf.Clamp01(s.manualWeight) : 1f;

            float blendIn = s.useCustomTransition ? s.blendInDuration : c.AutoBlendIn;
            float blendOut = s.useCustomTransition ? s.blendOutDuration : c.AutoBlendOut;
            if (blendIn > 0 && elapsed < blendIn)
            {
                float t = Mathf.Clamp01((float)(elapsed / blendIn));
                weight *= Mathf.Clamp01(s.useCustomTransition && s.blendInCurve != null
                    ? s.blendInCurve.Evaluate(t) : t);
            }
            double remaining = d.End - time;
            if (blendOut > 0 && remaining < blendOut)
            {
                float t = Mathf.Clamp01((float)(remaining / blendOut));
                weight *= Mathf.Clamp01(s.useCustomTransition && s.blendOutCurve != null
                    ? s.blendOutCurve.Evaluate(1f - t) : t);
            }

            if (s.weightCurve != null)
            {
                if (s.curveEvaluationMode == AnimationCurveEvaluationMode.WholeClip)
                {
                    float t = d.Duration > 0 ? Mathf.Clamp01((float)(elapsed / d.Duration)) : 0f;
                    weight *= Mathf.Clamp01(s.weightCurve.Evaluate(t));
                }
                else if (blendIn > 0 && elapsed < blendIn)
                    weight *= Mathf.Clamp01(s.weightCurve.Evaluate(Mathf.Clamp01((float)(elapsed / blendIn))));
                else if (blendOut > 0 && remaining < blendOut)
                    weight *= Mathf.Clamp01(s.weightCurve.Evaluate(Mathf.Clamp01(1f - (float)(remaining / blendOut))));
            }
            return Mathf.Clamp01(weight * completion);
        }

        private static float EvaluateTimelineWeight(ClipRuntime c, double time)
        {
            var d = c.Data;
            var s = d.Asset.settings;
            double elapsed = time - d.Start;
            double remaining = d.End - time;
            float weight = c.WeightOverride.HasValue ? Mathf.Clamp01(c.WeightOverride.Value) :
                s.weightMode == AnimationClipWeightMode.Manual ? Mathf.Clamp01(s.manualWeight) : 1f;
            float blendIn = s.useCustomTransition ? s.blendInDuration : c.AutoBlendIn;
            float blendOut = s.useCustomTransition ? s.blendOutDuration : c.AutoBlendOut;
            if (blendIn > 0 && elapsed < blendIn)
            {
                float t = Mathf.Clamp01((float)(elapsed / blendIn));
                weight *= Mathf.Clamp01(s.useCustomTransition && s.blendInCurve != null ? s.blendInCurve.Evaluate(t) : t);
            }
            if (blendOut > 0 && remaining < blendOut)
            {
                float t = Mathf.Clamp01((float)(remaining / blendOut));
                weight *= Mathf.Clamp01(s.useCustomTransition && s.blendOutCurve != null ? s.blendOutCurve.Evaluate(1f - t) : t);
            }
            if (s.weightCurve != null && s.curveEvaluationMode == AnimationCurveEvaluationMode.WholeClip)
            {
                float t = d.Duration > 0 ? Mathf.Clamp01((float)(elapsed / d.Duration)) : 0f;
                weight *= Mathf.Clamp01(s.weightCurve.Evaluate(t));
            }
            return Mathf.Clamp01(weight);
        }

        /// <summary>Track内の有効クリップ順で速度倍率を設定。</summary>
        public bool SetClipSpeed(int clipIndex, float multiplier)
        {
            var c = FindClip(clipIndex);
            if (c == null) return false;
            c.SpeedMultiplier = Mathf.Max(0.01f, multiplier);
            return true;
        }

        /// <summary>クリップのウェイトを実行時に上書き。</summary>
        public bool SetClipWeight(int clipIndex, float weight)
        {
            var c = FindClip(clipIndex);
            if (c == null) return false;
            c.WeightOverride = Mathf.Clamp01(weight);
            return true;
        }

        public bool ClearClipWeightOverride(int clipIndex)
        {
            var c = FindClip(clipIndex);
            if (c == null) return false;
            c.WeightOverride = null;
            return true;
        }

        public bool SetClipEnabled(int clipIndex, bool enabled) =>
            SetClipWeight(clipIndex, enabled ? 1f : 0f);

        private ClipRuntime FindClip(int index)
        {
            if (index < 0) return null;
            int current = 0;
            foreach (var layer in layers)
                foreach (var clip in layer.Clips)
                    if (current++ == index) return clip;
            return null;
        }

        public void ResetPlaybackState(bool resetParameters = true)
        {
            previousTime = double.NaN;
            if (resetParameters) parameters.ResetForPlayback();
        }

        /// <summary>このプレイヤーが生成したPlayableを破棄する。</summary>
        public void Destroy()
        {
            foreach (var layer in layers)
            {
                foreach (var clip in layer.Clips)
                {
                    if (clip.BlendTreePlayable != null)
                        clip.BlendTreePlayable.Destroy();
                    else if (clip.Playable.IsValid())
                        clip.Playable.Destroy();
                }
                if (layer.Mixer.IsValid()) layer.Mixer.Destroy();
            }
            if (rootPlayable.IsValid()) rootPlayable.Destroy();
        }
    }
}
