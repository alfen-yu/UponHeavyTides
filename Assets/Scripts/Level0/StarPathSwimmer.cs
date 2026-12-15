using UnityEngine;

namespace UponHeavyTides.Level0
{
    public class StarPathSwimmer : MonoBehaviour
    {
        [SerializeField] private int starPoints = 5;
        [SerializeField] private int chordStep = 2;
        [SerializeField] private float outerRadius = 24f;
        [SerializeField] private float innerRadius = 10f;
        [SerializeField] private float swimHeight = 4.2f;
        [SerializeField] private float angleOffsetDegrees = 135f;
        [SerializeField] private Vector3 mapCenter = Vector3.zero;
        [SerializeField] private float moveSpeed = 14.5f;
        [SerializeField] private float turnSpeed = 6.5f;

        private Vector3[] waypoints;
        private int currentIndex = 0;

        public void ConfigureStar(int points, float outerR, float innerR, float height, float angleDeg, Vector3 center, float speed)
        {
            starPoints = Mathf.Max(3, points);
            chordStep = starPoints >= 7 ? 3 : 2;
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
            var anim = GetComponent<FishSchoolAnimator>();
            if (anim != null) anim.enabled = false;
            BuildWaypoints();
            if (waypoints != null && waypoints.Length > 0)
            {
                transform.position = waypoints[0];
                currentIndex = 1 % waypoints.Length;
            }
        }

        private void BuildWaypoints()
        {
            int n = Mathf.Max(5, starPoints);
            int step = Mathf.Clamp(chordStep, 2, n - 2);
            while (Gcd(n, step) != 1 && step > 1)
            {
                step--;
            }

            waypoints = new Vector3[n];
            float angleStep = Mathf.PI * 2f / n;
            float offsetRad = angleOffsetDegrees * Mathf.Deg2Rad;

            int idx = 0;
            for (int i = 0; i < n; i++)
            {
                float a = offsetRad - idx * angleStep;
                waypoints[i] = new Vector3(
                    mapCenter.x + Mathf.Cos(a) * outerRadius,
                    swimHeight + Mathf.Sin(i * 1.1f) * 0.5f,
                    mapCenter.z + Mathf.Sin(a) * outerRadius
                );
                idx = (idx + step) % n;
            }
        }

        private static int Gcd(int a, int b)
        {
            while (b != 0)
            {
                int t = b;
                b = a % b;
                a = t;
            }
            return a;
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
