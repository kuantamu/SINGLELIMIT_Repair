using UnityEngine;

public class ChengeWepon : MonoBehaviour
{
    [SerializeField]
    PlayerWeaponSystem playerWeaponSystem;
    [SerializeField]
    WeaponData weaponDataA;
    [SerializeField]
    WeaponData weaponDataB;


    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
           WeaponChange(weaponDataA);
        }
        if(Input.GetKeyDown(KeyCode.Alpha2))
        {
            WeaponChange(weaponDataB);
        }
    }

    void WeaponChange(WeaponData weaponData)
    {
        playerWeaponSystem.ChangeWeapon(weaponData);
        Debug.Log("武器変更" + weaponData.name);
    }
}
