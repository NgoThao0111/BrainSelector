# Kế hoạch triển khai Level-k Traffic

Dựa trên [thiết kế Level-k](level-k-traffic-architecture.md) và `Assets/Script/BrainFramework`. Bắt đầu bằng một đoạn đường thẳng, mỗi chiều có một làn. Mỗi xe chạy theo chiều đã được gán lúc spawn và biến mất khi đến mặt cuối của làn gốc. Xe không cần `Transform` đích. Mặt cuối lấy từ hình học BoxCollider và dùng để kiểm tra vòng đời xe.

## Lộ trình

| Mốc | Triển khai | Điều kiện hoàn thành |
| --- | --- | --- |
| 1. Scope, Selector, L0 | **1A:** Nối `BrainRuntime`, `StepSnapshot`, selector và hai BoxCollider. Chạy thử bám tâm làn và dừng bằng raycast. **1B:** Thêm A* và bám waypoint để vòng vật cản trong làn gốc hoặc tạm mượn làn đối diện. | L0 tự tìm và chạy theo đường vòng khi khả thi, trở lại làn gốc rồi biến mất ở cuối làn. Xe dừng khi không có đường an toàn và thử lại khi đường thông. Báo cáo ghi snapshot và các query đã đọc. |
| 2. Dữ liệu và kiểm tra an toàn chung | Ghi cùng một snapshot cho mọi xe ở đầu tick, rồi mới chọn và áp dụng lệnh. Snapshot chứa ID, làn gốc, vị trí, vận tốc, kích thước, hướng, vật cản và giới hạn đường. Tách `LaneGeometry`, `TrafficSensors`, kiểm tra quỹ đạo và điều khiển xe. | Kiểm thử được xe theo sau, giảm tốc, dừng và giữ khoảng cách. Bộ kiểm tra loại quỹ đạo chạm vật cản, thân xe khác hoặc vượt biên ngoài. |
| 3. Hành động và dự đoán | Dùng tập phương án giữ làn, giảm tốc, dừng, dịch ngang, lấn làn và trở về. Mô phỏng trên bản sao dữ liệu với bước cố định, khoảng dự đoán hữu hạn và cùng giới hạn động học với xe thật. | Dự đoán lặp lại từ cùng snapshot. Phương án khả thi được chấm theo tiến độ dọc làn, khoảng cách an toàn, độ mượt và các tiêu chí của cấp đang chạy. Tập rỗng trả về lệnh giảm tốc hoặc dừng. |
| 4. L1 | `TrafficBrainL1` dự đoán xe khác theo L0. Dùng Separation, Alignment và Cohesion để sinh phương án và chọn phản ứng tốt nhất. | Xe giảm xung đột với xe xung quanh. L1 dùng cùng kiểm tra an toàn chung, kể cả khi Boids chưa có lực giữ làn. |
| 5. L2 | `TrafficBrainL2` dự đoán L1. Dùng lực tiến theo chiều làn, lực tương tác với xe, lực biên đường và lực về tâm làn để sinh phương án. | Xe điều chỉnh mức dịch ngang, tốc độ và thời điểm quay về theo chuyển động dự đoán của các xe khác. |
| 6. L3 | `TrafficBrainL3` dự đoán L2. Dùng luật để tạo và lọc hành động giữ làn, theo xe, vượt, nhường và quay về. Gom logic theo vai trò để dễ kiểm thử. | Chạy đủ tình huống vượt ba xe và né vật cản, kể cả trường hợp phải chờ hoặc hủy phương án. |
| 7. Chạy hỗn hợp | Đăng ký mỗi level bằng một brain và một ID (`L0` đến `L3`) trên cùng scope. Chạy kịch bản cố định trước, sau đó mới dùng `Random`. | Đo số va chạm, lượt vượt/né thành công, thời gian từ spawn đến cuối làn, lưu lượng và thời gian xử lý mỗi tick. Khi đánh giá riêng tác động của độ sâu Level-k, giữ chung chính sách, tập hành động và hàm chấm điểm. |

### Vượt xe trên đường hai chiều

1. **Xe A vượt** nhận diện B chậm phía trước. A chỉ bắt đầu lấn khi có hành lang đủ rộng và dự đoán đủ thời gian để vượt, trở về và ổn định trước khi gặp C hoặc hết làn. A bám B nếu điều kiện chưa đủ. Khi đang vượt, A đánh giá lại mỗi tick và chọn trở về khi có khoảng trống hoặc giảm tốc theo quỹ đạo khả thi. Chỉ kết thúc pha vượt sau khi cả thân A đã về làn gốc với khoảng cách đủ trước B.
2. **Xe B được vượt** giữ hành lang ổn định, tránh tăng tốc khi A đi song song và duy trì khoảng cách với xe phía trước. B chỉ dịch về phía mép ngoài nếu quy tắc của level cho phép và còn chỗ cho toàn bộ thân xe.
3. **Xe C ngược chiều** giảm tốc hoặc dừng trước vùng xung đột. Có thể dịch về mép ngoài trong làn của C khi đủ chỗ. A kiểm tra an toàn theo chuyển động quan sát được và quỹ đạo dự đoán của C. Khả năng C sẽ nhường không đủ để A bắt đầu vượt.
4. Kiểm thử riêng các ca không có C, C còn xa, C đến gần, C không nhường, A thiếu chỗ nhập lại, B bất ngờ giảm tốc và hai xe đồng thời muốn lấn vào cùng hành lang. Lưu pha vượt theo từng xe để tránh đổi ý mỗi tick. Các trạng thái đó đi vào snapshot và bản sao dự đoán.

### Né vật cản trên một chiều

1. Gán tất cả GameObject mang collider vật cản vào layer `TrafficObstacle`. Raycast về phía trước chỉ đọc layer này. Với phiên bản chạy nhiều xe, lấy thêm dữ liệu xe qua layer xe hoặc registry riêng.
2. Khi raycast hoặc shape cast phát hiện tuyến hiện tại bị chặn, L0 dùng A* trong làn gốc trước. Nếu không có đường đi đủ rộng, mở vùng tìm kiếm sang làn đối diện. Kiểm tra toàn bộ đoạn dịch ngang, đi qua và về làn bằng kích thước thân xe và khoảng đệm.
3. Chỉ nhận đường vòng qua làn đối diện khi có hành lang trở về và cửa sổ an toàn cho cả lượt lấn. Nếu cả hai lượt tìm đều thất bại hoặc hành lang chưa an toàn, dừng chờ rồi thử lại. Giữ nguyên ID làn gốc và lấy đầu ra của làn đó làm điều kiện biến mất.
4. Kiểm thử vật cản lệch trái, lệch phải, chiếm hết làn, gần cuối làn và có xe khác đi cạnh. Cần kiểm tra xe đã qua hết chiều dài vật cản trước khi trở về tâm.

## Hướng dẫn tự làm mốc 1

Các đoạn C# ở bước 1–6 là mẫu cho mốc **1A** để tự tạo file trong Unity. Có thể giữ chúng cùng một thư mục ngoài `Editor`. Chạy thử một xe trên mỗi làn để kiểm chứng luồng chọn brain và vòng đời xe. Sau đó thực hiện [bước 7](#7-hoàn-thành-l0-bằng-a-và-bám-waypoint) để hoàn thành mốc **1B** và dùng A* né vật cản.

### 1. Tạo Scope và Snapshot

Tạo `TrafficScope.cs`. `BrainContext` là kiểu dữ liệu đầu vào chung của selector và brain. `TrafficCommand` mang vị trí và hướng để component xe áp dụng. Khi chạy, `BrainRuntime.Awake` lấy cấu hình trên Inspector để tạo scope và đăng ký các brain, selector có kiểu tương thích.

```csharp
using System;
using BrainFrameWork;
using UnityEngine;

public struct TrafficCommand
{
    public Vector3 Position;
    public Vector3 Forward;
}

[Serializable]
public sealed class TrafficScope
    : ConfiguredBrainScope<BrainContext, TrafficCommand>
{
}
```

Tạo `TrafficSnapshot.cs`. Snapshot giữ các giá trị đã thu thập cho một xe ở một tick. `TrafficMotion` chứa vị trí trên đường tâm, hướng tiến, thời gian bước và giới hạn quãng đường tính từ raycast và mặt cuối làn. `TrafficQueries` khai báo hai query dùng chung. `Read<T>` so khớp đối tượng query với khai báo tương ứng rồi trả dữ liệu đã lưu. Mỗi query có kiểu cố định nên ép kiểu dựa trên đúng đối tượng đã so khớp. Query ID được dùng để ghi báo cáo. Khi bổ sung query, thêm khai báo và nhánh đọc tương ứng. Các giá trị được sao chép lúc tạo snapshot, nên hai context có thể đọc cùng dữ liệu ngay cả khi xe cập nhật sau bước quyết định.

```csharp
using System;
using BrainFrameWork;
using UnityEngine;

public readonly struct TrafficMotion
{
    public Vector3 CenterlinePoint { get; }
    public Vector3 Forward { get; }
    public float ForwardStepLimit { get; }
    public float DeltaTime { get; }

    public TrafficMotion(Vector3 centerlinePoint, Vector3 forward,
        float forwardStepLimit, float deltaTime)
    {
        CenterlinePoint = centerlinePoint;
        Forward = forward;
        ForwardStepLimit = forwardStepLimit;
        DeltaTime = deltaTime;
    }
}

public static class TrafficQueries
{
    public static readonly WorldQuery<float> LevelSample = new("traffic.level-sample");
    public static readonly WorldQuery<TrafficMotion> Motion = new("traffic.motion");
}

public sealed class TrafficSnapshot : IWorldSnapshot
{
    private readonly float levelSample;
    private readonly TrafficMotion motion;

    public string Id { get; }

    public TrafficSnapshot(string id, float levelSample, TrafficMotion motion)
    {
        Id = id;
        this.levelSample = levelSample;
        this.motion = motion;
    }

    public T Read<T>(WorldQuery<T> query)
    {
        if (ReferenceEquals(query, TrafficQueries.LevelSample))
            return (T)(object)levelSample;

        if (ReferenceEquals(query, TrafficQueries.Motion))
            return (T)(object)motion;

        throw new ArgumentException($"Unknown traffic query '{query.Id}'.", nameof(query));
    }
}
```

### 2. Tạo Selector

Tạo `TrafficLevelSelector.cs`. Trường `mode` hiện trên Inspector và chọn ID đúng theo enum. Chế độ `Random` đọc `TrafficQueries.LevelSample` qua context rồi chuyển mẫu `[0, 1]` của xe thành chỉ số trong danh sách brain đã đăng ký. Xe giữ mẫu từ `Start`, nên các lần gọi `Select` sau chọn cùng level với cùng cấu hình. Chế độ cố định chỉ đối chiếu ID trong danh sách và báo lỗi nếu brain còn thiếu. Trong mốc đầu, `L0` và `Random` đều chạy được khi danh sách có duy nhất L0.

```csharp
using System;
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

[Serializable]
public sealed class TrafficLevelSelector : BrainSelector<BrainContext>
{
    private enum LevelMode { L0, L1, L2, L3, Random }

    [SerializeField] private LevelMode mode = LevelMode.L0;

    public override string Select(
        BrainContext context, IReadOnlyList<string> brainIds)
    {
        if (mode == LevelMode.Random)
        {
            float sample = context.Read(TrafficQueries.LevelSample);
            int index = Mathf.Min(brainIds.Count - 1,
                Mathf.FloorToInt(sample * brainIds.Count));
            return brainIds[index];
        }

        string requested = mode.ToString();
        foreach (string id in brainIds)
        {
            if (id == requested)
                return id;
        }

        throw new InvalidOperationException($"Traffic brain '{requested}' is missing.");
    }
}
```

### 3. Tạo Brain L0

Tạo `TrafficBrainL0.cs` cho mốc 1A. `Evaluate` đọc `TrafficQueries.Motion` qua context rồi chuyển dữ liệu cho `FollowLane`. Hàm này tính quãng đường theo `speed * DeltaTime`, giới hạn bằng `ForwardStepLimit` và trả vị trí tiếp theo dọc đường tâm cùng hướng tiến. Ở bước 7, thay đường tâm cố định bằng tuyến waypoint do A* tìm khi cần vòng vật cản, kể cả trên đoạn đường thẳng.

```csharp
using System;
using BrainFrameWork;
using UnityEngine;

[Serializable]
public sealed class TrafficBrainL0 : Brain<BrainContext, TrafficCommand>
{
    [SerializeField, Min(0f)] private float speed = 5f;

    public override TrafficCommand Evaluate(BrainContext context)
    {
        return FollowLane(context.Read(TrafficQueries.Motion), speed);
    }

    public static TrafficCommand FollowLane(TrafficMotion motion, float speed)
    {
        float distance = Mathf.Min(speed * motion.DeltaTime, motion.ForwardStepLimit);

        return new TrafficCommand
        {
            Position = motion.CenterlinePoint + motion.Forward * distance,
            Forward = motion.Forward
        };
    }
}
```

### 4. Lấy hình học từ hai BoxCollider

Tạo `TrafficRoad.cs`. Kéo hai collider vào `laneA` và `laneB`. Mỗi box có local Z là trục dọc và local +Z là chiều xe chạy. `center ± size.z / 2` tạo điểm đầu và điểm cuối theo tọa độ local, sau đó `TransformPoint` chuyển sang tọa độ world, tính cả rotation và scale. Chỉ dùng XZ để giữ nguyên cao độ pivot xe, phù hợp đoạn đường phẳng. Collider có thể là trigger vì nó dùng làm dữ liệu hình học.

```csharp
using UnityEngine;

public sealed class TrafficRoad : MonoBehaviour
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
}
```

### 5. Nối xe với Scope

Tạo `TrafficVehicle.cs`. `Start` lấy scope sau khi `BrainRuntime.Awake` đăng ký, chụp hình học làn gốc và lấy mẫu level cho xe. `FixedUpdate` chiếu vị trí xe lên đường tâm để tính tiến độ. Raycast chạy từ điểm trên đường tâm ở cao độ `rayHeight` so với pivot và chỉ đọc `obstacleMask`. Trừ `frontClearance` khỏi khoảng cách hit để chừa chỗ cho nửa thân trước và khoảng đệm. Xe chụp kết quả vào `TrafficSnapshot`, dùng ID của component và số lần chụp để nhận diện snapshot trong báo cáo.

`scope.StepSnapshot(snapshot)` tạo hai `BrainContext` riêng từ cùng snapshot. Framework gọi selector và đóng context của selector, sau đó gọi brain với context còn lại. Nhờ vậy, báo cáo có `SnapshotId`, `SelectorReads` và `BrainReads` riêng. Khi có kết quả, Rigidbody kinematic nhận lệnh. Xe bị xóa ở tick nhìn thấy pivot chạm mặt cuối làn, sau khi physics đã áp dụng bước di chuyển trước đó.

```csharp
using BrainFrameWork;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class TrafficVehicle : MonoBehaviour
{
    [SerializeField] private BrainRuntime runtime;
    [SerializeField] private TrafficRoad road;
    [SerializeField] private TrafficRoad.Direction direction;
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField, Min(0f)] private float rayHeight = 0.5f;
    [SerializeField, Min(0.1f)] private float sensorRange = 10f;
    [SerializeField, Min(0.1f)] private float frontClearance = 2.5f;

    private BrainScope<BrainContext, TrafficCommand> scope;
    private Rigidbody body;
    private Vector3 entry;
    private Vector3 forward;
    private float length;
    private float levelSample;
    private long snapshotNumber;

    private void Start()
    {
        body = GetComponent<Rigidbody>();
        scope = runtime.GetScope<BrainContext, TrafficCommand>("traffic");
        road.GetLane(direction, out entry, out Vector3 exit);
        entry.y = body.position.y;
        exit.y = entry.y;
        length = Vector3.Distance(entry, exit);
        if (length <= 0.001f)
        {
            Debug.LogError("The traffic lane needs horizontal length.", this);
            enabled = false;
            return;
        }

        forward = (exit - entry) / length;
        levelSample = Random.value;
    }

    private void FixedUpdate()
    {
        float progress = Mathf.Clamp(Vector3.Dot(body.position - entry, forward), 0f, length);
        float remaining = length - progress;
        if (remaining <= 0.001f)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 centerlinePoint = entry + forward * progress;
        Vector3 rayOrigin = centerlinePoint + Vector3.up * rayHeight;
        float stepLimit = Mathf.Min(remaining, Mathf.Max(0f, sensorRange - frontClearance));

        if (Physics.Raycast(rayOrigin, forward, out RaycastHit hit, sensorRange,
            obstacleMask, QueryTriggerInteraction.Ignore))
        {
            stepLimit = Mathf.Min(stepLimit, Mathf.Max(0f, hit.distance - frontClearance));
        }

        var motion = new TrafficMotion(centerlinePoint, forward, stepLimit, Time.fixedDeltaTime);
        var snapshot = new TrafficSnapshot(
            $"vehicle-{GetInstanceID()}-snapshot-{++snapshotNumber}", levelSample, motion);
        var report = scope.StepSnapshot(snapshot);

        if (report.HasResult)
        {
            body.MovePosition(report.Result.Position);
            body.MoveRotation(Quaternion.LookRotation(report.Result.Forward));
        }
    }
}
```

Đặt `frontClearance` theo khoảng cách từ pivot đến mũi xe cộng khoảng đệm, và đặt `sensorRange` lớn hơn giá trị này. Ví dụ dùng `2.5` và `10` nếu mũi xe cách pivot tối đa `2` mét. Chọn `rayHeight` để tia đi qua thân vật cản, đặt xe ban đầu ở tâm làn, hướng model theo local +Z và đặt ngoài collider vật cản. Một tia giữa chỉ kiểm tra được đường tâm ở cao độ đã chọn. Bước 7 dùng hình bao thân xe để phát hiện vật cản lệch tâm và kiểm tra chuyển động ngang.

### 6. Cấu hình Inspector và chạy thử

1. Trong scene thử, đặt hai box song song, mỗi box phủ một chiều. Xoay một box 180° quanh trục Y để hai local +Z ngược nhau. Nếu dùng scene `2-way street`, chọn một đoạn thẳng để thử và tạo cặp box logic riêng phủ đúng đoạn đó.
2. Thêm `TrafficRoad` vào một GameObject rồi gán hai collider. Tạo layer `TrafficObstacle`, gán nó cho GameObject thực sự mang collider của vật cản. Collider vật cản dùng chế độ thường để raycast nhận, vì mẫu gọi `QueryTriggerInteraction.Ignore`.
3. Thêm `BrainRuntime`. Trong Inspector, bấm **Add Scope**, chọn `TrafficScope` và nhập `traffic` ở Scope Id. Bấm **Add Brain**, chọn `TrafficBrainL0` và nhập `L0` ở Brain Id. Ở Selector chọn `TrafficLevelSelector` và đặt Mode là `L0`.
4. Thêm `TrafficVehicle` lên root xe cùng Rigidbody. Bật **Is Kinematic**, tắt **Use Gravity**, gán runtime, road, hướng A hoặc B và chọn `TrafficObstacle` trong Obstacle Mask. Đặt một xe ở tâm mỗi box, gần đầu vào. Mẫu di chuyển theo hướng +Z của root xe.
5. Chạy thử đường trống. Xe A và B phải chạy ngược chiều và lần lượt biến mất ở đúng mặt cuối box của mình. Thêm vật cản trên tâm một làn, đủ xa điểm spawn và trước cuối làn. Kiểm tra xe trong làn đó dừng, xe chiều kia đi tiếp, rồi dời vật cản ra để xe chạy lại.
6. Kiểm tra báo cáo trong Console. Mỗi lần `StepSnapshot` phải ghi brain `L0`, ID snapshot và `BrainReads` chứa `traffic.motion`. Với Mode `L0`, `SelectorReads` để trống vì selector chỉ dùng cấu hình. Thoát Play Mode, đổi sang `Random` rồi chạy lại. Lúc này `SelectorReads` phải chứa `traffic.level-sample`.

### 7. Hoàn thành L0 bằng A* và bám waypoint

Trong project hiện tại, `TrafficBrainL0` nằm trong `Level0Brain.cs`, component điều khiển xe là `LevelKVehicle`, và hai box được gán trong `Road2Way`. Áp dụng bước này vào các lớp đó cùng `TrafficSnapshot` và `TrafficCommand` hiện có. `LevelKScope` và `LevelKSelector` tiếp tục dùng cấu hình hiện tại.

Giữ `TrafficScope`, selector và `StepSnapshot`. Tách phần mới thành `TrafficPathPlanner` để dựng đường, `TrafficPathFollower` để bám waypoint, và bộ kiểm tra hành lang để vừa kiểm tra tuyến A* vừa giới hạn bước di chuyển thực tế. `TrafficBrainL0.Evaluate` đọc snapshot, gọi các phần này và trả lệnh. L0 dùng vị trí và vận tốc đang quan sát để kiểm tra an toàn, đúng với vai trò chính sách cơ sở của Level‑k.

1. **Mở rộng dữ liệu đọc.** Thêm `TrafficQueries.Navigation` và nhánh tương ứng trong `TrafficSnapshot.Read<T>`. `TrafficVehicle` ghi vị trí thực, heading, kích thước xe, ID làn gốc, hình học hai box, vật cản và trạng thái xe gần đó vào snapshot. Raycast trên `TrafficObstacle` là tín hiệu phát hiện nhanh. Để đánh dấu vùng chiếm chỗ, thu collider trong vùng tìm kiếm hoặc dùng danh sách vật cản rồi sao chép hình học cần thiết trước `StepSnapshot`. Đọc xe gần đó từ registry hoặc layer xe riêng. Tăng tầm thu thập để thấy cả đoạn vòng, chỗ nhập lại và đoạn xe ngược chiều có thể đi tới trong thời gian đó. Nếu thiếu dữ liệu để kiểm tra một hành lang, xe chờ trước khi lấn.
2. **Dựng graph nhỏ theo mặt đường.** Dùng trục tiến của làn gốc làm trục dọc và trục vuông góc trên mặt phẳng XZ làm trục ngang. Lấy các hàng điểm dọc đường và vài cột ngang trong mỗi làn. Điểm xuất phát là vị trí thực của xe. Điểm kết thúc tìm kiếm là một điểm trên tâm làn gốc sau vật cản, đủ xa để cả đuôi xe thoát khỏi vật cản và để xe nhập lại trước mặt cuối. Điểm đó được suy ra từ snapshot. Khi kết nối các hàng, dùng cạnh tiến thẳng hoặc tiến chéo với độ dốc ngang phù hợp khả năng lái. Kiểm tra hình bao xe dọc toàn bộ cạnh, gồm cả đoạn đổi hướng, rồi loại cạnh chạm vùng vật cản có khoảng đệm hoặc vượt mép ngoài của hai box. Giữ cùng chiều tiến của làn gốc kể cả khi đi bên trong box đối diện.
3. **Chạy A* hai lượt khi tuyến hiện tại bị chặn.** Lượt đầu giới hạn toàn bộ hình bao xe trong làn gốc. Nếu thất bại, lượt hai cho phép mượn làn đối diện, vẫn bắt buộc về làn gốc trước cuối đường. Dùng tổng chiều dài cạnh cộng chi phí đổi làn và quãng đường đi trong làn đối diện. Dùng khoảng cách thẳng tới điểm nhập lại làm heuristic. Khi tìm thấy tuyến, lần theo nút cha để lấy waypoint. Kiểm tra hành lang lấn theo thời gian từ lúc thân xe qua vạch đến lúc toàn thân trở lại, đối chiếu vị trí xe ngược chiều theo vận tốc quan sát và chừa khoảng đệm. Nếu quỹ đạo dự kiến gây xung đột, lưu trạng thái chờ để thử lại ở tick sau. Khi xe đã lấn, kiểm tra lại mỗi tick và chọn đường về khả thi hoặc giảm tốc theo khoảng trống thực tế trước khi áp dụng lệnh.
4. **Nối waypoint với chuyển động và vòng đời.** Thay `FollowLane` bằng phần bám đoạn waypoint từ vị trí thực. Giới hạn bước theo `speed * DeltaTime`, khoảng cách tới waypoint và khoảng trống dọc theo hướng lệnh. Với mốc này có thể đi hết tối đa một đoạn waypoint mỗi tick để tránh cắt góc. Thay `ForwardStepLimit` từ tia ở tâm bằng giới hạn kiểm tra theo đoạn xe sắp đi. Lưu tuyến và chỉ số waypoint theo từng xe, vì một scope có thể phục vụ nhiều xe. Ví dụ snapshot mang bản sao kế hoạch hiện tại, brain trả về kế hoạch cập nhật cùng lệnh và `TrafficVehicle` lưu kết quả cho tick kế. Kiểm tra lại tuyến đang bám khi có vật cản mới. Sau waypoint nhập lại, tiếp tục bám tâm. Chỉ xóa xe ở mặt cuối làn gốc khi xe đã về làn đó. Nếu hết chỗ nhập lại, dừng trước khi bắt đầu lấn.

Mã giả sau mô tả luồng nối các lớp. `FindRoute` chạy A* trên các cạnh đã kiểm tra hình học. `CanUseRouteNow` kiểm tra thời điểm xe chiếm hành lang bằng snapshot hiện tại. `FollowNextWaypoint` trả lệnh giới hạn theo khoảng trống thực tế của bước kế tiếp.

```text
Evaluate(context):
    state = context.Read(TrafficQueries.Navigation)
    route = state.CurrentRoute

    if route is missing or its remaining edges are blocked:
        if state.VehicleOccupiesOppositeLane:
            route = FindRoute(state, bothLanes, endInOriginalLane)
        else:
            route = FindRoute(state, originalLaneOnly, endInOriginalLane)
            if route is missing:
                route = FindRoute(state, bothLanes, endInOriginalLane)

    if route is missing or CanUseRouteNow(state, route) is false:
        return BrakeWithinVerifiedClearance(state)

    return FollowNextWaypoint(state, route)
```

Với đường trống, có thể dùng tuyến thẳng theo tâm làn làm tuyến ban đầu và giữ nguyên tới khi phát hiện bị chặn. Khi kiểm thử, vẽ các cạnh hợp lệ và waypoint bằng Gizmos để thấy A* chọn đường nào. Chạy lần lượt các ca sau:

| Kịch bản | Kết quả cần thấy |
| --- | --- |
| Vật cản lệch, trong làn còn đủ chỗ cho cả thân xe | A* tìm đường vòng trong làn gốc rồi về tâm. |
| Vật cản chắn hết làn, làn đối diện trống và đủ chỗ trở về | Xe lấn sang làn đối diện, vượt qua vật cản, nhập lại và biến mất ở cuối làn gốc. |
| Làn đối diện có xe tới gần | Xe chờ trước vật cản. Khi đủ khoảng trống cho cả lượt lấn và trở về, A* tìm lại đường và xe đi tiếp. |
| Hai làn cùng tắc hoặc vật cản ở quá gần cuối làn | Xe dừng trước vật cản và giữ nguyên làn gốc. |
| Vật cản mới xuất hiện khi đang bám waypoint | Xe kiểm tra lại đoạn sắp đi, giảm tốc nếu cần và tìm lại tuyến từ vị trí thực. |

## Nối thêm brain sau L0

Tạo mỗi lớp `[Serializable]` kế thừa `Brain<BrainContext, TrafficCommand>` và đăng ký với ID tương ứng. Thêm `WorldQuery<T>` cho dữ liệu brain cần và đọc qua `context.Read(...)` trong `Evaluate`. Giữ selector làm nhiệm vụ chọn cấp của xe. Trong brain cấp cao, gọi chính sách của cấp thấp hơn trực tiếp trên bản sao trạng thái để dự đoán. Ví dụ L1 dùng lại `TrafficPathPlanner` và `TrafficPathFollower` của L0 với vật cản, kế hoạch theo xe và tốc độ của trạng thái mô phỏng. Framework chặn việc gọi lại `StepSnapshot` trên cùng scope khi scope đang chạy. Có thể tách mỗi brain thành phần dự đoán, thuật toán hành vi và bộ đánh giá phương án.

Khi chuyển sang nhiều xe, phần điều phối thu thập một bộ trạng thái dùng chung ở đầu tick. Snapshot đưa vào `StepSnapshot` cho từng xe có thể giữ cùng bộ trạng thái bất biến đó và kèm ID xe đang ra quyết định. Áp dụng lệnh sau khi đã tính xong cho mọi xe. Thay việc ép về tâm trong mẫu bằng bộ điều khiển có thể di chuyển ngang.
