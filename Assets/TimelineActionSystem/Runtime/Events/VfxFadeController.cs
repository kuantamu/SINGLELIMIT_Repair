using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ParticleSystem の既存カラーを維持したまま、発生済みパーティクルの Alpha を徐々に下げる。
/// ActionEventReceiver がフェード終了後の GameObject 破棄を管理する。
/// </summary>
public sealed class VfxFadeController : MonoBehaviour
{
    private sealed class ParticleCache
    {
        public ParticleSystem system;
        public ParticleSystem.Particle[] particles;
        public readonly Dictionary<uint, float> originalAlpha = new Dictionary<uint, float>();
    }

    private readonly List<ParticleCache> caches = new List<ParticleCache>();
    private float duration;
    private float elapsed;
    private bool fading;

    public bool IsComplete { get; private set; }

    public void BeginFade(float fadeDuration)
    {
        if (fading || IsComplete)
            return;

        duration = Mathf.Max(0.001f, fadeDuration);
        elapsed = 0f;
        fading = true;

        caches.Clear();
        ParticleSystem[] systems = GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem system in systems)
        {
            var main = system.main;
            var cache = new ParticleCache
            {
                system = system,
                particles = new ParticleSystem.Particle[Mathf.Max(1, main.maxParticles)]
            };
            caches.Add(cache);

            // 新しい粒子を発生させず、現在画面に残っている粒子だけをフェードさせる。
            system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (caches.Count == 0)
            IsComplete = true;
    }

    private void Update()
    {
        if (!fading || IsComplete)
            return;

        elapsed += Time.deltaTime;
        float alphaMultiplier = 1f - Mathf.Clamp01(elapsed / duration);

        foreach (ParticleCache cache in caches)
        {
            if (cache.system == null)
                continue;

            int count = cache.system.GetParticles(cache.particles);
            for (int i = 0; i < count; i++)
            {
                ParticleSystem.Particle particle = cache.particles[i];
                uint seed = particle.randomSeed;

                if (!cache.originalAlpha.TryGetValue(seed, out float baseAlpha))
                {
                    baseAlpha = particle.startColor.a / 255f;
                    cache.originalAlpha[seed] = baseAlpha;
                }

                Color32 color = particle.startColor;
                color.a = (byte)Mathf.Clamp(
                    Mathf.RoundToInt(baseAlpha * alphaMultiplier * 255f), 0, 255);
                particle.startColor = color;
                cache.particles[i] = particle;
            }

            cache.system.SetParticles(cache.particles, count);
        }

        if (elapsed >= duration)
            IsComplete = true;
    }
}
