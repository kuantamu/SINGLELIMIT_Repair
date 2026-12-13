using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// ステータス1行分（例: 攻撃力 / 防御力 / HP ...）。
/// 横の「＋」ボタンを押すと仮購入（まだお金は減らない）。
/// 実際の購入は StatusShopManager の購入ボタンで確定します。
/// </summary>
public class StatusShopRow : MonoBehaviour
{
    [Header("設定")]
    [SerializeField] private string statusName = "攻撃力";
    [SerializeField] private int initialLevel = 0;
    [SerializeField] private int maxLevel = 99;
    [Tooltip("1回目の購入にかかるお金")]
    [SerializeField] private int baseCost = 100;
    [Tooltip("レベルが1上がるごとに増えるお金（0なら一定）")]
    [SerializeField] private int costIncrease = 50;

    [Header("UI")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text levelText;    // 例: 「Lv 3」
    [SerializeField] private TMP_Text pendingText;  // 例: 「+2」（仮購入分）
    [SerializeField] private TMP_Text costText;     // 次の1回にかかる金額
    [SerializeField] private Button plusButton;     // ステータス横のボタン（仮購入）

    [Header("イベント")]
    [Tooltip("購入確定時に呼ばれる。引数は上がったレベル数。既存ステータスの加算処理をここに繋ぐ")]
    public UnityEvent<int> onApplied;

    private StatusShopManager _manager;

    public int Level { get; private set; }
    public int Pending { get; private set; }

    /// <summary>仮購入分の合計金額</summary>
    public int PendingCost
    {
        get
        {
            int sum = 0;
            for (int i = 0; i < Pending; i++) sum += CostAt(Level + i);
            return sum;
        }
    }

    private int CostAt(int level) => baseCost + costIncrease * level;
    private int NextCost => CostAt(Level + Pending);
    private bool IsMax => Level + Pending >= maxLevel;

    public void Init(StatusShopManager manager)
    {
        _manager = manager;
        Level = initialLevel;
        Pending = 0;
        plusButton.onClick.RemoveAllListeners();
        plusButton.onClick.AddListener(OnClickPlus);
        Refresh();
    }

    private void OnClickPlus()
    {
        if (IsMax) return;

        // 仮購入分も含めた合計が所持金を超えるなら仮購入させない
        if (_manager.TotalPendingCost + NextCost > ShopMoney.Current) return;

        Pending++;
        _manager.Refresh();
    }

    /// <summary>仮購入を取り消す</summary>
    public void CancelPending()
    {
        Pending = 0;
        Refresh();
    }

    /// <summary>仮購入を確定（お金は Manager 側で支払い済み）</summary>
    public void Commit()
    {
        if (Pending <= 0) return;
        int amount = Pending;
        Level += amount;
        Pending = 0;
        onApplied?.Invoke(amount);
        Refresh();
    }

    public void Refresh()
    {
        if (nameText != null) nameText.text = statusName;
        if (levelText != null) levelText.text = $"Lv {Level}";
        if (pendingText != null) pendingText.text = Pending > 0 ? $"+{Pending}" : "";
        if (costText != null) costText.text = IsMax ? "MAX" : NextCost.ToString();

        bool canAdd = !IsMax && (_manager == null || _manager.TotalPendingCost + NextCost <= ShopMoney.Current);
        plusButton.interactable = canAdd;
    }
}
