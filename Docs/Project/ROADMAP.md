# 提案ロードマップ

## この資料について

ここにあるのは調査から得た**候補**であり、ユーザーが決定した仕様や承認済みの実装計画ではありません。実装状況は `DEVELOPMENT_STATUS.md`、未決の方針は `DESIGN_DECISIONS.md` に記載します。順序・優先度・期限は未決定です。

## 0. 方針の確認

コード変更の前に、次の仕様を決める候補です。

- プレイヤーとカメラの入力をInput Systemへ統一するか、旧Input Managerを当面維持するか。
- 通貨の唯一の管理元を何にするか。ショップと敵報酬のどのAPIを接続するか。
- 購入アイテムをどのインベントリへ追加し、ステータス購入をどのキャラクターへ適用するか。
- どのSceneを起動Sceneにし、どの遷移をBuild Settingsへ登録するか。
- 属性耐性とDefense状態をダメージ計算でどう扱うか。

## 1. 起動・接続の検証

仕様確認後に候補となる作業:

- 起動Sceneとシーン遷移のInspector設定を監査し、Build Settingsとの整合を確認する。
- ItemShopSlot/StatusShopRowのUnityEvent、通貨、購入結果の適用先を確認する。
- Player、Enemy、Timeline、Targeting、HitBoxのPrefab参照とレイヤー設定を確認する。
- CharacterStatusDataなど必須ScriptableObject参照に対するエラー時の扱いを決める。

## 2. 実装の一貫性

仕様決定後に検討できる候補:

- 入力経路を決め、InputActions資産、PlayerInput、独自IInputProvider、カメラ入力の責務を整える。
- 通貨の管理元とショップの接続を整理する。
- 属性耐性・Defense・HP境界など、ダメージ仕様に対応するコード経路を確認する。
- 現在のConsole警告（旧Input Manager、TMP日本語フォント、Account API）を原因別に調査し、必要な対応を選ぶ。
- SkeletonとSkeletonKnightの差分を整理し、共通化の費用対効果を判断する。先に統合しない。

## 3. 拡張前の保守性確認

- ゲーム仕様が定まった後、必要に応じてセーブ/ロード、インベントリ、複数敵報酬、テスト方針の要件を定義する。
- `Main` と `TimelineActionSystem` にasmdefを導入する場合は、既存参照・Editor専用コード・パッケージ依存を調査してから判断する。
- 命名整理を行う場合は、UnityのGUID参照、Prefab、Scene、Timeline、外部アセットを含む参照範囲を先に確認する。

## 完了基準

各候補の作業に進む場合は、対象仕様、影響するPrefab/Scene/データ、確認方法を先に決めます。完了扱いは実際に確認できた結果に限り、実装予定を完了済みとして記録しません。
