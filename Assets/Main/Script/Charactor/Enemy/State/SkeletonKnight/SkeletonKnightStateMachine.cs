using UnityEngine;

public sealed class SkeletonKnightStateMachine
{
    private readonly SkeletonKnightAI ai;
    private readonly SkeletonKnightMove movement;
    private readonly SkeletonKnightActionController actions;
    private readonly EnemySensor sensor;
    private readonly SkeletonKnightAttackSelector attackSelector;

    private readonly SkeletonKnightExploreState exploreState;
    private readonly SkeletonKnightStrafeState strafeState;
    private readonly SkeletonKnightAttackState attackState;
    private readonly SkeletonKnightDeathState deathState;
    private IEnemyState currentState;
    private bool isDead;

    public float AttackCooldown { get; private set; }
    public float AttackRange => ai.AttackRange;
    public Vector3 EnemyPosition => ai.Position;
    public Vector3 TargetPosition => sensor.TargetPosition;
    public bool HasTarget => !isDead && sensor.HasTarget();
    public bool IsDead => isDead;

    public SkeletonKnightStateMachine(
        SkeletonKnightAI ai,
        SkeletonKnightMove movement,
        SkeletonKnightActionController actions,
        EnemySensor sensor,
        SkeletonKnightAttackSelector attackSelector)
    {
        this.ai = ai;
        this.movement = movement;
        this.actions = actions;
        this.sensor = sensor;
        this.attackSelector = attackSelector;

        exploreState = new SkeletonKnightExploreState(this);
        strafeState = new SkeletonKnightStrafeState(this);
        attackState = new SkeletonKnightAttackState(this);
        deathState = new SkeletonKnightDeathState(this);
    }

    public void Initialize()
    {
        ChangeState(exploreState);
    }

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

        // 死亡状態は終端状態。死亡後の通常状態への遷移を禁止する。
        if (isDead && nextState != deathState)
            return;

        currentState?.Exit();
        currentState = nextState;
        currentState.Enter();
    }

    public void Die()
    {
        if (isDead)
            return;

        isDead = true;
        ChangeState(deathState);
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
    public void PlayAttack(int actionId) => actions.PlayAttack(actionId);
    public void PlayDeath() => actions.PlayDeath();
    public void CancelAttackAnimation() => actions.CancelAttackAndPlayStrafe();
    public void WalkBlend(Vector2 input) => actions.SetMovementAnimation(input);

    /// <summary>指定した水平距離で使用可能な攻撃があるか確認する。</summary>
    public bool CanSelectAttack(float distance)
    {
        return attackSelector != null && attackSelector.HasAvailableAttack(distance);
    }

    /// <summary>現在の対象との水平距離を使って攻撃を選択する。</summary>
    public bool TrySelectAttack(out int actionId)
    {
        actionId = -1;
        Vector3 offset = TargetPosition - EnemyPosition;
        offset.y = 0f;
        return attackSelector != null && attackSelector.TrySelectAttack(offset.magnitude, out actionId);
    }

    public void StartAttackCooldown()
    {
        float min = Mathf.Min(ai.RandomAttackIntervalMin, ai.RandomAttackIntervalMax);
        float max = Mathf.Max(ai.RandomAttackIntervalMin, ai.RandomAttackIntervalMax);
        AttackCooldown = Random.Range(min, max);
    }

    /// <summary>攻撃中の状態だけがアニメーション終了通知を受け取る。</summary>
    public void OnAttackAnimationEnded()
    {
        if (!isDead && currentState == attackState)
            attackState.OnAnimationEnded();
    }
}
