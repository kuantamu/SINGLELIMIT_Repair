
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Timeline;
using TimelineActionSystem.Animation;

[CustomEditor(typeof(AnimationTimelineClip))]
public class AnimationTimelineClipEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUI.BeginChangeCheck();

        DrawDefaultInspector();

        bool changed = EditorGUI.EndChangeCheck();

        serializedObject.ApplyModifiedProperties();

        if (changed)
        {
            EditorApplication.delayCall += UpdateTimelineDuration;
        }
    }

    private void UpdateTimelineDuration()
    {
        var asset = target as AnimationTimelineClip;

        if (asset == null)
            return;

        TimelineAsset timeline =
            TimelineEditor.inspectedAsset as TimelineAsset;

        if (timeline == null)
            return;

        bool updated = false;

        foreach (var track in timeline.GetOutputTracks())
        {
            foreach (var clip in track.GetClips())
            {
                if (clip.asset != asset)
                    continue;

                double newDuration = asset.duration;

                if (System.Math.Abs(
                    clip.duration - newDuration) < 0.0001)
                    continue;

                Undo.RecordObject(
                    track,
                    "Update Animation Clip Duration");

                clip.duration = newDuration;

                EditorUtility.SetDirty(track);

                updated = true;
            }
        }

        if (updated)
        {
            EditorUtility.SetDirty(timeline);
            TimelineEditor.Refresh(
                RefreshReason.ContentsModified);
        }
    }
}
#endif
