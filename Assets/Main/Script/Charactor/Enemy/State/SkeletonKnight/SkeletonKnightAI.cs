using UnityEngine;

public sealed class SkeletonKnightAI : EnemyAIBase
{
    [Header("参照")]
    [SerializeField] private TargetingSystem targetingSystem;

    [Header("戦闘設定")]
    [SerializeField, Min(0f)] private float attackRange = 2f;
    [SerializeField, Min(0f)] private float randomAttackIntervalMin = 2f;
    [SerializeField, Min(0f)] private float randomAttackIntervalMax = 10f;

    [Header("攻撃選択")]
    [SerializeField] private SkeletonKnightAttackSelector attackSelector = new SkeletonKnightAttackSelector();

    private SkeletonKnightMove movement;
    private SkeletonKnightActionController actions;
    private EnemySensor sensor;
    private SkeletonKnightStateMachine stateMachine;
    private CharactorStatus characterStatus;
    private bool deathRequested;

    public float AttackRange => attackRange;
    public float RandomAttackIntervalMin => randomAttackIntervalMin;
    public float RandomAttackIntervalMax => randomAttackIntervalMax;
    public Vector3 Position => transform.position;
    public bool HasTarget => sensor != null && sensor.HasTarget();
    public Vector3 TargetPosition => sensor != null ? sensor.TargetPosition : Vector3.zero;
    public bool IsDead => deathRequested || (stateMachine != null && stateMachine.IsDead);

    protected override void OnInitialize()
    {
        movement = Controller.GetFeature<SkeletonKnightMove>();
        actions = Controller.GetFeature<SkeletonKnightActionController>();

        // 同じキャラクターに付いているCharactorStatusを取得する。
        characterStatus = GetComponent<CharactorStatus>();
        if (characterStatus == null)
            characterStatus = GetComponentInParent<CharactorStatus>();
        if (characterStatus == null)
            characterStatus = GetComponentInChildren<CharactorStatus>();

        if (targetingSystem == null)
            targetingSystem = GetComponentInChildren<TargetingSystem>();

        sensor = new EnemySensor(targetingSystem);

        if (movement == null || actions == null || targetingSystem == null || characterStatus == null)
        {
            Debug.LogError("SkeletonKnightAIにはSkeletonKnightMove、SkeletonKnightActionController、TargetingSystem、CharactorStatusが必要です。", this);
            enabled = false;
            return;
        }

        if (attackSelector == null)
            attackSelector = new SkeletonKnightAttackSelector();

        stateMachine = new SkeletonKnightStateMachine(this, movement, actions, sensor, attackSelector);
        actions.AttackAnimationEnded += stateMachine.OnAttackAnimationEnded;
        stateMachine.Initialize();

        // 初期化前に死亡通知を受け取っていた場合も、初期化後に死亡状態へ移行する。
        if (deathRequested)
            stateMachine.Die();
    }

    protected override void OnShutdown()
    {
        if (actions != null && stateMachine != null)
            actions.AttackAnimationEnded -= stateMachine.OnAttackAnimationEnded;

        stateMachine = null;
    }

    /// <summary>HP管理側などから呼び出す死亡処理の入口。</summary>
    public void Die()
    {
        if (deathRequested)
            return;

        deathRequested = true;
        stateMachine?.Die();
    }

    public override void Tick(float deltaTime)
    {
        // ステータス側で死亡状態になったら、死亡ステートへ移行する。
        if (!deathRequested &&
            characterStatus != null &&
            characterStatus.GetStatus().HitState == HitState.Dead)
        {
            Die();
        }

        // 死亡後は通常のAI更新を行わない。
        if (IsDead)
            return;

        stateMachine?.Tick(deltaTime);
    }
}
