using UnityEngine;
using TMPro;
using UponHeavyTides.Player;

namespace UponHeavyTides.Interaction
{
    public class ObjectiveGuidePointer : MonoBehaviour
    {
        public static ObjectiveGuidePointer Instance { get; private set; }

        [Header("Guide Indicator Settings")]
        [SerializeField] private Color signColor = new Color(1f, 0.85f, 0.2f, 1f);
        [SerializeField] private float floatingArrowDistance = 1.6f;
        [SerializeField] private float floatingArrowHeight = 0.9f;

        private GameObject arrowVisualRoot;
        private TextMeshPro arrow3DText;
        private TextMeshProUGUI hudGuideText;
        private Camera mainCam;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            CreateGuideVisuals();
        }

        private void Start()
        {
            mainCam = Camera.main;
            CreateHUDPointer();
        }

        private void CreateGuideVisuals()
        {
            if (arrowVisualRoot != null) return;

            arrowVisualRoot = new GameObject("ObjectiveDirectionSign");
            arrowVisualRoot.transform.SetParent(transform, false);

            GameObject textObj = new GameObject("SignText");
            textObj.transform.SetParent(arrowVisualRoot.transform, false);
            textObj.transform.localPosition = Vector3.zero;

            arrow3DText = textObj.AddComponent<TextMeshPro>();
            arrow3DText.text = "\u25BA";
            arrow3DText.fontSize = 4.5f;
            arrow3DText.fontStyle = FontStyles.Bold;
            arrow3DText.alignment = TextAlignmentOptions.Center;
            arrow3DText.color = signColor;

            arrowVisualRoot.SetActive(false);
        }

        private void CreateHUDPointer()
        {
            var canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            var existing = canvas.transform.Find("HUD_ObjectiveGuideSign");
            if (existing != null)
            {
                hudGuideText = existing.GetComponent<TextMeshProUGUI>();
                return;
            }

            GameObject guideObj = new GameObject("HUD_ObjectiveGuideSign");
            guideObj.transform.SetParent(canvas.transform, false);

            RectTransform rt = guideObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.30f, 0.84f);
            rt.anchorMax = new Vector2(0.70f, 0.89f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            hudGuideText = guideObj.AddComponent<TextMeshProUGUI>();
            hudGuideText.fontSize = 17;
            hudGuideText.fontStyle = FontStyles.Bold;
            hudGuideText.alignment = TextAlignmentOptions.Center;
            hudGuideText.color = signColor;
            hudGuideText.text = "";
        }

        private void LateUpdate()
        {
            if (mainCam == null) mainCam = Camera.main;
            var activeMarker = ObjectiveMarker.CurrentActiveMarker;

            if (activeMarker == null || !activeMarker.isActiveAndEnabled)
            {
                if (arrowVisualRoot != null) arrowVisualRoot.SetActive(false);
                if (hudGuideText != null) hudGuideText.text = "";
                return;
            }

            Transform playerT = PlayerMovement.Instance != null ? PlayerMovement.Instance.transform : null;
            if (playerT == null) return;

            Vector3 targetPos = activeMarker.transform.position;
            Vector3 toTarget = (targetPos - playerT.position);
            float distance = toTarget.magnitude;
            toTarget.y = 0;

            if (distance < 2.5f)
            {
                if (arrowVisualRoot != null) arrowVisualRoot.SetActive(false);
                if (hudGuideText != null) hudGuideText.text = "";
                return;
            }

            if (arrowVisualRoot != null)
            {
                arrowVisualRoot.SetActive(true);
                Vector3 forwardDir = mainCam != null ? mainCam.transform.forward : playerT.forward;
                forwardDir.y = 0f;
                forwardDir.Normalize();

                arrowVisualRoot.transform.position = playerT.position + forwardDir * floatingArrowDistance + Vector3.up * floatingArrowHeight;
                if (toTarget.sqrMagnitude > 0.01f)
                {
                    arrowVisualRoot.transform.rotation = Quaternion.LookRotation(toTarget);
                }
            }

            if (hudGuideText != null && mainCam != null)
            {
                Vector3 camForward = mainCam.transform.forward;
                camForward.y = 0f;
                camForward.Normalize();

                Vector3 targetDir = toTarget.normalized;
                float angle = Vector3.SignedAngle(camForward, targetDir, Vector3.up);

                string arrowSymbol;
                if (Mathf.Abs(angle) < 25f)
                {
                    arrowSymbol = "\u25B2 Ahead";
                }
                else if (angle < -25f)
                {
                    arrowSymbol = "\u25C4 Look Left";
                }
                else
                {
                    arrowSymbol = "Look Right \u25BA";
                }

                hudGuideText.text = $"<color=#FFD700>{arrowSymbol} ({Mathf.RoundToInt(distance)}m)</color>";
            }
        }
    }
}
