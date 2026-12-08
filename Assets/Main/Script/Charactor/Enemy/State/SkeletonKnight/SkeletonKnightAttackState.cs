/// <summary>攻撃を選択・再生し、終了通知を待つ状態。</summary>
public sealed class SkeletonKnightAttackState : IEnemyState
{
    private readonly SkeletonKnightStateMachine machine;
    private bool animationEnded;

    public SkeletonKnightAttackState(SkeletonKnightStateMachine machine)
    {
        this.machine = machine;
    }

    public void Enter()
    {
        animationEnded = false;
        machine.Stop();

        // 攻撃状態に入ったタイミングで、Selectorから今回の攻撃を1つ選ぶ。
        if (!machine.TrySelectAttack(out int actionId))
        {
            // 距離条件に合う攻撃が未登録の場合、毎フレーム再選択し続けないよう待機時間を設定する。
            machine.StartAttackCooldown();
            machine.EnterStrafeState();
            return;
        }

        machine.PlayAttack(actionId);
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

    public void OnAnimationEnded()
    {
        animationEnded = true;
    }

    public void Exit()
    {
        machine.Stop();
        machine.CancelAttackAnimation();
    }
}
