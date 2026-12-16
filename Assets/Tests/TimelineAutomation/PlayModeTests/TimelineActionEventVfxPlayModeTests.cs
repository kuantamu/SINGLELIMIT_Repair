using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace SINGLELIMIT.Tests.TimelineAutomation
{
    public sealed class TimelineActionEventVfxPlayModeTests
    {
        private const string ScenePath = "Assets/Tests/TimelineAutomation/TimelineActionEventVfxSmoke.unity";
        private const string TimelinePath = "Assets/Tests/TimelineAutomation/TimelineActionEventVfxSmoke.playable";
        private const string VfxPrefabPath = "Assets/Tests/TimelineAutomation/TimelineAutomationSmokeVfx.prefab";
        private const string PresetName = "TimelineActionEventVfxSmoke";
        private const string ActionName = "VfxSmoke";
        private const float ClipStart = 0.25f;
        private const float ClipDuration = 0.4f;
        private const int MaxFramesToWait = 240;

        private Scene loadedScene;
        private GameObject playerObject;
        private Component actionPlayer;
        private PlayableDirector director;
        private PlayableAsset runtimeTimeline;
        private ScriptableObject runtimePreset;
        private EventInfo playbackStartedEvent;
        private EventInfo playbackEndedEvent;
        private Delegate playbackStartedHandler;
        private Delegate playbackEndedHandler;
        private int playbackStartedCount;
        private int playbackEndedCount;

        [UnityTest]
        public IEnumerator VfxStartsAtClipTimeAndIsDestroyedAtClipEnd()
        {
#if !UNITY_EDITOR
            Assert.Ignore("The dedicated Timeline automation fixture is loaded from AssetDatabase in the Editor.");
            yield break;
#else
            var expectedTimeline = AssetDatabase.LoadAssetAtPath<PlayableAsset>(TimelinePath);
            var expectedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VfxPrefabPath);
            Assert.That(expectedTimeline, Is.Not.Null, "Dedicated event Timeline asset was not found.");
            Assert.That(expectedPrefab, Is.Not.Null, "Dedicated VFX Prefab was not found.");

            // Validate the serialized clip reference independently of runtime prefab provenance.
            GameObject clipPrefab = FindActionEventPrefabReference(expectedTimeline);
            Assert.That(clipPrefab, Is.Not.Null, "ActionEventClip.effectPrefab is null.");
            Assert.That(clipPrefab, Is.SameAs(expectedPrefab),
                "ActionEventClip does not reference the expected VFX Prefab Asset.");
            string expectedPrefabGuid = AssetDatabase.AssetPathToGUID(VfxPrefabPath);
            Assert.That(expectedPrefabGuid, Is.Not.Empty, "Expected VFX Prefab has no Asset GUID.");
            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(clipPrefab)),
                Is.EqualTo(expectedPrefabGuid), "ActionEventClip references a different Prefab Asset GUID.");

            ParticleSystem expectedParticle = expectedPrefab.GetComponent<ParticleSystem>();
            Assert.That(expectedParticle, Is.Not.Null, "The dedicated Prefab has no root ParticleSystem.");
            Assert.That(expectedPrefab.name, Is.EqualTo("TimelineAutomationSmokeVfx"),
                "The dedicated Prefab identifier changed unexpectedly.");

            // ActionEventReceiver logs this when the test-only character has no combat Status.
            LogAssert.Expect(
                LogType.Warning,
                "CharactorStatus が見つかりません。攻撃力・陣営が使えず、ダメージは固定値(Damage Value)になります。Attacker を設定してください。");

            loadedScene = EditorSceneManager.LoadSceneInPlayMode(
                ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            Assert.That(loadedScene.IsValid(), Is.True, "Unity did not start loading the dedicated test Scene.");
            for (int frame = 0; frame < 120 && !loadedScene.isLoaded; frame++)
                yield return null;
            Assert.That(loadedScene.IsValid() && loadedScene.isLoaded, Is.True,
                "Dedicated test Scene did not load.");

            playerObject = loadedScene.GetRootGameObjects()
                .SingleOrDefault(item => item.name == "TimelineActionEventVfxTestPlayer");
            Assert.That(playerObject, Is.Not.Null, "Dedicated test player GameObject was not found.");

            director = playerObject.GetComponent<PlayableDirector>();
            Assert.That(director, Is.Not.Null);
            Assert.That(director.playableAsset, Is.SameAs(expectedTimeline));

            Type playerType = FindProjectType("TimelineActionPlayer");
            Assert.That(playerType, Is.Not.Null,
                "TimelineActionPlayer type could not be resolved from the existing runtime assembly.");
            actionPlayer = playerObject.GetComponent(playerType);
            Assert.That(actionPlayer, Is.Not.Null);

            // Keep the saved TimelineAsset unchanged. Give its runtime clone a short idle tail so
            // the ActionEventMixer evaluates the clip's inactive state before the Director ends.
            runtimeTimeline = UnityEngine.Object.Instantiate(expectedTimeline);
            SetRuntimeTimelineDuration(runtimeTimeline, ClipStart + ClipDuration + 0.5d);
            runtimePreset = UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<ScriptableObject>(
                    "Assets/Tests/TimelineAutomation/TimelineActionEventVfxSmokePreset.asset"));
            Assert.That(runtimePreset, Is.Not.Null, "Could not create the in-memory test Preset clone.");
            ReplaceRuntimePresetTimeline(runtimePreset, runtimeTimeline);
            ReplacePlayerPreset(actionPlayer, runtimePreset);

            SubscribePlaybackEvent("PlaybackStarted", nameof(OnPlaybackStarted), out playbackStartedEvent,
                out playbackStartedHandler);
            SubscribePlaybackEvent("PlaybackEnded", nameof(OnPlaybackEnded), out playbackEndedEvent,
                out playbackEndedHandler);

            MethodInfo playMethod = playerType.GetMethod(
                "Play",
                new[] { typeof(string), typeof(string), typeof(float), typeof(float), typeof(bool) });
            Assert.That(playMethod, Is.Not.Null, "TimelineActionPlayer.Play overload was not found.");

            bool playStarted = (bool)playMethod.Invoke(
                actionPlayer,
                new object[] { PresetName, ActionName, 1f, 0f, true });
            Assert.That(playStarted, Is.True, "TimelineActionPlayer rejected the test action.");
            Assert.That(director.state, Is.EqualTo(PlayState.Playing),
                "Event Timeline did not enter Playing state.");
            Assert.That(playbackStartedCount, Is.EqualTo(1),
                "PlaybackStarted was not raised exactly once for the target action.");

            Transform effectRoot = playerObject.transform.Find("TestVfxRoot");
            Assert.That(effectRoot, Is.Not.Null, "Test VFX root was not configured.");
            Assert.That(effectRoot.childCount, Is.Zero, "VFX appeared before the ActionEventClip start time.");

            // Inspect every frame before the start boundary, then wait for the Mixer to create the VFX.
            int frames = 0;
            while (director.state == PlayState.Playing && director.time < ClipStart && frames++ < MaxFramesToWait)
            {
                Assert.That(effectRoot.childCount, Is.Zero,
                    "VFX spawned before the configured ActionEventClip start time.");
                yield return null;
            }

            frames = 0;
            while (effectRoot.childCount == 0 && director.state == PlayState.Playing &&
                   frames++ < MaxFramesToWait)
                yield return null;

            Assert.That(effectRoot.childCount, Is.EqualTo(1),
                "ActionEventClip did not generate exactly one VFX under TestVfxRoot.");
            GameObject instance = effectRoot.GetChild(0).gameObject;
            Assert.That(instance, Is.Not.Null, "Generated VFX GameObject is null.");
            Assert.That(instance.name, Is.EqualTo(expectedPrefab.name + "(Clone)"),
                "Generated VFX does not carry the dedicated Prefab's runtime identifier.");

            ParticleSystem[] generatedParticles = instance.GetComponentsInChildren<ParticleSystem>(true);
            Assert.That(generatedParticles.Length, Is.EqualTo(1),
                "Generated VFX does not have exactly the dedicated Prefab's single ParticleSystem.");
            ParticleSystem particle = generatedParticles[0];
            Assert.That(particle, Is.Not.Null);
            Assert.That(director.time, Is.LessThan(ClipStart + ClipDuration),
                "VFX was not generated before the ActionEventClip ended.");
            Assert.That(particle.isPlaying, Is.True, "Generated ParticleSystem is not playing.");
            AssertParticleSignatureMatches(expectedParticle, particle);

            // The dedicated Prefab loops for 10 seconds, so it must still exist before the 0.4s clip ends.
            yield return null;
            Assert.That(director.state, Is.EqualTo(PlayState.Playing));
            Assert.That(director.time, Is.LessThan(ClipStart + ClipDuration));
            Assert.That(instance != null && particle.isPlaying, Is.True,
                "VFX stopped before the ActionEventClip end boundary.");

            // Wait by observing Director state and object lifetime, not by assuming an exact frame duration.
            frames = 0;
            while (director.state == PlayState.Playing && frames++ < MaxFramesToWait)
                yield return null;
            Assert.That(director.state, Is.Not.EqualTo(PlayState.Playing),
                "Event Timeline did not stop after its final clip.");

            frames = 0;
            while (instance != null && frames++ < 4)
                yield return null;
            Assert.That(instance == null, Is.True,
                "VFX was not destroyed after the ActionEventClip stop condition.");
            Assert.That(effectRoot.childCount, Is.Zero,
                "TestVfxRoot still contains the VFX after the ActionEventClip ended.");
            Assert.That(playbackEndedCount, Is.Zero,
                "PlaybackEnded fired before the looping target action was explicitly stopped.");

            // This fixture intentionally loops its animation; stopping it explicitly must end that same action once.
            MethodInfo stopMethod = playerType.GetMethod("Stop", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(stopMethod, Is.Not.Null, "TimelineActionPlayer.Stop was not found.");
            stopMethod.Invoke(actionPlayer, null);
            Assert.That(playbackEndedCount, Is.EqualTo(1),
                "PlaybackEnded was not raised exactly once for the target action.");

            LogAssert.NoUnexpectedReceived();
#endif
        }

        [UnityTearDown]
        public IEnumerator CleanupTestScene()
        {
            if (actionPlayer != null)
            {
                if (playbackStartedEvent != null && playbackStartedHandler != null)
                    playbackStartedEvent.RemoveEventHandler(actionPlayer, playbackStartedHandler);
                if (playbackEndedEvent != null && playbackEndedHandler != null)
                    playbackEndedEvent.RemoveEventHandler(actionPlayer, playbackEndedHandler);

                MethodInfo stop = actionPlayer.GetType().GetMethod(
                    "Stop", BindingFlags.Instance | BindingFlags.Public);
                stop?.Invoke(actionPlayer, null);
            }

            if (loadedScene.IsValid() && loadedScene.isLoaded)
            {
                AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(loadedScene);
                if (unloadOperation != null)
                    yield return unloadOperation;
            }

            if (runtimePreset != null)
                UnityEngine.Object.Destroy(runtimePreset);
            if (runtimeTimeline != null)
                UnityEngine.Object.Destroy(runtimeTimeline);

            loadedScene = default;
            playerObject = null;
            actionPlayer = null;
            director = null;
            playbackStartedEvent = null;
            playbackEndedEvent = null;
            playbackStartedHandler = null;
            playbackEndedHandler = null;
            runtimePreset = null;
            runtimeTimeline = null;
        }

        private static void SetRuntimeTimelineDuration(PlayableAsset timeline, double duration)
        {
            PropertyInfo durationMode = timeline.GetType().GetProperty("durationMode");
            PropertyInfo fixedDuration = timeline.GetType().GetProperty("fixedDuration");
            Assert.That(durationMode, Is.Not.Null, "TimelineAsset.durationMode was not found.");
            Assert.That(fixedDuration, Is.Not.Null, "TimelineAsset.fixedDuration was not found.");
            object fixedLength = Enum.Parse(durationMode.PropertyType, "FixedLength");
            durationMode.SetValue(timeline, fixedLength);
            fixedDuration.SetValue(timeline, duration);
            Assert.That(timeline.duration, Is.GreaterThan(ClipStart + ClipDuration),
                "Runtime Timeline clone has no evaluation time after the ActionEventClip.");
        }

        private static void ReplaceRuntimePresetTimeline(ScriptableObject preset, PlayableAsset timeline)
        {
            PropertyInfo entriesProperty = preset.GetType().GetProperty("Entries");
            Assert.That(entriesProperty, Is.Not.Null, "TimelineActionPreset.Entries was not found.");
            var entries = entriesProperty.GetValue(preset) as IEnumerable;
            Assert.That(entries, Is.Not.Null, "Cloned TimelineActionPreset has no entries.");

            object targetEntry = null;
            foreach (object entry in entries)
            {
                if (entry != null && (string)entry.GetType().GetField("actionName").GetValue(entry) == ActionName)
                {
                    targetEntry = entry;
                    break;
                }
            }

            Assert.That(targetEntry, Is.Not.Null, "Cloned TimelineActionPreset is missing the test action.");
            FieldInfo timelineField = targetEntry.GetType().GetField("timeline");
            Assert.That(timelineField, Is.Not.Null, "TimelineActionPreset.Entry.timeline was not found.");
            timelineField.SetValue(targetEntry, timeline);
        }

        private static void ReplacePlayerPreset(Component player, ScriptableObject preset)
        {
            FieldInfo presetsField = player.GetType().GetField(
                "presets", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(presetsField, Is.Not.Null, "TimelineActionPlayer.presets was not found.");
            var presets = presetsField.GetValue(player) as IList;
            Assert.That(presets, Is.Not.Null, "TimelineActionPlayer presets list was not available.");

            for (int index = 0; index < presets.Count; index++)
            {
                object current = presets[index];
                if (current == null)
                    continue;

                PropertyInfo presetName = current.GetType().GetProperty("PresetName");
                if (presetName?.GetValue(current) as string == PresetName)
                {
                    presets[index] = preset;
                    return;
                }
            }

            Assert.Fail("TimelineActionPlayer does not contain the dedicated test Preset.");
        }

        private static GameObject FindActionEventPrefabReference(PlayableAsset timeline)
        {
            MethodInfo getOutputTracks = timeline.GetType().GetMethod("GetOutputTracks", Type.EmptyTypes);
            Assert.That(getOutputTracks, Is.Not.Null, "TimelineAsset.GetOutputTracks was not found.");

            var tracks = getOutputTracks.Invoke(timeline, null) as IEnumerable;
            Assert.That(tracks, Is.Not.Null, "TimelineAsset returned no track collection.");

            var prefabReferences = new List<GameObject>();
            foreach (object track in tracks)
            {
                if (track == null || track.GetType().Name != "ActionEventTrack")
                    continue;

                MethodInfo getClips = track.GetType().GetMethod("GetClips", Type.EmptyTypes);
                Assert.That(getClips, Is.Not.Null, "ActionEventTrack.GetClips was not found.");
                var clips = getClips.Invoke(track, null) as IEnumerable;
                Assert.That(clips, Is.Not.Null, "ActionEventTrack returned no clip collection.");

                foreach (object timelineClip in clips)
                {
                    PropertyInfo assetProperty = timelineClip.GetType().GetProperty("asset");
                    Assert.That(assetProperty, Is.Not.Null, "TimelineClip.asset was not found.");
                    object clipAsset = assetProperty.GetValue(timelineClip);
                    Assert.That(clipAsset, Is.Not.Null, "ActionEventTrack contains a clip without an asset.");

                    FieldInfo prefabField = clipAsset.GetType().GetField("effectPrefab");
                    Assert.That(prefabField, Is.Not.Null,
                        "ActionEventClip.effectPrefab was not found on the serialized clip asset.");
                    prefabReferences.Add(prefabField.GetValue(clipAsset) as GameObject);
                }
            }

            Assert.That(prefabReferences.Count, Is.EqualTo(1),
                "Expected exactly one ActionEventClip in the dedicated Timeline.");
            return prefabReferences[0];
        }

        private static void AssertParticleSignatureMatches(ParticleSystem expected, ParticleSystem actual)
        {
            var expectedMain = expected.main;
            var actualMain = actual.main;
            Assert.That(actualMain.duration, Is.EqualTo(expectedMain.duration));
            Assert.That(actualMain.loop, Is.EqualTo(expectedMain.loop));
            Assert.That(actualMain.maxParticles, Is.EqualTo(expectedMain.maxParticles));
            Assert.That(actualMain.startLifetime.constant, Is.EqualTo(expectedMain.startLifetime.constant));
            Assert.That(actualMain.startSize.constant, Is.EqualTo(expectedMain.startSize.constant));
            Assert.That(actualMain.startColor.color, Is.EqualTo(expectedMain.startColor.color));

            var expectedEmission = expected.emission;
            var actualEmission = actual.emission;
            Assert.That(actualEmission.rateOverTime.constant,
                Is.EqualTo(expectedEmission.rateOverTime.constant),
                "Generated VFX emission does not match the dedicated Prefab signature.");
        }

        private void SubscribePlaybackEvent(
            string eventName,
            string callbackName,
            out EventInfo eventInfo,
            out Delegate handler)
        {
            eventInfo = actionPlayer.GetType().GetEvent(eventName);
            Assert.That(eventInfo, Is.Not.Null, $"TimelineActionPlayer.{eventName} was not found.");
            MethodInfo callback = GetType().GetMethod(
                callbackName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(callback, Is.Not.Null, $"Event callback {callbackName} was not found.");
            handler = Delegate.CreateDelegate(eventInfo.EventHandlerType, this, callback);
            eventInfo.AddEventHandler(actionPlayer, handler);
        }

        private void OnPlaybackStarted(string presetName, object entry)
        {
            if (IsTargetAction(presetName, entry))
                playbackStartedCount++;
        }

        private void OnPlaybackEnded(string presetName, object entry)
        {
            if (IsTargetAction(presetName, entry))
                playbackEndedCount++;
        }

        private static bool IsTargetAction(string presetName, object entry)
        {
            if (presetName != PresetName || entry == null)
                return false;

            FieldInfo actionNameField = entry.GetType().GetField("actionName");
            return actionNameField != null &&
                   string.Equals(actionNameField.GetValue(entry) as string, ActionName, StringComparison.Ordinal);
        }

        private static Type FindProjectType(string typeName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(typeName, false);
                if (type != null)
                    return type;
            }

            return null;
        }
    }
}
