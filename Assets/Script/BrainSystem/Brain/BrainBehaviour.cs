using UnityEngine;

namespace BrainSystem.Runtime
{
    // A new brain type supplies its own component, runner and (optionally) custom editor.
    // The host does not enumerate or switch over concrete brain implementations.
    public abstract class BrainBehaviour : MonoBehaviour
    {
        public string brainName = "Brain";
        public abstract IBrainRunner CreateRunner(BrainContext context);
    }

    public interface IBrainRunner
    {
        void Tick(float deltaTime);
    }
}
