using System;
using BrainFrameWork;
using UnityEngine;

namespace TwoWayTraffic
{
    // Khai báo kiểu dữ liệu để BrainRuntime cấu hình scope trong Inspector.
    [Serializable]
    public sealed class TrafficScope : ConfiguredBrainScope<BrainContext, Vector3>
    {
    }
}
