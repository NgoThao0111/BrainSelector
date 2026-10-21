using UnityEngine;
using BrainSystem.Runtime;
using System;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody2D))]
public class CarSensor : MonoBehaviour, IAgentSensor
{
    private Rigidbody2D rb;
    private float distanceToObstacle = float.MaxValue;
    private TrafficLight currentTrafficLight;
    private Road currentRoad;
    private int currentLane;

    [Header("Obstacle Detection")]
    [SerializeField] private float sensorRange = 30f;
    [SerializeField] private LayerMask obstacleLayer = ~0;
    [SerializeField] private float raycastOriginDistance = 2f;

    [Header("Road Detection")]
    [SerializeField] private LayerMask roadMask;      // put roads/lanes on a "Road" layer

    [Header("Destination")]
    [SerializeField] private Transform destination;  
 
    // [Header("Debug")]
    // [SerializeField] private bool showObstacleDetectionGizmos = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Sense(WorldState state)
    {
        state.Set("speed", GetCarSpeed());
        state.Set("obstacleAhead", GetObstacleAhead());
        state.Set("distanceToObstacle", GetDistanceToObstacle());
        state.Set("trafficLight", GetCurrentTrafficLight());
        state.Set("availableLanes", GetAvailableLaneList());
        state.Set("currentLane", GetCurrentLane());
        state.Set("distanceToDestination", GetDistanceToDestination());
    }

    private float GetCarSpeed()
    {
        return rb.linearVelocity.magnitude;
    }

    private Boolean GetObstacleAhead()
    {
        Vector3 origin = transform.position + transform.forward * raycastOriginDistance;

        // Detect obstacles in front of the car.
        bool hitObstacle = Physics.Raycast(
            origin,
            transform.forward,
            out RaycastHit hit,
            sensorRange,
            obstacleLayer
        );

        if (hitObstacle)
        {
            distanceToObstacle = hit.distance;
            return true;
        }
        else
        {
            distanceToObstacle = float.MaxValue;
            return false;
        }
    }

    private float GetDistanceToObstacle()
    {
        return distanceToObstacle;
    }

    public void SetCurrentTrafficLight(TrafficLight light)
    {
        currentTrafficLight = light;
    }

    public void ClearCurrentTrafficLight(TrafficLight light)
    {
        if (currentTrafficLight == light)
        {
            currentTrafficLight = null;
        }
    }

    private string GetCurrentTrafficLight()
    {
        if(currentTrafficLight == null)
            return "none";
        return currentTrafficLight.GetCurrentColor();
    }

    private List<int> GetAvailableLaneList()
    {
        
        List<int> availableLanes = new List<int>();
        if (Physics.Raycast(transform.position + Vector3.up, Vector3.down,
                            out RaycastHit hit, 5f, roadMask))
        {
            var road = hit.collider.GetComponentInParent<Road>();
            if (road != null) currentRoad = road;   // updates automatically when the car enters another road
        }

        if (currentRoad != null)
        {
            availableLanes = currentRoad.GetAvailableLanes();
            currentLane = currentRoad.GetLaneIndex(transform.position);
        }
        return availableLanes;
    }

    private int GetCurrentLane()
    {
        return currentLane;
    }

    private float GetDistanceToDestination()
    {
        return Vector3.Distance(transform.position, destination.position);
    }

}