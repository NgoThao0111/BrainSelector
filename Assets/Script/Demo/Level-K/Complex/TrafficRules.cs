using UnityEngine;

namespace LevelKTraffic
{
    internal static class TrafficRules
    {
        internal static TrafficAction Baseline(TrafficWorld world, int index, bool allowPass)
        {
            TrafficState self = world.Vehicles[index];
            TrafficLane home = world.Lanes[self.Home];
            TrafficLane other = world.Lanes[1 - self.Home];
            float remaining = (home.End - self.Position.y) * home.Direction;
            float speed = self.Cruise;
            float leadGap = float.PositiveInfinity;
            float leadSpeed = speed;
            float leadCruise = speed;
            int leadId = 0;
            bool spaceForReturn = true;
            bool passedTarget = true;
            bool giveSpace = false;
            bool yield = false;
            bool occupied = false;
            for (int i = 0; i < world.Vehicles.Length; i++)
            {
                TrafficState peer = world.Vehicles[i];
                if (i == index || !peer.Active)
                    continue;

                float delta = (peer.Position.y - self.Position.y) * home.Direction;
                float combinedLength = self.HalfSize.y + peer.HalfSize.y + TrafficWorld.Margin;
                bool borrowing = world.IsBorrowing(peer);
                occupied |= borrowing;
                if (peer.Home == self.Home)
                {
                    if (delta >= 0f && delta - combinedLength < leadGap)
                    {
                        leadGap = delta - combinedLength;
                        leadSpeed = peer.Speed;
                        leadCruise = peer.Cruise;
                        leadId = peer.Id;
                    }
                    if (self.Maneuver == TrafficManeuver.Pass && peer.Id == self.PassTarget)
                        passedTarget = delta < -combinedLength - peer.Speed * 0.75f;
                    if (delta < 0f && -delta < combinedLength + peer.Speed * 0.75f)
                        spaceForReturn = false;
                    giveSpace |= borrowing && Mathf.Abs(delta) < combinedLength + 12f;
                }
                else
                {
                    yield |= borrowing && delta >= -combinedLength && delta < combinedLength +
                        Mathf.Max(12f, (self.Speed + peer.Speed) * 1.5f);
                }
            }

            float laneChangeTime = Mathf.Abs(other.Center - home.Center) / TrafficWorld.SideSpeed;
            float mergeDistance = speed * laneChangeTime;
            Vector2 rejoin = new Vector2(home.Center, self.Position.y + home.Direction * mergeDistance);
            bool canReturn = spaceForReturn && leadGap > Mathf.Max(5f, speed * 1.1f) &&
                world.ClearOfObstacles(self.Position, rejoin, self.HalfSize) &&
                world.ClearOfObstacles(rejoin, rejoin + Vector2.up * home.Direction * 4f, self.HalfSize);

            if (world.IsBorrowing(self))
            {
                bool clearedObstacle = self.Maneuver != TrafficManeuver.AvoidObstacle ||
                    self.Position.y * home.Direction >= self.ClearAfter;
                bool reachedOtherLane = Mathf.Abs(self.Position.x - other.Center) < 0.05f;
                if (canReturn && (self.Maneuver == TrafficManeuver.Return ||
                    (reachedOtherLane && passedTarget && clearedObstacle)))
                    return new TrafficAction(speed, home.Center, TrafficManeuver.Return);

                if (self.Maneuver == TrafficManeuver.AvoidObstacle && !reachedOtherLane)
                {
                    float advance = Mathf.Abs(self.Position.x - other.Center) / TrafficWorld.SideSpeed * speed;
                    var entryPoint = new Vector2(other.Center, self.Position.y + home.Direction * advance);
                    if (!world.ClearOfObstacles(self.Position, entryPoint, self.HalfSize))
                        speed = 0f;
                }

                return self.Maneuver == TrafficManeuver.Return
                    ? new TrafficAction(0f, self.Position.x, TrafficManeuver.Return)
                    : new TrafficAction(speed, other.Center, self.Maneuver, self.PassTarget, self.ClearAfter);
            }

            float awayFromCenter = Mathf.Sign(home.Center - other.Center);
            float edge = home.Center + awayFromCenter *
                Mathf.Max(0f, home.Area.width * 0.5f - self.HalfSize.x - TrafficWorld.Margin);
            if (yield)
                return new TrafficAction(0f, edge, TrafficManeuver.Yield);

            float followSpeed = Mathf.Min(speed, Mathf.Max(0f, leadGap / 0.8f),
                Mathf.Max(0f, leadSpeed + (leadGap - Mathf.Max(2f, self.Speed * 0.75f)) * 0.6f));
            if (giveSpace)
                return new TrafficAction(followSpeed * 0.6f, edge, TrafficManeuver.GiveSpace);

            if (!occupied && !world.ClearOfObstacles(self.Position,
                    new Vector2(home.Center, self.Position.y + home.Direction * Mathf.Min(remaining, mergeDistance + 12f)),
                    self.HalfSize))
            {
                float entrySpeed = speed;
                bool route = TrafficPath.TryFindFirstWaypoint(world, self, out Vector2 waypoint) &&
                    Mathf.Abs(waypoint.x - other.Center) < 0.05f;
                if (!route && !world.ClearOfObstacles(self.Position,
                    self.Position + Vector2.up * home.Direction * 8f, self.HalfSize))
                {
                    // A vehicle that had to wait can enter laterally before resuming forward motion.
                    TrafficState atEntry = self;
                    atEntry.Position.x = other.Center;
                    route = world.ClearOfObstacles(self.Position, atEntry.Position, self.HalfSize) &&
                        TrafficPath.TryFindFirstWaypoint(world, atEntry, out _);
                    entrySpeed = 0f;
                }

                // Reserve enough road to merge back after the last obstacle on the home lane.
                float distance = mergeDistance + 8f;
                float clearAfter = self.Position.y * home.Direction;
                foreach (Rect obstacle in world.Obstacles)
                {
                    float near = ((home.Direction > 0 ? obstacle.yMin : obstacle.yMax) - self.Position.y) * home.Direction;
                    float far = ((home.Direction > 0 ? obstacle.yMax : obstacle.yMin) - self.Position.y) * home.Direction;
                    if (obstacle.xMin <= home.Center + self.HalfSize.x &&
                        obstacle.xMax >= home.Center - self.HalfSize.x &&
                        near <= mergeDistance + 12f && far > 0f)
                    {
                        clearAfter = Mathf.Max(clearAfter, self.Position.y * home.Direction + far + self.HalfSize.y + 0.5f);
                        distance = Mathf.Max(distance, far + mergeDistance + self.HalfSize.y + 5f);
                    }
                }

                if (route && CanBorrow(world, index, other.Center, distance, remaining, entrySpeed))
                    return new TrafficAction(entrySpeed, other.Center, TrafficManeuver.AvoidObstacle, clearAfter: clearAfter);
            }

            float gain = speed - leadCruise;
            if (allowPass && !occupied && gain > 1f && leadGap < Mathf.Max(14f, speed * 2f))
            {
                // Include both vehicles' lengths and the headway needed for re-entry.
                float passTime = Mathf.Max(laneChangeTime * 2f, (leadGap + self.HalfSize.y * 4f + 7f) / gain);
                if (CanBorrow(world, index, other.Center, speed * passTime + mergeDistance, remaining, speed))
                    return new TrafficAction(speed, other.Center, TrafficManeuver.Pass, leadId);
            }

            return new TrafficAction(followSpeed, home.Center, TrafficManeuver.Follow);
        }

        private static bool CanBorrow(TrafficWorld world, int index, float side, float distance, float remaining, float entrySpeed)
        {
            TrafficState self = world.Vehicles[index];
            int direction = world.Lanes[self.Home].Direction;
            TrafficLane other = world.Lanes[1 - self.Home];
            float end = self.Position.y + direction * distance;
            if (distance + self.HalfSize.y >= remaining || end < other.Area.yMin || end > other.Area.yMax)
                return false;

            float changeTime = Mathf.Abs(side - self.Position.x) / TrafficWorld.SideSpeed;
            float change = changeTime * entrySpeed;
            Vector2 entry = new Vector2(side, self.Position.y + direction * change);
            if (!world.ClearOfObstacles(self.Position, entry, self.HalfSize) ||
                !world.ClearOfObstacles(entry, new Vector2(side, end), self.HalfSize))
                return false;

            for (int i = 0; i < world.Vehicles.Length; i++)
            {
                TrafficState peer = world.Vehicles[i];
                if (!peer.Active || peer.Home == self.Home)
                    continue;

                float gap = (peer.Position.y - self.Position.y) * direction;
                float clearance = self.HalfSize.y + peer.HalfSize.y + 4f;
                if (gap >= -clearance &&
                    gap < distance + Mathf.Max(peer.Speed, peer.Cruise) *
                    (changeTime + (distance - change) / self.Cruise) + clearance)
                    return false;
            }
            return true;
        }

        internal static bool IsClear(TrafficWorld world, int index, Vector2 next, float dt, bool movingPeers)
        {
            TrafficState self = world.Vehicles[index];
            if (!world.ClearOfObstacles(self.Position, next, self.HalfSize))
                return false;

            for (int i = 0; i < world.Vehicles.Length; i++)
            {
                TrafficState peer = world.Vehicles[i];
                if (!peer.Active || i == index)
                    continue;

                Vector2 relative = self.Position - peer.Position;
                Vector2 peerMotion = movingPeers
                    ? new Vector2(peer.SideSpeed, peer.Speed * world.Lanes[peer.Home].Direction) * dt
                    : Vector2.zero;
                Vector2 padding = self.HalfSize + peer.HalfSize + Vector2.one * TrafficWorld.Margin;
                if (TrafficWorld.Sweeps(relative, next - peer.Position - peerMotion, new Rect(), padding))
                    return false;
            }
            return true;
        }
    }
}
