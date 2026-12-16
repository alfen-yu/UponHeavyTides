using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UponHeavyTides.Core;
using UponHeavyTides.Level0;
using UponHeavyTides.Player;

namespace UponHeavyTides.Interaction
{
    public class ScenePortalTunnel : MonoBehaviour
    {
        [SerializeField] private string targetSceneName = "Level1";
        [SerializeField] private bool startsLocked = true;
        [SerializeField] private GameObject blockingGate;
        [SerializeField] private Light[] tunnelLights;

        private bool isUnlocked = false;
        private bool isLoading = false;

        private void Awake()
        {
            isUnlocked = !startsLocked;
            ApplyLockVisuals();
        }

        public void UnlockTunnel()
        {
            if (isUnlocked) return;
            isUnlocked = true;
            ApplyLockVisuals();
            ObjectiveMarker.Attach(gameObject, new Vector3(0f, 3.2f, 0f), new Color(0.25f, 0.95f, 1f));
        }

        private void ApplyLockVisuals()
        {
            if (blockingGate != null)
            {
                blockingGate.SetActive(!isUnlocked);
            }
            if (tunnelLights != null)
            {
                foreach (var l in tunnelLights)
                {
                    if (l != null) l.enabled = isUnlocked;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isUnlocked || isLoading) return;
            if (other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null)
            {
                isLoading = true;
                ObjectiveMarker.Remove(gameObject);
                if (targetSceneName == "Level2")
                {
                    StartCoroutine(AskBringCrabChoiceRoutine());
                }
                else
                {
                    SceneManager.LoadScene(targetSceneName);
                }
            }
        }

        private IEnumerator AskBringCrabChoiceRoutine()
        {
            var pm = PlayerMovement.Instance;
            if (pm != null) pm.enabled = false;
            Camera mainCam = Camera.main;
            var camTracker = mainCam != null ? mainCam.GetComponent<CameraTracker>() : null;
            if (camTracker != null) camTracker.enabled = false;

            var crabObj = GameObject.Find("Crab");
            if (pm != null && crabObj != null)
            {
                Vector3 playerPos = pm.transform.position;
                Vector3 crabPos = playerPos + pm.transform.forward * 2.2f + pm.transform.right * 0.6f;
                crabPos.y = playerPos.y + 0.35f;
                var crabComp = crabObj.GetComponent<UponHeavyTides.AI.Companion>();
                if (crabComp != null) crabComp.enabled = false;
                crabObj.transform.position = crabPos;
                crabObj.transform.LookAt(new Vector3(playerPos.x, crabPos.y, playerPos.z));
                pm.transform.LookAt(new Vector3(crabPos.x, playerPos.y, crabPos.z));

                if (mainCam != null)
                {
                    Vector3 mid = (playerPos + crabPos) * 0.5f + Vector3.up * 1.1f;
                    Vector3 side = Vector3.Cross(Vector3.up, (crabPos - playerPos).normalized).normalized;
                    mainCam.transform.position = mid + side * 3.6f + Vector3.up * 0.7f;
                    mainCam.transform.LookAt(mid);
                }
            }

            bool dialogueFinished = false;
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.StartDialogue(new List<DialogueLine>
                {
                    new DialogueLine
                    {
                        speakerName = "You",
                        speakerColor = new Color(0.55f, 0.9f, 1f),
                        text = "Crab, are you sure you want to come with us toward our possible end?"
                    },
                    new DialogueLine
                    {
                        speakerName = "Crab Companion",
                        speakerColor = new Color(1f, 0.65f, 0.3f),
                        text = "Yes, I'll always stick with you!"
                    }
                }, () => dialogueFinished = true);

                while (!dialogueFinished)
                {
                    yield return null;
                }
            }

            GameObject choiceCanvasObj = new GameObject("CrabChoice_Canvas");
            var canvas = choiceCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            var scaler = choiceCanvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            GameObject panel = new GameObject("ChoicePanel");
            panel.transform.SetParent(choiceCanvasObj.transform, false);
            var pr = panel.AddComponent<RectTransform>();
            pr.anchorMin = new Vector2(0.26f, 0.40f);
            pr.anchorMax = new Vector2(0.74f, 0.60f);
            pr.offsetMin = Vector2.zero;
            pr.offsetMax = Vector2.zero;
            panel.AddComponent<Image>().color = new Color(0.03f, 0.11f, 0.18f, 0.94f);
            var outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.2f, 0.9f, 1f, 0.9f);
            outline.effectDistance = new Vector2(3f, 3f);

            GameObject txtObj = new GameObject("ChoiceText");
            txtObj.transform.SetParent(panel.transform, false);
            var tr = txtObj.AddComponent<RectTransform>();
            tr.anchorMin = new Vector2(0.05f, 0.08f);
            tr.anchorMax = new Vector2(0.95f, 0.92f);
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            var tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 24;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.text = "<color=#FFD700><b>Bring Crab Companion?</b></color>\n\n<color=#00FF99>[" +
                       GameInput.WithPad("Y", GameInput.Label(PadButton.South)) + "]</color> Yes    |    <color=#FF6666>[" +
                       GameInput.WithPad("N", GameInput.Label(PadButton.East)) + "]</color> No";

            Time.timeScale = 0f;
            GameInput.BlockNotebook = true;
            while (true)
            {
                if (GameInput.YesPressed)
                {
                    GameState.BringCrabToLevel2 = true;
                    break;
                }
                if (GameInput.NoPressed)
                {
                    GameState.BringCrabToLevel2 = false;
                    break;
                }
                yield return null;
            }
            GameInput.BlockNotebook = false;
            Time.timeScale = 1f;
            Destroy(choiceCanvasObj);
            SceneManager.LoadScene(targetSceneName);
        }

        public static void UnlockAllInScene()
        {
            foreach (var portal in FindObjectsByType<ScenePortalTunnel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                portal.UnlockTunnel();
            }
        }
    }
}
