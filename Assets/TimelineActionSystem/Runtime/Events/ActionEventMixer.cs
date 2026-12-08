using UnityEngine;
using UnityEngine.Playables;

public sealed class ActionEventMixer : PlayableBehaviour
{

    private ActionEventReceiver cachedReceiver;

    public override void OnGraphStop(Playable playable)
    {
        // エディットモードのプレビューだけを後片付けする。
        // ゲーム実行中のエフェクト・攻撃判定の寿命には干渉しない。
        if (!Application.isPlaying && cachedReceiver != null)
        {
            cachedReceiver.StopAllVfx();
            cachedReceiver.StopAllAttackBoxes();
            cachedReceiver = null;
        }
    }


    public override void ProcessFrame(
        Playable playable,
        FrameData info,
        object playerData)
    {
        if (playerData is not ActionEventReceiver receiver)
            return;

        cachedReceiver = receiver;

        int count = playable.GetInputCount();

        // クリップのアクティブ状態を確認して、イベントを発火させる。
        for (int i = 0; i < count; i++)
        {
            Playable input = playable.GetInput(i);

            if (!input.IsValid())
                continue;

            float weight = playable.GetInputWeight(i);

            var behaviour =
                ((ScriptPlayable<ActionEventBehaviour>)input)
                .GetBehaviour();

            bool active = weight > 0.001f;

            // クリップ開始
            if (active && !behaviour.wasActive)
            {
                switch (behaviour.eventType)
                {
                    case ActionEventType.PlayVfx:
                        behaviour.spawnedEffect = receiver.PlayVfx(
                            behaviour.effectPrefab,
                            // クリップ連動停止が有効なら、寿命はMixerのクリップ終了判定に任せる。
                            // effectDuration は Timeline 上の初期クリップ長としてのみ使う。
                            (behaviour.stopWhenClipEnds || behaviour.remainAfterClipEnds)
                                ? 0f : behaviour.effectDuration,
                            behaviour.positionOffset,
                            behaviour.rotationOffset,
                            behaviour.scaleMultiplier,
                            behaviour.effectSpeed);
                        break;

                    case ActionEventType.PlaySfx:
                        receiver.PlaySfx(behaviour.audioClip);
                        break;

                    case ActionEventType.AttackWindow:
                        // 攻撃判定(Box)を生成して判定を開始する
                        behaviour.spawnedAttack = receiver.BeginAttack(
                            behaviour.attackId,
                            behaviour.attackHit);
                        break;
                    case ActionEventType.ComboWindow:
                        receiver.SetComboWindow(true);
                        break;

                    case ActionEventType.ApplyBuff:
                        // クリップの開始時に、自分へバフ・デバフを付与する(1回だけ)
                        receiver.ApplyBuffsToSelf(behaviour.selfBuffs);
                        break;
                }
            }

            // クリップ終了
            if (!active && behaviour.wasActive)
            {
                switch (behaviour.eventType)
                {
                    case ActionEventType.PlayVfx:
                        if (behaviour.remainAfterClipEnds)
                        {
                            receiver.ReleaseVfx(
                                behaviour.spawnedEffect,
                                behaviour.remainDuration,
                                behaviour.fadeOutDuration);
                            behaviour.spawnedEffect = null;
                        }
                        else if (behaviour.stopWhenClipEnds)
                        {
                            receiver.StopVfx(
                                behaviour.spawnedEffect,
                                behaviour.fadeOutDuration);
                            behaviour.spawnedEffect = null;
                        }
                        break;

                    case ActionEventType.AttackWindow:
                        // 攻撃判定を消して、判定を終了する
                        receiver.EndAttack(behaviour.spawnedAttack);
                        behaviour.spawnedAttack = null;
                        break;
                    case ActionEventType.ComboWindow:
                        receiver.SetComboWindow(false);
                        break;
                }
            }


            if (!Application.isPlaying &&
                active &&
                behaviour.eventType == ActionEventType.PlayVfx &&
                behaviour.spawnedEffect != null)
            {
                float previewTime = Mathf.Max(
                    0f, (float)input.GetTime());

                ParticleSystem[] particles =
                    behaviour.spawnedEffect
                        .GetComponentsInChildren<ParticleSystem>(true);

                foreach (ParticleSystem particle in particles)
                {
                    particle.Simulate(
                        previewTime,
                        withChildren: true,
                        restart: true,
                        fixedTimeStep: true);
                }
            }

            behaviour.wasActive = active;

        }
    }
}
