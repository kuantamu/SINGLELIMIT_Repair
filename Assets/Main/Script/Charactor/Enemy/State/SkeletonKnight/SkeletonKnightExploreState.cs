using UnityEngine;

// / <summary>
// / 発見してないなら待機状態になる。
// / 待機中は対象を探す。
// / 発見したらStrafeStateへ遷移する。
// / </summary>
public class SkeletonKnightExploreState : IEnemyState
{
    private readonly SkeletonKnightStateMachine machine;

    public SkeletonKnightExploreState(SkeletonKnightStateMachine machine) => this.machine = machine;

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
