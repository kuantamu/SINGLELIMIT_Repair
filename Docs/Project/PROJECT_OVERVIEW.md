# SINGLELIMIT プロジェクト概要

## この資料について

プロジェクトの全体像、主要フォルダ、技術基盤を案内します。システム間の詳細な呼び出し関係は `ARCHITECTURE.md`、機能の実装分類とEditorの現況は `DEVELOPMENT_STATUS.md` を参照してください。

## 確認できた基本情報

- Unity Editor: **6000.4.12f1**
- Unity MCPが接続したプロジェクト: `SINGLELIMIT_Repair`
- 主な描画基盤: Universal Render Pipeline（URP）17.4.0
- 主な導入パッケージ: Input System 1.19.0、AI Navigation 2.0.14、Post Processing 3.5.4、Characters Animation Feature 1.0.0、Worldbuilding Feature 1.0.1
- UniTaskはUPMの直接依存ではなく、`Assets/Plugins/UniTask` に含まれる
- 独自のTimeline行動システムは `Assets/TimelineActionSystem` にある

コードには三人称カメラ、プレイヤー移動・攻撃・回避、敵AI、ターゲット選択、ダメージ処理が存在します。このため、実装上は三人称アクション戦闘を中心とする構成です。ゲーム全体の正式なジャンル説明や製品仕様は資料から確認できず、ここでは確定しません。

## Assetsの構成

```text
Assets/
├─ Main/                  ゲーム固有コードとデータ
│  ├─ Font/               TMPフォントアセット（今回検索で1件確認）
│  ├─ InputSystem/        PlayerActions.inputactions
│  ├─ Prefab/             Charactor、Enemy、MapObject、Player
│  ├─ Scene/              EffectScene、PreHome、PreScene、ShopScene、TitleScene
│  ├─ Script/             Buff、Camera、Charactor、HitBox、Shop、Status等
│  ├─ Status/             Enemy、Playerのステータスアセット
│  └─ TimelineAsset/      Player、Enemy、Character、Blendtree
├─ TimelineActionSystem/  独自Timeline・Playable実装（Editor / Runtime）
├─ Plugins/               UniTaskなどのコード
├─ TextMesh Pro/          フォント、描画資産、サンプル
├─ Casual_Hit/            ヒット効果資産とデモ
├─ Kevin Iglesias/        人型アニメーション資産とデモ
├─ Matthew Guz/           スラッシュ効果資産とデモ
└─ PersonalSpace/         個人用資産
```

`Main` には上記のほか、`Animation`、`Charactor`、`Image`、`Manager`、`Material`、`PlayerWepon/Base`、`Render` が存在します。外部アセットにはデモシーンやサンプルコードも含まれます。ゲーム本体のコードと外部資産を分けて参照してください。

## 技術的な構成の要約

- プレイヤーと敵は、複数のMonoBehaviour機能をコントローラーが初期化する構成です。
- アニメーションや行動タイミングはTimelineと `TimelineActionSystem` で扱います。
- ステータス、武器、Timeline Preset、Blend TreeはScriptableObject等のアセットとして設定します。
- ダメージ判定は攻撃側 `HitBox` と受け側 `HurtBox` に分かれています。
- `Main/Scene` では5つのシーンアセットを確認しました。`TitleScene` の役割・遷移上の位置付けは不明です。
- Unity MCPで確認できたBuild Settingsのシーンリストは空です。どのシーンを正式な起動シーンにするかは未確認です。

## 読み方

新しい作業では `AGENTS.md` のルールを先に読み、依存関係は `ARCHITECTURE.md`、現状は `DEVELOPMENT_STATUS.md`、提案は `ROADMAP.md`、未決事項は `DESIGN_DECISIONS.md` で確認してください。
