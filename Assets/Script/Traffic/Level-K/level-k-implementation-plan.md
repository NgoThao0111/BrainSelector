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

Giữ `LevelKScope`, `LevelKSelector` và `StepSnapshot`. Tách phần tìm đường thành `TrafficPathPlanner`, với kiểm tra hành lang dùng chung cho từng cạnh A* và bước di chuyển thực tế. `TrafficBrainL0.Evaluate` đọc snapshot, tìm tuyến khi cần và trả lệnh bám waypoint. Mẫu bên dưới kiểm tra xe khác bằng vị trí collider và giới hạn tốc độ. Mốc 2 và 3 bổ sung vận tốc quan sát để dự đoán chính xác hơn.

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

Khi chuyển sang nhiều xe, phần điều phối thu thập một bộ trạng thái dùng chung ở đầu tick. Snapshot đưa vào `StepSnapshot` cho từng xe có thể giữ cùng bộ trạng thái bất biến đó và kèm ID xe đang ra quyết định. Áp dụng lệnh sau khi đã tính xong cho mọi xe.

## Mã triển khai phần 7

Áp dụng các đoạn C# sau lên các lớp đang có trong project. Mẫu dành cho một đoạn phẳng, hai box liền mép, song song và có hai đầu thẳng hàng. Grid có một hàng ở mặt cuối làn. A* tìm đến tâm làn gốc tại hàng đó, nên toàn bộ đoạn nhập lại được kiểm tra trước khi xe đi. Bán kính `bodyRadius` phải bao trọn hình chiếu thân xe quanh pivot ở mọi góc quay. Kiểm tra dùng hình chữ nhật bao ngoài của collider khi chiếu lên mặt đường, nên có thể từ chối các lối sát mép mà xe thật vừa đủ lọt. Xe dùng chuyển động kinematic với góc đổi hướng rời rạc tại waypoint. Các đoạn mã dưới đây triển khai mốc 1B, còn các mốc 2–7 có hướng dẫn riêng phía dưới.

### 7A. Mở rộng hình học và snapshot

Thêm phương thức sau vào `Road2Way`. Component xe dùng hai collider để đọc bề rộng và độ lệch tâm làn bên kia theo hệ tọa độ của làn hiện tại.

```csharp
public BoxCollider GetLaneBox(Direction direction)
{
    return direction == Direction.A ? laneA : laneB;
}
```

Tạo `TrafficNavigation.cs`. Một điểm `Vector2` có X là tọa độ ngang và Y là tiến độ dọc. `TrafficBlock` giữ hình chiếu vật cản hoặc xe khác. `MaxSpeed` bằng 0 với vật cản tĩnh và bằng giới hạn tốc độ cấu hình với collider xe. `TrafficRoute` sao chép waypoint khi tạo và chỉ cho đọc từng điểm, nên có thể truyền lại cùng tuyến qua nhiều snapshot. `TrafficNavigation` sao chép danh sách vùng chiếm chỗ và giữ kế hoạch riêng của xe đang quyết định.

```csharp
using System.Collections.Generic;
using UnityEngine;

namespace LevelK
{
    public readonly struct TrafficBlock
    {
        public Rect Area { get; }
        public float MaxSpeed { get; }

        public TrafficBlock(Rect area, float maxSpeed)
        {
            Area = area;
            MaxSpeed = maxSpeed;
        }
    }

    public sealed class TrafficRoute
    {
        private readonly Vector2[] points;

        public TrafficRoute(List<Vector2> points) => this.points = points.ToArray();
        public int Count => points.Length;
        public Vector2 this[int index] => points[index];
    }

    public sealed class TrafficNavigation
    {
        public Vector3 Origin { get; }
        public Vector3 Forward { get; }
        public Vector3 Right => Vector3.Cross(Vector3.up, Forward);
        public Vector2 Position { get; }
        public Vector3 Heading { get; }
        public Rect OriginalLane { get; }
        public Rect Road { get; }
        public float Radius { get; }
        public float DeltaTime { get; }
        public IReadOnlyList<TrafficBlock> Blocks { get; }
        public TrafficRoute Route { get; }
        public int Waypoint { get; }

        public TrafficNavigation(Vector3 origin, Vector3 forward, Vector2 position,
            Vector3 heading, Rect originalLane, Rect road, float radius, float deltaTime,
            List<TrafficBlock> blocks, TrafficRoute route, int waypoint)
        {
            Origin = origin;
            Forward = forward;
            Position = position;
            Heading = heading;
            OriginalLane = originalLane;
            Road = road;
            Radius = radius;
            DeltaTime = deltaTime;
            Blocks = new List<TrafficBlock>(blocks).AsReadOnly();
            Route = route;
            Waypoint = waypoint;
        }

        public Vector3 ToWorld(Vector2 p) => Origin + Right * p.x + Forward * p.y;
    }
}
```

Trong `TrafficSnapshot.cs`, thêm query vào `TrafficQueries` và thay constructor cũ bằng constructor sau. Thêm nhánh `Navigation` vào `Read<T>` trước lệnh `throw`. Giữ nguyên query `LevelSample` để selector hiện tại tiếp tục dùng được. Các bước dưới đây cũng giữ `Motion` trong snapshot để tương thích với hướng dẫn mốc 1A.

```csharp
// Trong TrafficQueries
public static readonly WorldQuery<TrafficNavigation> Navigation = new("traffic.navigation");

// Trong TrafficSnapshot
private readonly TrafficNavigation navigation;

public TrafficSnapshot(string id, float levelSample, TrafficMotion motion,
    TrafficNavigation navigation)
{
    Id = id;
    this.levelSample = levelSample;
    this.motion = motion;
    this.navigation = navigation;
}

// Trong Read<T>, trước throw
if (ReferenceEquals(query, TrafficQueries.Navigation))
    return (T)(object)navigation;
```

Thêm hai trường vào `TrafficCommand` trong `LevelKScope.cs`. Brain trả lại kế hoạch và chỉ số waypoint để component xe lưu sau mỗi `StepSnapshot`.

```csharp
public TrafficRoute Route;
public int Waypoint;
```

### 7B. Tạo A* và kiểm tra hành lang

Tạo `TrafficPathPlanner.cs`. Mỗi hàng grid có cùng tập tọa độ ngang, gồm cả tâm gốc. Điểm xuất phát dùng tọa độ thật. Mỗi cạnh tiến tới hàng kế, với giới hạn dịch ngang bằng một nửa quãng tiến dọc. `IsClear` kiểm tra cả cạnh bằng cách giao đoạn thẳng với hình chữ nhật đã nới theo bán kính xe. `Plan` dùng chi phí chiều dài và một khoản phạt khi thân xe chiếm làn bên kia. `Search` dùng danh sách mở đơn giản để tiện kiểm tra từng bước trong scene ngắn. Mỗi nút lưu hàng, cột, tổng chi phí và nút cha để dựng waypoint.

```csharp
using System.Collections.Generic;
using UnityEngine;

namespace LevelK
{
    public static class TrafficPathPlanner
    {
        private sealed class Node
        {
            public int Row;
            public Vector2 Point;
            public float Cost;
            public float Score;
            public Node Parent;
        }

        public static bool FitsLane(Rect lane, float x, float radius)
        {
            return x >= lane.xMin + radius && x <= lane.xMax - radius;
        }

        public static TrafficRoute Plan(TrafficNavigation state, float rowSpacing,
            float columnSpacing)
        {
            if (FitsLane(state.OriginalLane, state.Position.x, state.Radius))
            {
                TrafficRoute local = Search(state, state.OriginalLane, rowSpacing, columnSpacing);
                if (local != null)
                    return local;
            }

            return Search(state, state.Road, rowSpacing, columnSpacing);
        }

        private static TrafficRoute Search(TrafficNavigation state, Rect area,
            float rowSpacing, float columnSpacing)
        {
            float minX = area.xMin + state.Radius;
            float maxX = area.xMax - state.Radius;
            float distance = state.OriginalLane.yMax - state.Position.y;
            if (minX > 0f || maxX < 0f || distance <= 0f)
                return null;

            var columns = new List<float> { 0f };
            for (float x = columnSpacing; x <= maxX; x += columnSpacing)
                columns.Add(x);
            for (float x = -columnSpacing; x >= minX; x -= columnSpacing)
                columns.Add(x);

            int rows = Mathf.Max(1, Mathf.FloorToInt(distance / rowSpacing));
            float rowLength = distance / rows;
            var goal = new Vector2(0f, state.OriginalLane.yMax);
            var best = new Node[rows + 1, columns.Count];
            var open = new List<Node>
            {
                new Node { Point = state.Position, Score = Vector2.Distance(state.Position, goal) }
            };

            while (open.Count > 0)
            {
                int selected = 0;
                for (int i = 1; i < open.Count; i++)
                {
                    if (open[i].Score < open[selected].Score)
                        selected = i;
                }

                Node current = open[selected];
                open.RemoveAt(selected);
                if (current.Row == rows)
                {
                    var points = new List<Vector2>();
                    for (Node node = current; node.Parent != null; node = node.Parent)
                        points.Add(node.Point);
                    points.Reverse();
                    return new TrafficRoute(points);
                }

                int row = current.Row + 1;
                int columnCount = row == rows ? 1 : columns.Count;
                for (int column = 0; column < columnCount; column++)
                {
                    var next = new Vector2(columns[column],
                        row == rows ? goal.y : state.Position.y + row * rowLength);
                    if (Mathf.Abs(next.x - current.Point.x) > rowLength * 0.5f ||
                        !IsClear(state, area, current.Point, next, 0f, false))
                        continue;

                    float length = Vector2.Distance(current.Point, next);
                    float cost = current.Cost + length;
                    if (!FitsLane(state.OriginalLane, current.Point.x, state.Radius) ||
                        !FitsLane(state.OriginalLane, next.x, state.Radius))
                        cost += length;

                    Node previous = best[row, column];
                    if (previous != null && previous.Cost <= cost)
                        continue;
                    if (previous != null)
                        open.Remove(previous);

                    var candidate = new Node
                    {
                        Row = row, Point = next, Parent = current, Cost = cost,
                        Score = cost + Vector2.Distance(next, goal)
                    };
                    best[row, column] = candidate;
                    open.Add(candidate);
                }
            }

            return null;
        }

        public static bool IsClear(TrafficNavigation state, Rect area, Vector2 from,
            Vector2 to, float elapsed, bool checkVehicles)
        {
            if (!FitsLane(area, from.x, state.Radius) || !FitsLane(area, to.x, state.Radius))
                return false;

            Vector2 change = to - from;
            foreach (TrafficBlock block in state.Blocks)
            {
                if (block.MaxSpeed > 0f && !checkVehicles)
                    continue;

                float padding = state.Radius + block.MaxSpeed * elapsed;
                float low = 0f;
                float high = 1f;
                if (Clip(from.x, change.x, block.Area.xMin - padding,
                        block.Area.xMax + padding, ref low, ref high) &&
                    Clip(from.y, change.y, block.Area.yMin - padding,
                        block.Area.yMax + padding, ref low, ref high))
                    return false;
            }

            return true;
        }

        private static bool Clip(float start, float delta, float min, float max,
            ref float low, ref float high)
        {
            if (Mathf.Abs(delta) < 0.00001f)
                return start >= min && start <= max;

            float a = (min - start) / delta;
            float b = (max - start) / delta;
            low = Mathf.Max(low, Mathf.Min(a, b));
            high = Mathf.Min(high, Mathf.Max(a, b));
            return low <= high;
        }
    }
}
```

Đoạn `Clip` tìm khoảng tham số từ 0 đến 1 mà cạnh nằm trong mỗi trục của vùng chiếm chỗ. Khi hai khoảng giao nhau, loại cạnh. Trong A*, đường chỉ tránh vật tĩnh. Khi kiểm tra xe động, `MaxSpeed * elapsed` nới vùng theo quãng đường xe kia có thể đi tới kể từ snapshot. Dùng giới hạn tốc độ dương và đủ lớn cho mọi xe, kể cả xe đang đứng yên. Quy tắc bảo thủ này có thể làm xe chờ lâu ở scene đông. Mốc 2 và 3 sẽ dùng trạng thái chung và mô hình chuyển động để đánh giá chính xác hơn.

### 7C. Áp dụng tuyến trong Brain L0

Thay lớp `TrafficBrainL0` trong `Level0Brain.cs` bằng mã dưới. `Evaluate` đọc query. `Decide` dùng lại được khi mô phỏng L0. Nó giữ tuyến còn thông, gọi lại A* khi tuyến bị chặn và kiểm tra xe động trên các cạnh sẽ chiếm làn đối diện. Khi chạy, một tick chỉ đến tối đa waypoint kế; nếu có xung đột trước mũi xe, lệnh giữ vị trí và thử lại tick sau. Điều này phù hợp Rigidbody kinematic ở mốc này.

```csharp
using System;
using BrainFrameWork;
using UnityEngine;

namespace LevelK
{
    [Serializable]
    public sealed class TrafficBrainL0 : Brain<BrainContext, TrafficCommand>
    {
        [SerializeField, Min(0.1f)] private float speed = 5f;
        [SerializeField, Min(0.5f)] private float rowSpacing = 2f;
        [SerializeField, Min(0.1f)] private float columnSpacing = 0.5f;

        public override TrafficCommand Evaluate(BrainContext context)
        {
            return Decide(context.Read(TrafficQueries.Navigation), speed,
                rowSpacing, columnSpacing);
        }

        public static TrafficCommand Decide(TrafficNavigation state, float speed,
            float rowSpacing, float columnSpacing)
        {
            TrafficRoute route = state.Route;
            int waypoint = state.Waypoint;
            if (!RemainingRouteIsClear(state, route, waypoint))
            {
                route = TrafficPathPlanner.Plan(state, rowSpacing, columnSpacing);
                waypoint = 0;
            }

            var command = new TrafficCommand
            {
                Position = state.ToWorld(state.Position), Forward = state.Heading,
                Route = route, Waypoint = waypoint
            };
            if (route == null || waypoint >= route.Count || speed <= 0f)
                return command;

            float step = speed * state.DeltaTime;
            if (!BorrowingIsClear(state, route, waypoint, step))
                return command;

            Vector2 target = route[waypoint];
            Vector2 next = Vector2.MoveTowards(state.Position, target, step);
            if (!TrafficPathPlanner.IsClear(state, state.Road, state.Position, next,
                    state.DeltaTime, true))
                return command;

            command.Position = state.ToWorld(next);
            Vector3 movement = command.Position - state.ToWorld(state.Position);
            if (movement.sqrMagnitude > 0.000001f)
                command.Forward = movement.normalized;
            if (next == target)
                command.Waypoint++;
            return command;
        }

        private static bool RemainingRouteIsClear(TrafficNavigation state,
            TrafficRoute route, int waypoint)
        {
            if (route == null || waypoint >= route.Count)
                return false;

            Vector2 from = state.Position;
            for (int i = waypoint; i < route.Count; i++)
            {
                if (!TrafficPathPlanner.IsClear(state, state.Road, from, route[i], 0f, false))
                    return false;
                from = route[i];
            }
            return true;
        }

        private static bool BorrowingIsClear(TrafficNavigation state, TrafficRoute route,
            int waypoint, float step)
        {
            Vector2 from = state.Position;
            float elapsed = 0f;
            for (int i = waypoint; i < route.Count; i++)
            {
                Vector2 to = route[i];
                bool borrows = !TrafficPathPlanner.FitsLane(state.OriginalLane, from.x, state.Radius) ||
                    !TrafficPathPlanner.FitsLane(state.OriginalLane, to.x, state.Radius);
                if (borrows)
                {
                    elapsed += Mathf.Ceil(Vector2.Distance(from, to) / step) * state.DeltaTime;
                    if (!TrafficPathPlanner.IsClear(state, state.Road, from, to, elapsed, true))
                        return false;
                }
                else if (i == waypoint)
                {
                    return true;
                }
                else
                {
                    break;
                }
                from = to;
            }
            return true;
        }
    }
}
```

`BorrowingIsClear` kiểm tra cả pha lấn ngay ở tick chuẩn bị chạm làn bên kia. Nếu waypoint ngay trước mặt vẫn nằm trọn trong làn gốc, xe được tiến tới đó và việc kiểm tra cửa sổ lấn sẽ diễn ra ở tick bắt đầu đổi làn. Mẫu dừng ngay khi tuyến sắp thực thi mất an toàn. Mốc 2 thêm cơ chế giữ quyền sử dụng hành lang và tìm đường về khẩn cấp khi nhiều xe có thể thay đổi quyết định đồng thời.

### 7D. Thu thập collider và thực thi trên xe

Thay `LevelKVehicle.cs` bằng mẫu dưới. `Start` lấy box của mỗi chiều và chuyển thành khoảng ngang trong hệ tọa độ của làn gốc. Mỗi tick lấy hình chiếu collider vật cản và xe khác, tạo snapshot rồi áp dụng lệnh. `OverlapBox` phủ toàn bộ đoạn đường thử và có thêm vùng đệm ở hai đầu để thấy xe gần cửa vào. Mask xe và vật cản nên tách biệt. Raycast ở đây vẫn cấp dữ liệu cho query `Motion` của mốc 1A. A* đọc vùng chiếm chỗ riêng để có thể tìm cả đường vòng nằm ngoài tia giữa.

```csharp
using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace LevelK
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LevelKVehicle : MonoBehaviour
    {
        [SerializeField] private BrainRuntime runtime;
        [SerializeField] private Road2Way road;
        [SerializeField] private Road2Way.Direction direction;
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField] private LayerMask vehicleMask;
        [SerializeField, Min(0.1f)] private float bodyRadius = 1.25f;
        [SerializeField, Min(0.1f)] private float vehicleSpeedLimit = 6f;
        [SerializeField, Min(0.1f)] private float sensorPadding = 15f;
        [SerializeField, Min(0.1f)] private float sensorHalfHeight = 2f;
        [SerializeField, Min(0f)] private float rayHeight = 0.5f;

        private BrainScope<BrainContext, TrafficCommand> scope;
        private Rigidbody body;
        private Vector3 entry;
        private Vector3 forward;
        private Vector3 right;
        private float length;
        private Rect originalLane;
        private Rect wholeRoad;
        private float levelSample;
        private long snapshotNumber;
        private TrafficRoute route;
        private int waypoint;

        private void Start()
        {
            body = GetComponent<Rigidbody>();
            scope = runtime.GetScope<BrainContext, TrafficCommand>("levelk");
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
            right = Vector3.Cross(Vector3.up, forward);
            var otherDirection = direction == Road2Way.Direction.A
                ? Road2Way.Direction.B : Road2Way.Direction.A;
            originalLane = LaneArea(road.GetLaneBox(direction));
            Rect opposite = LaneArea(road.GetLaneBox(otherDirection));
            wholeRoad = Rect.MinMaxRect(Mathf.Min(originalLane.xMin, opposite.xMin), 0f,
                Mathf.Max(originalLane.xMax, opposite.xMax), length);
            levelSample = Random.value;
        }

        private Rect LaneArea(BoxCollider box)
        {
            float x = Vector3.Dot(box.transform.TransformPoint(box.center) - entry, right);
            Vector3 halfWidth = box.transform.TransformVector(Vector3.right * (box.size.x * 0.5f));
            float width = Mathf.Abs(Vector3.Dot(halfWidth, right));
            return Rect.MinMaxRect(x - width, 0f, x + width, length);
        }

        private Vector2 Project(Vector3 world)
        {
            Vector3 offset = world - entry;
            return new Vector2(Vector3.Dot(offset, right), Vector3.Dot(offset, forward));
        }

        private Rect ProjectBounds(Bounds bounds)
        {
            Vector2 center = Project(bounds.center);
            Vector3 extents = bounds.extents;
            float x = Mathf.Abs(right.x) * extents.x + Mathf.Abs(right.z) * extents.z;
            float y = Mathf.Abs(forward.x) * extents.x + Mathf.Abs(forward.z) * extents.z;
            return Rect.MinMaxRect(center.x - x, center.y - y, center.x + x, center.y + y);
        }

        private List<TrafficBlock> CaptureBlocks()
        {
            Vector3 center = entry + right * wholeRoad.center.x + forward * wholeRoad.center.y;
            var size = new Vector3(wholeRoad.width * 0.5f + sensorPadding, sensorHalfHeight,
                wholeRoad.height * 0.5f + sensorPadding);
            var blocks = new List<TrafficBlock>();
            int mask = obstacleMask.value | vehicleMask.value;
            foreach (Collider hit in Physics.OverlapBox(center, size,
                Quaternion.LookRotation(forward), mask, QueryTriggerInteraction.Ignore))
            {
                if (hit.attachedRigidbody == body)
                    continue;

                bool isVehicle = (vehicleMask.value & (1 << hit.gameObject.layer)) != 0;
                blocks.Add(new TrafficBlock(ProjectBounds(hit.bounds),
                    isVehicle ? vehicleSpeedLimit : 0f));
            }

            return blocks;
        }

        private void FixedUpdate()
        {
            Vector2 position = Project(body.position);
            float remaining = Mathf.Max(0f, length - position.y);
            if (remaining <= 0.001f && TrafficPathPlanner.FitsLane(originalLane, position.x, bodyRadius))
            {
                Destroy(gameObject);
                return;
            }

            Vector3 centerline = entry + forward * position.y;
            float stepLimit = remaining;
            if (Physics.Raycast(centerline + Vector3.up * rayHeight, forward,
                out RaycastHit hit, remaining, obstacleMask, QueryTriggerInteraction.Ignore))
                stepLimit = Mathf.Max(0f, hit.distance - bodyRadius);

            var motion = new TrafficMotion(centerline, forward, stepLimit, Time.fixedDeltaTime);
            var navigation = new TrafficNavigation(entry, forward, position,
                body.rotation * Vector3.forward, originalLane, wholeRoad, bodyRadius,
                Time.fixedDeltaTime, CaptureBlocks(), route, waypoint);
            var snapshot = new TrafficSnapshot($"vehicle-{GetEntityId()}-snapshot-{++snapshotNumber}",
                levelSample, motion, navigation);
            var report = scope.StepSnapshot(snapshot);
            if (!report.HasResult)
                return;

            TrafficCommand command = report.Result;
            route = command.Route;
            waypoint = command.Waypoint;
            body.MovePosition(command.Position);
            body.MoveRotation(Quaternion.LookRotation(command.Forward));
        }
    }
}
```

`ProjectBounds` xuất hình chữ nhật bao ngoài collider trong hệ tọa độ làn. `OverlapBox` nhận bán kích thước theo X, Y, Z. `CaptureBlocks` bỏ các collider gắn với cùng Rigidbody để xe tự quan sát được khoảng trống phía trước. Khi một xe chạy ngang tâm, component giữ nguyên `direction`, còn điều kiện xóa kiểm tra cả vị trí dọc và bề ngang của làn gốc.

### 7E. Cài đặt và thử trong Unity Editor

1. Dùng bản sao scene `2-way street` để thử. Đặt hai BoxCollider thẳng, cùng chiều dài và chạm nhau ở vạch giữa. Local +Z của A và B ngược nhau. Bật **Is Trigger** trên hai box logic. Gán A và B vào `Road2Way`. Đặt mặt cuối hai box thẳng hàng.
2. Trong **Project Settings → Tags and Layers**, tạo `TrafficObstacle` và `TrafficVehicle`. Gán đúng layer cho từng GameObject chứa collider, kể cả collider trên child. Vật cản và collider dùng để nhận diện xe cần bật và để **Is Trigger** tắt. Trên các prefab xe, chọn hai layer tương ứng cho **Obstacle Mask** và **Vehicle Mask**. Bật **Is Kinematic** và tắt **Use Gravity** trên Rigidbody root.
3. Trong `BrainRuntime`, chọn `LevelKScope` có Scope Id `levelk`, brain `TrafficBrainL0` có Brain Id `L0` và `LevelKSelector` có Mode `L0`. Gán `Runtime`, `Road` và `Direction` trên prefab `LevelKVehicle`. Đặt pivot xe ở tâm làn gần đầu vào và hướng +Z theo chiều box.
4. Đặt **Body Radius** theo khoảng cách lớn nhất từ pivot đến một góc của hình chiếu thân xe, cộng khoảng đệm. Làn gốc phải rộng hơn hai lần bán kính. Đặt **Vehicle Speed Limit** tối thiểu bằng tốc độ cao nhất của xe trong scene. Chỉnh **Sensor Padding** đủ thấy xe có thể tới từ ngoài đầu box trong khoảng thời gian lấn làn. **Sensor Half Height** cần bao phủ collider xe và vật cản.
5. Bắt đầu với **Row Spacing** `2`, **Column Spacing** `0.5`, **Speed** `5`. Với thông số này mỗi hàng cho dịch ngang tối đa khoảng một mét. Đặt vật cản cách điểm spawn và mặt cuối đủ xa để xe dịch ngang rồi dịch về. Nếu có lối hợp lệ nhưng grid bỏ sót, thử giảm **Column Spacing** và chừa thêm chiều dài trước vật cản. Dùng scene ngắn, một xe mỗi chiều khi thử để số nút và số collider nhỏ.
6. Chạy Play Mode lần lượt theo bảng ca ở phần 7. Để kiểm tra chờ xe ngược chiều, đặt xe B đủ gần đường vòng nhưng chạy tới cuối làn và rời scene. Xe A phải đi tiếp khi vùng kiểm tra thông. Kiểm tra Console có `BrainReads` chứa `traffic.navigation`. Sau khi chuyển sang `Random`, `SelectorReads` có thêm `traffic.level-sample`.

#### Nếu `HasResult` là `True` mà xe đứng yên

Trong scene `2-way street` hiện tại, hai BoxCollider làn có `Size X = 1` và `Transform Scale X = 2`, nên mỗi làn rộng `2 m`. `Agent` có `Body Radius = 1.25 m`. A* co biên theo bán kính xe, vì vậy waypoint cuối tại tâm làn gốc đòi hỏi làn rộng tối thiểu `2.5 m`. Cả lượt tìm trong làn và lượt tìm qua làn đối diện đều không thể kết thúc tại tâm làn theo cấu hình này. L0 trả lệnh giữ nguyên vị trí, nên `HasResult` vẫn là `True`.

Trong Inspector, bỏ chọn **Constrain Proportions** nếu cần, rồi đặt **Scale X = 3** cho cả `LaneA` và `LaneB`. Giữ nguyên Scale Y và Z. Đặt **Local Position X** của `LaneA` thành `1.5` và của `LaneB` thành `-1.5` để hai box vẫn liền mép. Với `Agent` chạy chiều A, đặt **Position X = 1.5** để pivot ở tâm làn. Có thể giữ `Body Radius = 1.25`. Để thử hai chiều sau khi xe A chạy được, xoay `LaneB` **Y = 180°** vì hai box hiện cùng hướng +Z, rồi bật **Is Trigger** cho cả hai box logic.

## Mốc 2. Điều phối nhiều xe và quyền dùng hành lang

Tạo component `TrafficSimulation` làm nơi duy nhất điều phối `FixedUpdate`. Xe đăng ký với component này và cung cấp phương thức chụp trạng thái, chọn lệnh và áp dụng lệnh. Chuyển nội dung `LevelKVehicle.FixedUpdate` thành các phương thức đó để mỗi xe chỉ được điều khiển một lần trong tick. Khởi tạo các tham chiếu trước khi đăng ký, hủy đăng ký khi disable, và xử lý xe tới cửa ra sau khi đã lập danh sách trạng thái tick. Đổi snapshot theo xe thành một bộ trạng thái world bất biến cộng với ID xe đang ra quyết định. Giữ route, waypoint và mẫu level riêng cho từng xe.

```text
TrafficSimulation.FixedUpdate:
    chụp trạng thái tất cả xe và vật cản trước khi áp dụng bất kỳ lệnh nào
    lập snapshot theo từng xe từ cùng bộ dữ liệu đã chụp
    gọi StepSnapshot và lưu lệnh dự kiến cho từng xe
    kiểm tra lại từng lệnh với quyền dùng hành lang và các lệnh cùng tick
    áp dụng tất cả lệnh đã được duyệt
    xử lý xe đã ở mặt cuối làn gốc
```

Luồng này đảm bảo một xe ra quyết định dựa trên cùng thời điểm với xe khác. Bộ kiểm tra cuối dùng khoảng cách tối thiểu theo thân xe, quãng phanh và thời gian chiếm vùng xung đột. Khi xe xin lấn, giữ một quyền sử dụng gồm ID chủ xe, khoảng dọc theo đường và khoảng thời gian dự kiến. Ưu tiên xe đang ở trong vùng lấn, sau đó dùng thứ tự yêu cầu và ID ổn định. Giữ quyền đến khi thân xe đã trở về làn gốc. Xe bị từ chối giữ làn và giảm tốc trước vùng xung đột. Nếu tình huống đổi khi đang lấn, thử một đường nhập lại ngắn hơn hoặc giảm tốc theo khoảng trống đã kiểm tra. Phiên bản nhiều xe cần cập nhật cả kế hoạch theo kết quả duyệt, chẳng hạn giữ waypoint cũ khi lệnh tiến bị thay bằng lệnh đứng.

**Trong Unity Editor.** Tạo GameObject `TrafficSimulation`, thêm component mới và gán `Road2Way`, `BrainRuntime`, mask xe, mask vật cản. Gán component điều phối vào prefab xe. Giữ một `BrainRuntime` cho toàn bộ scene thử. Đặt hai xe cùng chiều cách nhau đủ xa và một xe ngược chiều. Kiểm tra cả hai xe có snapshot cùng số tick, xe sau giữ khoảng cách, và hai yêu cầu lấn vào cùng đoạn đường chỉ có một yêu cầu được duyệt. Tạo thêm ca xe bị tắt giữa tick hoặc tới cuối làn để kiểm tra dọn đăng ký và quyền giữ hành lang.

## Mốc 3. Dự đoán quỹ đạo và chọn phản ứng

Tạo `TrafficPredictor` nhận dữ liệu world, cấp chính sách giả định, số bước và khoảng thời gian mỗi bước. Giữ hàm chính sách tách khỏi `BrainContext` để `Evaluate` chỉ đọc snapshot rồi gọi chính sách. Mô phỏng bằng cách chọn hành động cho từng xe từ cùng trạng thái bản sao, sau đó mới cập nhật tất cả trạng thái. Với cấp trên L0, dự đoán xe khác bằng đúng cấp `k - 1`. Kết thúc chuỗi tại `TrafficBrainL0.Decide` với tốc độ, grid và route của xe giả lập. Dùng khoảng thời gian và số xe giới hạn để tránh số lần mô phỏng tăng quá nhanh. Dùng cùng quy tắc giới hạn tốc độ, tăng giảm tốc và dịch ngang giữa mô phỏng với bộ thực thi.

Tạo `TrafficDecisionModel` nhận phương án như giữ làn, giảm tốc, dừng và dịch ngang. Mô phỏng xe mình theo từng phương án. Loại phương án nếu hình bao đụng xe, vật cản, mép đường hoặc vi phạm quyền dùng hành lang. Chấm phương án còn lại theo tiến độ dọc làn, độ mượt và chi phí về làn hoặc luật tùy cấp. Dùng thứ tự cố định khi bằng điểm. Khi hết phương án, chọn lệnh phanh trong quãng đã xác minh. Giữ thêm lớp kiểm tra chung ở cuối tick để xét xung đột giữa các lệnh thật.

**Trong Unity Editor.** Trên `TrafficSimulation` hoặc component cấu hình riêng, expose bước dự đoán, số bước, số xe xét tối đa và khoảng cách an toàn. Có thể thử bước `0.2` giây với `10` bước và tối đa `3` xe gần nhất. Tăng tầm khi phép vượt hoặc né cần dài hơn và dừng chờ nếu tầm dự đoán không đủ kiểm tra toàn hành lang. Thêm Gizmos để vẽ quỹ đạo dự đoán và lệnh được chọn. Chạy lại cùng setup hai lần để kiểm tra cùng snapshot và tham số cho cùng kết quả. Dùng Profiler đo thời gian tính theo tick trước khi tăng số xe.

## Mốc 4. L1 với Predictive Boids

Tạo `TrafficBrainL1 : Brain<BrainContext, TrafficCommand>` với `[Serializable]`. `Evaluate` đọc query world và gọi chính sách L1. Lấy quỹ đạo L0 của các xe gần nhất. Dùng **Separation** để đề xuất hướng tách khỏi các xe có nguy cơ giao nhau, **Alignment** để đề xuất tốc độ hoặc hướng theo dòng cùng chiều, và **Cohesion** để đề xuất dịch chuyển về vùng của nhóm cùng chiều khi đủ khoảng cách. Cộng hướng tiến dọc làn để có phương án cơ sở. Dùng kết quả Boids tạo một vài mức tốc độ và hướng, đưa qua `TrafficDecisionModel` cùng các phương án phanh và giữ làn. Giới hạn vật lý và ranh giới đường vẫn được bộ kiểm tra chung áp dụng.

**Trong Unity Editor.** Thoát Play Mode, vào `BrainRuntime → LevelKScope → Add Brain`, chọn `TrafficBrainL1`, nhập Brain Id `L1` và đặt selector Mode `L1`. Expose ba trọng số Boids và bán kính xét xe. Tăng từng trọng số trong scene có hai xe cùng chiều và một xe ngược chiều để thấy tác động riêng. Quan sát xe sau giảm tốc hoặc tìm phương án tránh thay vì áp sát khi xe trước chậm.

## Mốc 5. L2 với Predictive Social Force Model

Tạo `TrafficBrainL2` theo cùng kiểu của L1. L2 dự đoán xe xung quanh theo L1. Tính lực tiến dọc đường, lực đẩy khỏi vùng xung đột với xe, lực đẩy gần mép và lực kéo về tâm làn gốc. Dùng tổng lực để tạo vận tốc đề xuất trong giới hạn tốc độ và gia tốc, rồi thêm các phương án gần đó và phương án phanh để bộ quyết định so sánh. Khi một xe được duyệt mượn làn, dùng đường về theo waypoint làm hướng tham chiếu trong pha lấn và tăng ưu tiên trở về sau khi thân xe đã qua vật cản.

**Trong Unity Editor.** Thêm `TrafficBrainL2` với Brain Id `L2`, chọn Mode `L2`. Expose trọng số bốn thành phần và khoảng cách bắt đầu hiệu lực cho lực biên. Thử vật cản lệch tâm, vật cản chiếm hết làn và xe chạy gần mép. Xem Gizmos theo từng lực, kiểm tra xe giữ đủ khoảng cách rồi quay về tâm làn sau khi qua vật cản.

## Mốc 6. L3 với quy tắc vượt và nhường

Tạo `TrafficBrainL3`. L3 lấy dự đoán L2 rồi dùng quy tắc để sinh phương án. Một xe có thể đổi vai trò theo tick. Lưu pha theo ID xe vào trạng thái dùng chung để tránh đổi ý liên tục và để mô phỏng có thể sao chép pha hiện tại.

| Vai trò | Điều kiện và phương án |
| --- | --- |
| Xe vượt A | Theo B khi A đi nhanh hơn nhưng chưa đủ chỗ. Xin quyền lấn nếu tuyến vượt có vùng nhập lại, đủ thời gian và an toàn theo dự đoán. Khi đã song song, duy trì đường đã duyệt hoặc chọn đường về khả thi nếu vùng xung đột thay đổi. Khi thân A đã vượt qua B đủ khoảng cách, về làn gốc. |
| Xe được vượt B | Giữ hành lang, tránh tăng tốc khi A đang song song, giảm tốc nếu cần tạo khoảng trống và nếu xe phía sau vẫn giữ đủ khoảng cách. Chỉ dịch ngang khi toàn bộ thân xe còn trong làn và không tạo xung đột mới. |
| Xe ngược chiều C | Khi đường dự kiến giao với A, giảm tốc hoặc dừng trước vùng xung đột. Có thể dịch về mép ngoài làn mình nếu đủ chỗ. A vẫn phải kiểm tra quỹ đạo của C trước khi lấn. |

Tách các điều kiện trên thành ba hàm tạo phương án để kiểm thử theo vai trò. Dùng `TrafficDecisionModel` lọc và chấm các phương án, ưu tiên an toàn và hoàn thành việc nhập lại khi đã lấn. Với né vật cản tĩnh, dùng lại graph và đích nhập lại của L0. Khi vượt xe đang di chuyển, điểm dự kiến nhập lại nằm sau vị trí tương lai của B theo chiều tiến của A và phải có đủ khoảng cách cho cả hai thân xe. A* hoặc ứng viên đổi làn chỉ cung cấp tuyến hình học. Bộ dự đoán và quyền sử dụng hành lang quyết định thời điểm thực hiện.

**Trong Unity Editor.** Thêm `TrafficBrainL3`, nhập Brain Id `L3`, chọn Mode `L3`. Tạo mỗi ca với hai xe A và B cùng chiều, C ngược chiều. Khi mốc 2 đã dùng cấu hình theo xe, chỉnh tốc độ mong muốn của A cao hơn B. Lần lượt đặt C ngoài vùng xung đột, đặt C tới gần và cho C giữ tốc để kiểm tra A chờ. Vẽ pha hiện tại và vùng đã giữ bằng Gizmos. Xác nhận B và C vẫn có lệnh hợp lệ khi A đang vượt hoặc phải quay về sớm.

## Mốc 7. Chạy hỗn hợp và nghiệm thu

Giữ một `LevelKScope` có đủ `L0`, `L1`, `L2`, `L3`. Chạy từng Mode cố định trên cùng cấu hình ban đầu, rồi chọn `Random` để thử hỗn hợp. Khi cần so sánh lặp lại, thay `Random.value` bằng mẫu từ bộ sinh seed cố định của spawner và lưu mẫu trong snapshot của xe. Đăng ký brain theo cùng thứ tự giữa các lần chạy để mẫu ánh xạ cùng level. Có thể thêm `[SerializeField]` cho tốc độ mong muốn trên prefab hoặc thông số spawn rồi đưa vào snapshot, để tạo xe nhanh và chậm trong cùng scope mà vẫn dùng chung Brain Id.

**Trong Unity Editor.** Tạo GameObject spawner với hai điểm đầu vào nằm trong hai box. Spawn xe kinematic khi vùng đầu vào đủ chỗ, truyền hướng và cấu hình mong muốn. Chạy Play Mode với vật cản giữa đoạn, ba xe trong ca vượt và nhiều xe spawn liên tiếp. Dùng **Profiler → CPU Usage** xem chi phí chụp dữ liệu, dự đoán và chọn lệnh. Ghi số lượt hoàn thành làn, thời gian xuất hiện đến khi rời lane, thời gian chờ, số lượt vượt hoặc né thành công, số lần phanh khẩn và số va chạm. Xác nhận xe biến mất tại đầu ra làn gốc trong cả ca chạy thẳng lẫn ca lấn lane. Sau khi chạy đối chứng theo từng Mode, đổi sang `Random` và xem `BrainId` trong báo cáo để xác nhận mỗi xe giữ cùng level trong một lượt chạy.
