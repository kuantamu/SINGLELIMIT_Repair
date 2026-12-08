/// <summary>対象を探し、発見したら戦闘状態へ移行する。</summary>
public sealed class SkeletonExploreState : IEnemyState
{
    private readonly SkeletonStateMachine machine;

    public SkeletonExploreState(SkeletonStateMachine machine) => this.machine = machine;

    public void Enter()
    {
        machine.ClearTarget();
        machine.Stop();
        machine.PlayIdle();
    }

    public void Update(float deltaTime)
    {
        if (machine.HasTarget)
            machine.EnterStrafeState();
    }

    public void Exit() { }
}
