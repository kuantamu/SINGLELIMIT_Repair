using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Playerに付属する機能を収集・初期化し、入力から行動機能へ処理を渡す。
/// PlayerFeatureBaseを継承した機能コンポーネントは、このGameObjectに配置する。
/// </summary>
[RequireComponent(typeof(PlayerMovement), typeof(PlayerActionController), typeof(PlayerWeaponSystem))]
public sealed class PlayerController : MonoBehaviour
{
    private readonly List<PlayerFeatureBase> features = new();
    private IInputProvider inputProvider;
    private PlayerActionController actionController;
    private bool initialized;

    public T GetFeature<T>() where T : PlayerFeatureBase
    {
        foreach (PlayerFeatureBase feature in features)
        {
            if (feature is T typedFeature)
                return typedFeature;
        }
        return null;
    }

    private void Awake()
    {
        features.Clear();
        GetComponents(features);

        inputProvider = GetComponent<IInputProvider>();
        actionController = GetFeature<PlayerActionController>();

        if (inputProvider == null)
            Debug.LogError($"{name}: IInputProviderを実装した入力コンポーネントが必要です。", this);
        if (actionController == null)
            Debug.LogError($"{name}: PlayerActionControllerがありません。", this);
    }

    private void Start()
    {
        // 武器・移動・入力などの機能を先に初期化し、行動管理を最後に初期化する。
        foreach (PlayerFeatureBase feature in features)
        {
            if (feature == null || feature is PlayerActionBase)
                continue;
            feature.Initialize(this);
        }

        foreach (PlayerFeatureBase feature in features)
        {
            if (feature is PlayerActionBase)
                feature.Initialize(this);
        }

        initialized = true;
    }

    private void Update()
    {
        if (!initialized || inputProvider == null || actionController == null)
            return;

        // 入力取得をPlayerController側で先に実行し、同フレームの行動判断に反映する。
        if (inputProvider is PlayerInputHandler inputHandler)
            inputHandler.CaptureInput();

        actionController.HandleInput(inputProvider);
    }

    private void OnDestroy()
    {
        // 行動機能のイベント購読を先に解除する。
        for (int i = features.Count - 1; i >= 0; i--)
        {
            if (features[i] is PlayerActionBase)
                features[i]?.Shutdown();
        }

        for (int i = features.Count - 1; i >= 0; i--)
        {
            if (features[i] != null && features[i] is not PlayerActionBase)
                features[i].Shutdown();
        }

        initialized = false;
    }
}
