#if UNITY_EDITOR
using System;
using System.IO;
using TimelineActionSystem.Animation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

namespace SINGLELIMIT.Tests.BlendTreeAutomation
{
    /// <summary>Creates isolated fixtures for the BlendTree automation tests.</summary>
    public static class BlendTreeAutomationAssetBuilder
    {
        public const string Root = "Assets/Tests/BlendTreeAutomation";
        public const string ClipsFolder = Root + "/AnimationClips";
        public const string TreePath = Root + "/BlendTreeAutomationSmoke.asset";
        public const string TimelinePath = Root + "/BlendTreeAutomationSmoke.playable";
        public const string PresetPath = Root + "/BlendTreeAutomationSmokePreset.asset";
        public const string ScenePath = Root + "/BlendTreeAutomationSmoke.unity";
        public const string PresetName = "BlendTreeAutomationSmoke";
        public const string ActionName = "BlendTreeSmoke";

        [MenuItem("SINGLELIMIT/Tests/BlendTree Automation/Create Dedicated Test Assets")]
        public static void CreateDedicatedTestAssets()
        {
            string[] assetPaths =
            {
                TreePath,
                TimelinePath,
                PresetPath,
                ScenePath,
                $"{ClipsFolder}/BlendTreePose_Origin.anim",
                $"{ClipsFolder}/BlendTreePose_Right.anim",
                $"{ClipsFolder}/BlendTreePose_Up.anim"
            };
            if (Array.Exists(assetPaths, path => File.Exists(path) || AssetDatabase.LoadMainAssetAtPath(path) != null))
                throw new InvalidOperationException(
                    $"The dedicated BlendTree test path already exists. No existing data was overwritten: {Root}");

            Scene originalActiveScene = SceneManager.GetActiveScene();
            CreateFolders();

            AnimationClip leftClip = CreateClip("BlendTreePose_Origin", 0f);
            AnimationClip rightClip = CreateClip("BlendTreePose_Right", 10f);
            AnimationClip upClip = CreateClip("BlendTreePose_Up", 20f);
            AnimationBlendTree tree = CreateTree(leftClip, rightClip, upClip);
            TimelineAsset timeline = CreateTimeline(tree);
            TimelineActionPreset preset = CreatePreset(timeline);
            CreateScene(preset, originalActiveScene);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Created dedicated BlendTree automation fixtures at {Root}");
        }

        private static void CreateFolders()
        {
            CreateFolderIfMissing(Root, "Editor");
            CreateFolderIfMissing(Root, "PlayModeTests");
            CreateFolderIfMissing(Root, "AnimationClips");
        }

        private static void CreateFolderIfMissing(string parent, string name)
        {
            string path = $"{parent}/{name}";
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static AnimationClip CreateClip(string assetName, float x)
        {
            var clip = new AnimationClip
            {
                name = assetName,
                frameRate = 30f,
                wrapMode = WrapMode.Loop
            };
            clip.SetCurve(
                "AnimatedNode",
                typeof(Transform),
                "m_LocalPosition.x",
                AnimationCurve.Linear(0f, x, 1f, x));
            clip.SetCurve(
                "AnimatedNode",
                typeof(Transform),
                "m_LocalPosition.y",
                AnimationCurve.Constant(0f, 1f, 0f));
            clip.SetCurve(
                "AnimatedNode",
                typeof(Transform),
                "m_LocalPosition.z",
                AnimationCurve.Constant(0f, 1f, 0f));
            AssetDatabase.CreateAsset(clip, $"{ClipsFolder}/{assetName}.anim");
            return clip;
        }

        private static AnimationBlendTree CreateTree(
            AnimationClip origin,
            AnimationClip right,
            AnimationClip up)
        {
            var tree = ScriptableObject.CreateInstance<AnimationBlendTree>();
            tree.name = "BlendTreeAutomationSmoke";
            var serialized = new SerializedObject(tree);
            serialized.FindProperty("blendType").enumValueIndex =
                (int)AnimationBlendTreeType.SimpleDirectional2D;
            serialized.FindProperty("parameterX").stringValue = "MoveX";
            serialized.FindProperty("parameterY").stringValue = "MoveY";
            SerializedProperty children = serialized.FindProperty("children");
            children.arraySize = 3;
            SetChild(children.GetArrayElementAtIndex(0), origin, 0f, 0f);
            SetChild(children.GetArrayElementAtIndex(1), right, 1f, 0f);
            SetChild(children.GetArrayElementAtIndex(2), up, 0f, 1f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(tree, TreePath);
            EditorUtility.SetDirty(tree);
            return tree;
        }

        private static void SetChild(
            SerializedProperty child,
            AnimationClip clip,
            float x,
            float y)
        {
            child.FindPropertyRelative("animationClip").objectReferenceValue = clip;
            child.FindPropertyRelative("childBlendTree").objectReferenceValue = null;
            child.FindPropertyRelative("threshold").floatValue = x;
            child.FindPropertyRelative("positionY").floatValue = y;
            child.FindPropertyRelative("speed").floatValue = 1f;
            child.FindPropertyRelative("loop").boolValue = true;
        }

        private static TimelineAsset CreateTimeline(AnimationBlendTree tree)
        {
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            timeline.name = "BlendTreeAutomationSmoke";
            timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            timeline.fixedDuration = 2d;
            AssetDatabase.CreateAsset(timeline, TimelinePath);

            TimelineActionSystem.Animation.AnimationTrack track =
                timeline.CreateTrack<TimelineActionSystem.Animation.AnimationTrack>(null, "BlendTree Test Track");
            ConfigureTrackParameters(track);
            TimelineClip timelineClip = track.CreateClip<AnimationTimelineClip>();
            var clipAsset = (AnimationTimelineClip)timelineClip.asset;
            clipAsset.animationClip = null;
            clipAsset.blendTree = tree;
            clipAsset.layerIndex = 0;
            timelineClip.start = 0d;
            timelineClip.duration = 2d;
            timelineClip.displayName = "BlendTreeAutomationSmoke";

            EditorUtility.SetDirty(track);
            EditorUtility.SetDirty(clipAsset);
            EditorUtility.SetDirty(timeline);
            return timeline;
        }

        private static void ConfigureTrackParameters(TimelineActionSystem.Animation.AnimationTrack track)
        {
            var serialized = new SerializedObject(track);
            SerializedProperty parameters = serialized.FindProperty("parameters");
            parameters.arraySize = 2;
            SetFloatParameter(parameters.GetArrayElementAtIndex(0), "MoveX");
            SetFloatParameter(parameters.GetArrayElementAtIndex(1), "MoveY");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloatParameter(SerializedProperty parameter, string name)
        {
            parameter.FindPropertyRelative("parameterName").stringValue = name;
            parameter.FindPropertyRelative("type").enumValueIndex = (int)AnimationParameterType.Float;
            parameter.FindPropertyRelative("defaultFloat").floatValue = 0f;
            parameter.FindPropertyRelative("updateMode").enumValueIndex = (int)AnimationParameterUpdateMode.Immediate;
            parameter.FindPropertyRelative("smoothDuration").floatValue = 0f;
            parameter.FindPropertyRelative("resetMode").enumValueIndex = (int)AnimationParameterResetMode.Reset;
        }

        private static TimelineActionPreset CreatePreset(TimelineAsset timeline)
        {
            var preset = ScriptableObject.CreateInstance<TimelineActionPreset>();
            preset.name = "BlendTreeAutomationSmokePreset";
            var serialized = new SerializedObject(preset);
            serialized.FindProperty("presetName").stringValue = PresetName;
            SerializedProperty entries = serialized.FindProperty("entries");
            entries.arraySize = 1;
            SerializedProperty entry = entries.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("id").intValue = 1;
            entry.FindPropertyRelative("actionName").stringValue = ActionName;
            entry.FindPropertyRelative("timeline").objectReferenceValue = timeline;
            entry.FindPropertyRelative("loopAnimation").boolValue = true;
            entry.FindPropertyRelative("animationClip").objectReferenceValue = null;
            entry.FindPropertyRelative("defaultSpeed").floatValue = 1f;
            entry.FindPropertyRelative("transitionDuration").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(preset, PresetPath);
            EditorUtility.SetDirty(preset);
            return preset;
        }

        private static void CreateScene(TimelineActionPreset preset, Scene originalActiveScene)
        {
            Scene testScene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Additive);
            try
            {
                var playerObject = new GameObject("BlendTreeAutomationTestPlayer");
                var animatedNode = new GameObject("AnimatedNode");
                animatedNode.transform.SetParent(playerObject.transform, false);
                Animator animator = playerObject.AddComponent<Animator>();
                TimelineActionPlayer player = playerObject.AddComponent<TimelineActionPlayer>();

                var directorPreviewObject = new GameObject("TimelineDirectorBinding");
                var directorAnimatedNode = new GameObject("AnimatedNode");
                directorAnimatedNode.transform.SetParent(directorPreviewObject.transform, false);
                Animator directorAnimator = directorPreviewObject.AddComponent<Animator>();
                TimelineAsset timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath);
                TimelineActionSystem.Animation.AnimationTrack animationTrack = null;
                foreach (TrackAsset track in timeline.GetOutputTracks())
                {
                    if (track is TimelineActionSystem.Animation.AnimationTrack customTrack)
                    {
                        animationTrack = customTrack;
                        break;
                    }
                }
                if (animationTrack == null)
                    throw new InvalidOperationException("Dedicated Timeline is missing its custom AnimationTrack.");
                playerObject.GetComponent<PlayableDirector>().SetGenericBinding(animationTrack, directorAnimator);

                var serialized = new SerializedObject(player);
                serialized.FindProperty("animator").objectReferenceValue = animator;
                SerializedProperty presets = serialized.FindProperty("presets");
                presets.arraySize = 1;
                presets.GetArrayElementAtIndex(0).objectReferenceValue = preset;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                EditorSceneManager.SaveScene(testScene, ScenePath);
            }
            finally
            {
                if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
                    SceneManager.SetActiveScene(originalActiveScene);
                if (testScene.IsValid() && testScene.isLoaded)
                    EditorSceneManager.CloseScene(testScene, true);
            }
        }
    }
}
#endif
