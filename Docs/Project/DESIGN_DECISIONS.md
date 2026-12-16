# 設計上の決定・未決事項

## この資料について

コードから観察できる現在の構造と、過去に明示的に決められた方針を区別します。今回確認できた資料には、過去の設計決定ログや正式なゲーム仕様書がありません。そのため、コード上の構造を「当初からの意図」とは扱いません。

## 現行コードで確認できる構造

| 項目 | 現在確認できること | 当初の理由 |
|---|---|---|
| プレイヤー機能 | PlayerControllerが同一GameObject上のPlayerFeatureBaseを集めて初期化する。 | 不明 |
| 敵機能 | EnemyControllerがEnemyFeatureBaseを集め、AIを別順で初期化する。 | 不明 |
| アニメーション | TimelineActionPresetのEntry名とIDを使い、TimelineActionPlayerで行動を再生する。 | 不明 |
| 武器 | WeaponDataが攻撃力とTimeline Presetを参照し、Preset名から行動IDを作る。 | 不明 |
| 当たり判定 | HitBoxとHurtBoxを分け、CharactorStatusへダメージとBuffを渡す。 | 不明 |
| ステータス | 初期値はCharactorStatusData、実行時の値はCharactorStatus/StatusBaseに置く。 | 不明 |
| バフ | BuffManagerとStatusEffectを実行時に生成し、CharactorStatusが更新する。 | 不明 |
| ショップ通貨 | ShopMoneyは固定初期値を持つ仮の静的実装。CharactorStatus.Moneyとは別経路。 | 仮実装とのコメントあり。正式な置換先は不明 |
| 入力 | 新Input System資産と旧Input Manager APIの双方が存在する。 | 移行方針は不明 |
| シーン | Build Settings scene listは空。 | 起動シーンの決定理由は不明 |

## 未決定の仕様

次の項目はコードだけでは確定できません。AIは独断で決定せず、変更に必要となった時点で確認してください。

1. 新Input Systemと旧Input Managerのどちらを正式な入力経路にするか。
2. 通貨の唯一の管理元、初期値、敵報酬との接続、ショップでの消費方式。
3. アイテムの購入後に追加するインベントリや効果の仕様。
4. ステータスショップ購入の適用先、ゲーム内での保存範囲、レベル上限や費用式。
5. 属性耐性の値の意味（割合か倍率か等）、DamageInfoとの結び付け、Defense状態の意味。
6. 起動Scene、Scene間の進行順、Build Settingsに含めるScene。
7. Skeleton系AIを個別実装のまま保つか、共通化するか。
8. 日本語UIに使うフォントとフォールバック。
9. セーブ/ロード、インベントリ、敵報酬等の未確認機能が正式要件に含まれるか。

## 記録ルール

決定が明示された場合は、決定内容、決定日、根拠または理由、影響範囲を追記します。未決の候補は決定事項の表に入れず、`ROADMAP.md` の提案またはこの未決一覧に置きます。
