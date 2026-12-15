using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UponHeavyTides.Level2
{
    public class DestructibleCoral : MonoBehaviour
    {
        [Header("Destruction Settings")]
        [SerializeField] private Color debrisColor = new Color(0.85f, 0.35f, 0.75f, 1f);
        [SerializeField] private int debrisCount = 8;
        [SerializeField] private float debrisScale = 0.35f;
        [SerializeField] private float explosionForce = 7.5f;
        [SerializeField] private float debrisLifetime = 12f;

        private bool isShattered = false;
        private readonly List<Collider> colliders = new List<Collider>();
        private readonly List<Renderer> renderers = new List<Renderer>();

        public bool IsShattered => isShattered;

        private void Awake()
        {
            GetComponentsInChildren(true, colliders);
            GetComponentsInChildren(true, renderers);

            var mainRenderer = GetComponentInChildren<Renderer>();
            if (mainRenderer != null && mainRenderer.sharedMaterial != null)
            {
                if (mainRenderer.sharedMaterial.HasProperty("_BaseColor"))
                {
                    debrisColor = mainRenderer.sharedMaterial.GetColor("_BaseColor");
                }
                else if (mainRenderer.sharedMaterial.HasProperty("_Color"))
                {
                    debrisColor = mainRenderer.sharedMaterial.color;
                }
            }
        }

        public void Shatter(Vector3 impactOrigin, float forceMultiplier = 1f)
        {
            if (isShattered) return;
            isShattered = true;

            foreach (var col in colliders)
            {
                if (col != null) col.enabled = false;
            }
            foreach (var rend in renderers)
            {
                if (rend != null) rend.enabled = false;
            }

            SpawnDebrisParticles(transform.position + Vector3.up * 0.6f);
            SpawnRigidBodyDebris(impactOrigin, forceMultiplier);
        }

        private void SpawnDebrisParticles(Vector3 center)
        {
            GameObject psObj = new GameObject("CoralDebrisParticles");
            psObj.transform.position = center;

            var ps = psObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.6f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.28f);
            main.gravityModifier = 0.45f;
            main.startColor = new ParticleSystem.MinMaxGradient(debrisColor, Color.Lerp(debrisColor, Color.white, 0.35f));
            main.maxParticles = 45;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.7f;

            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.bounce = 0.3f;
            collision.dampen = 0.4f;

            var psRend = psObj.GetComponent<ParticleSystemRenderer>();
            if (psRend != null)
            {
                Shader urpParticle = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (urpParticle == null) urpParticle = Shader.Find("Particles/Standard Unlit");
                if (urpParticle != null)
                {
                    Material mat = new Material(urpParticle);
                    mat.SetColor("_BaseColor", debrisColor);
                    psRend.sharedMaterial = mat;
                }
            }

            ps.Play();
        }

        private void SpawnRigidBodyDebris(Vector3 impactOrigin, float forceMultiplier)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material chunkMat = urpLit != null ? new Material(urpLit) : null;
            if (chunkMat != null)
            {
                chunkMat.SetColor("_BaseColor", debrisColor);
                chunkMat.SetColor("_EmissionColor", debrisColor * 0.25f);
                chunkMat.EnableKeyword("_EMISSION");
            }

            Vector3 basePos = transform.position + Vector3.up * 0.5f;
            for (int i = 0; i < debrisCount; i++)
            {
                GameObject chunk = GameObject.CreatePrimitive(i % 2 == 0 ? PrimitiveType.Cube : PrimitiveType.Sphere);
                chunk.name = $"CoralDebrisChunk_{i}";
                chunk.transform.position = basePos + Random.insideUnitSphere * 0.65f;
                chunk.transform.rotation = Random.rotation;
                chunk.transform.localScale = new Vector3(
                    debrisScale * Random.Range(0.7f, 1.4f),
                    debrisScale * Random.Range(0.6f, 1.3f),
                    debrisScale * Random.Range(0.7f, 1.4f)
                );

                if (chunkMat != null)
                {
                    var rend = chunk.GetComponent<Renderer>();
                    if (rend != null) rend.sharedMaterial = chunkMat;
                }

                var rb = chunk.AddComponent<Rigidbody>();
                rb.mass = 1.2f;
                rb.linearDamping = 1.1f;
                rb.angularDamping = 0.8f;
                rb.AddExplosionForce(explosionForce * forceMultiplier, impactOrigin, 8f, 1.2f, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 6f, ForceMode.Impulse);

                Destroy(chunk, debrisLifetime);
            }
        }
    }
}
