using System;
using BrainFrameWork;
using UnityEngine;

namespace LevelKTraffic
{
    [Serializable]
    public abstract class TrafficBrain : Brain<TrafficObservation, TrafficAction>
    {
        protected abstract int Level { get; }

        public sealed override TrafficAction Evaluate(TrafficObservation observation) =>
            TrafficReasoning.Decide(observation.World, observation.VehicleIndex, Level);
    }

    [Serializable] public sealed class TrafficL0Brain : TrafficBrain { protected override int Level => 0; }
    [Serializable] public sealed class TrafficL1Brain : TrafficBrain { protected override int Level => 1; }
    [Serializable] public sealed class TrafficL2Brain : TrafficBrain { protected override int Level => 2; }
    [Serializable] public sealed class TrafficL3Brain : TrafficBrain { protected override int Level => 3; }

    internal static class TrafficReasoning
    {
        private const float PredictionStep = 0.4f;
        private const int Steps = 3;
        private const int MaxPeers = 2;

        internal static TrafficAction Decide(TrafficWorld world, int index, int level)
        {
            TrafficAction baseline = TrafficRules.Baseline(world, index, true);
            if (level == 0)
                return baseline;

            TrafficState self = world.Vehicles[index];
            int[] peers = ClosestPeers(world, index);
            if (peers[0] < 0)
                return baseline;

            var paths = new Vector2[MaxPeers, Steps];
            var speeds = new float[MaxPeers, Steps];
            for (int p = 0; p < MaxPeers && peers[p] >= 0; p++)
                Predict(world, peers[p], level - 1, p, paths, speeds);

            float bestScore = float.NegativeInfinity;
            var best = new TrafficAction(0f, self.Position.x, self.Maneuver, self.PassTarget, self.ClearAfter);
            var candidates = new TrafficAction[6];
            candidates[0] = baseline;
            candidates[1] = baseline.AtSpeed(baseline.Speed * 0.65f);
            candidates[2] = baseline.AtSpeed(0f);
            candidates[3] = best;
            candidates[4] = TrafficRules.Baseline(world, index, false);
            candidates[5] = baseline.Maneuver == TrafficManeuver.Follow && level < 3
                ? SteeringCandidate(world, self, level, baseline, peers, paths, speeds)
                : baseline;

            foreach (TrafficAction candidate in candidates)
            {
                if (level == 3 && baseline.Maneuver == TrafficManeuver.Yield &&
                    candidate.Maneuver != TrafficManeuver.Yield && candidate.Speed > 0f)
                    continue;

                float score = Score(world, index, level, candidate, baseline, peers, paths, speeds);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            return best;
        }

        private static TrafficAction SteeringCandidate(TrafficWorld world, TrafficState self, int level,
            TrafficAction baseline, int[] peers, Vector2[,] paths, float[,] speeds)
        {
            TrafficLane lane = world.Lanes[self.Home];
            Vector2 steering = Vector2.zero;
            for (int p = 0; p < MaxPeers && peers[p] >= 0; p++)
            {
                TrafficState peer = world.Vehicles[peers[p]];
                Vector2 offset = self.Position - paths[p, 0];
                float distance = Mathf.Max(0.5f, offset.magnitude);
                if (level == 1)
                {
                    steering += offset.normalized * (5f / distance);
                    if (peer.Home == self.Home)
                    {
                        steering.x -= offset.x * 0.12f; // Cohesion
                        steering.y += lane.Direction * (speeds[p, 0] - self.Speed) * 0.35f; // Alignment
                    }
                }
                else
                {
                    steering += Repulsion(offset, distance, self.HalfSize.y + peer.HalfSize.y);
                }
            }

            if (level == 2)
                steering += RoadForce(lane, world.Lanes[1 - self.Home], self, baseline.TargetSide);

            float margin = self.HalfSize.x + TrafficWorld.Margin;
            float side = Mathf.Clamp(self.Position.x + steering.x, lane.Area.xMin + margin, lane.Area.xMax - margin);
            float speed = Mathf.Clamp(self.Speed + steering.y * lane.Direction, 0f, baseline.Speed);
            return new TrafficAction(speed, side, TrafficManeuver.Follow);
        }

        private static Vector2 Repulsion(Vector2 offset, float distance, float clearance) =>
            offset.normalized * Mathf.Exp(-Mathf.Max(0f, distance - clearance) / 4f) * 4f;

        private static Vector2 RoadForce(TrafficLane home, TrafficLane other, TrafficState self, float targetSide)
        {
            float left = Mathf.Min(home.Area.xMin, other.Area.xMin);
            float right = Mathf.Max(home.Area.xMax, other.Area.xMax);
            float side = self.Position.x;
            float boundary = Mathf.Exp(-(side - left)) - Mathf.Exp(-(right - side));
            float laneForce = (targetSide - side) * 0.8f;
            return new Vector2(boundary + laneForce, home.Direction * self.Cruise * 0.25f);
        }

        private static int[] ClosestPeers(TrafficWorld world, int index)
        {
            var peers = new[] { -1, -1 };
            var distances = new[] { 45f, 45f };
            for (int i = 0; i < world.Vehicles.Length; i++)
            {
                if (i == index || !world.Vehicles[i].Active)
                    continue;
                float distance = Vector2.Distance(world.Vehicles[i].Position, world.Vehicles[index].Position);
                for (int p = 0; p < MaxPeers; p++)
                {
                    if (distance >= distances[p])
                        continue;
                    for (int slot = MaxPeers - 1; slot > p; slot--)
                    {
                        peers[slot] = peers[slot - 1];
                        distances[slot] = distances[slot - 1];
                    }
                    distances[p] = distance;
                    peers[p] = i;
                    break;
                }
            }
            return peers;
        }

        private static void Predict(TrafficWorld observed, int index, int level, int path,
            Vector2[,] positions, float[,] speeds)
        {
            TrafficWorld simulation = observed.Copy();
            for (int step = 0; step < Steps; step++)
            {
                TrafficAction action = Decide(simulation, index, level);
                TrafficState self = simulation.Vehicles[index];
                Vector2 next = simulation.Advance(self, action, PredictionStep);
                if (!TrafficRules.IsClear(simulation, index, next, PredictionStep, true))
                    next = self.Position;

                for (int i = 0; i < simulation.Vehicles.Length; i++)
                {
                    TrafficState vehicle = simulation.Vehicles[i];
                    if (!vehicle.Active)
                        continue;
                    TrafficLane lane = simulation.Lanes[vehicle.Home];
                    if (i == index)
                    {
                        vehicle.SideSpeed = (next.x - self.Position.x) / PredictionStep;
                        vehicle.Speed = Mathf.Abs(next.y - self.Position.y) / PredictionStep;
                        vehicle.Position = next;
                        simulation.RecordAction(ref vehicle, action);
                    }
                    else
                    {
                        vehicle.Position.y += vehicle.Speed * lane.Direction * PredictionStep;
                    }
                    vehicle.Active = (lane.End - vehicle.Position.y) * lane.Direction > 0f;
                    simulation.Vehicles[i] = vehicle;
                }
                positions[path, step] = simulation.Vehicles[index].Position;
                speeds[path, step] = simulation.Vehicles[index].Active ? simulation.Vehicles[index].Speed : 0f;
            }
        }

        private static float Score(TrafficWorld world, int index, int level, TrafficAction action,
            TrafficAction baseline, int[] peers, Vector2[,] paths, float[,] speeds)
        {
            TrafficState self = world.Vehicles[index];
            TrafficLane home = world.Lanes[self.Home];
            TrafficLane other = world.Lanes[1 - self.Home];
            Vector2 position = self.Position;
            float score = action.Speed * 0.8f - Mathf.Abs(action.Speed - self.Speed) * 0.15f;
            score -= Mathf.Abs(action.TargetSide - baseline.TargetSide) * 0.65f;
            if (action.Maneuver == baseline.Maneuver)
                score += level == 3 ? 2f : 1f;

            for (int step = 0; step < Steps; step++)
            {
                Vector2 next = world.Advance(self, action, PredictionStep);
                if (!world.ClearOfObstacles(position, next, self.HalfSize))
                    return float.NegativeInfinity;

                var interaction = Vector2.zero;
                for (int p = 0; p < MaxPeers && peers[p] >= 0; p++)
                {
                    TrafficState peer = world.Vehicles[peers[p]];
                    Vector2 before = step == 0 ? peer.Position : paths[p, step - 1];
                    Vector2 after = paths[p, step];
                    Vector2 offset = next - after;
                    Vector2 padding = self.HalfSize + peer.HalfSize + Vector2.one * TrafficWorld.Margin;
                    if (TrafficWorld.Sweeps(position - before, offset, new Rect(), padding))
                        return float.NegativeInfinity;

                    float distance = offset.magnitude;
                    if (level == 1)
                    {
                        score -= 2.5f / Mathf.Max(0.5f, distance);
                        if (peer.Home == self.Home && action.Maneuver == TrafficManeuver.Follow)
                        {
                            score -= 0.08f * Mathf.Abs(action.Speed - speeds[p, step]) / (1f + distance);
                            score -= 0.08f * Mathf.Abs(offset.x) / (1f + distance);
                        }
                    }
                    else if (level == 2)
                    {
                        interaction += Repulsion(offset, distance, padding.y);
                    }
                    else
                        score -= 1.5f / Mathf.Max(0.5f, distance);
                }

                if (level == 2)
                {
                    Vector2 force = RoadForce(home, other, self, baseline.TargetSide) + interaction;
                    score += Vector2.Dot(force, next - position) * 0.12f;
                }

                position = next;
                self.Position = next;
            }
            return score;
        }
    }
}
