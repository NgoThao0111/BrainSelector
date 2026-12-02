using UnityEngine;

public sealed class Road2Way : MonoBehaviour
{
    public enum Direction { A, B }

    [SerializeField] private BoxCollider laneA;
    [SerializeField] private BoxCollider laneB;

    public void GetLane(Direction direction, out Vector3 entry, out Vector3 exit)
    {
        BoxCollider box = direction == Direction.A ? laneA : laneB;
        Vector3 halfLength = Vector3.forward * (box.size.z * 0.5f);
        entry = box.transform.TransformPoint(box.center - halfLength);
        exit = box.transform.TransformPoint(box.center + halfLength);
    }

    public BoxCollider GetLaneBox(Direction direction)
    {
        return direction == Direction.A ? laneA : laneB;
    }
}