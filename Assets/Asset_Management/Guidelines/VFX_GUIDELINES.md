# VFX制作基準

斬撃、爆発、煙などのVFXを生成・調整・登録する際の確認項目です。既存プロジェクトにはParticle Systemを使う外部VFX Prefabと、Timeline Action Systemから呼び出す仕組みがあります。VFX Graphの利用状況や性能予算は確定していないため、未確認事項は「要確認」とします。

## テクスチャとMaterial

- 使用テクスチャ、解像度、Alphaチャンネル、色空間、圧縮形式、ファイルサイズを記録する。
- テクスチャの端、Alphaのにじみ、UVの範囲、フレームアニメーションの並びを確認する。
- 使用MaterialのShaderがURPに対応しているか、Blend、ZWrite、Cull、Render Queue、発光設定を確認する。
- 透明エフェクトの重なりによる過剰なOverdrawや、画面全体を覆う描画がないか確認する。
- テクスチャ解像度・枚数・Material共有・Overdraw予算は要確認。

## Particle System

- Prefab内のParticle System数、子階層、各Systemの役割、RendererとMaterialの参照を記録する。
- Duration、Loop、Start Lifetime、Start Speed、Start Size、Emission Rate、Shape、Simulation Spaceを確認する。
- エフェクトの生成から消滅までの時間、クリップ終了時の動作、残留時間、フェード時間を確認する。
- 不要なCollision、Trails、Lights、Sub Emitters、毎フレーム生成などがないか確認する。
- 同時表示数、最大パーティクル数、寿命、負荷予算はプロジェクト基準が未確認のため要確認。
- 実際のゲームカメラ、画面解像度、複数同時再生で見た目と負荷を確認する。

## Timeline Action Systemとの連携

- 現在の連携経路はTimelineのAction Event Trackにある`ActionEventClip`から、`ActionEventReceiver`がVFX Prefabを生成する方式。
- `PlayVfx`イベントにPrefab、位置・回転オフセット、スケール倍率、再生速度、寿命、クリップ終了時の停止／残留／フェードを設定する。
- キャラクターに設定された`effectRoot`または既存の生成基準を確認し、生成位置・向きを実ゲーム内で確かめる。
- 既存のTimeline Action Systemやイベント形式を独断で置き換えない。別のVFX再生システムを追加しない。
- 既存TimelineやPrefabの参照を変える場合は、参照先と影響範囲を確認し、別途許可を得る。
- VFX Graphを使う場合、現行イベント受け口との互換性・再生方法は未確認。採用前に要確認。

## 登録時の記録

- VFXの用途、生成元、構成Particle System数、Material／Texture参照、寿命、負荷確認方法。
- 接続するTimelineのアクション候補とイベント設定、未確認事項をカタログに記録する。