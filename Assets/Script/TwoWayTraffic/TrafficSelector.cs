using System;
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace TwoWayTraffic
{
    public enum TrafficMode { AStar, Boid, Sfm, RuleBased }

    [Serializable]
    public sealed class TrafficSelector : BrainSelector<BrainContext>
    {
        [SerializeField] private TrafficMode mode;

        public TrafficSelector() { }

        public TrafficSelector(TrafficMode mode)
        {
            this.mode = mode;
        }

        public override string Select(BrainContext context, IReadOnlyList<string> brainIds)
        {
            // Chế độ được chọn trên Inspector và có thể đổi khi chạy.
            string id = mode.ToString();
            foreach (string registered in brainIds)
                if (registered == id)
                    return id;

            return null;
        }
    }
}
