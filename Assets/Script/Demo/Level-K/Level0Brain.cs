using System;
using BrainFrameWork;
using UnityEngine;

namespace LevelK
{
    [Serializable]
    public sealed class TrafficBrainL0 : Brain<BrainContext, TrafficCommand>
    {
        [SerializeField, Min(0f)] private float speed = 5f;

        public override TrafficCommand Evaluate(BrainContext context)
        {
            return FollowLane(context.Read(TrafficQueries.Motion), speed);
        }

        public static TrafficCommand FollowLane(TrafficMotion motion, float speed)
        {
            float distance = Mathf.Min(speed * motion.DeltaTime, motion.ForwardStepLimit);

            return new TrafficCommand
            {
                Position = motion.CenterlinePoint + motion.Forward * distance,
                Forward = motion.Forward
            };
        }
    }
}

