# 開発状況

## 判定基準

- **実装済み**: 対応するコードまたはUnityアセットを確認できた状態。完成度や全シーンでの接続を保証するものではありません。
- **開発中**: 作業途中であることを示す根拠がある状態。
- **設計済み・未実装**: 要件・設計は確認できるが、実装を確認できない状態。
- **未着手**: 対象要件が定義され、実装がないと確認できる状態。
- **要確認**: 要件、接続、稼働状態などの根拠が不足している状態。

## 機能ごとの状況

| 分類 | 機能 | 確認内容 |
|---|---|---|
| 実装済み | プレイヤー行動 | 入力取得、移動、地上/空中処理、ガード、攻撃コンボ、回避、特殊攻撃のコードがある。実機バランスは未確認。 |
| 実装済み | 武器 | ScriptableObject、武器変更、攻撃力差分適用、Timeline Preset登録、行動ID構築がある。 |
| 実装済み | Timeline行動 | Preset、Playable再生、AnimationTrack、Action Event、VFX/SFX、攻撃判定連携のコードがある。 |
| 実装済み | 敵AI | Skeleton系とSkeletonKnight系のAI・StateMachine・Stateがある。 |
| 実装済み | ターゲット選択 | Targetable、TargetingSystem、EnemySensorがある。 |
| 実装済み | ダメージ・状態 | HitBox/HurtBox、HP、クリティカル、DefenseRate、死亡状態、Damage Popupのコードがある。 |
| 実装済み | バフ | BuffManager、BuffFactory、StatusEffect、Poison/AttackUp等のコードがある。 |
| 実装済み | ショップ画面処理 | アイテム枠、確認パネル、ステータス行、仮購入/確定、ShopMoneyのコードがある。商品・通貨・実ステータスとの全接続は未確認。 |
| 実装済み | Sceneアセット | Main/SceneにEffectScene、PreHome、PreScene、ShopScene、TitleSceneがある。TitleSceneの役割は不明。 |
| 開発中 | — | 作業中であると断定できる継続タスクや作業記録は見つかっていない。 |
| 設計済み・未実装 | — | 実装済み機能とは別に、確定した過去設計として未実装と確認できる項目は見つかっていない。 |
| 未着手 | — | 要件が定義済みで未着手と確認できる項目は見つかっていない。 |
| 要確認 | シーン進行・起動 | Mainに5シーンがある。Build Settingsのscene listは空。正式な起動シーンと遷移順は不明。 |
| 要確認 | 通貨・購入の接続 | ShopMoneyは静的な仮実装。CharactorStatusのMoneyおよび敵報酬との統合、購入後の適用イベント接続は不明。 |
| 要確認 | アイテム在庫 | ItemData型と購入通知はあるが、Main内にItemDataアセットは見つからず、インベントリ実装も確認できていない。 |
| 要確認 | 入力 | Input Systemアセット/コンポーネントと旧Input Manager APIが併存。最終的に採用する方式は未決定。 |
| 要確認 | Combat stats | 属性耐性とDefense状態のダメージ計算上の仕様・利用範囲は不明。 |
| 要確認 | Prefab/Scene配線 | 全UnityEvent、Inspector参照、TimelineのEntry設定を網羅的には監査していない。 |
| 要確認 | 永続化 | セーブ/ロードやセッションをまたぐ通貨・進行の要件と実装範囲は不明。 |
| 要確認 | TMPフォント | `Assets/Main/Font/極太明朝 SDF.asset` を確認。Consoleには別の `LiberationSans SDF` で日本語グリフが見つからない警告が5件ある。新フォントの適用範囲は未確認。 |

## Unity Editorの確認スナップショット

**2026-12-14（Unity MCP取得）**

- プロジェクト: `SINGLELIMIT_Repair`
- Unity: `6000.4.12f1`
- Editor: Ready、コンパイル中ではない、Play Mode停止、Sceneは未変更（dirty=false）
- アクティブシーン: `PreHome`（`Assets/Main/Scene/PreHome.unity`）
- Build target: StandaloneWindows64。Build Settingsのシーン一覧は空。
- Console: エラー0、警告7、コンパイル失敗なし。
- 警告の内訳: Input Manager非推奨1件、Unity Account APIのタイムアウト1件、`LiberationSans SDF` に日本語グリフがないというTitle (2)向け警告5件。

このスナップショットは取得時点の状態です。後続作業ではUnity MCPで再確認してください。

## 調査上の制約

この分類はコードと検索できたアセットに基づきます。全Prefab・SceneのInspector配線、実プレイの挙動、演出品質、バランス、セーブ仕様は検証していません。テストやビルドを実行した記録ではありません。
