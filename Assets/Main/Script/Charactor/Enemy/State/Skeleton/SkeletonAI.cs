using UnityEngine;

/// <summary>Skeleton固有の行動判断とFSMを所有する。</summary>
public sealed class SkeletonAI : EnemyAIBase
{
    [Header("参照") ]
    [SerializeField] private TargetingSystem targetingSystem;

    [Header("戦闘設定") ]
    [SerializeField, Min(0f)] private float attackRange = 2f;
    [SerializeField, Min(0f)] private float randomAttackIntervalMin = 2f;
    [SerializeField, Min(0f)] private float randomAttackIntervalMax = 10f;

    private SkeletonMove movement;
    private SkeletonActionController actions;
    private EnemySensor sensor;
    private SkeletonStateMachine stateMachine;

    public float AttackRange => attackRange;
    public float RandomAttackIntervalMin => randomAttackIntervalMin;
    public float RandomAttackIntervalMax => randomAttackIntervalMax;
    public Vector3 Position => transform.position;
    public bool HasTarget => sensor != null && sensor.HasTarget();
    public Vector3 TargetPosition => sensor != null ? sensor.TargetPosition : Vector3.zero;

    protected override void OnInitialize()
    {
        movement = Controller.GetFeature<SkeletonMove>();
        actions = Controller.GetFeature<SkeletonActionController>();

        if (targetingSystem == null) targetingSystem = GetComponentInChildren<TargetingSystem>();
        sensor = new EnemySensor(targetingSystem);

        if (movement == null || actions == null || targetingSystem == null)
        {
            Debug.LogError("SkeletonAIにはSkeletonMove、SkeletonActionController、TargetingSystemが必要です。", this);
            enabled = false;
            return;
        }

        stateMachine = new SkeletonStateMachine(this, movement, actions, sensor);
        actions.AttackAnimationEnded += stateMachine.OnAttackAnimationEnded;
        stateMachine.Initialize();
    }

    protected override void OnShutdown()
    {
        if (actions != null && stateMachine != null)
            actions.AttackAnimationEnded -= stateMachine.OnAttackAnimationEnded;
        stateMachine = null;
    }

    public override void Tick(float deltaTime)
    {
        stateMachine?.Tick(deltaTime);
    }
}
