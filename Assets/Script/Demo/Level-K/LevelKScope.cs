using System;
using BrainFrameWork;
using UnityEngine;

namespace LevelK
{
    public struct TrafficCommand
    {
        public Vector3 Position;
        public Vector3 Forward;
    }

    [Serializable]
    public class LevelKScope : ConfiguredBrainScope<BrainContext, TrafficCommand>
    {
    }
}