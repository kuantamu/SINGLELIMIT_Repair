using UnityEngine;

/// <summary>
/// 売り物アイテムのデータ。
/// Project右クリック → Create → Shop → ItemData で作成。
/// 既にアイテム用のデータがある場合は、それを使ってもOKです。
/// </summary>
[CreateAssetMenu(fileName = "NewItem", menuName = "Shop/ItemData")]
public class ItemData : ScriptableObject
{
    public string itemName = "アイテム";
    public Sprite icon;
    public int price = 100;
    [TextArea] public string description;
}
