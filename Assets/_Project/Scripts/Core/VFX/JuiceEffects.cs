using System.Collections;
using UnityEngine;

namespace Core.VFX
{
    /// <summary>
    /// Lightweight runtime VFX helper for placement sparkles, win confetti,
    /// and smooth CanvasGroup panel transitions without requiring prefab setup.
    /// </summary>
    public static class JuiceEffects
    {
        public static void SpawnSparkles(Vector3 worldPos, Sprite sparkleSprite, Color tint)
        {
            GameObject go = new GameObject("VFX_Sparkles");
            go.transform.position = new Vector3(worldPos.x, worldPos.y, -1f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            main.startColor = new ParticleSystem.MinMaxGradient(tint, Color.white);
            main.gravityModifier = -0.2f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 60;
            if (sparkleSprite != null)
            {
                Material mat = new Material(Shader.Find("Sprites/Default"));
                mat.mainTexture = sparkleSprite.texture;
                renderer.material = mat;
            }

            ps.Play();
        }

        public static void SpawnConfetti(Vector3 worldPos, Sprite particleSprite)
        {
            GameObject go = new GameObject("VFX_Confetti");
            go.transform.position = new Vector3(worldPos.x, worldPos.y, -1.5f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1.2f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.85f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.35f, 0.42f), 0f),
                    new GradientColorKey(new Color(1f, 0.84f, 0.22f), 0.33f),
                    new GradientColorKey(new Color(0.32f, 0.82f, 0.48f), 0.66f),
                    new GradientColorKey(new Color(0.34f, 0.68f, 0.98f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
            main.startColor = new ParticleSystem.MinMaxGradient(grad);

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 45f;
            shape.radius = 0.6f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 70;
            if (particleSprite != null)
            {
                Material mat = new Material(Shader.Find("Sprites/Default"));
                mat.mainTexture = particleSprite.texture;
                renderer.material = mat;
            }

            ps.Play();
        }

        public static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration = 0.22f)
        {
            if (group == null) yield break;
            float t = 0f;
            group.alpha = from;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duration);
                group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            group.alpha = to;
        }
    }
}
