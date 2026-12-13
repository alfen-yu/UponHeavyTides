using UnityEngine;
using UponHeavyTides.Player;

namespace UponHeavyTides.Level2
{
    public class AllyFollower : MonoBehaviour
    {
        [SerializeField] private Vector3 localFollowOffset = new Vector3(2.2f, 0f, -1.2f);
        [SerializeField] private float followSpeed = 5.5f;
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobFrequency = 2.2f;
        [SerializeField] private float baseHeight = 0.25f;

        private Transform playerTransform;
        private float phaseOffset;

        public void Configure(Vector3 offset, float height, float speed = 5.5f)
        {
            localFollowOffset = offset;
            baseHeight = height;
            followSpeed = speed;
        }

        private void Start()
        {
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            if (PlayerMovement.Instance != null)
            {
                playerTransform = PlayerMovement.Instance.transform;
            }
            else
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }
        }

        private void LateUpdate()
        {
            if (playerTransform == null) return;

            Vector3 desiredPos = playerTransform.position + playerTransform.TransformDirection(localFollowOffset);
            desiredPos.y = baseHeight + Mathf.Sin(Time.time * bobFrequency + phaseOffset) * bobAmplitude;

            transform.position = Vector3.Lerp(transform.position, desiredPos, followSpeed * Time.deltaTime);

            Vector3 lookDir = playerTransform.forward;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir.normalized), 6f * Time.deltaTime);
            }
        }
    }
}
