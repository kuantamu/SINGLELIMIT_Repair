using System;
using System.IO;
using TimelineActionSystem.Animation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

public static class TimelineActionEventVfxSmokeBuilder
{
    private const string Root = "Assets/Tests/TimelineAutomation";
    private const string ScenePath = Root + "/TimelineActionEventVfxSmoke.unity";
    private const string TimelinePath = Root + "/TimelineActionEventVfxSmoke.playable";
    private const string PresetPath = Root + "/TimelineActionEventVfxSmokePreset.asset";
    private const string VfxPrefabPath = Root + "/TimelineAutomationSmokeVfx.prefab";
    private const string PresetName = "TimelineActionEventVfxSmoke";
    private const string ActionName = "VfxSmoke";
    private const double ClipStart = 0.25d;
    private const double TimelineClipDuration = 0.4d;
    private const float EffectDuration = 10f;

    [MenuItem("Tools/SINGLELIMIT/Timeline Automation/Build Action Event VFX Smoke Test")]
    public static void BuildSmokeTest()
    {
        try
        {
            ValidateEditorState();
            ValidateInputsAndOutputPaths();
            TimelineAutomationFactory.EnsureFolder("Assets/Tests");
            TimelineAutomationFactory.EnsureFolder(Root);

            GameObject effectPrefab = CreateVfxPrefab();
            TimelineAsset timeline = TimelineAutomationFactory.CreateTimelineAsset(TimelinePath, 30f);
            ActionEventTrack eventTrack = TimelineAutomationFactory.AddActionEventTrack(
                timeline,
                "Smoke VFX Event Track");
            TimelineClip timelineClip = TimelineAutomationFactory.AddActionEventClip(
                eventTrack,
                ActionEventType.PlayVfx,
                ClipStart,
                TimelineClipDuration,
                effectPrefab: effectPrefab,
                effectDuration: EffectDuration,
                stopWhenClipEnds: true,
                remainAfterClipEnds: false,
                fadeOutDuration: 0f);
            var eventClip = (ActionEventClip)timelineClip.asset;

            AnimationClip animationClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                Root + "/TimelineAutomationSmoke.anim");
            Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>(
                Root + "/TimelineAutomationSmokeAvatar.asset");
            if (animationClip == null || avatar == null || !avatar.isValid)
                throw new InvalidOperationException("The existing Timeline smoke AnimationClip or Avatar is missing/invalid.");

            TimelineActionPreset preset = TimelineAutomationFactory.CreatePresetAsset(
                PresetPath,
                PresetName);
            TimelineAutomationFactory.RegisterPresetEntry(
                preset,
                1,
                ActionName,
                timeline,
                animationClip,
                loopAnimation: true,
                defaultSpeed: 1f,
                transitionDuration: 0f);

            Scene testScene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Additive);
            SceneManager.SetActiveScene(testScene);

            var playerObject = new GameObject("TimelineActionEventVfxTestPlayer");
            SceneManager.MoveGameObjectToScene(playerObject, testScene);

            var animatedBone = new GameObject("AnimatedBone");
            animatedBone.transform.SetParent(playerObject.transform, false);
            var effectRoot = new GameObject("TestVfxRoot");
            effectRoot.transform.SetParent(playerObject.transform, false);

            var animator = playerObject.AddComponent<Animator>();
            animator.avatar = avatar;

            var director = playerObject.AddComponent<PlayableDirector>();
            director.playableAsset = timeline;
            director.timeUpdateMode = DirectorUpdateMode.Manual;
            director.playOnAwake = false;

            var receiver = playerObject.AddComponent<ActionEventReceiver>();
            var receiverProperties = new SerializedObject(receiver);
            receiverProperties.FindProperty("effectRoot").objectReferenceValue = effectRoot.transform;
            receiverProperties.FindProperty("audioSource").objectReferenceValue = null;
            receiverProperties.FindProperty("attackRoot").objectReferenceValue = effectRoot.transform;
            receiverProperties.FindProperty("attacker").objectReferenceValue = null;
            receiverProperties.FindProperty("debugLog").boolValue = false;
            receiverProperties.ApplyModifiedProperties();

            var actionPlayer = playerObject.AddComponent<TimelineActionPlayer>();
            var playerProperties = new SerializedObject(actionPlayer);
            playerProperties.FindProperty("animator").objectReferenceValue = animator;
            playerProperties.FindProperty("eventReceiver").objectReferenceValue = receiver;
            SerializedProperty presets = playerProperties.FindProperty("presets");
            presets.arraySize = 1;
            presets.GetArrayElementAtIndex(0).objectReferenceValue = preset;
            playerProperties.FindProperty("initialDefaultPreset").stringValue = string.Empty;
            playerProperties.FindProperty("initialDefaultAction").stringValue = string.Empty;
            playerProperties.ApplyModifiedProperties();

            TimelineAutomationFactory.BindActionEventTrack(director, eventTrack, receiver);
            EditorUtility.SetDirty(actionPlayer);
            EditorUtility.SetDirty(receiver);

            TimelineAutomationFactory.SaveAndValidateActionEvent(
                timeline,
                eventTrack,
                eventClip,
                effectPrefab,
                ClipStart,
                TimelineClipDuration,
                EffectDuration,
                director,
                receiver);

            if (!EditorSceneManager.SaveScene(testScene, ScenePath))
                throw new IOException($"Could not save the generated test Scene: {ScenePath}");
            if (testScene.isDirty)
                throw new IOException("The generated test Scene remained Dirty after saving.");

            Debug.Log(
                $"Action Event VFX smoke setup created and validated. Scene={ScenePath}, " +
                $"Timeline={TimelinePath}, Track={eventTrack.GetType().FullName}, " +
                $"ClipStart={timelineClip.start:F2}, ClipDuration={timelineClip.duration:F2}, " +
                $"EffectDuration={eventClip.effectDuration:F2}, EffectPrefab={VfxPrefabPath}, Preset={PresetPath}");
        }
        catch (Exception exception)
        {
            Debug.LogError("Action Event VFX smoke setup stopped: " + exception);
        }
    }

    private static GameObject CreateVfxPrefab()
    {
        Scene previewScene = EditorSceneManager.NewPreviewScene();
        GameObject root = null;
        try
        {
            root = new GameObject("TimelineAutomationSmokeVfx");
            SceneManager.MoveGameObjectToScene(root, previewScene);

            var particleSystem = root.AddComponent<ParticleSystem>();
            var main = particleSystem.main;
            main.duration = EffectDuration;
            main.loop = true;
            main.startLifetime = EffectDuration;
            main.startSpeed = 0f;
            main.startSize = 0.25f;
            main.startColor = new Color(0.15f, 0.65f, 1f, 1f);
            main.playOnAwake = true;
            main.maxParticles = 64;

            var emission = particleSystem.emission;
            emission.rateOverTime = 12f;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, VfxPrefabPath);
            if (prefab == null)
                throw new IOException("Unity did not create the test VFX Prefab.");
            return prefab;
        }
        finally
        {
            if (root != null)
                UnityEngine.Object.DestroyImmediate(root);
            EditorSceneManager.ClosePreviewScene(previewScene);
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

    private static void ValidateInputsAndOutputPaths()
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "/TimelineAutomationSmoke.anim") == null)
            throw new FileNotFoundException("Build the base Timeline smoke test first; its test AnimationClip is required.");

        string[] outputs = { ScenePath, TimelinePath, PresetPath, VfxPrefabPath };
        foreach (string path in outputs)
        {
            if (File.Exists(path) || AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new IOException($"Output already exists; refusing to overwrite: {path}");
        }
    }
}
