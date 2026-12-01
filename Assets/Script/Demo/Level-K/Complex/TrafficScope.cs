using System;
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace LevelKTraffic
{
    [Serializable]
    public sealed class TrafficScope : ConfiguredBrainScope<TrafficObservation, TrafficAction> { }

    public enum TrafficLevel { L0, L1, L2, L3, Random }

    [Serializable]
    public sealed class TrafficLevelSelector : BrainSelector<TrafficObservation>
    {
        [SerializeField] private TrafficLevel level;

        public override string Select(TrafficObservation observation, IReadOnlyList<string> brainIds)
        {
            if (level == TrafficLevel.Random)
                return brainIds[Mathf.Min(brainIds.Count - 1, (int)(observation.LevelRoll * brainIds.Count))];

            string id = level.ToString();
            for (int i = 0; i < brainIds.Count; i++)
                if (brainIds[i] == id)
                    return id;

            throw new InvalidOperationException($"Register a traffic brain with ID '{id}' in TrafficScope.");
        }
    }

    public sealed class TrafficObservation
    {
        public float LevelRoll { get; }
        internal TrafficWorld World { get; }
        internal int VehicleIndex { get; }

        internal TrafficObservation(TrafficWorld world, int vehicleIndex, float levelRoll)
        {
            World = world;
            VehicleIndex = vehicleIndex;
            LevelRoll = levelRoll;
        }
    }

    public enum TrafficManeuver { Follow, Pass, AvoidObstacle, Return, GiveSpace, Yield }

    public readonly struct TrafficAction
    {
        public float Speed { get; }
        public float TargetSide { get; }
        public TrafficManeuver Maneuver { get; }
        internal int PassTarget { get; }
        internal float ClearAfter { get; }

        internal TrafficAction(float speed, float targetSide, TrafficManeuver maneuver,
            int passTarget = 0, float clearAfter = 0f)
        {
            Speed = speed;
            TargetSide = targetSide;
            Maneuver = maneuver;
            PassTarget = passTarget;
            ClearAfter = clearAfter;
        }

        internal TrafficAction AtSpeed(float speed) =>
            new TrafficAction(speed, TargetSide, Maneuver, PassTarget, ClearAfter);

        public override string ToString() => $"{Maneuver} ({Speed:F1} m/s)";
    }
}
