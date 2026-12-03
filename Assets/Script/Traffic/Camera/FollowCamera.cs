using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target Settings")]
    [Tooltip("The transform the camera will follow.")]
    [SerializeField] private Transform target;
    
    [Tooltip("Offset distance from the target.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 5f, -10f);

    [Header("Movement Settings")]
    [Tooltip("How smoothly the camera catches up to the target. Higher values mean faster/stiffer movement.")]
    [SerializeField] private float smoothSpeed = 10f;

    [Tooltip("Should the camera rotate to look at the target?")]
    [SerializeField] private bool lookAtTarget = true;

    private void LateUpdate()
    {
        if (target == null) return;

        // Calculate the desired position based on target position and offset
        Vector3 desiredPosition = target.position + offset;

        // Smoothly interpolate between current position and desired position
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        // Optionally rotate the camera to look directly at the target
        if (lookAtTarget)
        {
            transform.LookAt(target);
        }
    }
}