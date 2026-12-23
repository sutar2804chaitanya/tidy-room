using UnityEngine;

namespace Core.VFX
{
    /// <summary>
    /// A fixed budget of world-space particles. The same pooled particles
    /// serve the tray, placements, dust, celebration and finished-room taps.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class JuiceEffects : MonoBehaviour
    {
        static JuiceEffects pool;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetPool() => pool=null;
        ParticleSystem stars, dust, confetti;
        static readonly Color[] confettiColors = {
            new Color32(255,118,103,255),new Color32(255,215,80,255),
            new Color32(109,245,183,255),new Color32(255,252,209,255)
        };

        public static void Prepare(GameObject host, Sprite sparkle, Sprite puff)
        {
            pool=host.AddComponent<JuiceEffects>();
            pool.stars=pool.CreateEmitter("Sparkles",sparkle,56);
            pool.dust=pool.CreateEmitter("Dust puffs",puff,24);
            pool.confetti=pool.CreateEmitter("Confetti",sparkle,40);
        }

        ParticleSystem CreateEmitter(string id, Sprite sprite, int budget)
        {
            var go = new GameObject(id);
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            go.transform.SetParent(transform,false);
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = budget;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = id=="Confetti" ? .88f : 0;
            var emit = particles.emission;
            emit.enabled=false;
            var shape=particles.shape;
            shape.enabled=false;
            var size=particles.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
                new Keyframe(0,.15f),new Keyframe(.24f,1),new Keyframe(1,0)));
            var renderer=particles.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder=70;
            renderer.sharedMaterial=new Material(Shader.Find("Sprites/Default")) {mainTexture=sprite.texture};
            return particles;
        }

        void OnDestroy()
        {
            if (pool==this) pool=null;
            Release(stars);
            Release(dust);
            Release(confetti);
        }

        static void Release(ParticleSystem particles)
        {
            if (particles) Destroy(particles.GetComponent<ParticleSystemRenderer>().sharedMaterial);
        }

        public static void SpawnSparkles(Vector3 pos, Color tint, int amount=9)
        {
            if (!pool) return;
            for (int i=0;i<amount;i++)
            {
                float angle = (i + Random.value*.6f)*Mathf.PI*2/amount;
                Vector3 d = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle),0);
                var p = new ParticleSystem.EmitParams {
                    position=pos+d*.13f, velocity=d*Random.Range(.58f,1.46f)+Vector3.up*.28f,
                    startSize=Random.Range(.13f,.28f), startLifetime=Random.Range(.28f,.49f),
                    startColor=Color.Lerp(tint,Color.white,Random.value*.95f)
                };
                pool.stars.Emit(p,1);
            }
        }

        public static void Puff(Vector3 pos)
        {
            if (!pool) return;
            for (int i=0;i<10;i++)
            {
                var p = new ParticleSystem.EmitParams {
                    position=pos+(Vector3)Random.insideUnitCircle*.26f,
                    velocity=new Vector3(Random.Range(-.65f,.65f), Random.Range(.36f,1.36f),0),
                    startSize=Random.Range(.32f,.75f), startLifetime=Random.Range(.3f,.53f),
                    startColor=new Color(1,.98f,.89f,.75f)
                };
                pool.dust.Emit(p,1);
            }
        }

        public static void SpawnConfetti(Vector3 pos)
        {
            if (!pool) return;
            for (int i=0;i<36;i++)
            {
                var p = new ParticleSystem.EmitParams {
                    position=pos+Vector3.right*Random.Range(-1f,1f),
                    velocity=new Vector3(Random.Range(-3,3f),Random.Range(1.4f,5.1f),0),
                    startSize=Random.Range(.13f,.33f),startLifetime=Random.Range(.78f,1.45f),
                    startColor=confettiColors[i%confettiColors.Length],rotation=Random.Range(0,90)
                };
                pool.confetti.Emit(p,1);
            }
        }
    }
}
