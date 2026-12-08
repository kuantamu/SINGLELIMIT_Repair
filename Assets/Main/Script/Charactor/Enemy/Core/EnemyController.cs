using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 敵に付属する機能を収集・初期化し、AIの更新を管理する。
/// EnemyFeatureBaseを継承した機能コンポーネントは、このGameObjectに配置する。
/// </summary>
public sealed class EnemyController : MonoBehaviour
{
    private readonly List<EnemyFeatureBase> features = new();
    private EnemyAIBase ai;
    private CharactorStatus status;
    private bool initialized;

    /// <summary>登録された機能から指定した型のコンポーネントを取得する。</summary>
    public T GetFeature<T>() where T : EnemyFeatureBase
    {
        foreach (EnemyFeatureBase feature in features)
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

        foreach (EnemyFeatureBase feature in features)
        {
            if (feature is not EnemyAIBase foundAI)
                continue;

            if (ai != null)
            {
                Debug.LogError($"{name}: EnemyAIBase は1つだけ配置してください。", this);
                continue;
            }

            ai = foundAI;
        }

        if (ai == null)
            Debug.LogError($"{name}: EnemyAIBase を継承したAIがありません。", this);
    }

    private void Start()
    {
        // AIが依存する移動・アクション等を先に初期化する。
        // コンポーネントのInspector上の並び順に初期化結果が左右されないようにする。
        foreach (EnemyFeatureBase feature in features)
        {
            if (feature == ai)
                continue;

            feature.Initialize(this);
        }

        // すべての機能が初期化された後でAIを初期化する。
        ai?.Initialize(this);
        initialized = true;
    }

    private void FixedUpdate()
    {
        if (initialized && ai != null && ai.isActiveAndEnabled)
            ai.Tick(Time.fixedDeltaTime);
    }

    private void OnDestroy()
    {
        // AIのイベント購読を先に解除してから、依存する機能を終了する。
        if (ai != null)
            ai.Shutdown();

        for (int i = features.Count - 1; i >= 0; i--)
        {
            EnemyFeatureBase feature = features[i];
            if (feature != null && feature != ai)
                feature.Shutdown();
        }

        initialized = false;
    }
}
