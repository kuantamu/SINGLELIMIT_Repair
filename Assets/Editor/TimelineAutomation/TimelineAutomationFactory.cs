using System;
using System.IO;
using System.Linq;
using TimelineActionSystem.Animation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using CustomAnimationTrack = TimelineActionSystem.Animation.AnimationTrack;

/// <summary>
/// Editor-only helpers for authoring the existing SINGLELIMIT Timeline Action System.
/// These methods create Unity's existing TimelineActionSystem assets and do not
/// provide a parallel playback implementation.
/// </summary>
public static class TimelineAutomationFactory
{
    public static TimelineAsset CreateTimelineAsset(string assetPath, float frameRate = 60f)
    {
        ValidateNewAssetPath<TimelineAsset>(assetPath);
        if (frameRate <= 0f)
            throw new ArgumentOutOfRangeException(nameof(frameRate));

        var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
        timeline.name = Path.GetFileNameWithoutExtension(assetPath);
        AssetDatabase.CreateAsset(timeline, assetPath);
        timeline.editorSettings.frameRate = frameRate;
        EditorUtility.SetDirty(timeline);
        return timeline;
    }

    public static CustomAnimationTrack AddAnimationTrack(TimelineAsset timeline, string trackName)
    {
        if (timeline == null)
            throw new ArgumentNullException(nameof(timeline));

        var track = timeline.CreateTrack<CustomAnimationTrack>(null, trackName);
        EditorUtility.SetDirty(timeline);
        EditorUtility.SetDirty(track);
        return track;
    }

    public static ActionEventTrack AddActionEventTrack(TimelineAsset timeline, string trackName)
    {
        if (timeline == null)
            throw new ArgumentNullException(nameof(timeline));

        var track = timeline.CreateTrack<ActionEventTrack>(null, trackName);
        EditorUtility.SetDirty(timeline);
        EditorUtility.SetDirty(track);
        return track;
    }

    public static AnimationClip CreateTransformAnimationClip(
        string assetPath,
        string transformPath,
        string propertyName,
        AnimationCurve curve,
        float frameRate = 30f)
    {
        ValidateNewAssetPath<AnimationClip>(assetPath);
        if (curve == null)
            throw new ArgumentNullException(nameof(curve));
        if (frameRate <= 0f)
            throw new ArgumentOutOfRangeException(nameof(frameRate));

        var clip = new AnimationClip
        {
            name = Path.GetFileNameWithoutExtension(assetPath),
            frameRate = frameRate
        };
        AnimationUtility.SetEditorCurve(
            clip,
            EditorCurveBinding.FloatCurve(transformPath, typeof(Transform), propertyName),
            curve);
        AssetDatabase.CreateAsset(clip, assetPath);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    public static TimelineClip AddAnimationClip(
        CustomAnimationTrack track,
        AnimationClip animationClip,
        double start,
        double duration,
        int layerIndex = 0)
    {
        if (track == null)
            throw new ArgumentNullException(nameof(track));
        if (animationClip == null)
            throw new ArgumentNullException(nameof(animationClip));
        ValidateClipTiming(start, duration);

        TimelineClip timelineClip = track.CreateClip<AnimationTimelineClip>();
        var clipAsset = (AnimationTimelineClip)timelineClip.asset;
        clipAsset.animationClip = animationClip;
        clipAsset.blendTree = null;
        clipAsset.layerIndex = layerIndex;
        clipAsset.UpdateFrameRange();
        timelineClip.start = start;
        timelineClip.duration = duration;

        EditorUtility.SetDirty(clipAsset);
        EditorUtility.SetDirty(track);
        EditorUtility.SetDirty(track.timelineAsset);
        return timelineClip;
    }

    public static TimelineClip AddActionEventClip(
        ActionEventTrack track,
        ActionEventType eventType,
        double start,
        double duration,
        GameObject effectPrefab = null,
        AudioClip audioClip = null,
        float effectDuration = -1f,
        bool stopWhenClipEnds = true,
        bool remainAfterClipEnds = false,
        float remainDuration = 1f,
        float fadeOutDuration = 0.5f,
        float effectSpeed = 1f)
    {
        if (track == null)
            throw new ArgumentNullException(nameof(track));
        ValidateClipTiming(start, duration);

        TimelineClip timelineClip = track.CreateClip<ActionEventClip>();
        var clipAsset = (ActionEventClip)timelineClip.asset;
        clipAsset.eventType = eventType;
        clipAsset.effectPrefab = effectPrefab;
        clipAsset.audioClip = audioClip;
        clipAsset.effectDuration = Mathf.Max(
            0.01f,
            effectDuration > 0f ? effectDuration : (float)duration);
        clipAsset.effectSpeed = Mathf.Max(0.01f, effectSpeed);
        clipAsset.stopWhenClipEnds = stopWhenClipEnds;
        clipAsset.remainAfterClipEnds = remainAfterClipEnds;
        clipAsset.remainDuration = Mathf.Max(0f, remainDuration);
        clipAsset.fadeOutDuration = Mathf.Max(0f, fadeOutDuration);
        timelineClip.start = start;
        timelineClip.duration = duration;

        EditorUtility.SetDirty(clipAsset);
        EditorUtility.SetDirty(track);
        EditorUtility.SetDirty(track.timelineAsset);
        return timelineClip;
    }

    public static void SaveAndValidateActionEvent(
        TimelineAsset timeline,
        ActionEventTrack track,
        ActionEventClip expectedClip,
        GameObject expectedEffectPrefab,
        double expectedStart,
        double expectedClipDuration,
        float expectedEffectDuration,
        PlayableDirector director,
        ActionEventReceiver receiver)
    {
        if (timeline == null || track == null || expectedClip == null ||
            director == null || receiver == null)
            throw new ArgumentNullException("Action Event validation received a null object.");

        AssetDatabase.SaveAssets();

        string timelinePath = AssetDatabase.GetAssetPath(timeline);
        var loadedTimeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(timelinePath);
        if (loadedTimeline != timeline)
            throw new InvalidOperationException("TimelineAsset could not be read back from its saved path.");
        if (!loadedTimeline.GetOutputTracks().Any(output => output == track && output.GetType() == typeof(ActionEventTrack)))
            throw new InvalidOperationException("ActionEventTrack was not found on the saved TimelineAsset.");

        TimelineClip clip = track.GetClips().FirstOrDefault(item => item.asset == expectedClip);
        if (clip == null)
            throw new InvalidOperationException("ActionEventClip was not found on the ActionEventTrack.");
        if (Math.Abs(clip.start - expectedStart) > 0.0001d ||
            Math.Abs(clip.duration - expectedClipDuration) > 0.0001d)
            throw new InvalidOperationException("ActionEventClip start/duration did not match the requested values.");
        if (expectedClip.eventType != ActionEventType.PlayVfx ||
            expectedClip.effectPrefab != expectedEffectPrefab ||
            Math.Abs(expectedClip.effectDuration - expectedEffectDuration) > 0.0001f)
            throw new InvalidOperationException("ActionEventClip VFX settings did not match the requested values.");
        if (director.GetGenericBinding(track) != receiver)
            throw new InvalidOperationException("ActionEventTrack is not bound to the expected ActionEventReceiver.");

        var savedSubAssets = AssetDatabase.LoadAllAssetsAtPath(timelinePath);
        if (!savedSubAssets.Contains(track) || !savedSubAssets.Contains(expectedClip))
            throw new InvalidOperationException("ActionEventTrack or ActionEventClip was not saved as a Timeline subasset.");
    }

    public static TimelineActionPreset CreatePresetAsset(string assetPath, string presetName)
    {
        ValidateNewAssetPath<TimelineActionPreset>(assetPath);
        if (string.IsNullOrWhiteSpace(presetName))
            throw new ArgumentException("Preset name is required.", nameof(presetName));

        var preset = ScriptableObject.CreateInstance<TimelineActionPreset>();
        preset.name = Path.GetFileNameWithoutExtension(assetPath);
        AssetDatabase.CreateAsset(preset, assetPath);

        var serializedPreset = new SerializedObject(preset);
        serializedPreset.FindProperty("presetName").stringValue = presetName;
        serializedPreset.ApplyModifiedProperties();
        EditorUtility.SetDirty(preset);
        return preset;
    }

    public static void RegisterPresetEntry(
        TimelineActionPreset preset,
        int id,
        string actionName,
        TimelineAsset timeline,
        AnimationClip animationClip,
        bool loopAnimation = false,
        float defaultSpeed = 1f,
        float transitionDuration = 0f)
    {
        if (preset == null)
            throw new ArgumentNullException(nameof(preset));
        if (string.IsNullOrWhiteSpace(actionName))
            throw new ArgumentException("Action name is required.", nameof(actionName));
        if (timeline == null)
            throw new ArgumentNullException(nameof(timeline));
        if (defaultSpeed < 0.01f)
            throw new ArgumentOutOfRangeException(nameof(defaultSpeed));
        if (transitionDuration < 0f)
            throw new ArgumentOutOfRangeException(nameof(transitionDuration));

        var serializedPreset = new SerializedObject(preset);
        SerializedProperty entries = serializedPreset.FindProperty("entries");
        int index = entries.arraySize;
        entries.InsertArrayElementAtIndex(index);

        SerializedProperty entry = entries.GetArrayElementAtIndex(index);
        entry.FindPropertyRelative("id").intValue = id;
        entry.FindPropertyRelative("actionName").stringValue = actionName;
        entry.FindPropertyRelative("timeline").objectReferenceValue = timeline;
        entry.FindPropertyRelative("loopAnimation").boolValue = loopAnimation;
        entry.FindPropertyRelative("animationClip").objectReferenceValue = animationClip;
        entry.FindPropertyRelative("defaultSpeed").floatValue = defaultSpeed;
        entry.FindPropertyRelative("transitionDuration").floatValue = transitionDuration;

        serializedPreset.ApplyModifiedProperties();
        EditorUtility.SetDirty(preset);
    }

    public static void BindAnimationTrack(
        PlayableDirector director,
        CustomAnimationTrack track,
        Animator animator)
    {
        BindTrack(director, track, animator);
    }

    public static void BindActionEventTrack(
        PlayableDirector director,
        ActionEventTrack track,
        ActionEventReceiver receiver)
    {
        BindTrack(director, track, receiver);
    }

    public static void BindTrack(
        PlayableDirector director,
        TrackAsset track,
        UnityEngine.Object binding)
    {
        if (director == null)
            throw new ArgumentNullException(nameof(director));
        if (track == null)
            throw new ArgumentNullException(nameof(track));
        if (binding == null)
            throw new ArgumentNullException(nameof(binding));

        Undo.RecordObject(director, "Bind Timeline Track");
        director.SetGenericBinding(track, binding);
        EditorUtility.SetDirty(director);
    }

    public static void SaveAndValidate(
        TimelineAsset timeline,
        CustomAnimationTrack expectedTrack,
        AnimationClip expectedAnimationClip,
        TimelineActionPreset preset,
        string expectedActionName)
    {
        if (timeline == null || expectedTrack == null || expectedAnimationClip == null || preset == null)
            throw new ArgumentNullException("Generated Timeline validation received a null asset.");

        AssetDatabase.SaveAssets();

        string timelinePath = AssetDatabase.GetAssetPath(timeline);
        var loadedTimeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(timelinePath);
        if (loadedTimeline != timeline)
            throw new InvalidOperationException("TimelineAsset could not be read back from its saved path.");
        if (!loadedTimeline.GetOutputTracks().Any(track => track == expectedTrack && track.GetType() == typeof(CustomAnimationTrack)))
            throw new InvalidOperationException("The custom AnimationTrack was not found on the saved TimelineAsset.");

        TimelineClip generatedClip = expectedTrack.GetClips().FirstOrDefault(clip =>
            clip.asset is AnimationTimelineClip animationAsset &&
            animationAsset.animationClip == expectedAnimationClip);
        if (generatedClip == null)
            throw new InvalidOperationException("The AnimationTimelineClip reference was not found on the saved track.");
        if (Math.Abs(generatedClip.duration - expectedAnimationClip.length) > 0.05d)
            throw new InvalidOperationException("The Timeline clip duration does not match the generated animation length.");

        TimelineActionPreset.Entry entry = preset.Entries.FirstOrDefault(item =>
            item != null && item.actionName == expectedActionName);
        if (entry == null || entry.timeline != loadedTimeline || entry.animationClip != expectedAnimationClip)
            throw new InvalidOperationException("The TimelineActionPreset entry did not retain its Timeline/AnimationClip references.");

        var savedSubAssets = AssetDatabase.LoadAllAssetsAtPath(timelinePath);
        if (!savedSubAssets.Contains(expectedTrack) || !savedSubAssets.Contains(generatedClip.asset))
            throw new InvalidOperationException("The Track or PlayableAsset subasset was not saved inside the TimelineAsset.");
    }

    public static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
            return;

        string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
        string folderName = Path.GetFileName(folderPath);
        if (string.IsNullOrEmpty(parent) || !AssetDatabase.IsValidFolder(parent))
            throw new DirectoryNotFoundException($"Parent folder does not exist: {parent}");

        AssetDatabase.CreateFolder(parent, folderName);
    }

    private static void ValidateNewAssetPath<T>(string assetPath) where T : UnityEngine.Object
    {
        if (string.IsNullOrWhiteSpace(assetPath) || !assetPath.StartsWith("Assets/", StringComparison.Ordinal))
            throw new ArgumentException("Asset path must be project-relative and under Assets/.", nameof(assetPath));
        if (!AssetDatabase.IsValidFolder(Path.GetDirectoryName(assetPath)?.Replace('\\', '/')))
            throw new DirectoryNotFoundException($"Asset folder does not exist: {Path.GetDirectoryName(assetPath)}");
        if (AssetDatabase.LoadAssetAtPath<T>(assetPath) != null || File.Exists(assetPath))
            throw new IOException($"Refusing to overwrite an existing asset: {assetPath}");
    }

    private static void ValidateClipTiming(double start, double duration)
    {
        if (start < 0d)
            throw new ArgumentOutOfRangeException(nameof(start));
        if (duration <= 0d)
            throw new ArgumentOutOfRangeException(nameof(duration));
    }
}
