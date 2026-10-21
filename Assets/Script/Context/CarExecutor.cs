using System;
using System.Collections;
using System.Collections.Generic;
using BrainSystem.Runtime;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class CarExecutor : MonoBehaviour, IAgentExecutor
{
    private Rigidbody2D rb;
    private Coroutine activeAction;
    private bool isExecuting;

    [Header("Speed Change")]
    [SerializeField] private float slowSpeedChangeRate = 1f;
    [SerializeField] private float normalSpeedChangeRate = 5f;
    [SerializeField] private float fastSpeedChangeRate = 10f;

    [Header("Lane Change")]
    [SerializeField] private LayerMask roadMask;
    [SerializeField] private float laneChangeSpeed = 5f;

    public bool IsExecuting => isExecuting;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnDisable()
    {
        if (activeAction != null)
            StopCoroutine(activeAction);

        activeAction = null;
        isExecuting = false;
    }

    public void Execute(ActionCommand command, WorldState state)
    {
        if (command == null)
            throw new ArgumentNullException(nameof(command));
        if (state == null)
            throw new ArgumentNullException(nameof(state));
        if (isExecuting)
            throw new InvalidOperationException(
                "The car is already executing an action.");

        switch (command.ActionName)
        {
            case "ChangeSpeed":
                float targetSpeed = command.Get<float>("targetSpeed");
                if (targetSpeed < 0f)
                    throw new ArgumentOutOfRangeException(
                        "targetSpeed", targetSpeed, "Speed cannot be negative.");

                float changeRate = GetSpeedChangeRate(command.Get<string>("mode"));
                RequireSpeedState(state);
                StartAction(ChangeSpeed(targetSpeed, changeRate, state));
                break;

            case "ChangeLane":
                int targetLane = command.Get<int>("targetLane");
                if (laneChangeSpeed <= 0f)
                    throw new InvalidOperationException(
                        "Lane change speed must be greater than zero.");

                Road road = GetCurrentRoad();
                if (!road.GetAvailableLanes().Contains(targetLane))
                    throw new ArgumentOutOfRangeException(
                        "targetLane",
                        targetLane,
                        "The requested lane is not available on the current road.");

                StartAction(ChangeLane(road.GetLaneCenter(targetLane)));
                break;

            case "Wait":
                float seconds = command.Get<float>("second");
                if (seconds < 0f)
                    throw new ArgumentOutOfRangeException(
                        "second", seconds, "Wait duration cannot be negative.");

                RequireSpeedState(state);
                StartAction(Wait(seconds, state));
                break;

            default:
                throw new ArgumentException(
                    $"CarExecutor does not support action '{command.ActionName}'.",
                    nameof(command));
        }
    }

    private void StartAction(IEnumerator action)
    {
        isExecuting = true;
        Coroutine coroutine = StartCoroutine(RunAction(action));
        if (isExecuting)
            activeAction = coroutine;
    }

    private IEnumerator RunAction(IEnumerator action)
    {
        try
        {
            yield return action;
        }
        finally
        {
            activeAction = null;
            isExecuting = false;
        }
    }

    private IEnumerator ChangeSpeed(
        float targetSpeed,
        float changeRate,
        WorldState state)
    {
        Vector2 direction = rb.linearVelocity.normalized;
        if (direction == Vector2.zero)
            direction = transform.up;

        float speed = rb.linearVelocity.magnitude;
        while (!Mathf.Approximately(speed, targetSpeed))
        {
            speed = Mathf.MoveTowards(
                speed,
                targetSpeed,
                changeRate * Time.fixedDeltaTime);
            rb.linearVelocity = direction * speed;
            state.Set("speed", speed);
            yield return new WaitForFixedUpdate();
        }

        rb.linearVelocity = direction * targetSpeed;
        state.Set("speed", targetSpeed);
    }

    private IEnumerator ChangeLane(Vector3 targetPosition)
    {
        while (Vector3.Distance(transform.position, targetPosition) > 0.01f)
        {
            Vector3 nextPosition = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                laneChangeSpeed * Time.fixedDeltaTime);
            rb.MovePosition(new Vector2(nextPosition.x, nextPosition.y));
            transform.position = new Vector3(
                nextPosition.x, nextPosition.y, nextPosition.z);
            yield return new WaitForFixedUpdate();
        }

        rb.MovePosition(new Vector2(targetPosition.x, targetPosition.y));
        transform.position = targetPosition;
    }

    private IEnumerator Wait(float seconds, WorldState state)
    {
        float speed = rb.linearVelocity.magnitude;
        float elapsed = 0f;

        while (elapsed < seconds)
        {
            Vector2 velocity = rb.linearVelocity;
            if (speed > 0f)
            {
                Vector2 direction = velocity.normalized;
                if (direction == Vector2.zero)
                    direction = transform.up;

                rb.linearVelocity = direction * speed;
            }

            state.Set("speed", speed);
            yield return new WaitForFixedUpdate();
            elapsed += Time.fixedDeltaTime;
        }
    }

    private float GetSpeedChangeRate(string mode)
    {
        float rate;
        switch (mode)
        {
            case "slow":
                rate = slowSpeedChangeRate;
                break;
            case "normal":
                rate = normalSpeedChangeRate;
                break;
            case "fast":
                rate = fastSpeedChangeRate;
                break;
            default:
                throw new ArgumentException(
                    $"Unsupported speed change mode: {mode}", nameof(mode));
        }

        if (rate <= 0f)
            throw new InvalidOperationException(
                $"The speed change rate for mode '{mode}' must be greater than zero.");

        return rate;
    }

    private static void RequireSpeedState(WorldState state)
    {
        if (!state.Contains("speed"))
            throw new ArgumentException(
                "Car actions require a WorldState with a float 'speed' field.",
                nameof(state));

        state.Get<float>("speed");
    }

    private Road GetCurrentRoad()
    {
        bool hitRoad = Physics.Raycast(
            transform.position + Vector3.up,
            Vector3.down,
            out RaycastHit hit,
            5f,
            roadMask);

        Road road = hitRoad ? hit.collider.GetComponentInParent<Road>() : null;
        if (road == null)
            throw new InvalidOperationException(
                "Cannot change lanes because no Road was detected beneath the car. "
                + "Configure CarExecutor's road mask and ensure the road is within range.");

        return road;
    }
}
