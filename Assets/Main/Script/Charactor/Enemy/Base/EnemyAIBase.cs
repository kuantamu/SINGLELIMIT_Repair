/// <summary>敵AIの更新入口。判断方法やFSMは派生クラスが定義する。</summary>
public abstract class EnemyAIBase : EnemyFeatureBase
{
    public abstract void Tick(float deltaTime);
}
