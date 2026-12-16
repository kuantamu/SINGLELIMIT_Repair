using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;

namespace SINGLELIMIT.Tests.BlendTreeAutomation
{
    public sealed class BlendTreeEvaluatorEditModeTests
    {
        private const string TreePath = "Assets/Tests/BlendTreeAutomation/BlendTreeAutomationSmoke.asset";
        private const string TimelinePath = "Assets/Tests/BlendTreeAutomation/BlendTreeAutomationSmoke.playable";

        [Test]
        public void GeneratedTreeAndTimelineReferencesAreValidAndWeightsMatchTheExistingEvaluator()
        {
            ScriptableObject tree = AssetDatabase.LoadAssetAtPath<ScriptableObject>(TreePath);
            Assert.That(tree, Is.Not.Null, "Dedicated BlendTree asset was not generated.");
            Assert.That(tree.GetType().Name, Is.EqualTo("AnimationBlendTree"));
            Assert.That(GetProperty(tree, "BlendType").ToString(), Is.EqualTo("SimpleDirectional2D"));
            Assert.That(GetProperty(tree, "ParameterX"), Is.EqualTo("MoveX"));
            Assert.That(GetProperty(tree, "ParameterY"), Is.EqualTo("MoveY"));

            var children = GetProperty(tree, "Children") as IEnumerable;
            Assert.That(children, Is.Not.Null);
            object[] childList = children.Cast<object>().ToArray();
            Assert.That(childList.Length, Is.EqualTo(3));
            AssertChild(childList[0], "BlendTreePose_Origin", 0f, 0f);
            AssertChild(childList[1], "BlendTreePose_Right", 1f, 0f);
            AssertChild(childList[2], "BlendTreePose_Up", 0f, 1f);

            TimelineAsset timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath);
            Assert.That(timeline, Is.Not.Null, "Dedicated TimelineAsset was not generated.");
            TrackAsset track = timeline.GetOutputTracks().SingleOrDefault(item => item.GetType().Name == "AnimationTrack");
            Assert.That(track, Is.Not.Null, "Timeline does not contain the custom AnimationTrack.");
            TimelineClip clip = track.GetClips().SingleOrDefault();
            Assert.That(clip, Is.Not.Null, "Custom AnimationTrack does not contain exactly one clip.");
            FieldInfo blendTreeField = clip.asset.GetType().GetField("blendTree");
            Assert.That(blendTreeField, Is.Not.Null);
            Assert.That(blendTreeField.GetValue(clip.asset), Is.SameAs(tree),
                "Timeline AnimationTimelineClip does not reference the generated BlendTree Asset.");

            AssertWeights(EvaluateWeights(tree, 0f, 0f), 1f, 0f, 0f);
            AssertWeights(EvaluateWeights(tree, 1f, 0f), 0f, 1f, 0f);

            // The existing 2D evaluator uses normalized inverse distance for every 2D mode.
            Vector2 midpoint = new Vector2(0.5f, 0f);
            float inverseOrigin = 1f / Vector2.Distance(midpoint, Vector2.zero);
            float inverseRight = 1f / Vector2.Distance(midpoint, Vector2.right);
            float inverseUp = 1f / Vector2.Distance(midpoint, Vector2.up);
            float inverseTotal = inverseOrigin + inverseRight + inverseUp;
            AssertWeights(EvaluateWeights(tree, midpoint.x, midpoint.y),
                inverseOrigin / inverseTotal,
                inverseRight / inverseTotal,
                inverseUp / inverseTotal);
        }

        private static void AssertChild(object child, string clipName, float x, float y)
        {
            AnimationClip clip = child.GetType().GetField("animationClip").GetValue(child) as AnimationClip;
            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.name, Is.EqualTo(clipName));
            Assert.That((float)child.GetType().GetField("threshold").GetValue(child), Is.EqualTo(x));
            Assert.That((float)child.GetType().GetField("positionY").GetValue(child), Is.EqualTo(y));
            Assert.That((bool)child.GetType().GetProperty("IsValid").GetValue(child), Is.True);
        }

        private static float[] EvaluateWeights(ScriptableObject tree, float x, float y)
        {
            Type parameterType = FindType("AnimationParameterData");
            Type controllerType = FindType("TimelineActionSystem.Animation.AnimationParameterController");
            Type evaluatorType = FindType("TimelineActionSystem.Animation.AnimationBlendTreeEvaluator");
            Assert.That(parameterType, Is.Not.Null);
            Assert.That(controllerType, Is.Not.Null);
            Assert.That(evaluatorType, Is.Not.Null);

            Array definitions = Array.CreateInstance(parameterType, 2);
            definitions.SetValue(CreateFloatDefinition(parameterType, "MoveX"), 0);
            definitions.SetValue(CreateFloatDefinition(parameterType, "MoveY"), 1);
            ConstructorInfo constructor = controllerType.GetConstructors()
                .Single(item => item.GetParameters().Length == 1);
            object controller = constructor.Invoke(new object[] { definitions });
            MethodInfo setFloat = controllerType.GetMethod("SetFloat");
            Assert.That((bool)setFloat.Invoke(controller, new object[] { "MoveX", x }), Is.True);
            Assert.That((bool)setFloat.Invoke(controller, new object[] { "MoveY", y }), Is.True);

            MethodInfo evaluate = evaluatorType.GetMethod("Evaluate", BindingFlags.Public | BindingFlags.Static);
            Assert.That(evaluate, Is.Not.Null);
            return (float[])evaluate.Invoke(null, new[] { tree, controller });
        }

        private static object CreateFloatDefinition(Type parameterType, string name)
        {
            object definition = Activator.CreateInstance(parameterType);
            parameterType.GetField("parameterName").SetValue(definition, name);
            parameterType.GetField("type").SetValue(definition, Enum.ToObject(
                parameterType.GetField("type").FieldType, 0));
            parameterType.GetField("updateMode").SetValue(definition, Enum.ToObject(
                parameterType.GetField("updateMode").FieldType, 0));
            return definition;
        }

        private static void AssertWeights(float[] actual, float a, float b, float c)
        {
            Assert.That(actual, Has.Length.EqualTo(3));
            Assert.That(actual[0], Is.EqualTo(a).Within(0.0001f));
            Assert.That(actual[1], Is.EqualTo(b).Within(0.0001f));
            Assert.That(actual[2], Is.EqualTo(c).Within(0.0001f));
            Assert.That(actual.Sum(), Is.EqualTo(1f).Within(0.0001f));
        }

        private static object GetProperty(object target, string name) =>
            target.GetType().GetProperty(name).GetValue(target);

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
    }
}
