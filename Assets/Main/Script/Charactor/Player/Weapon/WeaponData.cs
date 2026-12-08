using UnityEngine;

/// <summary>武器固有のデータ。行動モーションは1つのTimelineActionPresetにまとめる。</summary>
[CreateAssetMenu(fileName = "WeaponData", menuName = "SINGLELIMIT/Weapon Data")]
public sealed class WeaponData : ScriptableObject
{
    [Header("基本情報")]
    [SerializeField] private string weaponId;
    [SerializeField] private string weaponName;
    [SerializeField] private Sprite weaponIcon;

    [Header("性能")]
    [Min(0f)]
    [SerializeField] private float attackPower;

    [Header("行動")]
    [SerializeField] private TimelineActionPreset timelinePreset;

    public string WeaponId => weaponId;
    public string WeaponName => string.IsNullOrWhiteSpace(weaponName) ? name : weaponName;
    public Sprite WeaponIcon => weaponIcon;
    public float AttackPower => attackPower;
    public TimelineActionPreset TimelinePreset => timelinePreset;
}
