using System;
using TimelineActionSystem.Animation;
using UnityEngine;

/// <summary>Skeleton専用のTimelineアクション登録・再生を担当する。</summary>
public sealed class SkeletonActionController : EnemyActionBase
{
    [Header("Timeline参照") ]
    [SerializeField] private TimelineActionPlayer actionPlayer;
    [SerializeField] private string timelineGroup = "Enemy_1";

    [Header("Action ID") ]
    [SerializeField] private int idleActionId = 0;
    [SerializeField] private int strafeActionId = 1;
    [SerializeField] private int attackActionId = 2;

    private string expectedPresetName;
    private int expectedActionId = -1;

    public event Action AttackAnimationEnded;

    private void Awake()
    {
        // EnemyControllerからの初期化順に依存しないよう、参照だけはAwakeで確定する。
        if (actionPlayer == null) actionPlayer = GetComponent<TimelineActionPlayer>();
    }

    protected override void OnInitialize()
    {
        if (actionPlayer == null)
        {
            Debug.LogError("SkeletonActionControllerにTimelineActionPlayerが必要です。", this);
            return;
        }
        actionPlayer.PlaybackEnded += OnPlaybackEnded;
    }

    protected override void OnShutdown()
    {
        if (actionPlayer != null) actionPlayer.PlaybackEnded -= OnPlaybackEnded;
    }

    public void PlayIdle() => PlayLoop(idleActionId);
    public void PlayStrafe() => PlayLoop(strafeActionId);

    public void PlayAttack()
    {
        if (actionPlayer == null) return;
        expectedPresetName = timelineGroup;
        expectedActionId = attackActionId;
        actionPlayer.ForcePlay(timelineGroup, attackActionId, -1f, -1f, false);
    }

    public void CancelAttackAndPlayStrafe()
    {
        expectedActionId = -1;
        actionPlayer?.ForcePlay(timelineGroup, strafeActionId);
    }

    public void SetMovementAnimation(Vector2 input)
    {
        if (actionPlayer == null) return;
        input = Vector2.ClampMagnitude(input, 1f);
        actionPlayer.SetAnimationFloat("MoveX", input.x);
        actionPlayer.SetAnimationFloat("MoveY", input.y);
    }

    private void PlayLoop(int actionId)
    {
        if (actionPlayer == null) return;
        expectedActionId = -1;
        actionPlayer.Play(timelineGroup, actionId);
    }

    private void OnPlaybackEnded(string presetName, TimelineActionPreset.Entry entry)
    {
        if (presetName != expectedPresetName || entry == null || entry.id != expectedActionId) return;
        expectedActionId = -1;
        AttackAnimationEnded?.Invoke();
    }
}
