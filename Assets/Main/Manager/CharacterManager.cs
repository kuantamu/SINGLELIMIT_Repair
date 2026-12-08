using UnityEngine;

public class CharacterManager : MonoBehaviour
{
    [SerializeField]
    CharactorStatus Enemy;
    [SerializeField]
    CharactorStatus Player;

    private void FixedUpdate()
    {
        if (Enemy == null) return;
        if(Enemy.GetStatus().HitState == HitState.Dead)
        {
            Player.AddMoney(Enemy.GetMoney());
            Enemy = null;
        }
    }

}
