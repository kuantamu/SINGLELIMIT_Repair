using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ステータス購入画面の管理役。
/// 各行の「＋」で仮購入 → ここの「購入」ボタンで一括購入。
/// 「リセット」ボタン（任意）で仮購入を取り消せます。
/// </summary>
public class StatusShopManager : MonoBehaviour
{
    [SerializeField] private StatusShopRow[] rows;
    [SerializeField] private Button buyButton;      // 購入ボタン
    [SerializeField] private Button resetButton;    // 仮購入リセット（任意・未設定でもOK）
    [SerializeField] private TMP_Text totalCostText; // 仮購入の合計金額（任意）
    [SerializeField] private TMP_Text moneyText;     // 所持金表示（任意。既に別の表示があるなら不要）

    public int TotalPendingCost
    {
        get
        {
            int sum = 0;
            foreach (var row in rows) sum += row.PendingCost;
            return sum;
        }
    }

    private void Awake()
    {
        foreach (var row in rows) row.Init(this);

        buyButton.onClick.AddListener(OnClickBuy);
        if (resetButton != null) resetButton.onClick.AddListener(OnClickReset);
    }

    private void OnEnable()
    {
        // 画面を開き直したとき、仮購入が残らないようにする
        foreach (var row in rows) row.CancelPending();
        Refresh();
    }

    private void OnClickBuy()
    {
        int total = TotalPendingCost;
        if (total <= 0) return;

        // お金が足りなければ何もしない
        if (!ShopMoney.TrySpend(total)) return;

        foreach (var row in rows) row.Commit();
        Refresh();
    }

    private void OnClickReset()
    {
        foreach (var row in rows) row.CancelPending();
        Refresh();
    }

    /// <summary>表示とボタン状態の更新</summary>
    public void Refresh()
    {
        foreach (var row in rows) row.Refresh();

        int total = TotalPendingCost;
        buyButton.interactable = total > 0 && total <= ShopMoney.Current;
        if (resetButton != null) resetButton.interactable = total > 0;
        if (totalCostText != null) totalCostText.text = total.ToString();
        if (moneyText != null) moneyText.text = ShopMoney.Current.ToString();
    }
}
