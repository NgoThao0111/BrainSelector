using UnityEngine;

namespace LevelKTraffic
{
    [DisallowMultipleComponent]
    public sealed class TrafficVehicle : MonoBehaviour
    {
        [SerializeField] private TrafficRoad road;
        [SerializeField, Range(0, 1)] private int homeLane;
        [SerializeField, Min(0.5f)] private float cruiseSpeed = 10f;
        [SerializeField] private Vector2 halfSize = new Vector2(0.85f, 1.8f);

        internal TrafficState State;
        internal TrafficAction Action;
        internal float Height;
        internal float LevelRoll;
        public string SelectedBrain { get; internal set; }
        public TrafficManeuver Maneuver => State.Maneuver;
        public float Speed => State.Speed;

        private void Start()
        {
            if (road == null)
            {
                Debug.LogError("Assign a TrafficRoad to the vehicle.", this);
                return;
            }
            road.Register(this, homeLane, cruiseSpeed, halfSize);
        }

        private void OnEnable()
        {
            if (State.Active && road != null)
                road.Resume(this);
        }

        private void OnDisable()
        {
            if (road != null)
                road.Unregister(this);
        }
    }
}
