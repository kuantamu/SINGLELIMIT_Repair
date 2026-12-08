using System;
using UnityEngine;

/// <summary>装備武器の変更、攻撃力反映、TimelinePresetの登録と行動一覧の構築を担当する。</summary>
public sealed class PlayerWeaponSystem : PlayerFeatureBase
{
    [SerializeField] private WeaponData startingWeapon;

    private TimelineActionPlayer actionPlayer;
    private CharactorStatus characterStatus;
    private float appliedWeaponAttackPower;

    public WeaponData CurrentWeapon { get; private set; }
    public WeaponActionSet CurrentActionSet { get; private set; }
    public event Action<WeaponActionSet> WeaponChanged;

    protected override void OnInitialize()
    {
        actionPlayer = GetComponent<TimelineActionPlayer>();
        if (actionPlayer == null)
            actionPlayer = GetComponentInChildren<TimelineActionPlayer>();

        characterStatus = GetComponent<CharactorStatus>();

        if (actionPlayer == null)
            Debug.LogError("PlayerWeaponSystemにはTimelineActionPlayerが必要です。", this);
        if (characterStatus == null)
            Debug.LogWarning("CharactorStatusが見つかりません。武器攻撃力は反映されません。", this);

        if (startingWeapon != null)
            ApplyWeapon(startingWeapon, notify: false);
        else
            Debug.LogWarning("開始武器が設定されていません。", this);
    }

    /// <summary>武器を変更する。攻撃・回避・特殊行動中の変更は拒否する。</summary>
    public bool ChangeWeapon(WeaponData weapon)
    {
        if (weapon == null)
        {
            Debug.LogWarning("変更先のWeaponDataがnullです。", this);
            return false;
        }

        PlayerActionController actionController = Controller?.GetFeature<PlayerActionController>();
        if (actionController != null && actionController.CurrentState != PlayerActionState.Locomotion)
        {
            Debug.LogWarning("行動中は武器を変更できません。", this);
            return false;
        }

        return ApplyWeapon(weapon, notify: true);
    }

    private bool ApplyWeapon(WeaponData weapon, bool notify)
    {
        if (actionPlayer == null)
            return false;

        if (weapon.TimelinePreset == null)
        {
            Debug.LogError($"武器 '{weapon.WeaponName}' にTimelinePresetが設定されていません。", weapon);
            return false;
        }

        if (!WeaponActionSet.TryCreate(weapon.TimelinePreset, out WeaponActionSet actionSet, out string error))
        {
            Debug.LogError($"武器 '{weapon.WeaponName}' の行動設定を構築できません: {error}", weapon);
            return false;
        }

        if (!actionPlayer.RegisterPreset(weapon.TimelinePreset))
        {
            Debug.LogError($"武器 '{weapon.WeaponName}' のTimelinePresetをTimelineActionPlayerに登録できません。", weapon);
            return false;
        }

        // 現在の武器加算分だけ差し替え、Status側の基礎攻撃力やバフ分は維持する。
        if (characterStatus != null)
        {
            float delta = weapon.AttackPower - appliedWeaponAttackPower;
            characterStatus.AddAttackModifier(delta);
        }

        appliedWeaponAttackPower = weapon.AttackPower;
        CurrentWeapon = weapon;
        CurrentActionSet = actionSet;

        if (notify)
            WeaponChanged?.Invoke(CurrentActionSet);

        return true;
    }
}
