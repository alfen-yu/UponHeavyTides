using UnityEngine;
using UnityEngine.SceneManagement;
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
                SceneManager.LoadScene(targetSceneName);
            }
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
