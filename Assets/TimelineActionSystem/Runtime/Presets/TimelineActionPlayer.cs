using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using TimelineActionSystem.Animation;

[RequireComponent(typeof(PlayableDirector))]
public sealed class TimelineActionPlayer : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Animator animator;
    [SerializeField] private ActionEventReceiver eventReceiver;
    [SerializeField] private List<TimelineActionPreset> presets = new();

    [Header("初期デフォルト再生")]
    [SerializeField] private string initialDefaultPreset = "";
    [SerializeField] private string initialDefaultAction = "";

    public event Action<string, TimelineActionPreset.Entry> PlaybackStarted;
    public event Action<string, TimelineActionPreset.Entry> PlaybackEnded;

    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    // 各スロットは通常Clip、またはAnimationTrack全体のPlayableを保持する。
    private readonly Playable[] slotRoots = new Playable[2];
    private readonly AnimationClipPlayable[] legacyClips = new AnimationClipPlayable[2];
    private readonly AnimationPlayer[] animationPlayers = new AnimationPlayer[2];

    private PlayableDirector eventDirector;

    private int currentSlot = -1;
    private int targetSlot = -1;
    private bool transitioning;
    private float transitionElapsed;
    private float transitionDuration;

    private TimelineActionPreset defaultPreset;
    private TimelineActionPreset.Entry defaultEntry;

    private TimelineActionPreset activePreset;
    private TimelineActionPreset.Entry activeEntry;
    private bool activeAllowsPlaybackChange = true;
    private bool activeIsDefault;

    private bool playbackChangeAllowed = true;
    private float actionElapsed;
    private float actionDuration;

    private bool eventPlaying;
    private float eventElapsed;
    private float eventSpeed = 1f;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (eventReceiver == null)
            eventReceiver = GetComponent<ActionEventReceiver>();

        eventDirector = GetComponent<PlayableDirector>();
        eventDirector.timeUpdateMode = DirectorUpdateMode.Manual;

        if (animator == null)
        {
            Debug.LogError("Animator が必要です。", this);
            enabled = false;
            return;
        }

        graph = PlayableGraph.Create($"{name}_ActionGraph");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);

        mixer = AnimationMixerPlayable.Create(graph, 2);

        var output = AnimationPlayableOutput.Create(
            graph, "Action Animation", animator);

        output.SetSourcePlayable(mixer);

        mixer.SetInputWeight(0, 0f);
        mixer.SetInputWeight(1, 0f);

        graph.Play();

        if (!string.IsNullOrWhiteSpace(initialDefaultPreset) &&
            !string.IsNullOrWhiteSpace(initialDefaultAction))
        {
            SetDefaultPlayback(
                initialDefaultPreset,
                initialDefaultAction,
                true);
        }
    }

    // --------------------------------------------------
    // 公開 API
    // --------------------------------------------------

    /// <summary>武器などから渡されたPresetを実行時に登録する。</summary>
    public bool RegisterPreset(TimelineActionPreset preset)
    {
        if (preset == null)
        {
            Debug.LogWarning("登録するTimelineActionPresetがnullです。", this);
            return false;
        }

        foreach (TimelineActionPreset registered in presets)
        {
            if (registered == null)
                continue;

            if (registered == preset)
                return true;

            if (string.Equals(registered.PresetName, preset.PresetName, StringComparison.Ordinal))
            {
                Debug.LogError(
                    $"同じPresetName '{preset.PresetName}' の別アセットが既に登録されています。PresetNameは一意にしてください。",
                    this);
                return false;
            }
        }

        presets.Add(preset);
        return true;
    }

    public bool Play(
        string presetName,
        string actionName,
        float speed = -1f,
        float transition = -1f,
        bool allowPlaybackChange = true)
    {
        if (!TryFindEntry(
                presetName, actionName,
                out var preset, out var entry))
            return false;

        float actualSpeed = speed > 0f
            ? speed : entry.defaultSpeed;

        float actualTransition = transition >= 0f
            ? transition : entry.transitionDuration;

        return PlayEntry(
            preset, entry,
            actualSpeed, actualTransition,
            allowPlaybackChange,
            force: false,
            isDefault: false);
    }

    public bool Play(
        string presetName,
        int entryId,
        float speed = -1f,
        float transition = -1f,
        bool allowPlaybackChange = true)
    {
        var preset = FindPreset(presetName);
        if (preset == null)
            return false;

        foreach (var entry in preset.Entries)
        {
            if (entry.id != entryId)
                continue;

            float actualSpeed = speed > 0f
                ? speed : entry.defaultSpeed;

            float actualTransition = transition >= 0f
                ? transition : entry.transitionDuration;

            return PlayEntry(
                preset, entry,
                actualSpeed, actualTransition,
                allowPlaybackChange,
                force: false,
                isDefault: false);
        }

        Debug.LogWarning($"ID が見つかりません: {entryId}", this);
        return false;
    }

    public bool ForcePlay(
        string presetName,
        string actionName,
        float speed = -1f,
        float transition = -1f,
        bool allowPlaybackChange = true)
    {
        if (!TryFindEntry(
                presetName, actionName,
                out var preset, out var entry))
            return false;

        float actualSpeed = speed > 0f
            ? speed : entry.defaultSpeed;

        float actualTransition = transition >= 0f
            ? transition : entry.transitionDuration;

        return PlayEntry(
            preset, entry,
            actualSpeed, actualTransition,
            allowPlaybackChange,
            force: true,
            isDefault: false);
    }

    public bool ForcePlay(
        string presetName,
        int entryId,
        float speed = -1f,
        float transition = -1f,
        bool allowPlaybackChange = true)
    {
        var preset = FindPreset(presetName);
        if (preset == null)
            return false;

        foreach (var entry in preset.Entries)
        {
            if (entry.id != entryId)
                continue;

            float actualSpeed = speed > 0f
                ? speed : entry.defaultSpeed;

            float actualTransition = transition >= 0f
                ? transition : entry.transitionDuration;

            return PlayEntry(
                preset, entry,
                actualSpeed, actualTransition,
                allowPlaybackChange,
                force: true,
                isDefault: false);
        }

        Debug.LogWarning($"ID が見つかりません: {entryId}", this);
        return false;
    }

    public void SetPlaybackChangeAllowed(bool allowed)
    {
        playbackChangeAllowed = allowed;
    }

    public bool SetDefaultPlayback(
        string presetName,
        string actionName,
        bool playImmediately = true)
    {
        if (!TryFindEntry(
                presetName, actionName,
                out var preset, out var entry))
        {
            Debug.LogWarning(
                "デフォルト再生の設定に失敗しました。 " +
                "プリセット名・アクション名を確認してください。",
                this);
            return false;
        }

        defaultPreset = preset;
        defaultEntry = entry;

        initialDefaultPreset = presetName;
        initialDefaultAction = actionName;

        if (playImmediately)
            return PlayDefault();

        return true;
    }

    public bool PlayDefault()
    {
        if (defaultPreset == null || defaultEntry == null)
        {
            Debug.LogWarning("デフォルト再生が設定されていません。", this);
            return false;
        }

        if (activeIsDefault &&
            activePreset == defaultPreset &&
            activeEntry == defaultEntry)
        {
            return true;
        }

        return PlayEntry(
            defaultPreset,
            defaultEntry,
            defaultEntry.defaultSpeed,
            defaultEntry.transitionDuration,
            playbackChangeAllowed = true,
            force: true,
            isDefault: true);
    }

    public void Stop()
    {
        FinishActiveAction();

        if (!graph.IsValid())
            return;

        mixer.SetInputWeight(0, 0f);
        mixer.SetInputWeight(1, 0f);

        ClearSlot(0);
        ClearSlot(1);

        currentSlot = -1;
        targetSlot = -1;
        transitioning = false;
    }

    // --------------------------------------------------
    // 再生処理
    // --------------------------------------------------

    private bool PlayEntry(
        TimelineActionPreset preset,
        TimelineActionPreset.Entry entry,
        float speed,
        float duration,
        bool allowChange,
        bool force,
        bool isDefault)
    {
        if (preset == null || entry == null ||
            (entry.animationClip == null && !HasAnimationTrack(entry.timeline)))
        {
            Debug.LogWarning(
                "再生できません。プリセット、エントリ、AnimationClipまたはAnimationTrackを確認してください。",
                this);
            return false;
        }

        speed = Mathf.Max(0.01f, speed);
        duration = Mathf.Max(0f, duration);

        // 同一プリセット・同一 Timeline の通常再生は無視する。
        // ForcePlay なら同じアクションも再スタートできない。
        if (IsSameAction(preset, entry))
            return false;

        // 現在の再生が変更を許可していない場合は拒否する。
        if (!force &&
            activeEntry != null &&
            (!playbackChangeAllowed ||
             !activeAllowsPlaybackChange))
        {
            return false;
        }

        if (!graph.IsValid())
            return false;

        CollapseTransition();

        // 古いアクションの終了通知とイベントを片付ける。
        FinishActiveAction();

        int nextSlot = currentSlot < 0 ? 0 : 1 - currentSlot;
        ClearSlot(nextSlot);

        TimelineActionSystem.Animation.AnimationTrack animationTrack = FindAnimationTrack(entry.timeline);
        if (animationTrack != null)
        {
            animationPlayers[nextSlot] = new AnimationPlayer(graph, animationTrack);
            if (!animationPlayers[nextSlot].IsValid)
            {
                animationPlayers[nextSlot].Destroy();
                animationPlayers[nextSlot] = null;
                Debug.LogError("AnimationPlayerの構築に失敗しました。", this);
                return false;
            }
            slotRoots[nextSlot] = animationPlayers[nextSlot].RootPlayable;
        }
        else
        {
            legacyClips[nextSlot] = AnimationClipPlayable.Create(graph, entry.animationClip);
            legacyClips[nextSlot].SetSpeed(0); // Updateから手動で時刻を進める
            legacyClips[nextSlot].SetApplyFootIK(false);
            legacyClips[nextSlot].SetApplyPlayableIK(false);
            slotRoots[nextSlot] = legacyClips[nextSlot];
        }

        if (!slotRoots[nextSlot].IsValid() ||
            !graph.Connect(slotRoots[nextSlot], 0, mixer, nextSlot))
        {
            ClearSlot(nextSlot);
            Debug.LogError("アニメーションPlayableの接続に失敗しました。", this);
            return false;
        }

        mixer.SetInputWeight(nextSlot, 0f);

        activePreset = preset;
        activeEntry = entry;
        activeAllowsPlaybackChange = allowChange;
        activeIsDefault = isDefault;

        actionElapsed = 0f;

        double timelineLength = entry.timeline != null ? entry.timeline.duration : 0d;
        float clipLength = entry.animationClip != null ? entry.animationClip.length : 0f;
        float totalLength = Mathf.Max(clipLength, (float)timelineLength);
        actionDuration = entry.loopAnimation
            ? float.PositiveInfinity
            : Mathf.Max(0.01f, totalLength / speed);

        eventSpeed = speed;

        if (currentSlot < 0 || duration <= 0f)
        {
            if (currentSlot >= 0)
                mixer.SetInputWeight(currentSlot, 0f);

            mixer.SetInputWeight(nextSlot, 1f);

            currentSlot = nextSlot;
            targetSlot = -1;
            transitioning = false;
        }
        else
        {
            targetSlot = nextSlot;
            transitionElapsed = 0f;
            transitionDuration = duration;
            transitioning = true;
        }

        if (entry.timeline != null)
            StartEventTimeline(entry.timeline);
        PlaybackStarted?.Invoke(preset.PresetName, entry);
        return true;
    }

    private bool IsSameAction(
        TimelineActionPreset preset,
        TimelineActionPreset.Entry entry)
    {
        if (activePreset != preset || activeEntry == null)
            return false;

        if (entry.timeline != null)
            return activeEntry.timeline == entry.timeline;

        return activeEntry == entry;
    }

    private void CollapseTransition()
    {
        if (!transitioning)
            return;

        int keepSlot =
            mixer.GetInputWeight(targetSlot) >
            mixer.GetInputWeight(currentSlot)
                ? targetSlot
                : currentSlot;

        int discardSlot = 1 - keepSlot;

        mixer.SetInputWeight(keepSlot, 1f);
        mixer.SetInputWeight(discardSlot, 0f);

        currentSlot = keepSlot;
        targetSlot = -1;
        transitioning = false;

        ClearSlot(discardSlot);
    }

    private void FinishActiveAction()
    {
        if (activeEntry == null)
        {
            StopEventTimeline();
            return;
        }

        string endedPresetName = activePreset.PresetName;
        var endedEntry = activeEntry;

        StopEventTimeline();

        activePreset = null;
        activeEntry = null;
        activeAllowsPlaybackChange = true;
        activeIsDefault = false;

        PlaybackEnded?.Invoke(endedPresetName, endedEntry);
    }

    // --------------------------------------------------
    // Timeline イベント再生
    // --------------------------------------------------

    private void StartEventTimeline(TimelineAsset asset)
    {
        StopEventTimeline();

        eventDirector.playableAsset = asset;
        eventDirector.RebuildGraph();

        foreach (var track in asset.GetOutputTracks())
        {
            if (track is ActionEventTrack)
            {
                eventDirector.SetGenericBinding(
                    track, eventReceiver);
            }
        }

        eventElapsed = 0f;
        eventDirector.time = 0d;
        eventDirector.Play();
        eventDirector.Evaluate();

        eventPlaying = true;
    }

    private void StopEventTimeline(bool stopVfx = false)
    {
        if (eventDirector != null)
            eventDirector.Stop();

        eventPlaying = false;
        eventElapsed = 0f;

        if (eventReceiver != null)
        {
            eventReceiver.ResetAllAttackWindows();

            // Timeline の切り替え・終了では VFX を破棄しない。
            // VFX は ActionEventReceiver 側で個別の寿命を管理する。
            if (stopVfx)
                eventReceiver.StopAllVfx();
        }
    }

    private void Update()
    {
        if (!graph.IsValid())
            return;

        float dt = Time.deltaTime;

        if (transitioning)
        {
            transitionElapsed += dt;

            float t = Mathf.Clamp01(
                transitionElapsed / transitionDuration);

            mixer.SetInputWeight(currentSlot, 1f - t);
            mixer.SetInputWeight(targetSlot, t);

            if (t >= 1f)
            {
                mixer.SetInputWeight(currentSlot, 0f);
                currentSlot = targetSlot;
                targetSlot = -1;
                transitioning = false;
            }
        }

        if (activeEntry != null && currentSlot >= 0)
        {
            // 遷移中は新しいアクション(targetSlot)だけを進め、旧アクションの姿勢を保持する。
            int activeSlot = transitioning ? targetSlot : currentSlot;
            if (activeSlot >= 0)
            {
                double localTime = actionElapsed * eventSpeed;

                // ループ再生の場合、Timeline全体の再生時間を先頭に戻す
                if (activeEntry.loopAnimation &&
                    activeEntry.timeline != null &&
                    activeEntry.timeline.duration > 0d)
                {
                    localTime %= activeEntry.timeline.duration;
                }

                if (animationPlayers[activeSlot] != null &&
                    animationPlayers[activeSlot].IsValid)
                {
                    animationPlayers[activeSlot].Evaluate(
                        localTime,
                        dt * eventSpeed);
                }

                if (legacyClips[activeSlot].IsValid())
                {
                    double clipTime = localTime;
                    if (activeEntry.loopAnimation && activeEntry.animationClip != null && activeEntry.animationClip.length > 0f)
                        clipTime %= activeEntry.animationClip.length;
                    else if (activeEntry.animationClip != null)
                        clipTime = Math.Min(clipTime, activeEntry.animationClip.length);
                    legacyClips[activeSlot].SetTime(Math.Max(0d, clipTime));
                }
            }
        }

        if (eventPlaying)
        {
            eventElapsed += dt * eventSpeed;

            double length = eventDirector.playableAsset.duration;
            eventDirector.time = Math.Min(eventElapsed, length);
            eventDirector.Evaluate();

            // イベント Timeline が終了したら自動停止する。
            if (eventElapsed >= length)
                StopEventTimeline(stopVfx: false);
        }

        // 再生時間を更新
        if (activeEntry != null)
        {
            actionElapsed += dt;

            // ループしないアクションだけ終了判定を行う
            if (!activeEntry.loopAnimation &&
                actionElapsed >= actionDuration)
            {
                bool wasDefault = activeIsDefault;

                FinishActiveAction();

                if (!wasDefault)
                    PlayDefault();
            }
        }

        graph.Evaluate(dt);
    }

    // AnimationTrack パラメータ操作 API

    /// <summary>現在再生中（遷移中は遷移先）のAnimationTrackのFloatパラメータを更新します。</summary>
    public bool SetAnimationFloat(string parameterName, float value)
    {
        AnimationPlayer player = GetParameterTargetPlayer();
        return player != null && player.IsValid && player.Parameters.SetFloat(parameterName, value);
    }

    /// <summary>現在再生中（遷移中は遷移先）のAnimationTrackのIntパラメータを更新します。</summary>
    public bool SetAnimationInt(string parameterName, int value)
    {
        AnimationPlayer player = GetParameterTargetPlayer();
        return player != null && player.IsValid && player.Parameters.SetInt(parameterName, value);
    }

    /// <summary>現在再生中（遷移中は遷移先）のAnimationTrackのBoolパラメータを更新します。</summary>
    public bool SetAnimationBool(string parameterName, bool value)
    {
        AnimationPlayer player = GetParameterTargetPlayer();
        return player != null && player.IsValid && player.Parameters.SetBool(parameterName, value);
    }

    /// <summary>現在再生中（遷移中は遷移先）のAnimationTrackのTriggerを発火します。</summary>
    public bool SetAnimationTrigger(string parameterName)
    {
        AnimationPlayer player = GetParameterTargetPlayer();
        return player != null && player.IsValid && player.Parameters.SetTrigger(parameterName);
    }

    /// <summary>現在再生中（遷移中は遷移先）のAnimationTrackのTriggerをリセットします。</summary>
    public bool ResetAnimationTrigger(string parameterName)
    {
        AnimationPlayer player = GetParameterTargetPlayer();
        return player != null && player.IsValid && player.Parameters.ResetTrigger(parameterName);
    }

    /// <summary>パラメータ更新対象のAnimationPlayerを取得します。</summary>
    private AnimationPlayer GetParameterTargetPlayer()
    {
        int slot = transitioning ? targetSlot : currentSlot;
        if (slot < 0 || slot >= animationPlayers.Length)
            return null;
        return animationPlayers[slot];
    }

    // 検索・破棄

    private TimelineActionPreset FindPreset(string presetName)
    {
        foreach (var preset in presets)
        {
            if (preset != null &&
                preset.PresetName == presetName)
                return preset;
        }

        Debug.LogWarning(
            $"プリセットが見つかりません: {presetName}", this);
        return null;
    }

    private bool TryFindEntry(
        string presetName,
        string actionName,
        out TimelineActionPreset preset,
        out TimelineActionPreset.Entry entry)
    {
        preset = FindPreset(presetName);
        entry = null;

        if (preset == null)
            return false;

        foreach (var candidate in preset.Entries)
        {
            if (candidate != null &&
                candidate.actionName == actionName)
            {
                entry = candidate;
                return true;
            }
        }

        Debug.LogWarning(
            $"アクションが見つかりません: {actionName}", this);
        return false;
    }

    private void ClearSlot(int slot)
    {
        if (mixer.IsValid())
        {
            if (mixer.GetInput(slot).IsValid())
                graph.Disconnect(mixer, slot);
            mixer.SetInputWeight(slot, 0f);
        }

        if (animationPlayers[slot] != null)
        {
            animationPlayers[slot].Destroy();
            animationPlayers[slot] = null;
        }
        else if (legacyClips[slot].IsValid())
        {
            legacyClips[slot].Destroy();
        }

        legacyClips[slot] = default;
        slotRoots[slot] = default;
    }

    private static TimelineActionSystem.Animation.AnimationTrack FindAnimationTrack(TimelineAsset asset)
    {
        if (asset == null) return null;
        foreach (var track in asset.GetOutputTracks())
            if (track is TimelineActionSystem.Animation.AnimationTrack animationTrack)
                return animationTrack;
        return null;
    }

    private static bool HasAnimationTrack(TimelineAsset asset) =>
        FindAnimationTrack(asset) != null;

    private void OnDestroy()
    {
        FinishActiveAction();

        if (graph.IsValid())
            graph.Destroy();
    }
}