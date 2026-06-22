using UnityEngine;

namespace ZeroMinute
{
    public sealed class Trap : MonoBehaviour
    {
        [SerializeField] private int damage = 24;
        [SerializeField] private float activeTime = 1.7f;
        [SerializeField] private float warningTime = 0.8f;
        [SerializeField] private float safeTime = 1.9f;

        private Collider trigger;
        private LineRenderer coreBeam;
        private LineRenderer glowBeam;
        private Renderer[] emitterRenderers;
        private Light[] emitterLights;
        private ParticleSystem[] sparks;
        private float timer;
        private int state;

        private static readonly Color SafeColor = new Color(0.04f, 0.12f, 0.16f);
        private static readonly Color WarningColor = new Color(1f, 0.48f, 0.05f);
        private static readonly Color ActiveColor = new Color(1f, 0.015f, 0.06f);

        public void Configure(int hitDamage, float active, float warning, float safe, float offset)
        {
            damage = hitDamage;
            activeTime = active;
            warningTime = warning;
            safeTime = safe;
            timer = Mathf.Max(0.01f, offset);
        }

        public void ConfigureVisuals(
            LineRenderer core,
            LineRenderer glow,
            Renderer[] emitters,
            Light[] lights,
            ParticleSystem[] particleSystems)
        {
            coreBeam = core;
            glowBeam = glow;
            emitterRenderers = emitters;
            emitterLights = lights;
            sparks = particleSystems;
            ApplyState();
        }

        private void Awake()
        {
            trigger = GetComponent<Collider>();
            state = 0;
        }

        private void Start()
        {
            ApplyState();
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                state = (state + 1) % 3;
                timer = state switch
                {
                    0 => safeTime,
                    1 => warningTime,
                    _ => activeTime
                };
                ApplyState();
            }

            if (state == 1)
            {
                float pulse = 0.5f + Mathf.Sin(Time.time * 22f) * 0.5f;
                SetLineColor(coreBeam, Color.Lerp(new Color(1f, 0.18f, 0.02f, 0.15f),
                    new Color(1f, 0.75f, 0.08f, 0.75f), pulse));
                if (emitterLights != null)
                {
                    foreach (Light light in emitterLights)
                    {
                        if (light != null) light.intensity = 1.4f + pulse * 2.4f;
                    }
                }
            }
        }

        private void ApplyState()
        {
            if (trigger != null) trigger.enabled = state == 2;

            bool beamVisible = state != 0;
            if (coreBeam != null)
            {
                coreBeam.enabled = beamVisible;
                coreBeam.widthMultiplier = state == 2 ? 0.11f : 0.045f;
                SetLineColor(coreBeam, state == 2
                    ? new Color(1f, 0.82f, 0.82f, 1f)
                    : new Color(1f, 0.45f, 0.04f, 0.4f));
            }

            if (glowBeam != null)
            {
                glowBeam.enabled = beamVisible;
                glowBeam.widthMultiplier = state == 2 ? 0.48f : 0.18f;
                SetLineColor(glowBeam, state == 2
                    ? new Color(1f, 0.01f, 0.04f, 0.42f)
                    : new Color(1f, 0.32f, 0.02f, 0.16f));
            }

            Color emitterColor = state switch
            {
                0 => SafeColor,
                1 => WarningColor,
                _ => ActiveColor
            };

            if (emitterRenderers != null)
            {
                foreach (Renderer renderer in emitterRenderers)
                {
                    if (renderer == null) continue;
                    renderer.material.color = emitterColor;
                    renderer.material.EnableKeyword("_EMISSION");
                    renderer.material.SetColor("_EmissionColor", emitterColor * (state == 2 ? 7f : 2f));
                }
            }

            if (emitterLights != null)
            {
                foreach (Light light in emitterLights)
                {
                    if (light == null) continue;
                    light.color = emitterColor;
                    light.intensity = state == 0 ? 0.6f : state == 1 ? 2f : 5f;
                }
            }

            if (sparks != null)
            {
                foreach (ParticleSystem spark in sparks)
                {
                    if (spark == null) continue;
                    ParticleSystem.MainModule main = spark.main;
                    main.startColor = emitterColor;
                    ParticleSystem.EmissionModule emission = spark.emission;
                    emission.enabled = state == 2;
                    if (state == 2 && !spark.isPlaying) spark.Play();
                    if (state != 2 && spark.isPlaying) spark.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            if (state == 1)
            {
                AudioSynth.Play(transform.position, AudioSynth.Tone.Error, 0.12f);
            }
            else if (state == 2)
            {
                AudioSynth.Play(transform.position, AudioSynth.Tone.Enemy, 0.18f);
            }
        }

        private static void SetLineColor(LineRenderer line, Color color)
        {
            if (line == null) return;
            line.startColor = color;
            line.endColor = color;
        }

        private void OnTriggerEnter(Collider other)
        {
            DamagePlayer(other);
        }

        private void OnTriggerStay(Collider other)
        {
            DamagePlayer(other);
        }

        private void DamagePlayer(Collider other)
        {
            if (state == 2 && other.CompareTag("Player"))
            {
                other.GetComponent<PlayerHealth>()?.TakeDamage(damage, transform.position);
            }
        }
    }
}
