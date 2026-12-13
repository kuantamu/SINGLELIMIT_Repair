using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 「購入しますか？」パネル。購入 → onConfirm を実行して閉じる / やめる → 何もせず閉じる。
/// このスクリプトはパネル本体のGameObjectにアタッチします。
/// 最初は非表示（非アクティブ）にしておいてOK。
/// </summary>
public class ConfirmPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button yesButton;   // 「購入」
    [SerializeField] private Button noButton;    // 「やめる」

    private Action _onConfirm;
    private bool _initialized;

    private void Awake()
    {
        Init();
    }

    private void Init()
    {
        if (_initialized) return;
        _initialized = true;
        yesButton.onClick.AddListener(OnYes);
        noButton.onClick.AddListener(Close);
    }

    public void Open(string message, Action onConfirm)
    {
        Init();
        messageText.text = message;
        _onConfirm = onConfirm;
        gameObject.SetActive(true);
    }

    private void OnYes()
    {
        var action = _onConfirm;
        Close();
        action?.Invoke();
    }

    public void Close()
    {
        _onConfirm = null;
        gameObject.SetActive(false);
    }
}
