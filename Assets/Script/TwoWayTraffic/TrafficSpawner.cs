using System.Collections;
using UnityEngine;

namespace TwoWayTraffic
{
    public sealed class TrafficSpawner : MonoBehaviour
    {
        private enum BrainSelection { OneBrain, TwoBrains, FourBrains }

        [SerializeField] private TrafficVehicle vehiclePrefab;
        [SerializeField] private Transform destination;
        [SerializeField, Min(0.01f)] private float spawnInterval = 2f;
        [SerializeField, Min(0f)] private float spawnOffset = 1.5f;
        [SerializeField, Min(0f)] private float minSpeed = 3f;
        [SerializeField, Min(0f)] private float maxSpeed = 6f;
        [SerializeField] private BrainSelection selection;
        [SerializeField] private TrafficMode firstBrain;
        [SerializeField] private TrafficMode secondBrain = TrafficMode.Boid;

        private IEnumerator Start()
        {
            if (vehiclePrefab == null)
            {
                Debug.LogError("TrafficSpawner cần prefab có TrafficVehicle.", this);
                yield break;
            }

            while (true)
            {
                // Tạo một xe ở mỗi bên theo trục X cục bộ của điểm spawn.
                float randomOffset = Random.Range(-spawnOffset, spawnOffset);
                Spawn(randomOffset);
                yield return new WaitForSeconds(Mathf.Max(0.01f, spawnInterval));
            }
        }

        private void Spawn(float offset)
        {
            TrafficMode brain = firstBrain;
            if (selection == BrainSelection.TwoBrains)
                brain = Random.Range(0, 2) == 0 ? firstBrain : secondBrain;
            else if (selection == BrainSelection.FourBrains)
                brain = (TrafficMode)Random.Range(0, 4);

            float lower = Mathf.Max(0f, Mathf.Min(minSpeed, maxSpeed));
            float upper = Mathf.Max(0f, Mathf.Max(minSpeed, maxSpeed));
            Vector3 position = transform.position + transform.right * offset;
            TrafficVehicle vehicle = Instantiate(vehiclePrefab, position, transform.rotation);
            vehicle.ConfigureSpawn(Random.Range(lower, upper), brain, destination);
        }
    }
}
