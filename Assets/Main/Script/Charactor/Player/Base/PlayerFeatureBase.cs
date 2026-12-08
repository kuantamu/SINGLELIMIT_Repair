using UnityEngine;

/// <summary>PlayerController が収集・初期化・終了を管理する機能コンポーネントの共通基底。</summary>
public abstract class PlayerFeatureBase : MonoBehaviour
{
    public PlayerController Controller { get; private set; }
    public bool IsInitialized { get; private set; }

    public void Initialize(PlayerController controller)
    {
        if (controller == null)
        {
            Debug.LogError($"{GetType().Name}: PlayerController が null です。", this);
            return;
        }

        if (IsInitialized)
        {
            if (Controller != controller)
                Debug.LogError($"{GetType().Name}: 別の PlayerController で初期化されています。", this);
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
