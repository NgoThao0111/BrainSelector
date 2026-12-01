using BrainFrameWork;
using UnityEngine;

namespace LevelK
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LevelKVehicle : MonoBehaviour
    {
        [SerializeField] private BrainRuntime runtime;
        [SerializeField] private Road2Way road;
        [SerializeField] private Road2Way.Direction direction;
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField, Min(0f)] private float rayHeight = 0.5f;
        [SerializeField, Min(0.1f)] private float sensorRange = 10f;
        [SerializeField, Min(0.1f)] private float frontClearance = 2.5f;

        private BrainScope<BrainContext, TrafficCommand> scope;
        private Rigidbody body;
        private Vector3 entry;
        private Vector3 forward;
        private float length;
        private float levelSample;
        private long snapshotNumber;

        private void Start()
        {
            body = GetComponent<Rigidbody>();
            scope = runtime.GetScope<BrainContext, TrafficCommand>("levelk");
            road.GetLane(direction, out entry, out Vector3 exit);
            entry.y = body.position.y;
            exit.y = entry.y;
            length = Vector3.Distance(entry, exit);
            if (length <= 0.001f)
            {
                Debug.LogError("The traffic lane needs horizontal length.", this);
                enabled = false;
                return;
            }

            forward = (exit - entry) / length;
            levelSample = Random.value;
        }

        private void FixedUpdate()
        {
            float progress = Mathf.Clamp(Vector3.Dot(body.position - entry, forward), 0f, length);
            float remaining = length - progress;
            if (remaining <= 0.001f)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 centerlinePoint = entry + forward * progress;
            Vector3 rayOrigin = centerlinePoint + Vector3.up * rayHeight;
            float stepLimit = Mathf.Min(remaining, Mathf.Max(0f, sensorRange - frontClearance));

            if (Physics.Raycast(rayOrigin, forward, out RaycastHit hit, sensorRange,
                obstacleMask, QueryTriggerInteraction.Ignore))
            {
                stepLimit = Mathf.Min(stepLimit, Mathf.Max(0f, hit.distance - frontClearance));
            }

            var motion = new TrafficMotion(centerlinePoint, forward, stepLimit, Time.fixedDeltaTime);
            var snapshot = new TrafficSnapshot(
                $"vehicle-{GetEntityId()}-snapshot-{++snapshotNumber}", levelSample, motion);
            var report = scope.StepSnapshot(snapshot);

            if (report.HasResult)
            {
                body.MovePosition(report.Result.Position);
                body.MoveRotation(Quaternion.LookRotation(report.Result.Forward));
            }
        }
    }
}
