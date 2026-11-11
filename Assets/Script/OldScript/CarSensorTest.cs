using System.Collections;
using System.Collections.Generic;
using BrainSystem.Input;
using BrainSystem.Runtime;
using UnityEngine;

[RequireComponent(typeof(CarSensor), typeof(Rigidbody))]
public class CarSensorTest : MonoBehaviour
{
    [SerializeField] private float SensorUpdateInterval = 1f;

    [SerializeField] private StateSchema stateSchema;
    [SerializeField, Min(0.01f)] private float movementSpeed = 2f;

    private CarSensor sensor;
    private Rigidbody rb;
    private AgentState state;

    private void Awake()
    {
        sensor = GetComponent<CarSensor>();
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        if (stateSchema == null)
        {
            Debug.LogError("Assign a state schema before running the car sensor test.", this);
            enabled = false;
            return;
        }

        if (movementSpeed <= 0f)
        {
            Debug.LogError("Movement speed must be greater than zero.", this);
            enabled = false;
            return;
        }

        state = new AgentState(stateSchema);
        rb.linearVelocity = (Vector2)transform.up * movementSpeed;
        StartCoroutine(SenseEveryTwoSeconds());
    }

    private IEnumerator SenseEveryTwoSeconds()
    {
        while (true)
        {
            sensor.Sense(state);
            LogSensorState();
            yield return new WaitForSeconds(SensorUpdateInterval);
        }
    }

    private void LogSensorState()
    {
        List<int> availableLanes = state.Get<List<int>>("availableLanes");
        string lanes = $"[{string.Join(", ", availableLanes)}]";

        Debug.Log(
            $"Car sensor: speed={state.Get<float>("speed"):F2}, "
            + $"obstacleAhead={state.Get<bool>("obstacleAhead")}, "
            + $"distanceToObstacle={state.Get<float>("distanceToObstacle"):F2}, "
            + $"trafficLight={state.Get<string>("trafficLight")}, "
            + $"currentLane={state.Get<int>("currentLane")}, "
            + $"availableLanes={lanes}, "
            + $"distanceToDestination={state.Get<float>("distanceToDestination"):F2}",
            this);
    }
}
