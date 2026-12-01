using UnityEngine;

/// <summary>
/// 敵の各機能が共通して持つ基礎クラス
/// </summary>
public abstract class EnemyFeatureBase : MonoBehaviour
{
    public EnemyController Controller { get; private set; }

    private bool initialized;

    /// <summary>
    /// EnemyControllerから初期化される
    /// </summary>
    public void Initialize(EnemyController controller)
    {
        if (initialized)
            return;

        if (controller == null)
        {
            Debug.LogError("EnemyControllerが設定されていません。", this);
            return;
        }

        Controller = controller;
        initialized = true;

        OnInitialize();
    }

    /// <summary>
    /// 派生クラス独自の初期化処理
    /// </summary>
    protected virtual void OnInitialize()
    {
    }

    /// <summary>
    /// 終了時の処理
    /// </summary>
    public virtual void Shutdown()
    {
        initialized = false;
        Controller = null;
    }
}
