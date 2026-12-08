using UnityEngine;

public enum PlayerActionState
{
    Locomotion,
    Guard,
    Dodge,
    Attack,
    SpecialAttack,
}

/// <summary>入力に応じたPlayerの行動判断、攻撃コンボ、キャンセルを管理する。</summary>
public sealed class PlayerActionController : PlayerActionBase
{
    [Header("References")]
    [SerializeField] private TimelineActionPlayer actionPlayer;

    [Header("Attack Input Buffer")]
    [SerializeField, Min(0f)] private float attackBufferDuration = 0.2f;

    private PlayerMovement playerMove;
    private PlayerWeaponSystem weaponSystem;
    private WeaponActionSet actionSet;
    private TargetingSystem targetingSystem;
    private CharaGroundColDitection charaGround;
    private ActionEventReceiver eventReceiver;

    public PlayerActionState CurrentState { get; private set; } = PlayerActionState.Locomotion;

    private int attackStep;
    private bool comboWindowOpen;
    private string expectedPresetName;
    private int expectedActionId = -1;
    private float attackBufferExpireTime = -1f;
    private bool HasBufferedAttack => attackBufferExpireTime >= Time.time;

    protected override void OnInitialize()
    {
        playerMove = Controller.GetFeature<PlayerMovement>();
        weaponSystem = Controller.GetFeature<PlayerWeaponSystem>();
        actionSet = weaponSystem != null ? weaponSystem.CurrentActionSet : null;

        if (actionPlayer == null)
            actionPlayer = GetComponent<TimelineActionPlayer>();
        if (actionPlayer == null)
            actionPlayer = GetComponentInChildren<TimelineActionPlayer>();

        charaGround = GetComponentInChildren<CharaGroundColDitection>();
        eventReceiver = GetComponentInChildren<ActionEventReceiver>();
        targetingSystem = GetComponentInChildren<TargetingSystem>();

        if (playerMove == null)
            Debug.LogError("PlayerMovementがPlayerControllerに登録されていません。", this);
        if (actionPlayer == null)
            Debug.LogError("TimelineActionPlayerが見つかりません。", this);
        if (charaGround == null)
            Debug.LogError("CharaGroundColDitectionが見つかりません。", this);
        if (actionSet == null)
            Debug.LogError("開始武器またはWeaponActionSetが設定されていません。", this);

        if (actionPlayer != null)
            actionPlayer.PlaybackEnded += OnPlaybackEnded;
        if (eventReceiver != null)
            eventReceiver.ComboWindowChanged += OnComboWindowChanged;
        if (weaponSystem != null)
            weaponSystem.WeaponChanged += OnWeaponChanged;

        PlayLocomotionIdle();
    }

    protected override void OnShutdown()
    {
        if (actionPlayer != null)
            actionPlayer.PlaybackEnded -= OnPlaybackEnded;
        if (eventReceiver != null)
            eventReceiver.ComboWindowChanged -= OnComboWindowChanged;
        if (weaponSystem != null)
            weaponSystem.WeaponChanged -= OnWeaponChanged;
    }

    private void OnWeaponChanged(WeaponActionSet newActionSet)
    {
        actionSet = newActionSet;
        ResetActionState();
        PlayLocomotionIdle();
    }

    private void OnComboWindowChanged(bool open)
    {
        comboWindowOpen = CurrentState == PlayerActionState.Attack && open;
    }

    private void OnPlaybackEnded(string presetName, TimelineActionPreset.Entry entry)
    {
        if (entry == null || presetName != expectedPresetName || entry.id != expectedActionId)
            return;

        if (CurrentState == PlayerActionState.Attack ||
            CurrentState == PlayerActionState.Dodge ||
            CurrentState == PlayerActionState.SpecialAttack)
        {
            ResetActionState();
        }
    }

    /// <summary>PlayerControllerから毎フレーム呼び出す。</summary>
    public void HandleInput(IInputProvider input)
    {
        if (input == null || actionSet == null || playerMove == null || actionPlayer == null)
            return;

        bool grounded = charaGround == null || charaGround.GetGround();
        if (!grounded)
        {
            playerMove.AirMove(input.moveInput);
            return;
        }

        if (CurrentState == PlayerActionState.Attack)
        {
            HandleAttackInput(input);
            return;
        }

        if (CurrentState == PlayerActionState.SpecialAttack || CurrentState == PlayerActionState.Dodge)
            return;

        if (input.SpecialInput && actionSet.SpecialActionId >= 0)
        {
            StartSpecialAttack();
            return;
        }

        if (input.DodgeInput && actionSet.DodgeActionId >= 0)
        {
            StartDodge(input.moveInput);
            return;
        }

        if (input.GuardHold && actionSet.GuardActionId >= 0)
        {
            if (CurrentState != PlayerActionState.Guard)
            {
                CurrentState = PlayerActionState.Guard;
                actionPlayer.Play(actionSet.PresetName, actionSet.GuardActionId);
            }
            return;
        }

        if (CurrentState == PlayerActionState.Guard)
            CurrentState = PlayerActionState.Locomotion;

        if (input.AttackInput)
        {
            StartAttack(1, input.moveInput);
            return;
        }

        if (input.DushInput)
            playerMove.CanDush();

        playerMove.Move(input.moveInput);

        if (input.moveInput.sqrMagnitude > 0.0001f)
            actionPlayer.Play(actionSet.PresetName, actionSet.MoveActionId);
        else
        {
            playerMove.DushEnd();
            actionPlayer.Play(actionSet.PresetName, actionSet.IdleActionId);
        }
    }

    private void HandleAttackInput(IInputProvider input)
    {
        if (targetingSystem == null || targetingSystem.CurrentTarget == null)
            playerMove.MoveStop();

        if (input.AttackInput)
            BufferAttackInput();

        if (!comboWindowOpen)
            return;

        if (input.DodgeInput && actionSet.DodgeActionId >= 0)
        {
            CancelAttack();
            StartDodge(input.moveInput);
            return;
        }

        if (input.GuardHold && actionSet.GuardActionId >= 0)
        {
            CancelAttack();
            CurrentState = PlayerActionState.Guard;
            actionPlayer.ForcePlay(actionSet.PresetName, actionSet.GuardActionId, 1f, 0.15f, true);
            return;
        }

        if (HasBufferedAttack)
        {
            int nextStep = attackStep + 1;
            if (nextStep <= actionSet.AttackActionIds.Count)
            {
                ClearAttackBuffer();
                StartAttack(nextStep, input.moveInput);
            }
        }
    }

    private void StartAttack(int step, Vector3 moveInput)
    {
        int actionId = actionSet != null ? actionSet.GetAttackActionId(step) : -1;
        if (actionId < 0)
            return;

        CurrentState = PlayerActionState.Attack;
        attackStep = step;
        comboWindowOpen = false;
        expectedPresetName = actionSet.PresetName;
        expectedActionId = actionId;

        bool played = actionPlayer.ForcePlay(
            actionSet.PresetName, actionId, 1f, 0.15f, false);
        if (!played)
        {
            ResetActionState();
            return;
        }

        if (targetingSystem != null && targetingSystem.CurrentTarget != null)
            playerMove.LockOnMove(targetingSystem.CurrentTarget.transform, moveInput);
        else
            playerMove.MoveStop();
    }

    private void CancelAttack()
    {
        comboWindowOpen = false;
        attackStep = 0;
        ClearAttackBuffer();
        CurrentState = PlayerActionState.Locomotion;
        expectedActionId = -1;
    }

    private void StartDodge(Vector3 moveInput)
    {
        if (actionSet.DodgeActionId < 0)
            return;

        CurrentState = PlayerActionState.Dodge;
        comboWindowOpen = false;
        expectedPresetName = actionSet.PresetName;
        expectedActionId = actionSet.DodgeActionId;

        if (!actionPlayer.ForcePlay(actionSet.PresetName, actionSet.DodgeActionId, 1f, 0.15f, false))
        {
            ResetActionState();
            return;
        }

        playerMove.StartDodge(moveInput, 0.5f);
    }

    private void StartSpecialAttack()
    {
        if (actionSet.SpecialActionId < 0)
            return;

        CurrentState = PlayerActionState.SpecialAttack;
        comboWindowOpen = false;
        attackStep = 0;
        expectedPresetName = actionSet.PresetName;
        expectedActionId = actionSet.SpecialActionId;

        if (!actionPlayer.ForcePlay(actionSet.PresetName, actionSet.SpecialActionId, 1f, 0.15f, false))
            ResetActionState();
    }

    private void PlayLocomotionIdle()
    {
        if (actionSet != null && actionPlayer != null)
            actionPlayer.Play(actionSet.PresetName, actionSet.IdleActionId);
    }

    private void ResetActionState()
    {
        CurrentState = PlayerActionState.Locomotion;
        comboWindowOpen = false;
        attackStep = 0;
        expectedActionId = -1;
        expectedPresetName = null;
        ClearAttackBuffer();
    }

    private void BufferAttackInput()
    {
        attackBufferExpireTime = Time.time + attackBufferDuration;
    }

    private void ClearAttackBuffer()
    {
        attackBufferExpireTime = -1f;
    }
}
