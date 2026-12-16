using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Playables;
#endif

namespace SINGLELIMIT.Tests.BlendTreeAutomation
{
    public sealed class BlendTreeAutomationTests
    {
#if UNITY_EDITOR
        private const string TimelinePath = "Assets/Tests/BlendTreeAutomation/BlendTreeAutomationSmoke.playable";
        private const string ScenePath = "Assets/Tests/BlendTreeAutomation/BlendTreeAutomationSmoke.unity";
        private const string PresetName = "BlendTreeAutomationSmoke";
        private const string ActionName = "BlendTreeSmoke";
        private const int MaxFrames = 120;

        private Scene loadedScene;
        private Component player;
        private EventInfo playbackEndedEvent;
        private Delegate playbackEndedHandler;
        private int playbackEndedCount;
        private readonly List<string> testErrors = new();
        private readonly List<string> testWarnings = new();
        private bool previousIgnoreFailingMessages;

        [UnityTest]
        public IEnumerator TimelineActionPlayerDrivesAnimatorAndReleasesPlaybackCleanly()
        {
            previousIgnoreFailingMessages = LogAssert.ignoreFailingMessages;
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += CaptureUnityLog;
            loadedScene = EditorSceneManager.LoadSceneInPlayMode(
                ScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            for (int frame = 0; frame < MaxFrames && (!loadedScene.IsValid() || !loadedScene.isLoaded); frame++)
                yield return null;
            Assert.That(loadedScene.IsValid() && loadedScene.isLoaded, Is.True,
                "Dedicated BlendTree test Scene did not load.");

            GameObject playerObject = loadedScene.GetRootGameObjects()
                .SingleOrDefault(item => item.name == "BlendTreeAutomationTestPlayer");
            Assert.That(playerObject, Is.Not.Null);
            Animator animator = playerObject.GetComponent<Animator>();
            Assert.That(animator, Is.Not.Null);
            Assert.That(animator.isActiveAndEnabled, Is.True);
            Transform animatedNode = playerObject.transform.Find("AnimatedNode");
            Assert.That(animatedNode, Is.Not.Null);

            Type playerType = FindType("TimelineActionPlayer");
            Assert.That(playerType, Is.Not.Null);
            player = playerObject.GetComponent(playerType);
            Assert.That(player, Is.Not.Null);
            SubscribePlaybackEnded();

            MethodInfo play = playerType.GetMethod("Play", new[]
            {
                typeof(string), typeof(string), typeof(float), typeof(float), typeof(bool)
            });
            Assert.That(play, Is.Not.Null);
            bool started = (bool)play.Invoke(player,
                new object[] { PresetName, ActionName, 1f, 0f, true });
            Assert.That(started, Is.True, "TimelineActionPlayer rejected the BlendTree action.");

            Assert.That(SetFloat("MoveX", 0f), Is.True);
            Assert.That(SetFloat("MoveY", 0f), Is.True);
            yield return WaitForPose(animatedNode, 0f);
            Assert.That(animatedNode.localPosition.x, Is.EqualTo(0f).Within(0.05f),
                "Origin child AnimationClip was not applied to the Animator.");

            Assert.That(SetFloat("MoveX", 1f), Is.True);
            Assert.That(SetFloat("MoveY", 0f), Is.True);
            yield return WaitForPose(animatedNode, 10f);
            Assert.That(animatedNode.localPosition.x, Is.EqualTo(10f).Within(0.05f),
                "Changing the X parameter did not select the right child animation.");

            Assert.That(SetFloat("MoveX", 0.5f), Is.True);
            Assert.That(SetFloat("MoveY", 0f), Is.True);
            float expectedMidpoint = 10f * (1f / Vector2.Distance(new Vector2(0.5f, 0f), Vector2.right)) /
                ((1f / Vector2.Distance(new Vector2(0.5f, 0f), Vector2.zero)) +
                 (1f / Vector2.Distance(new Vector2(0.5f, 0f), Vector2.right)) +
                 (1f / Vector2.Distance(new Vector2(0.5f, 0f), Vector2.up))) +
                20f * (1f / Vector2.Distance(new Vector2(0.5f, 0f), Vector2.up)) /
                ((1f / Vector2.Distance(new Vector2(0.5f, 0f), Vector2.zero)) +
                 (1f / Vector2.Distance(new Vector2(0.5f, 0f), Vector2.right)) +
                 (1f / Vector2.Distance(new Vector2(0.5f, 0f), Vector2.up)));
            yield return WaitForPose(animatedNode, expectedMidpoint);
            Assert.That(animatedNode.localPosition.x, Is.EqualTo(expectedMidpoint).Within(0.1f),
                "A blended input did not produce the evaluator's expected animation pose.");

            MethodInfo stop = playerType.GetMethod("Stop", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(stop, Is.Not.Null);
            stop.Invoke(player, null);
            yield return null;
            yield return null;
            Assert.That(playbackEndedCount, Is.EqualTo(1),
                "PlaybackEnded was not raised exactly once when the test action was stopped.");
            Assert.That(animator.isActiveAndEnabled, Is.True,
                "Animator was left disabled after TimelineActionPlayer stopped.");
            Assert.That(float.IsNaN(animatedNode.localPosition.x) || float.IsInfinity(animatedNode.localPosition.x),
                Is.False, "Animator retained a non-finite transform value after playback stopped.");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (player != null)
            {
                if (playbackEndedEvent != null && playbackEndedHandler != null)
                    playbackEndedEvent.RemoveEventHandler(player, playbackEndedHandler);
                player.GetType().GetMethod("Stop", BindingFlags.Instance | BindingFlags.Public)?.Invoke(player, null);
            }

            if (loadedScene.IsValid() && loadedScene.isLoaded)
            {
                AsyncOperation unload = SceneManager.UnloadSceneAsync(loadedScene);
                if (unload != null)
                    yield return unload;
            }

            Application.logMessageReceived -= CaptureUnityLog;
            LogAssert.ignoreFailingMessages = previousIgnoreFailingMessages;
            Assert.That(testErrors, Is.Empty, "PlayMode test produced Unity Error/Exception logs: " + string.Join("\n", testErrors));
            Assert.That(testWarnings, Is.Empty, "PlayMode test produced Unity Warning logs: " + string.Join("\n", testWarnings));

            loadedScene = default;
            player = null;
            playbackEndedEvent = null;
            playbackEndedHandler = null;
            playbackEndedCount = 0;
            testErrors.Clear();
            testWarnings.Clear();
        }

        private void CaptureUnityLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                testErrors.Add(message);
            else if (type == LogType.Warning)
                testWarnings.Add(message);
        }

        private bool SetFloat(string name, float value)
        {
            MethodInfo method = player.GetType().GetMethod("SetAnimationFloat");
            Assert.That(method, Is.Not.Null);
            return (bool)method.Invoke(player, new object[] { name, value });
        }

        private IEnumerator WaitForPose(Transform target, float expected)
        {
            for (int frame = 0; frame < MaxFrames; frame++)
            {
                yield return null;
                if (Mathf.Abs(target.localPosition.x - expected) <= 0.05f)
                    yield break;
            }
        }

        private void SubscribePlaybackEnded()
        {
            playbackEndedEvent = player.GetType().GetEvent("PlaybackEnded");
            Assert.That(playbackEndedEvent, Is.Not.Null);
            MethodInfo callback = GetType().GetMethod(nameof(OnPlaybackEnded), BindingFlags.Instance | BindingFlags.NonPublic);
            playbackEndedHandler = Delegate.CreateDelegate(playbackEndedEvent.EventHandlerType, this, callback);
            playbackEndedEvent.AddEventHandler(player, playbackEndedHandler);
        }

        private void OnPlaybackEnded(string presetName, object entry)
        {
            if (presetName != PresetName || entry == null)
                return;
            if ((string)entry.GetType().GetField("actionName").GetValue(entry) == ActionName)
                playbackEndedCount++;
        }

        private static Type FindType(string name)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type found = assembly.GetTypes().FirstOrDefault(type =>
                    type.Name == name || type.FullName == name);
                if (found != null)
                    return found;
            }
            return null;
        }
#endif
    }
}
