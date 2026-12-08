/// <summary>
/// 死亡状態。移動・通常行動を停止し、死亡アクションを再生する。
/// 死亡後は他の状態へ遷移しない。
/// </summary>
public sealed class SkeletonKnightDeathState : IEnemyState
{
    private readonly SkeletonKnightStateMachine machine;

    public SkeletonKnightDeathState(SkeletonKnightStateMachine machine)
    {
        this.machine = machine;
    }

    public void Enter()
    {
        machine.Stop();
        machine.ClearTarget();
        machine.PlayDeath();
    }

    // 死亡状態ではAIによる追加処理を行わない。
    public void Update(float deltaTime) { }

    // 死亡状態は終端状態として扱う。
    public void Exit() { }
}
