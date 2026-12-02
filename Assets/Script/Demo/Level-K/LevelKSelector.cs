using System;
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace Traffic.LevelK
{
    [Serializable]
    public sealed class LevelKSelector : BrainSelector<BrainContext>
    {
        private enum LevelMode { L0, L1, L2, L3, Random }

        [SerializeField] private LevelMode mode = LevelMode.L0;

        public override string Select(BrainContext context, IReadOnlyList<string> brainIds)
        {
            if (mode == LevelMode.Random)
            {
                float sample = context.Read(TrafficQueries.LevelSample);
                int index = Mathf.Min(brainIds.Count - 1,
                    Mathf.FloorToInt(sample * brainIds.Count));
                return brainIds[index];
            }

            // Older scenes serialized the removed level as 5.
            string requested = (int)mode == 5 ? nameof(LevelMode.L3) : mode.ToString();
            foreach (string id in brainIds)
            {
                if (id == requested)
                    return id;
            }

            throw new InvalidOperationException($"Traffic brain '{requested}' is missing.");
        }
    }
}

