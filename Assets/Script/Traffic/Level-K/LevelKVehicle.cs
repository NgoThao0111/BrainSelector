using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;
using UnityEngine.Serialization;

namespace Traffic.LevelK
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(BrainRuntime))]
    public sealed class LevelKVehicle : MonoBehaviour
    {
        [SerializeField] private Road2Way road;
        [SerializeField] private Road2Way.Direction direction;
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField] private LayerMask vehicleMask;
        [SerializeField, Min(0.1f)] private float bodyRadius = 1.25f;
        [SerializeField, Min(0.1f)] private float vehicleSpeedLimit = 6f;
        [FormerlySerializedAs("sensorPadding")]
        [SerializeField, Min(0.1f)] private float sensorHalfLength = 15f;
        [SerializeField, Min(0.1f)] private float sensorHalfHeight = 2f;
        [SerializeField, Min(0f)] private float rayHeight = 0.5f;

        private BrainRuntime runtime;
        private BrainScope<BrainContext, TrafficCommand> scope;
        private Rigidbody body;
        private Vector3 entry;
        private Vector3 forward;
        private Vector3 right;
        private float length;
        private Rect originalLane;
        private Rect wholeRoad;
        private float levelSample;
        private long snapshotNumber;
        private TrafficRoute route;
        private int waypoint;

        private void Start()
        {
            runtime = GetComponent<BrainRuntime>();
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
            right = Vector3.Cross(Vector3.up, forward);
            var otherDirection = direction == Road2Way.Direction.A
                ? Road2Way.Direction.B : Road2Way.Direction.A;
            originalLane = LaneArea(road.GetLaneBox(direction));
            Rect opposite = LaneArea(road.GetLaneBox(otherDirection));
            wholeRoad = Rect.MinMaxRect(Mathf.Min(originalLane.xMin, opposite.xMin), 0f,
                Mathf.Max(originalLane.xMax, opposite.xMax), length);
            levelSample = Random.value;
        }

        private Rect LaneArea(BoxCollider box)
        {
            float x = Vector3.Dot(box.transform.TransformPoint(box.center) - entry, right);
            Vector3 halfWidth = box.transform.TransformVector(Vector3.right * (box.size.x * 0.5f));
            float width = Mathf.Abs(Vector3.Dot(halfWidth, right));
            return Rect.MinMaxRect(x - width, 0f, x + width, length);
        }

        private Vector2 Project(Vector3 world)
        {
            Vector3 offset = world - entry;
            return new Vector2(Vector3.Dot(offset, right), Vector3.Dot(offset, forward));
        }

        private Rect ProjectBounds(Bounds bounds)
        {
            Vector2 center = Project(bounds.center);
            Vector3 extents = bounds.extents;
            float x = Mathf.Abs(right.x) * extents.x + Mathf.Abs(right.z) * extents.z;
            float y = Mathf.Abs(forward.x) * extents.x + Mathf.Abs(forward.z) * extents.z;
            return Rect.MinMaxRect(center.x - x, center.y - y, center.x + x, center.y + y);
        }

        private List<TrafficBlock> CaptureBlocks(float progress)
        {
            Vector3 center = entry + right * wholeRoad.center.x + forward * progress;
            var size = new Vector3(wholeRoad.width * 0.5f, sensorHalfHeight, sensorHalfLength);
            var blocks = new List<TrafficBlock>();
            int mask = obstacleMask.value | vehicleMask.value;
            foreach (Collider hit in Physics.OverlapBox(center, size,
                Quaternion.LookRotation(forward), mask, QueryTriggerInteraction.Ignore))
            {
                if (hit.attachedRigidbody == body)
                    continue;

                bool isVehicle = (vehicleMask.value & (1 << hit.gameObject.layer)) != 0;
                blocks.Add(new TrafficBlock(ProjectBounds(hit.bounds),
                    isVehicle ? vehicleSpeedLimit : 0f));
            }

            return blocks;
        }

        private void FixedUpdate()
        {
            Vector2 position = Project(body.position);
            float remaining = Mathf.Max(0f, length - position.y);
            if (remaining <= 0.001f && TrafficPathPlanner.FitsLane(originalLane, position.x, bodyRadius))
            {
                Destroy(gameObject);
                return;
            }

            Vector3 centerline = entry + forward * position.y;
            float stepLimit = remaining;
            if (Physics.Raycast(centerline + Vector3.up * rayHeight, forward,
                out RaycastHit hit, remaining, obstacleMask, QueryTriggerInteraction.Ignore))
                stepLimit = Mathf.Max(0f, hit.distance - bodyRadius);

            var motion = new TrafficMotion(centerline, forward, stepLimit, Time.fixedDeltaTime);
            var navigation = new TrafficNavigation(entry, forward, position,
                body.rotation * Vector3.forward, originalLane, wholeRoad, bodyRadius,
                Time.fixedDeltaTime, CaptureBlocks(position.y), route, waypoint);
            var snapshot = new TrafficSnapshot($"vehicle-{GetEntityId()}-snapshot-{++snapshotNumber}",
                levelSample, motion, navigation);
            var report = scope.StepSnapshot(snapshot);
            if (!report.HasResult)
                return;

            TrafficCommand command = report.Result;
            route = command.Route;
            waypoint = command.Waypoint;
            body.MovePosition(command.Position);
            body.MoveRotation(Quaternion.LookRotation(command.Forward));
        }
    }
}
