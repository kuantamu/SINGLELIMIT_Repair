using UnityEngine;

/// <summary>
/// 攻撃範囲外では接近し、攻撃範囲内では観察と横移動を行う。
/// 主に攻撃可能になるまでの時間稼ぎを行う。
/// </summary>

public class SkeletonKnightStrafeState : IEnemyState
{
    private readonly SkeletonKnightStateMachine machine;
    private float phaseTimer;
    private int strafeDirection = 1;

    private const float DirectionChangeInterval = 3f;
    private const float ObserveDuration = 2f;

    private enum BehaviorPhase { None, Approach, Observe, Lateral }
    private BehaviorPhase currentPhase;

    public SkeletonKnightStrafeState(SkeletonKnightStateMachine machine)
    {
        this.machine = machine;
    }

    public void Enter()
    {
        phaseTimer = 0f;
        SetPhase(BehaviorPhase.Approach);
    }

    public void Update(float deltaTime)
    {
        if (!machine.HasTarget)
        {
            machine.EnterExploreState();
            return;
        }

        Vector3 toTarget = machine.TargetPosition - machine.EnemyPosition;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;
        Vector3 direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector3.zero;

        // 攻撃範囲外なら対象との距離を詰める。
        if (distance > machine.AttackRange)
        {
            SetPhase(BehaviorPhase.Approach);
            machine.Move(direction);
            machine.WalkBlend(machine.GetLocalMovementInput(direction));
            return;
        }

        // クールタイムが終わっていて、現在の距離で使える攻撃がある場合だけ攻撃状態へ移る。
        if (machine.AttackCooldown <= 0f && machine.CanSelectAttack(distance))
        {
            machine.EnterAttackState();
            return;
        }

        // 攻撃待ち中は対象を見ながら観察・横移動する。
        if (currentPhase == BehaviorPhase.Approach)
        {
            phaseTimer = 0f;
            SetPhase(BehaviorPhase.Observe);
        }

        UpdatePhase(deltaTime);

        if (currentPhase == BehaviorPhase.Observe)
        {
            machine.Stop();
            return;
        }

        Vector3 lateral = Vector3.Cross(Vector3.up, direction) * strafeDirection;
        machine.StrafeMove(lateral);
        machine.WalkBlend(machine.GetLocalMovementInput(lateral));
    }

    private void UpdatePhase(float deltaTime)
    {
        phaseTimer += deltaTime;
        float duration = currentPhase == BehaviorPhase.Observe ? ObserveDuration : DirectionChangeInterval;
        if (phaseTimer < duration) return;

        phaseTimer = 0f;
        if (currentPhase == BehaviorPhase.Observe)
            SetPhase(BehaviorPhase.Lateral);
        else
        {
            strafeDirection *= -1;
            SetPhase(BehaviorPhase.Observe);
        }
    }

    private void SetPhase(BehaviorPhase nextPhase)
    {
        if (currentPhase == nextPhase) return;
        currentPhase = nextPhase;

        switch (currentPhase)
        {
            case BehaviorPhase.Approach:
            case BehaviorPhase.Lateral:
                machine.PlayStrafe();
                break;
            case BehaviorPhase.Observe:
                machine.Stop();
                machine.PlayIdle();
                break;
        }
    }

    public void Exit() => machine.Stop();
}
