using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

public enum AttributeType
{
    Slash,   // aŒ‚
    Pierce,  // ŠÑ’Ê
    Strike   // ‘ÅŒ‚
}

public enum HitState
{
    Normal,
    Defense,
    Invincible,
    Dead
}
public enum Faction
{
    Player,
    Enemy,
    Ally
}

[Serializable]
public struct StatusBase
{
    [SerializeField,Tooltip("ƒqƒbƒgó‘Ô")]
    public HitState HitState;
    [SerializeField,Tooltip("w‰c")]
    public Faction Faction;
    //Å‘åHP
    [SerializeField,Tooltip("Å‘åHP")]
    public float MaxHP;
    //Œ»İHP
    [SerializeField,Tooltip("Œ»İHP")]
    public float CurrentHP;
    //UŒ‚
    [SerializeField,Tooltip("UŒ‚")]
    public float Attack;

    [SerializeField,Tooltip("‹}Š—¦(0`100)"),Range(0,100)]
    public float CriticalRate;

    [SerializeField,Tooltip("‹}Š”{—¦")]
    public float CriticalMult;

    [SerializeField,Tooltip("–hŒä—¦(0`100)"),Range(0,100)]
    public float DefenseRate;

    [SerializeField, Tooltip("“G‚È‚ç“¾‚ç‚ê‚é‚¨‹àƒvƒŒƒCƒ„[‚È‚ç‰Šú‚Ì‚¨‹à")]
    public int Money;

    [SerializeField,Tooltip("aŒ‚‘Ï«")]
    public float SlashResistance;
    [SerializeField,Tooltip("ŠÑ’Ê‘Ï«")]
    public float PierceResistance;
    [SerializeField,Tooltip("‘ÅŒ‚‘Ï«")]
    public float StrikeResistance;

    public float GetResistance(AttributeType type)
    {
        switch (type)
        {
            case AttributeType.Slash:
                return SlashResistance;
            case AttributeType.Pierce:
                return PierceResistance;
            case AttributeType.Strike:
                return StrikeResistance;
        }
        return 1.0f;
    }

    public void GetStatusLog()
    {
        Debug.Log(
            "HP:" + CurrentHP
            + "\nUŒ‚" + Attack
            + "\n‹}Š—¦" + CriticalRate
            + "\n‹}Š”{—¦" + CriticalMult
            + "\naŒ‚‘Ï«" + SlashResistance
            + "\nŠÑ’Ê‘Ï«" + PierceResistance
            + "\n‘ÅŒ‚‘Ï«" + StrikeResistance
            );

    }
}