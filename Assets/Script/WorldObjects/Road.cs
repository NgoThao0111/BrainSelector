using System.Collections.Generic;
using UnityEngine;

public class Road : MonoBehaviour
{
    Transform[] lanes;

    void Awake() => Refresh();

    // Call again if you add/remove lanes at runtime
    public void Refresh()
    {
        lanes = new Transform[transform.childCount];
        for (int i = 0; i < lanes.Length; i++) lanes[i] = transform.GetChild(i);

        // rightmost first => lane 1 is the right-most lane
        System.Array.Sort(lanes, (a, b) => Side(b.position).CompareTo(Side(a.position)));
    }

    // Signed offset along the road's right axis (+ = right)
    float Side(Vector3 worldPos) => Vector3.Dot(worldPos - transform.position, transform.right);

    public List<int> GetAvailableLanes()
    {
        var list = new List<int>(lanes.Length);
        for (int i = 1; i <= lanes.Length; i++) list.Add(i);
        return list;                      // 3 lanes => {1, 2, 3}
    }

    // Nearest lane to a world position, 1-based
    public int GetLaneIndex(Vector3 worldPos)
    {
        float s = Side(worldPos);
        int best = 1;
        float bestDist = float.MaxValue;
        for (int i = 0; i < lanes.Length; i++)
        {
            float d = Mathf.Abs(s - Side(lanes[i].position));
            if (d < bestDist) { bestDist = d; best = i + 1; }
        }
        return best;
    }

    // Useful later for the ChangeLane executor
    public Vector3 GetLaneCenter(int lane) => lanes[lane - 1].position;
}