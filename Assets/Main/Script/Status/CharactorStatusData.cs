using UnityEngine;

[CreateAssetMenu(fileName = "StatusData", menuName = "SINGLELIMIT/StatusData")]
public class CharactorStatusData : ScriptableObject
{
    [SerializeField]
    private StatusBase statusBase;

    public StatusBase GetBaseStatus()
    {
        return statusBase;
    }
}
