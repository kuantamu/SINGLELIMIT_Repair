/// <summary>
/// 敵AIの基礎クラス
/// </summary>
public abstract class EnemyAIBase : EnemyFeatureBase
{
    /// <summary>
    /// AIの更新処理
    /// </summary>
    public abstract void Tick(float deltaTime);
}
