using System;
using System.Collections.Generic;
using UnityEngine;

namespace TimelineActionSystem.Animation
{
    /// <summary>Trackに定義されたパラメータの実行時管理。</summary>
    public sealed class AnimationParameterController
    {
        private sealed class Value
        {
            public AnimationParameterData Definition;
            public float Float, Target, Start;
            public float Elapsed;
            public int Int;
            public bool Bool, Trigger;
        }

        private readonly Dictionary<string, Value> values =
            new Dictionary<string, Value>(StringComparer.Ordinal);

        public AnimationParameterController(IReadOnlyList<AnimationParameterData> definitions)
        {
            if (definitions == null) return;
            foreach (var d in definitions)
            {
                if (d == null || string.IsNullOrWhiteSpace(d.parameterName)) continue;
                if (values.ContainsKey(d.parameterName))
                {
                    Debug.LogWarning("重複したAnimation Parameter: " + d.parameterName);
                    continue;
                }
                values.Add(d.parameterName, new Value {
                    Definition = d, Float = d.defaultFloat, Target = d.defaultFloat,
                    Int = d.defaultInt, Bool = d.defaultBool
                });
            }
        }

        public bool SetFloat(string name, float value)
        {
            if (!Try(name, AnimationParameterType.Float, out var p)) return false;
            if (p.Definition.updateMode == AnimationParameterUpdateMode.Immediate ||
                p.Definition.smoothDuration <= 0f)
            {
                p.Float = p.Target = value;
                p.Elapsed = 0f;
            }
            else
            {
                p.Start = p.Float;
                p.Target = value;
                p.Elapsed = 0f;
            }
            return true;
        }

        public bool SetInt(string name, int value)
        { if (!Try(name, AnimationParameterType.Int, out var p)) return false; p.Int = value; return true; }

        public bool SetBool(string name, bool value)
        { if (!Try(name, AnimationParameterType.Bool, out var p)) return false; p.Bool = value; return true; }

        public bool SetTrigger(string name)
        { if (!Try(name, AnimationParameterType.Trigger, out var p)) return false; p.Trigger = true; return true; }

        public bool ResetTrigger(string name)
        { if (!Try(name, AnimationParameterType.Trigger, out var p)) return false; p.Trigger = false; return true; }

        /// <summary>Triggerを一度だけ取得して消費する。</summary>
        public bool ConsumeTrigger(string name)
        {
            if (!Try(name, AnimationParameterType.Trigger, out var p) || !p.Trigger) return false;
            p.Trigger = false;
            return true;
        }

        public bool TryGetFloat(string name, out float value)
        { value = 0; if (!Try(name, AnimationParameterType.Float, out var p)) return false; value = p.Float; return true; }

        public bool TryGetInt(string name, out int value)
        { value = 0; if (!Try(name, AnimationParameterType.Int, out var p)) return false; value = p.Int; return true; }

        public bool TryGetBool(string name, out bool value)
        { value = false; if (!Try(name, AnimationParameterType.Bool, out var p)) return false; value = p.Bool; return true; }

        public bool IsTriggerSet(string name) =>
            Try(name, AnimationParameterType.Trigger, out var p) && p.Trigger;

        public void Update(float deltaTime)
        {
            foreach (var p in values.Values)
            {
                if (p.Definition.type != AnimationParameterType.Float ||
                    p.Definition.updateMode != AnimationParameterUpdateMode.Smooth ||
                    p.Definition.smoothDuration <= 0f ||
                    Mathf.Approximately(p.Float, p.Target)) continue;

                p.Elapsed = Mathf.Min(p.Definition.smoothDuration, p.Elapsed + deltaTime);
                float t = Mathf.Clamp01(p.Elapsed / p.Definition.smoothDuration);
                if (p.Definition.smoothCurve != null)
                    t = Mathf.Clamp01(p.Definition.smoothCurve.Evaluate(t));
                p.Float = Mathf.LerpUnclamped(p.Start, p.Target, t);
            }
        }

        public void ResetForPlayback()
        {
            foreach (var p in values.Values)
            {
                if (p.Definition.resetMode != AnimationParameterResetMode.Reset) continue;
                p.Float = p.Target = p.Definition.defaultFloat;
                p.Int = p.Definition.defaultInt;
                p.Bool = p.Definition.defaultBool;
                p.Trigger = false;
                p.Elapsed = 0f;
                p.Start = p.Float;
            }
        }

        private bool Try(string name, AnimationParameterType type, out Value value)
        {
            value = null;
            if (string.IsNullOrEmpty(name) || !values.TryGetValue(name, out var p)) return false;
            if (p.Definition.type != type)
            {
                Debug.LogWarning($"Animation Parameter '{name}' の型が違います。定義:{p.Definition.type} 要求:{type}");
                return false;
            }
            value = p;
            return true;
        }
    }
}
