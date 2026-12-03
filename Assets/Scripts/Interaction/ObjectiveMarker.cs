using UnityEngine;
using TMPro;

namespace UponHeavyTides.Interaction
{
    public class ObjectiveMarker : MonoBehaviour
    {
        [Header("Appearance")]
        [SerializeField] private Color markerColor = new Color(1f, 0.85f, 0.2f, 1f);
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 1.6f, 0f);
        [SerializeField] private float bobAmplitude = 0.10f;
        [SerializeField] private float bobFrequency = 2.5f;

        [Header("Components")]
        private GameObject visualRoot;
        private TextMeshPro arrowText;
        private Light glowLight;
        private Camera targetCamera;

        public static ObjectiveMarker CurrentActiveMarker { get; private set; }

        private void Awake()
        {
            SetupMarkerVisuals();
            CurrentActiveMarker = this;
        }

        private void Start()
        {
            targetCamera = Camera.main;
            CurrentActiveMarker = this;
        }

        private void OnEnable()
        {
            CurrentActiveMarker = this;
        }

        private void OnDisable()
        {
            if (CurrentActiveMarker == this)
            {
                CurrentActiveMarker = null;
            }
        }

        private void OnDestroy()
        {
            if (CurrentActiveMarker == this)
            {
                CurrentActiveMarker = null;
            }
        }

        public void SetColor(Color color)
        {
            markerColor = color;
            if (arrowText != null)
            {
                Color arrowCol = color;
                arrowCol.a = 0.7f;
                arrowText.color = arrowCol;
            }
            if (glowLight != null) glowLight.color = color;
        }

        public void SetOffset(Vector3 offset)
        {
            localOffset = offset;
            if (visualRoot != null) visualRoot.transform.localPosition = localOffset;
        }

        private void SetupMarkerVisuals()
        {
            if (visualRoot != null) return;

            visualRoot = new GameObject("MarkerVisuals");
            visualRoot.transform.SetParent(transform, false);
            visualRoot.transform.localPosition = localOffset;

            GameObject arrowObj = new GameObject("MarkerArrow");
            arrowObj.transform.SetParent(visualRoot.transform, false);
            arrowObj.transform.localPosition = Vector3.zero;
            arrowText = arrowObj.AddComponent<TextMeshPro>();
            arrowText.text = "\u25BC";
            arrowText.fontSize = 6.0f;
            arrowText.alignment = TextAlignmentOptions.Center;
            Color fadedArrowCol = markerColor;
            fadedArrowCol.a = 0.7f;
            arrowText.color = fadedArrowCol;

            GameObject lightObj = new GameObject("MarkerLight");
            lightObj.transform.SetParent(visualRoot.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            glowLight = lightObj.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = markerColor;
            glowLight.intensity = 2.2f;
            glowLight.range = 4.5f;
            glowLight.shadows = LightShadows.None;
        }

        private void LateUpdate()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null || visualRoot == null) return;

            visualRoot.transform.rotation = Quaternion.LookRotation(visualRoot.transform.position - targetCamera.transform.position);

            float yBob = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            visualRoot.transform.localPosition = localOffset + new Vector3(0f, yBob, 0f);

            if (arrowText != null)
            {
                float pulse = 0.4f + 0.35f * Mathf.PingPong(Time.time * 2.2f, 1f);
                Color c = markerColor;
                c.a = pulse;
                arrowText.color = c;
            }
        }

        #region Static Helpers
        public static ObjectiveMarker Attach(GameObject targetObj, Vector3 offset, Color color, string unusedLabel = null)
        {
            if (targetObj == null) return null;
            var marker = targetObj.GetComponent<ObjectiveMarker>();
            if (marker == null)
            {
                marker = targetObj.AddComponent<ObjectiveMarker>();
            }
            marker.localOffset = offset;
            marker.SetColor(color);
            marker.enabled = true;
            if (marker.visualRoot != null) marker.visualRoot.SetActive(true);
            CurrentActiveMarker = marker;
            return marker;
        }

        public static void Remove(GameObject targetObj)
        {
            if (targetObj == null) return;
            var marker = targetObj.GetComponent<ObjectiveMarker>();
            if (marker != null)
            {
                if (CurrentActiveMarker == marker) CurrentActiveMarker = null;
                if (marker.visualRoot != null) Destroy(marker.visualRoot);
                Destroy(marker);
            }
        }

        public static GameObject CreateWorldMarker(string markerName, Vector3 worldPosition, Color color, string unusedLabel = null)
        {
            RemoveWorldMarker(markerName);

            GameObject markerObj = new GameObject($"[ObjectiveMarker]_{markerName}");
            markerObj.transform.position = worldPosition;
            var marker = markerObj.AddComponent<ObjectiveMarker>();
            marker.localOffset = Vector3.zero;
            marker.SetColor(color);
            CurrentActiveMarker = marker;
            return markerObj;
        }

        public static void RemoveWorldMarker(string markerName)
        {
            var existing = GameObject.Find($"[ObjectiveMarker]_{markerName}");
            if (existing != null)
            {
                var marker = existing.GetComponent<ObjectiveMarker>();
                if (CurrentActiveMarker == marker) CurrentActiveMarker = null;
                Destroy(existing);
            }
        }
        #endregion
    }
}
