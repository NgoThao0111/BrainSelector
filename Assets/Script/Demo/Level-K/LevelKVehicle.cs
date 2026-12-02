using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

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
        [SerializeField, Min(0.1f)] private float sensorAhead = 45f;
        [SerializeField, Min(0.1f)] private float sensorBehind = 25f;
        [SerializeField, Min(0.1f)] private float sensorSide = 6f;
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
        private Vector2? previousPosition;
        private Dictionary<Object, Vector2> previousObservations = new();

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

        private List<TrafficBlock> CaptureBlocks(Rect observedArea,
            out List<TrafficNeighborObservation> neighbors)
        {
            Vector3 center = entry + right * observedArea.center.x + forward * observedArea.center.y;
            var size = new Vector3(observedArea.width * 0.5f, sensorHalfHeight,
                observedArea.height * 0.5f);
            var blocks = new List<TrafficBlock>();
            var observedVehicles = new Dictionary<Object, Bounds>();
            int mask = obstacleMask.value | vehicleMask.value;
            foreach (Collider hit in Physics.OverlapBox(center, size,
                Quaternion.LookRotation(forward), mask, QueryTriggerInteraction.Ignore))
            {
                if (hit.attachedRigidbody == body)
                    continue;

                bool isVehicle = (vehicleMask.value & (1 << hit.gameObject.layer)) != 0;
                if (!isVehicle)
                {
                    blocks.Add(new TrafficBlock(ProjectBounds(hit.bounds), 0f));
                    continue;
                }

                Object key = hit.attachedRigidbody != null ? (Object)hit.attachedRigidbody : hit;
                Bounds bounds = hit.bounds;
                if (observedVehicles.TryGetValue(key, out Bounds combined))
                {
                    combined.Encapsulate(bounds);
                    bounds = combined;
                }
                observedVehicles[key] = bounds;
            }

            neighbors = new List<TrafficNeighborObservation>(observedVehicles.Count);
            var currentObservations = new Dictionary<Object, Vector2>(observedVehicles.Count);
            foreach (var observed in observedVehicles)
            {
                Rect area = ProjectBounds(observed.Value);
                blocks.Add(new TrafficBlock(area, vehicleSpeedLimit));
                Vector3 worldPosition;
                Vector3 worldHeading;
                if (observed.Key is Rigidbody otherBody)
                {
                    worldPosition = otherBody.position;
                    worldHeading = otherBody.rotation * Vector3.forward;
                }
                else
                {
                    worldPosition = observed.Value.center;
                    worldHeading = ((Collider)observed.Key).transform.forward;
                }

                Vector2 position = Project(worldPosition);
                var heading = new Vector2(Vector3.Dot(worldHeading, right), Vector3.Dot(worldHeading, forward));
                bool hasVelocity = previousObservations.TryGetValue(observed.Key, out Vector2 previous);
                Vector2 velocity = hasVelocity ? (position - previous) / Time.fixedDeltaTime : Vector2.zero;
                var extents = new Vector2(
                    Mathf.Max(Mathf.Abs(area.xMin - position.x), Mathf.Abs(area.xMax - position.x)),
                    Mathf.Max(Mathf.Abs(area.yMin - position.y), Mathf.Abs(area.yMax - position.y)));
                neighbors.Add(new TrafficNeighborObservation(position, heading, velocity, hasVelocity, extents.magnitude));
                currentObservations.Add(observed.Key, position);
            }

            previousObservations = currentObservations;
            return blocks;
        }

        private void FixedUpdate()
        {
            Vector2 position = Project(body.position);
            Vector2 velocity = previousPosition.HasValue
                ? (position - previousPosition.Value) / Time.fixedDeltaTime : Vector2.zero;
            previousPosition = position;
            float remaining = Mathf.Max(0f, length - position.y);
            if (remaining <= 0.001f && TrafficPathPlanner.FitsLane(originalLane, position.x, bodyRadius))
            {
                Destroy(gameObject);
                return;
            }

            Rect observedArea = Rect.MinMaxRect(position.x - sensorSide, position.y - sensorBehind,
                position.x + sensorSide, position.y + sensorAhead);
            Vector3 centerline = entry + forward * position.y;
            float stepLimit = Mathf.Min(remaining, Mathf.Max(0f, sensorAhead - bodyRadius));
            if (Physics.Raycast(body.position + Vector3.up * rayHeight, forward,
                out RaycastHit hit, Mathf.Min(remaining, sensorAhead), obstacleMask, QueryTriggerInteraction.Ignore))
                stepLimit = Mathf.Min(stepLimit, Mathf.Max(0f, hit.distance - bodyRadius));

            var motion = new TrafficMotion(centerline, forward, stepLimit, Time.fixedDeltaTime);
            List<TrafficBlock> blocks = CaptureBlocks(observedArea, out var neighbors);
            var navigation = new TrafficNavigation(entry, forward, position, body.rotation * Vector3.forward,
                originalLane, wholeRoad, observedArea, vehicleSpeedLimit, bodyRadius,
                Time.fixedDeltaTime, blocks, route, waypoint, velocity);
            var snapshot = new TrafficSnapshot($"vehicle-{GetEntityId()}-snapshot-{++snapshotNumber}",
                levelSample, motion, navigation, neighbors);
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
