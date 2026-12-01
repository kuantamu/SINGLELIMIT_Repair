using UnityEngine;

[CreateAssetMenu(fileName = "PlayerStatusBase", menuName = "Status/PlayerStatusBase")]
public class PlayerStatusBase : ScriptableObject
{
    public StatusBase statusBase = new StatusBase();

    [SerializeField]private float money;

    public float Money
    {
        get { return money; }
        set { money = value; }
    }

    public StatusBase GetStatusBase()
    {
        return statusBase;
    }
    public void SetStatusBase(StatusBase status)
    {
        statusBase = status;
    }
}

[CreateAssetMenu(fileName = "EnemyStatusBase", menuName = "Status/EnemyStatusBase")]
public class EnemyStatusBase : ScriptableObject
{
    public StatusBase statusBase = new StatusBase();

    [SerializeField] private float getMoney;

    public float Money
    {
        get { return getMoney; }
    }

    public StatusBase GetStatusBase()
    {
        return statusBase;
    }
    public void SetStatusBase(StatusBase status)
    {
        statusBase = status;
    }
}
