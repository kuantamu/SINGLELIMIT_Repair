using System;
using System.IO;
using TimelineActionSystem.Animation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using CustomAnimationTrack = TimelineActionSystem.Animation.AnimationTrack;

public static class TimelineAutomationSmokeBuilder
{
    private const string Root = "Assets/Tests/TimelineAutomation";
    private const string ScenePath = Root + "/TimelineAutomationSmoke.unity";
    private const string TimelinePath = Root + "/TimelineAutomationSmoke.playable";
    private const string AnimationPath = Root + "/TimelineAutomationSmoke.anim";
    private const string AvatarPath = Root + "/TimelineAutomationSmokeAvatar.asset";
    private const string PresetPath = Root + "/TimelineAutomationSmokePreset.asset";
    private const string PresetName = "TimelineAutomationSmoke";
    private const string ActionName = "SmokeAction";

    [MenuItem("Tools/SINGLELIMIT/Timeline Automation/Build Smoke Test")]
    public static void BuildSmokeTest()
    {
        try
        {
            ValidateEditorState();
            ValidateOutputPaths();
            TimelineAutomationFactory.EnsureFolder("Assets/Tests");
            TimelineAutomationFactory.EnsureFolder(Root);

            const float clipLength = 0.6f;
            TimelineAsset timeline = TimelineAutomationFactory.CreateTimelineAsset(TimelinePath, 30f);
            AnimationClip animationClip = TimelineAutomationFactory.CreateTransformAnimationClip(
                AnimationPath,
                "AnimatedBone",
                "m_LocalPosition.x",
                AnimationCurve.Linear(0f, 0f, clipLength, 0.8f),
                30f);

            CustomAnimationTrack animationTrack = TimelineAutomationFactory.AddAnimationTrack(
                timeline,
                "Smoke Animation Track");
            TimelineAutomationFactory.AddAnimationClip(
                animationTrack,
                animationClip,
                0d,
                clipLength);

            TimelineActionPreset preset = TimelineAutomationFactory.CreatePresetAsset(
                PresetPath,
                PresetName);
            TimelineAutomationFactory.RegisterPresetEntry(
                preset,
                1,
                ActionName,
                timeline,
                animationClip,
                loopAnimation: false,
                defaultSpeed: 1f,
                transitionDuration: 0f);

            Scene testScene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Additive);
            SceneManager.SetActiveScene(testScene);

            var playerObject = new GameObject("TimelineAutomationTestPlayer");
            SceneManager.MoveGameObjectToScene(playerObject, testScene);
            var animatedBone = new GameObject("AnimatedBone");
            animatedBone.transform.SetParent(playerObject.transform, false);

            Avatar avatar = AvatarBuilder.BuildGenericAvatar(playerObject, string.Empty);
            if (avatar == null || !avatar.isValid)
                throw new InvalidOperationException("Could not build a valid Generic Avatar for the test Animator.");
            avatar.name = "TimelineAutomationSmokeAvatar";
            AssetDatabase.CreateAsset(avatar, AvatarPath);

            var animator = playerObject.AddComponent<Animator>();
            animator.avatar = avatar;

            var director = playerObject.AddComponent<PlayableDirector>();
            director.playableAsset = timeline;
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            TimelineAutomationFactory.BindAnimationTrack(director, animationTrack, animator);

            var actionPlayer = playerObject.AddComponent<TimelineActionPlayer>();
            var serializedPlayer = new SerializedObject(actionPlayer);
            serializedPlayer.FindProperty("animator").objectReferenceValue = animator;
            serializedPlayer.FindProperty("eventReceiver").objectReferenceValue = null;
            SerializedProperty presets = serializedPlayer.FindProperty("presets");
            presets.arraySize = 1;
            presets.GetArrayElementAtIndex(0).objectReferenceValue = preset;
            serializedPlayer.FindProperty("initialDefaultPreset").stringValue = string.Empty;
            serializedPlayer.FindProperty("initialDefaultAction").stringValue = string.Empty;
            serializedPlayer.ApplyModifiedProperties();
            EditorUtility.SetDirty(actionPlayer);

            TimelineAutomationFactory.SaveAndValidate(
                timeline,
                animationTrack,
                animationClip,
                preset,
                ActionName);

            if (!EditorSceneManager.SaveScene(testScene, ScenePath))
                throw new IOException($"Could not save the generated test Scene: {ScenePath}");

            AssetDatabase.SaveAssets();
            Debug.Log(
                $"Timeline automation smoke setup created and validated. Scene={ScenePath}, " +
                $"Timeline={TimelinePath}, Track={animationTrack.GetType().FullName}, " +
                $"Clip={AnimationPath}, Preset={PresetPath}");
        }
        catch (Exception exception)
        {
            Debug.LogError("Timeline automation smoke setup stopped: " + exception);
        }
    }

    private static void ValidateEditorState()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Play Mode is active or about to change.");
        if (EditorApplication.isCompiling)
            throw new InvalidOperationException("Unity is compiling scripts.");

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded && scene.isDirty)
                throw new InvalidOperationException($"Dirty Scene blocks setup: {scene.path}");
        }
    }

    private static void ValidateOutputPaths()
    {
        string[] paths = { ScenePath, TimelinePath, AnimationPath, AvatarPath, PresetPath };
        foreach (string path in paths)
        {
            if (File.Exists(path) || AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new IOException($"Output already exists; refusing to overwrite: {path}");
        }
    }
}
