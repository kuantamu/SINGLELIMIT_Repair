using UnityEngine;

/// <summary>状態クラス共通の契約。状態自体はUnityコンポーネントではない。</summary>
public interface IEnemyState
{
    void Enter();
    void Update(float deltaTime);
    void Exit();
}

/// <summary>Skeleton専用の状態遷移と、各機能への橋渡しを行う。</summary>
public sealed class SkeletonStateMachine
{
    private readonly SkeletonAI ai;
    private readonly SkeletonMove movement;
    private readonly SkeletonActionController actions;
    private readonly EnemySensor sensor;

    private readonly SkeletonExploreState exploreState;
    private readonly SkeletonStrafeState strafeState;
    private readonly SkeletonAttackState attackState;
    private IEnemyState currentState;

    public float AttackCooldown { get; private set; }
    public float AttackRange => ai.AttackRange;
    public Vector3 EnemyPosition => ai.Position;
    public Vector3 TargetPosition => sensor.TargetPosition;
    public bool HasTarget => sensor.HasTarget();

    public SkeletonStateMachine(SkeletonAI ai, SkeletonMove movement, SkeletonActionController actions, EnemySensor sensor)
    {
        this.ai = ai;
        this.movement = movement;
        this.actions = actions;
        this.sensor = sensor;
        exploreState = new SkeletonExploreState(this);
        strafeState = new SkeletonStrafeState(this);
        attackState = new SkeletonAttackState(this);
    }

    public void Initialize() => ChangeState(exploreState);

    public void Tick(float deltaTime)
    {
        if (AttackCooldown > 0f)
            AttackCooldown = Mathf.Max(0f, AttackCooldown - deltaTime);

        if (HasTarget)
            movement.LookAt(TargetPosition, deltaTime);

        currentState?.Update(deltaTime);
    }

    private void ChangeState(IEnemyState nextState)
    {
        if (nextState == null || currentState == nextState)
            return;

        currentState?.Exit();
        currentState = nextState;
        currentState.Enter();
    }

    public void EnterExploreState() => ChangeState(exploreState);
    public void EnterStrafeState() => ChangeState(strafeState);
    public void EnterAttackState() => ChangeState(attackState);

    public void ClearTarget() => sensor.ClearTarget();
    public void Move(Vector3 direction) => movement.Move(direction);
    public Vector2 GetLocalMovementInput(Vector3 direction) => movement.GetLocalMovementInput(direction);
    public void StrafeMove(Vector3 direction) => movement.StrafeMove(direction);
    public void Stop() => movement.Stop();
    public void PlayIdle() => actions.PlayIdle();
    public void PlayStrafe() => actions.PlayStrafe();
    public void PlayAttack() => actions.PlayAttack();
    public void CancelAttackAnimation() => actions.CancelAttackAndPlayStrafe();
    public void WalkBlend(Vector2 input) => actions.SetMovementAnimation(input);

    public void StartAttackCooldown()
    {
        float min = Mathf.Min(ai.RandomAttackIntervalMin, ai.RandomAttackIntervalMax);
        float max = Mathf.Max(ai.RandomAttackIntervalMin, ai.RandomAttackIntervalMax);
        AttackCooldown = Random.Range(min, max);
    }

    /// <summary>攻撃中の状態だけがアニメーション終了通知を受け取る。</summary>
    public void OnAttackAnimationEnded()
    {
        if (currentState == attackState)
            attackState.OnAnimationEnded();
    }
}
