# アーキテクチャ

## この資料について

現行コードから確認できる主要システムと依存関係を記録します。これは当初の設計意図の記録ではありません。確認できない意図は `DESIGN_DECISIONS.md` に未確認として記載します。

## プレイヤーの処理

`PlayerController` は同一GameObject上の `PlayerFeatureBase` を収集し、移動・武器等を先に初期化してから行動コントローラーを初期化します。毎フレーム、入力プロバイダーの値を行動コントローラーへ渡します。

```text
PlayerInputHandler / IInputProvider
                ↓
        PlayerController
                ↓
      PlayerActionController
        ├─ PlayerMovement
        ├─ PlayerWeaponSystem
        │    ├─ WeaponData
        │    ├─ WeaponActionSet
        │    └─ TimelineActionPlayer
        ├─ CharaGroundColDitection
        ├─ TargetingSystem
        └─ ActionEventReceiver
```

`PlayerActionController` は攻撃コンボ、入力バッファ、ガード、回避、特殊攻撃を扱います。攻撃行動IDは `WeaponActionSet` が `TimelineActionPreset` のEntry名を見て構築します。武器変更は `PlayerWeaponSystem` がPresetを登録し、変更イベントを発行します。

## 敵の処理

```text
EnemyController
  └─ EnemyAIBase（種類ごとのAI）
       ├─ 移動機能
       ├─ ActionController → TimelineActionPlayer
       ├─ EnemySensor → TargetingSystem → Targetable
       └─ 種類固有StateMachine → Explore / Strafe / Attack / Death等
```

`EnemyController` は同一GameObject上の `EnemyFeatureBase` を初期化し、AIを固定更新で呼びます。SkeletonとSkeletonKnightは個別のAI・StateMachine・State群を持ちます。SkeletonKnightには攻撃選択器と死亡Stateがあります。両AIの機能差を共通化する仕様は確認できていません。

## ターゲット選択

`Targetable` はターゲット位置とキャラクターステータスを提供します。`TargetingSystem` はSphereColliderで候補を集め、陣営、距離、角度、遮蔽等の設定に基づいて有効候補や現在ターゲットを更新します。敵側の `EnemySensor` はターゲットシステムをAI向けに包みます。カメラ側にもターゲット操作コードがあります。

## Timelineとアクションイベント

```text
WeaponData / TimelineActionPreset
              ↓
      TimelineActionPlayer
        ├─ PlayableGraph / animation mixer
        ├─ Timeline AnimationTrack → Animator
        └─ ActionEventTrack / Mixer
               └─ ActionEventReceiver
                    ├─ HitBox生成・破棄
                    ├─ VFXの再生・停止
                    ├─ SFX再生
                    └─ コンボ受付イベント
```

`TimelineActionPlayer` はPreset内の行動を再生し、再生開始・終了をイベント通知します。TimelineのAction Eventクリップは開始・終了に合わせて `ActionEventReceiver` に処理を依頼します。攻撃設定はシリアライズ可能な `AttackHitSettings` に保持され、実行時に `HitBox` が生成されます。

## ダメージ、ステータス、バフ

```text
HitBox → HurtBox → CharactorStatus
                         ├─ StatusBase（実行時値）
                         ├─ BuffManager → StatusEffect（実行時効果）
                         └─ DamagePopupGenerator
```

`HitBox` は陣営、LayerMask、ヒット回数、再ヒット間隔等を確認して `HurtBox.ReceiveHit` を呼びます。`HurtBox` は部位倍率を適用し、`CharactorStatus` にダメージを渡し、条件に応じてBuffを付与します。`BuffManager` はキャラクターごとの実行時オブジェクトとして効果を更新します。効果の種類は `BuffFactory` が生成します。

## ショップと報酬

`StatusShopManager` と `StatusShopRow` はステータス行の仮購入・確定を扱い、`ItemShopSlot` はアイテム購入とUnityEvent通知を扱います。両者の所持金参照は `ShopMoney` に向いています。一方、敵報酬は `CharacterManager` から `CharactorStatus` のMoney値へ加算されます。この二つの通貨経路の接続はコード上で確認できません。

## データとコード配置

- `CharactorStatusData`: ステータス初期値を持つScriptableObject。実行時の `StatusBase` は `CharactorStatus` が保持します。
- `WeaponData`: 武器の識別子、表示情報、攻撃力、Timeline Presetを保持します。
- `TimelineActionPreset`: 名前付き行動EntryとTimeline等を保持します。
- `AnimationBlendTree`: アニメーションブレンド設定を保持します。
- `ItemData`: アイテムデータ用ScriptableObjectクラス。Main内の実アセットは今回見つかっていません。
- `BuffGrant`、`AttackHitSettings`、攻撃選択肢: MonoBehaviourやTimelineクリップに埋め込まれるシリアライズデータです。

Unity SearchではAssembly DefinitionがUniTask配下に見つかり、MainおよびTimelineActionSystem向けは見つかりませんでした。独自コードの明示的なasmdef境界は確認できていません。
