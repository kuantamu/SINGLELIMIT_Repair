using UnityEngine;

/// <summary>
/// 既存の「お金」システムとの接続窓口。
/// ショップ側はこのクラスだけを見るので、Current と TrySpend の中身を
/// 自作のお金クラスに差し替えてください。
/// （下はそのまま動かして試せる仮実装です）
/// </summary>
public static class ShopMoney
{
    // ---- 仮実装（テスト用）。差し替え対象 ----
    private static int _money = 1000;

    /// <summary>現在の所持金</summary>
    public static int Current
    {
        get
        {
            // 例: return MoneyManager.Instance.Money;
            return _money;
        }
    }

    /// <summary>所持金が足りれば引いて true、足りなければ何もせず false</summary>
    public static bool TrySpend(int amount)
    {
        if (amount < 0 || Current < amount) return false;

        // 例: MoneyManager.Instance.Money -= amount;
        _money -= amount;
        return true;
    }
}
