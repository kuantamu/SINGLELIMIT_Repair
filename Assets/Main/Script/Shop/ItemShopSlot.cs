using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// アイテム1枠分のスロット。
/// 「買う」ボタン → 確認パネル → 購入 で所持金を消費し、onPurchased を発火します。
/// やめる → 何も起きずパネルが閉じるだけ。
/// </summary>
public class ItemShopSlot : MonoBehaviour
{
    [Header("売るアイテム")]
    [SerializeField] private ItemData item;

    [Header("UI")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Button buyButton;          // 「買う」
    [SerializeField] private ConfirmPanel confirmPanel; // シーン内で共通の確認パネル

    [Header("イベント")]
    [Tooltip("購入が成立したとき。インベントリへの追加などをここに繋ぐ")]
    public UnityEvent<ItemData> onPurchased;
    [Tooltip("所持金が足りなかったとき。メッセージ表示や効果音など")]
    public UnityEvent onNotEnoughMoney;

    private void Awake()
    {
        buyButton.onClick.AddListener(OnClickBuy);
    }

    private void Start()
    {
        Refresh();
    }

    /// <summary>スクリプトからアイテムを差し替えたいとき用</summary>
    public void Setup(ItemData data)
    {
        item = data;
        Refresh();
    }

    private void Refresh()
    {
        if (item == null) return;
        if (iconImage != null) iconImage.sprite = item.icon;
        if (nameText != null) nameText.text = item.itemName;
        if (priceText != null) priceText.text = item.price.ToString();
    }

    private void OnClickBuy()
    {
        if (item == null) return;
        confirmPanel.Open($"{item.itemName} を {item.price} で購入しますか？", Purchase);
    }

    private void Purchase()
    {
        if (!ShopMoney.TrySpend(item.price))
        {
            onNotEnoughMoney?.Invoke();
            return;
        }
        onPurchased?.Invoke(item);
    }
}
