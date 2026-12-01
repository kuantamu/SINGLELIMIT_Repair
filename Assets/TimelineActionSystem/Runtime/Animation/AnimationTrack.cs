using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TimelineActionSystem.Animation
{
    [TrackColor(0.3f, 0.65f, 0.9f)]
    [TrackClipType(typeof(AnimationTimelineClip))]
    [TrackBindingType(typeof(Animator))]
    public sealed class AnimationTrack : TrackAsset
    {
        [Header("アニメーションレイヤー")]
        [SerializeField]
        private List<AnimationLayerData> layers = new()
        {
            new AnimationLayerData { layerName = "Locomotion", priority = 0, blendMode = LayerBlendMode.Override, weight = 1f },
            new AnimationLayerData { layerName = "Action", priority = 10, blendMode = LayerBlendMode.Override, weight = 1f },
            new AnimationLayerData { layerName = "UpperBody", priority = 20, blendMode = LayerBlendMode.Override, weight = 1f }
        };

        [Header("アニメーションパラメータ")]
        [SerializeField]
        private List<AnimationParameterData> parameters = new();

        public IReadOnlyList<AnimationLayerData> Layers => layers;
        public IReadOnlyList<AnimationParameterData> Parameters => parameters;

        // Timelineエディタに、このTrackがAnimator向けの出力を持つことを通知する。
        // これがないと、DirectorのGeneric Bindingがエディタプレビュー用Graphに
        // 正しく登録されず、スクラブ時にAnimatorが評価されない場合がある。
        public override IEnumerable<PlayableBinding> outputs
        {
            get
            {
                yield return AnimationPlayableBinding.Create(name, this);
            }
        }

        public List<AnimationClipTimelineData> GetAnimationClipData()
        {
            var result = new List<AnimationClipTimelineData>();
            foreach (var timelineClip in GetClips())
            {
                if (timelineClip.asset is not AnimationTimelineClip asset)
                    continue;
                if (asset.blendTree == null && asset.animationClip == null)
                    continue;
                if (asset.layerIndex < 0 || asset.layerIndex >= layers.Count)
                {
                    Debug.LogWarning($"クリップ「{timelineClip.displayName}」のレイヤー番号が不正です。", this);
                    continue;
                }
                result.Add(new AnimationClipTimelineData(timelineClip, asset));
            }
            return result;
        }

        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var director = go != null ? go.GetComponent<PlayableDirector>() : null;
            var animator = director != null ? director.GetGenericBinding(this) as Animator : null;
#if UNITY_EDITOR
            // Debug.Log($"[TAS Preview] CreateTrackMixer Track={name}, Owner={(go != null ? go.name : "null")}, Director={(director != null ? director.name : "null")}, Animator={(animator != null ? animator.name : "null")}, GraphValid={graph.IsValid()}, GameTime={Application.isPlaying}", this);
#endif
            if (animator == null)
            {
                Debug.LogWarning($"AnimationTrack「{name}」にAnimatorがバインドされていません。TimelineのTrack BindingにAnimatorを設定してください。", this);
                return ScriptPlayable<AnimationTrackPreviewBehaviour>.Create(graph, inputCount);
            }

            var player = new AnimationPlayer(graph, this);
            if (!player.IsValid)
                return ScriptPlayable<AnimationTrackPreviewBehaviour>.Create(graph, inputCount);

            // Timelineが所有するPlayableGraph内にAnimation出力を追加する。
            // Track mixerのPrepareFrameからTimeline時刻をAnimationPlayerへ渡す。
            var output = AnimationPlayableOutput.Create(graph, $"{name} Animation", animator);
            output.SetSourcePlayable(player.RootPlayable);

            var playable = ScriptPlayable<AnimationTrackPreviewBehaviour>.Create(graph, inputCount);
            playable.GetBehaviour().Initialize(player);

            // IMPORTANT:
            // The AnimationPlayableOutput above evaluates the player's animation graph,
            // but it does not make this ScriptPlayable part of an evaluated output path.
            // In the editor this meant PrepareFrame was never called while scrubbing.
            // Add a ScriptPlayableOutput as a second graph output so Timeline's graph
            // evaluation also traverses the behaviour that forwards the current time.
            var previewOutput = ScriptPlayableOutput.Create(graph, $"{name} Preview Evaluation");
            previewOutput.SetSourcePlayable(playable);

#if UNITY_EDITOR
            // Debug.Log($"[TAS Preview] OutputsCreated Track={name}, OutputCount={graph.GetOutputCount()}, PreviewOutputValid={previewOutput.IsOutputValid()}", this);
#endif
            return playable;
        }
    }

    internal sealed class AnimationTrackPreviewBehaviour : PlayableBehaviour
    {
        private AnimationPlayer player;
#if UNITY_EDITOR
        private double lastLoggedTime = double.NaN;
#endif

        public void Initialize(AnimationPlayer value) => player = value;

#if UNITY_EDITOR
        public override void OnGraphStart(Playable playable)
        {
            // Debug.Log($"[TAS Preview] OnGraphStart BehaviourPlayableValid={playable.IsValid()}, PlayerValid={player != null && player.IsValid}");
        }
#endif

        public override void PrepareFrame(Playable playable, FrameData info)
        {
            if (player == null || !player.IsValid)
                return;

            // Track mixerの時刻はTimeline全体の時刻として評価する。
            double timelineTime = playable.GetTime();
#if UNITY_EDITOR
            if (double.IsNaN(lastLoggedTime) || Math.Abs(timelineTime - lastLoggedTime) > 0.000001d)
            {
                //Debug.Log($"[TAS Preview] PrepareFrame TrackTime={timelineTime:F4}, Delta={info.deltaTime:F4}, EffectivePlayState={info.effectivePlayState}, EvaluationType={info.evaluationType}, PlayerValid={player.IsValid}");
                lastLoggedTime = timelineTime;
            }
#endif
            player.Evaluate(timelineTime, (float)info.deltaTime);
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            player?.Destroy();
            player = null;
        }
    }
}
