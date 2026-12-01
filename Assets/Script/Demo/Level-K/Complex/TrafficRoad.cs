using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace LevelKTraffic
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BrainRuntime))]
    public sealed class TrafficRoad : MonoBehaviour
    {
        [SerializeField] private BoxCollider lane0;
        [SerializeField] private BoxCollider lane1;
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField] private string scopeId = "traffic";
        [SerializeField, Min(0.02f)] private float decisionInterval = 0.2f;
        [SerializeField, Min(0.1f)] private float obstacleCastHeight = 1.2f;

        private readonly List<TrafficVehicle> vehicles = new List<TrafficVehicle>();
        private BrainScope<TrafficObservation, TrafficAction> scope;
        private TrafficLane[] lanes;
        private Rect[] obstacles;
        private Vector3 origin;
        private Vector3 forward;
        private Vector3 right;
        private Quaternion rotation;
        private float nextDecision;
        private int lastVehicleId;

        private void Awake()
        {
            if (lane0 == null || lane1 == null || lane0 == lane1)
            {
                InvalidLayout();
                return;
            }
            origin = lane0.transform.TransformPoint(lane0.center);
            forward = lane0.transform.forward;
            right = lane0.transform.right;
            rotation = lane0.transform.rotation;
            if (Vector3.Dot(lane0.transform.up, Vector3.up) < 0.999f ||
                Vector3.Dot(lane1.transform.up, Vector3.up) < 0.999f ||
                Mathf.Abs(Vector3.Dot(forward, lane1.transform.forward)) < 0.999f)
            {
                InvalidLayout();
                return;
            }

            Rect a = LaneArea(lane0);
            Rect b = LaneArea(lane1);
            bool adjacent = Mathf.Abs(a.xMax - b.xMin) < 0.1f || Mathf.Abs(b.xMax - a.xMin) < 0.1f;
            if (!adjacent || Mathf.Abs(a.yMin - b.yMin) > 0.1f || Mathf.Abs(a.yMax - b.yMax) > 0.1f)
            {
                InvalidLayout();
                return;
            }
            lanes = new[] { new TrafficLane(a, 1), new TrafficLane(b, -1) };
        }

        private void Start()
        {
            scope = GetComponent<BrainRuntime>().GetScope<TrafficObservation, TrafficAction>(scopeId);
            RefreshObstacles();
        }

        private Rect LaneArea(BoxCollider box)
        {
            Transform lane = box.transform;
            Vector2 center = Project(lane.TransformPoint(box.center));
            float width = lane.TransformVector(Vector3.right * box.size.x).magnitude;
            float length = lane.TransformVector(Vector3.forward * box.size.z).magnitude;
            return new Rect(center - new Vector2(width, length) * 0.5f, new Vector2(width, length));
        }

        private void InvalidLayout()
        {
            Debug.LogError("TrafficRoad needs two level, adjacent BoxColliders of equal length, aligned on local Z.", this);
            enabled = false;
        }

        private Vector2 Project(Vector3 point)
        {
            Vector3 offset = point - origin;
            return new Vector2(Vector3.Dot(offset, right), Vector3.Dot(offset, forward));
        }

        private Vector3 ToWorld(Vector2 point, float height) =>
            origin + right * point.x + forward * point.y + Vector3.up * height;

        internal void Register(TrafficVehicle vehicle, int home, float cruise, Vector2 halfSize)
        {
            if (lanes == null)
                return;

            TrafficLane lane = lanes[home];
            Vector2 position = Project(vehicle.transform.position);
            if (halfSize.x <= 0f || halfSize.y <= 0f || halfSize.x + TrafficWorld.Margin >= lane.Area.width * 0.5f ||
                halfSize.x + TrafficWorld.Margin >= lanes[1 - home].Area.width * 0.5f ||
                position.y < lane.Area.yMin || position.y > lane.Area.yMax)
            {
                Debug.LogError("Place the vehicle within its lane's length and set Half Size to fit both lanes.", vehicle);
                return;
            }
            position.x = lane.Center;
            foreach (TrafficVehicle peer in vehicles)
            {
                Vector2 separation = position - peer.State.Position;
                Vector2 clearance = halfSize + peer.State.HalfSize + Vector2.one * TrafficWorld.Margin;
                if (Mathf.Abs(separation.x) <= clearance.x && Mathf.Abs(separation.y) <= clearance.y)
                {
                    Debug.LogError("Place vehicles far enough apart before they join the road.", vehicle);
                    return;
                }
            }
            vehicle.Height = vehicle.transform.position.y - origin.y;
            vehicle.LevelRoll = Random.value;
            vehicle.State = new TrafficState
            {
                Position = position, Cruise = Mathf.Max(0.5f, cruise), HalfSize = halfSize,
                Home = home, Id = ++lastVehicleId, Active = true, Maneuver = TrafficManeuver.Follow
            };
            vehicle.Action = new TrafficAction(0f, lane.Center, TrafficManeuver.Follow);
            Place(vehicle);
            Resume(vehicle);
        }

        internal void Resume(TrafficVehicle vehicle)
        {
            if (!vehicles.Contains(vehicle))
            {
                vehicles.Add(vehicle);
                nextDecision = 0f;
            }
        }

        internal void Unregister(TrafficVehicle vehicle) => vehicles.Remove(vehicle);

        private void Place(TrafficVehicle vehicle)
        {
            TrafficState state = vehicle.State;
            Vector3 heading = forward * lanes[state.Home].Direction;
            vehicle.transform.SetPositionAndRotation(ToWorld(state.Position, vehicle.Height),
                Quaternion.LookRotation(heading, Vector3.up));
        }

        private void RefreshObstacles()
        {
            Rect a = lanes[0].Area;
            Rect b = lanes[1].Area;
            float min = Mathf.Min(a.xMin, b.xMin);
            float max = Mathf.Max(a.xMax, b.xMax);
            Vector3 center = ToWorld(new Vector2((min + max) * 0.5f, a.center.y), obstacleCastHeight * 0.5f);
            var hits = Physics.OverlapBox(center, new Vector3((max - min) * 0.5f, obstacleCastHeight, a.height * 0.5f),
                rotation, obstacleMask, QueryTriggerInteraction.Ignore);
            obstacles = new Rect[hits.Length];
            for (int i = 0; i < hits.Length; i++)
            {
                Bounds bounds = hits[i].bounds;
                Vector2 projected = Project(bounds.center);
                Vector3 size = bounds.extents;
                Vector3 side = new Vector3(Mathf.Abs(right.x), 0f, Mathf.Abs(right.z));
                Vector3 along = new Vector3(Mathf.Abs(forward.x), 0f, Mathf.Abs(forward.z));
                var extents = new Vector2(Vector3.Dot(size, side), Vector3.Dot(size, along));
                obstacles[i] = new Rect(projected - extents, extents * 2f);
            }
        }

        private void FixedUpdate()
        {
            if (scope == null || vehicles.Count == 0)
                return;

            bool decide = Time.fixedTime >= nextDecision;
            if (decide)
            {
                RefreshObstacles();
                nextDecision = Time.fixedTime + decisionInterval;
            }

            var states = new TrafficState[vehicles.Count];
            for (int i = 0; i < states.Length; i++)
                states[i] = vehicles[i].State;

            var world = new TrafficWorld(lanes, obstacles, states);
            if (decide)
                Decide(world);

            Move(world, Time.fixedDeltaTime);
        }

        private void Decide(TrafficWorld world)
        {
            bool reserved = false;
            foreach (TrafficState state in world.Vehicles)
                reserved |= world.IsBorrowing(state);

            for (int i = 0; i < vehicles.Count; i++)
            {
                TrafficVehicle vehicle = vehicles[i];
                var report = scope.Step(new TrafficObservation(world, i, vehicle.LevelRoll));
                vehicle.SelectedBrain = report.BrainId;
                TrafficAction action = report.Result;
                TrafficState state = world.Vehicles[i];
                bool startsBorrowing = !world.IsBorrowing(state) &&
                    (action.Maneuver == TrafficManeuver.Pass || action.Maneuver == TrafficManeuver.AvoidObstacle);
                if (startsBorrowing && reserved)
                    action = new TrafficAction(0f, state.Position.x, TrafficManeuver.Follow);

                reserved |= startsBorrowing;
                vehicle.Action = action;
            }
        }

        private void Move(TrafficWorld world, float dt)
        {
            // Unprocessed vehicles are stationary until their motion is accepted for this step.
            for (int i = 0; i < world.Vehicles.Length; i++)
            {
                world.Vehicles[i].Speed = 0f;
                world.Vehicles[i].SideSpeed = 0f;
            }

            for (int i = 0; i < vehicles.Count; i++)
            {
                TrafficVehicle vehicle = vehicles[i];
                TrafficState state = vehicle.State;
                Vector2 next = world.Advance(state, vehicle.Action, dt);
                TrafficLane lane = lanes[state.Home];
                next.y = lane.Direction > 0 ? Mathf.Min(next.y, lane.End) : Mathf.Max(next.y, lane.End);
                if (!CanMove(world, i, next, dt, vehicle.Height))
                {
                    next.y = state.Position.y;
                    if (!CanMove(world, i, next, dt, vehicle.Height))
                        next.x = state.Position.x;
                }

                state.SideSpeed = (next.x - state.Position.x) / dt;
                state.Speed = Mathf.Abs(next.y - state.Position.y) / dt;
                world.RecordAction(ref state, vehicle.Action);
                // Keep original positions in the shared snapshot and expose accepted velocities to later vehicles.
                world.Vehicles[i].SideSpeed = state.SideSpeed;
                world.Vehicles[i].Speed = state.Speed;
                state.Position = next;
                vehicle.State = state;
                Place(vehicle);
            }

            for (int i = vehicles.Count - 1; i >= 0; i--)
            {
                TrafficVehicle vehicle = vehicles[i];
                TrafficState state = vehicle.State;
                TrafficLane lane = lanes[state.Home];
                if ((lane.End - state.Position.y) * lane.Direction > 0f ||
                    Mathf.Abs(state.Position.x - lane.Center) > lane.Area.width * 0.5f - state.HalfSize.x)
                    continue;

                state.Active = false;
                vehicle.State = state;
                vehicles.RemoveAt(i);
                Destroy(vehicle.gameObject);
            }
        }

        private bool CanMove(TrafficWorld world, int index, Vector2 next, float dt, float height)
        {
            TrafficState state = world.Vehicles[index];
            if (!TrafficRules.IsClear(world, index, next, dt, true))
                return false;

            Vector2 delta = next - state.Position;
            if (delta.sqrMagnitude < 0.000001f)
                return true;

            float halfHeight = obstacleCastHeight * 0.5f;
            Vector3 center = ToWorld(state.Position, height + halfHeight);
            Vector3 movement = right * delta.x + forward * delta.y;
            return !Physics.BoxCast(center, new Vector3(state.HalfSize.x, halfHeight, state.HalfSize.y),
                movement.normalized, rotation, movement.magnitude, obstacleMask, QueryTriggerInteraction.Ignore);
        }
    }
}
