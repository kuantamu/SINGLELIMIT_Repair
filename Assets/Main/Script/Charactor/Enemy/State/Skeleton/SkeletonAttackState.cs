/// <summary>攻撃アニメーションの終了通知を待ち、再攻撃までの待機時間を設定する。</summary>
public sealed class SkeletonAttackState : IEnemyState
{
    private readonly SkeletonStateMachine machine;
    private bool animationEnded;

    public SkeletonAttackState(SkeletonStateMachine machine) => this.machine = machine;

    public void Enter()
    {
        animationEnded = false;
        machine.Stop();
        machine.PlayAttack();
    }

    public void Update(float deltaTime)
    {
        if (!machine.HasTarget)
        {
            machine.EnterExploreState();
            return;
        }

        if (!animationEnded)
            return;

        machine.StartAttackCooldown();
        machine.EnterStrafeState();
    }

    public void OnAnimationEnded() => animationEnded = true;

    public void Exit()
    {
        machine.Stop();
        machine.CancelAttackAnimation();
    }
}
