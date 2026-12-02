using UnityEngine;

namespace UponHeavyTides.Level0
{
    public class CollectibleItem : MonoBehaviour
    {
        public string itemName = "Sunlit Pearl";
        public string itemIdentifier = "Relic";
        [SerializeField] private float rotateSpeed = 60f;
        [SerializeField] private float bobHeight = 0.25f;
        [SerializeField] private float bobFrequency = 2f;

        [Header("Glow Light")]
        [SerializeField] private Color glowColor = new Color(0.2f, 0.85f, 1f, 1f);
        [SerializeField] private float glowIntensity = 1.8f;
        [SerializeField] private float glowRange = 4.5f;

        private Vector3 startPos;
        private Light pointLight;

        private void Start()
        {
            startPos = transform.position;
            EnsureGlowLight();
        }

        private void EnsureGlowLight()
        {
            pointLight = GetComponentInChildren<Light>();
            if (pointLight == null)
            {
                GameObject lightObj = new GameObject("GlowLight");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.localPosition = Vector3.up * 0.2f;
                pointLight = lightObj.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = glowColor;
                pointLight.intensity = glowIntensity;
                pointLight.range = glowRange;
                pointLight.shadows = LightShadows.None;
            }
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            float yOffset = Mathf.Sin(Time.time * bobFrequency) * bobHeight;
            transform.position = startPos + new Vector3(0f, yOffset, 0f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponent<UponHeavyTides.Player.PlayerMovement>() != null)
            {
                if (Level0Controller.Instance != null && !Level0Controller.Instance.hasMetElderTurtle)
                {
                    return;
                }

                Collect();
            }
        }

        private void Collect()
        {
            UponHeavyTides.Core.GameAudioManager.Instance?.PlayCollectSFX();

            if (Level0Controller.Instance != null)
            {
                Level0Controller.Instance.AddCollectible(itemName);
            }
            else
            {
                Debug.Log($"Collected: {itemName}");
            }

            Destroy(gameObject);
        }
    }
}
