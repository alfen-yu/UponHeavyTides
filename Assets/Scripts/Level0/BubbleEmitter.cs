using UnityEngine;

namespace UponHeavyTides.Level0
{
    public class BubbleEmitter : MonoBehaviour
    {
        [SerializeField] private float emissionRate = 6f;
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 0.7f, 0.3f);

        private void Start()
        {
            if (GetComponentInChildren<ParticleSystem>() != null) return;

            GameObject psObj = new GameObject("UnderwaterBubbles");
            psObj.transform.SetParent(transform, false);
            psObj.transform.localPosition = localOffset;

            var ps = psObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.gravityModifier = -0.18f;
            main.startColor = new Color(0.75f, 0.95f, 1f, 0.65f);
            main.maxParticles = 40;

            var emission = ps.emission;
            emission.rateOverTime = emissionRate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.8f;

            var rend = psObj.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
                if (sh != null)
                {
                    Material mat = new Material(sh);
                    mat.SetTexture("_BaseMap", CreateBubbleTexture());
                    mat.SetColor("_BaseColor", new Color(0.8f, 0.96f, 1f, 0.75f));
                    mat.SetFloat("_Surface", 1f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.renderQueue = 3000;
                    rend.sharedMaterial = mat;
                }
            }
            ps.Play();
        }

        private static Texture2D CreateBubbleTexture()
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        float rim = Mathf.SmoothStep(0.55f, 0.92f, d) * (1f - Mathf.SmoothStep(0.92f, 1f, d));
                        float highlight = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(dx, dy), new Vector2(-0.35f, 0.35f)) * 3.2f);
                        float alpha = Mathf.Clamp01(rim * 0.85f + highlight * 0.9f + 0.12f * (1f - d));
                        tex.SetPixel(x, y, new Color(0.9f, 0.98f, 1f, alpha));
                    }
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
