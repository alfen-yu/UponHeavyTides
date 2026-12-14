using UnityEngine;

namespace UponHeavyTides.Level0
{
    public class StarPathSwimmer : MonoBehaviour
    {
        [SerializeField] private int starPoints = 5;
        [SerializeField] private float outerRadius = 24f;
        [SerializeField] private float innerRadius = 10f;
        [SerializeField] private float swimHeight = 4.2f;
        [SerializeField] private float angleOffsetDegrees = 0f;
        [SerializeField] private Vector3 mapCenter = Vector3.zero;
        [SerializeField] private float moveSpeed = 5.5f;
        [SerializeField] private float turnSpeed = 4.5f;

        private Vector3[] waypoints;
        private int currentIndex = 0;

        public void ConfigureStar(int points, float outerR, float innerR, float height, float angleDeg, Vector3 center, float speed)
        {
            starPoints = Mathf.Max(3, points);
            outerRadius = outerR;
            innerRadius = innerR;
            swimHeight = height;
            angleOffsetDegrees = angleDeg;
            mapCenter = center;
            moveSpeed = speed;
            BuildWaypoints();
        }

        private void Awake()
        {
            BuildWaypoints();
        }

        private void BuildWaypoints()
        {
            int count = starPoints * 2;
            waypoints = new Vector3[count];
            float step = Mathf.PI * 2f / count;
            float offsetRad = angleOffsetDegrees * Mathf.Deg2Rad;

            for (int i = 0; i < count; i++)
            {
                float r = (i % 2 == 0) ? outerRadius : innerRadius;
                float a = offsetRad + i * step;
                waypoints[i] = new Vector3(
                    mapCenter.x + Mathf.Cos(a) * r,
                    swimHeight + Mathf.Sin(i * 1.1f) * 0.6f,
                    mapCenter.z + Mathf.Sin(a) * r
                );
            }
        }

        private void Update()
        {
            if (waypoints == null || waypoints.Length == 0) return;

            Vector3 target = waypoints[currentIndex];
            Vector3 toTarget = target - transform.position;
            if (toTarget.sqrMagnitude < 1.8f)
            {
                currentIndex = (currentIndex + 1) % waypoints.Length;
                return;
            }

            Vector3 dir = toTarget.normalized;
            transform.position += dir * (moveSpeed * Time.deltaTime);

            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }
        }
    }
}
