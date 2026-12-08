using UnityEngine;
using TMPro;

public class StatusShow : MonoBehaviour
{
    [SerializeField]
    CharactorStatus charactorStatus;
    StatusBase statusBase;
    [SerializeField]
    TMP_Text text;
    [SerializeField]
    PlayerWeaponSystem playerWeaponSystem;
    WeaponData weaponData;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
        
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        StatusUpdate();
    }

    public void StatusUpdate()
    {
        statusBase = charactorStatus.GetStatus();
        weaponData = playerWeaponSystem.CurrentWeapon;
        text.text =
            "装備武器:" + weaponData.name + "\n" +
            "武器攻撃力:" + weaponData.AttackPower.ToString() + "\n" +
            "HP:" + statusBase.CurrentHP.ToString() + "/" + statusBase.MaxHP.ToString() + "\n" +
            "攻撃力:" + statusBase.Attack.ToString() + "\n" +
            "ダメージカット率:" + statusBase.DefenseRate.ToString() + "\n" +
            "クリティカル率:" + statusBase.CriticalRate.ToString() + "%\n" +
            "クリティカルダメージ倍率:" + statusBase.CriticalMult.ToString() + "\n" + 
            "お金" + charactorStatus.GetMoney().ToString();
    }
}
