using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>TimelineActionPresetのEntry名から構築する、Player用の行動ID一覧。</summary>
public sealed class WeaponActionSet
{
    public string PresetName { get; }
    public int IdleActionId { get; }
    public int MoveActionId { get; }
    public int GuardActionId { get; }
    public int DodgeActionId { get; }
    public int SpecialActionId { get; }
    public IReadOnlyList<int> AttackActionIds { get; }

    private WeaponActionSet(
        string presetName,
        int idleActionId,
        int moveActionId,
        int guardActionId,
        int dodgeActionId,
        int specialActionId,
        List<int> attackActionIds)
    {
        PresetName = presetName;
        IdleActionId = idleActionId;
        MoveActionId = moveActionId;
        GuardActionId = guardActionId;
        DodgeActionId = dodgeActionId;
        SpecialActionId = specialActionId;
        AttackActionIds = attackActionIds.AsReadOnly();
    }

    public int GetAttackActionId(int step)
    {
        if (step < 1 || step > AttackActionIds.Count)
            return -1;
        return AttackActionIds[step - 1];
    }

    public static bool TryCreate(
        TimelineActionPreset preset,
        out WeaponActionSet actionSet,
        out string error)
    {
        actionSet = null;
        error = null;

        if (preset == null)
        {
            error = "TimelinePresetが設定されていません。";
            return false;
        }
        if (string.IsNullOrWhiteSpace(preset.PresetName))
        {
            error = "TimelinePresetのPresetNameが空です。";
            return false;
        }

        int idleId = FindId(preset, "Idle", "Idel");
        int moveId = FindId(preset, "Move", "RunFoward", "RunForward", "Locomotion");
        int guardId = FindId(preset, "Guard");
        int dodgeId = FindId(preset, "Dodge");
        int specialId = FindId(preset, "Special", "SpecialAttack");

        if (idleId < 0)
        {
            error = $"Preset '{preset.PresetName}' に Idle または Idel がありません。";
            return false;
        }
        if (moveId < 0)
        {
            error = $"Preset '{preset.PresetName}' に Move または RunFoward がありません。";
            return false;
        }

        var orderedAttacks = new List<(int order, int id)>();
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usedIds = new HashSet<int>();

        foreach (TimelineActionPreset.Entry entry in preset.Entries)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.actionName))
                continue;

            if (!usedNames.Add(entry.actionName.Trim()))
            {
                error = $"Preset '{preset.PresetName}' に同名Entry '{entry.actionName}' が複数あります。";
                return false;
            }
            if (!usedIds.Add(entry.id))
            {
                error = $"Preset '{preset.PresetName}' に重複したEntry ID '{entry.id}' があります。";
                return false;
            }

            if (TryGetAttackOrder(entry.actionName, out int order))
                orderedAttacks.Add((order, entry.id));
        }

        orderedAttacks.Sort((a, b) => a.order.CompareTo(b.order));
        for (int i = 1; i < orderedAttacks.Count; i++)
        {
            if (orderedAttacks[i - 1].order == orderedAttacks[i].order)
            {
                error = $"Preset '{preset.PresetName}' に同じ段数の攻撃Entryがあります。Attack名を確認してください。";
                return false;
            }
        }

        if (orderedAttacks.Count == 0)
        {
            error = $"Preset '{preset.PresetName}' に Attack / Attack01 形式のEntryがありません。";
            return false;
        }

        var attackIds = new List<int>(orderedAttacks.Count);
        foreach (var attack in orderedAttacks)
            attackIds.Add(attack.id);

        actionSet = new WeaponActionSet(
            preset.PresetName,
            idleId,
            moveId,
            guardId,
            dodgeId,
            specialId,
            attackIds);
        return true;
    }

    private static int FindId(TimelineActionPreset preset, params string[] names)
    {
        foreach (string name in names)
        {
            foreach (TimelineActionPreset.Entry entry in preset.Entries)
            {
                if (entry != null && string.Equals(
                    entry.actionName?.Trim(), name, StringComparison.OrdinalIgnoreCase))
                    return entry.id;
            }
        }
        return -1;
    }

    // Attack（数字なし）が先頭。続くAttack1 / Attack_01、Attack2 / Attack_02は
    // 数字の昇順で並べる。数字付きだけのPresetでもその並び順をコンボ順として使う。
    private static bool TryGetAttackOrder(string actionName, out int order)
    {
        order = -1;
        string value = actionName.Trim();
        if (!value.StartsWith("Attack", StringComparison.OrdinalIgnoreCase))
            return false;

        string suffix = value.Substring("Attack".Length).Replace("_", string.Empty);
        if (suffix.Length == 0)
        {
            order = 0;
            return true;
        }

        if (!int.TryParse(suffix, out int number) || number < 1)
            return false;

        order = number;
        return true;
    }
}
