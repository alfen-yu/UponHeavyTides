using UnityEngine;
using UponHeavyTides.Player;

namespace UponHeavyTides.Level1
{
    [RequireComponent(typeof(Collider))]
    public class Level1ObjectiveTrigger : MonoBehaviour
    {
        public enum TriggerType
        {
            GoldenShell,
            ClueTablet
        }

        [SerializeField] private TriggerType triggerType = TriggerType.GoldenShell;
        [SerializeField] private float triggerRadius = 4.2f;
        private bool hasTriggered = false;

        public bool HasTriggered => hasTriggered;

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        public void SetTriggerType(TriggerType type)
        {
            triggerType = type;
        }

        public void ResetTrigger()
        {
            hasTriggered = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (hasTriggered) return;
            if (!other.CompareTag("Player") && other.GetComponent<PlayerMovement>() == null) return;

            ActivateObjective();
        }

        private void OnTriggerStay(Collider other)
        {
            if (hasTriggered) return;
            if (!other.CompareTag("Player") && other.GetComponent<PlayerMovement>() == null) return;

            ActivateObjective();
        }

        private void Update()
        {
            if (hasTriggered) return;

            if (PlayerMovement.Instance != null)
            {
                float dist = Vector3.Distance(transform.position, PlayerMovement.Instance.transform.position);
                if (dist <= triggerRadius)
                {
                    ActivateObjective();
                }
            }
        }

        public void CheckProximityTrigger(Vector3 playerPosition)
        {
            if (hasTriggered) return;

            float dist = Vector3.Distance(transform.position, playerPosition);
            if (dist <= triggerRadius)
            {
                ActivateObjective();
            }
        }

        private void ActivateObjective()
        {
            if (hasTriggered) return;
            hasTriggered = true;

            if (triggerType == TriggerType.GoldenShell)
            {
                if (Level1Controller.Instance != null)
                {
                    Level1Controller.Instance.OnGoldenShellCollected();
                }
                gameObject.SetActive(false);
            }
            else if (triggerType == TriggerType.ClueTablet)
            {
                if (Level1Controller.Instance != null)
                {
                    Level1Controller.Instance.OnClueTabletDiscovered();
                }
            }
        }
    }
}
