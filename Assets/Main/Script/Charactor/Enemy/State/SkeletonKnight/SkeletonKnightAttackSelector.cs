using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 距離と重みを使って、次に使用する攻撃を選択する。
/// MonoBehaviourではなく、SkeletonKnightAIに設定を保持させるシリアライズ可能なクラス。
/// </summary>
[Serializable]
public sealed class SkeletonKnightAttackSelector
{
    [Serializable]
    public sealed class AttackOption
    {
        [Header("攻撃")]
        [SerializeField] private int actionId = 2;

        [Header("使用可能距離")]
        [SerializeField, Min(0f)] private float minDistance = 0f;
        [SerializeField, Min(0f)] private float maxDistance = 2f;

        [Header("選択重み")]
        [SerializeField, Min(0f)] private float weight = 1f;

        public int ActionId => actionId;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public float Weight => weight;

        public bool CanUse(float distance)
        {
            return distance >= minDistance
                && distance <= maxDistance
                && weight > 0f;
        }
    }

    [Header("攻撃候補")]
    [SerializeField]
    private List<AttackOption> attacks = new List<AttackOption>
    {
        new AttackOption()
    };

    [Header("選択設定")]
    [SerializeField] private bool avoidConsecutiveRepeat = true;

    private int previousActionId = -1;

    /// <summary>指定距離で使用可能な攻撃が登録されているか確認する。</summary>
    public bool HasAvailableAttack(float distance)
    {
        if (attacks == null)
            return false;

        foreach (AttackOption attack in attacks)
        {
            if (attack != null && attack.CanUse(distance))
                return true;
        }

        return false;
    }

    /// <summary>
    /// 指定距離で使用可能な攻撃から、重み付きランダムで1つ選ぶ。
    /// 候補がない場合はfalseを返す。
    /// </summary>
    public bool TrySelectAttack(float distance, out int actionId)
    {
        actionId = -1;

        if (attacks == null || attacks.Count == 0)
            return false;

        List<AttackOption> candidates = new List<AttackOption>();
        float totalWeight = 0f;

        // 距離条件を満たす攻撃を抽出する。
        foreach (AttackOption attack in attacks)
        {
            if (attack == null || !attack.CanUse(distance))
                continue;

            candidates.Add(attack);
            totalWeight += attack.Weight;
        }

        if (candidates.Count == 0)
            return false;

        // 直前と同じ攻撃を避けられる場合は候補から除外する。
        if (avoidConsecutiveRepeat && candidates.Count > 1)
        {
            float filteredWeight = 0f;
            foreach (AttackOption attack in candidates)
            {
                if (attack.ActionId != previousActionId)
                    filteredWeight += attack.Weight;
            }

            if (filteredWeight > 0f)
            {
                candidates.RemoveAll(attack => attack.ActionId == previousActionId);
                totalWeight = filteredWeight;
            }
        }

        if (totalWeight <= 0f)
            return false;

        float roll = UnityEngine.Random.value * totalWeight;

        foreach (AttackOption attack in candidates)
        {
            roll -= attack.Weight;
            if (roll <= 0f)
            {
                actionId = attack.ActionId;
                previousActionId = actionId;
                return true;
            }
        }

        // 浮動小数点誤差への保険。
        AttackOption last = candidates[candidates.Count - 1];
        actionId = last.ActionId;
        previousActionId = actionId;
        return true;
    }
}
