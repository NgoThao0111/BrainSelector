using System;
using BrainFrameWork;
using UnityEngine;

namespace Traffic.LevelK
{
    public struct TrafficCommand
    {
        public Vector3 Position;
        public Vector3 Forward;
        public TrafficRoute Route;
        public int Waypoint;
    }

    [Serializable]
    public class LevelKScope : ConfiguredBrainScope<BrainContext, TrafficCommand>
    {
    }
}