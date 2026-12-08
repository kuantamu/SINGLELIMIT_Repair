using UnityEngine;

/// <summary>EnemyController が管理する機能コンポーネントの共通基底。</summary>
public abstract class EnemyFeatureBase : MonoBehaviour
{
    public EnemyController Controller { get; private set; }
    public bool IsInitialized { get; private set; }

    public void Initialize(EnemyController controller)
    {
        if (controller == null)
        {
            Debug.LogError($"{GetType().Name}: EnemyController が null です。", this);
            return;
        }

        if (IsInitialized)
        {
            if (Controller != controller)
                Debug.LogError($"{GetType().Name}: 別の EnemyController で初期化されています。", this);
            return;
        }

        Controller = controller;
        IsInitialized = true;
        OnInitialize();
    }

    protected virtual void OnInitialize() { }

    public void Shutdown()
    {
        if (!IsInitialized) return;
        OnShutdown();
        IsInitialized = false;
        Controller = null;
    }

    protected virtual void OnShutdown() { }
}
