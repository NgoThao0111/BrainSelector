# Brain Agent

Thêm component **Brain Agent** vào GameObject của agent. Inspector gồm tên agent, state, action và component brain được chọn. Cài đặt riêng của brain được hiển thị bằng custom editor của brain đó. Sensor/executor là component MonoBehaviour do người dùng viết rồi gắn lên GameObject; kéo **component instance**, không kéo file `.cs`, vào hai ô tương ứng. Chúng không phải implement interface của framework.

## Tự cấu hình demo

1. Tạo một Cube làm agent, đặt tại `(0, 0, 0)`, rotation `(0, 0, 0)` để hướng tiến là `+Z`. Tạo Empty tên Destination tại `(0, 0, 50)`.
2. Gắn `DemoAgentExecutor`, `DemoAgentSensor` và `BrainAgent` lên Cube (Rigidbody được thêm tự động). Trên Rigidbody: tắt **Use Gravity**, tắt **Is Kinematic**, đặt **Linear Damping = 0**, bật **Freeze Rotation** cả ba trục. Trong sensor, kéo Rigidbody của Cube vào **Model**, kéo Empty vào **Destination**. Executor có **Initial Speed** mặc định bằng 0.
3. Trong Brain Agent, nhập **Agent Name**, kéo sensor và executor vừa thêm vào đúng ô.
4. Bấm **Create StateSchema** để lưu asset mới (hoặc chọn asset có sẵn). Mở **Fields**, thêm hai phần tử:

   | State Name | Type | Default Value | Method |
   | --- | --- | --- | --- |
   | `speed` | Float | `0` | `GetSpeed` |
   | `distanceToDestination` | Float | `0` | `GetDistanceToDestination` |

   Chọn Method ở dropdown phía dưới danh sách. Default Value dùng khởi tạo; sensor cập nhật lại trước lần xét rule đầu tiên.
5. Bấm **Create ActionSchema**. Mở **Fields**, thêm:

   | Action Name | Parameters | Method |
   | --- | --- | --- |
   | `accelerate` | Một parameter: Param Name `acceleration`, Type Float, Default Value `0`, Has Range tắt | `Accelerate` |
   | `stop` | Danh sách rỗng | `Stop` |

   Tên action trong schema không bắt buộc trùng tên hàm C#. Thứ tự và kiểu parameter phải khớp chữ ký hàm; tên parameter trong schema dùng để lưu giá trị của command.
6. Trong Brain Agent, bấm **Add brain...**, chọn `BrainSystem.Runtime.RuleBasedAgent` (hoặc thêm component Rule Based Agent rồi kéo vào ô **Brain**). Đặt **Check Interval = 0.2** giây trong phần cài đặt của Rule Based Agent. Bấm **Add rule** ba lần và nhập theo đúng thứ tự:

   | If state | Comparison | Value | Then action | acceleration |
   | --- | --- | --- | --- | --- |
   | `speed` | `<` | `5` | `accelerate` | `0.5` |
   | `speed` | `>` | `10` | `accelerate` | `-0.5` |
   | `distanceToDestination` | `<` | `5` | `stop` | Không có |

7. Bấm **Validate configuration**, kiểm tra Console rồi vào Play Mode. Inspector hiển thị snapshot state và số rule khớp ở lần kiểm tra gần nhất. Không chỉnh cấu hình trong Play Mode; thoát Play Mode để sửa.

Demo dùng Rigidbody động; executor cập nhật vận tốc trong FixedUpdate, sensor đọc trực tiếp `Rigidbody.linearVelocity.magnitude` và vị trí Rigidbody. Sensor không tham chiếu executor và vẫn đọc được vận tốc khi model bị thay đổi bởi hệ thống khác. Không cần NavMesh. Agent chạy thẳng theo `transform.forward`; Destination phải nằm phía trước trên đường chạy. Sensor đo khoảng cách Euclid tới Destination. Đây là ví dụ chuyển động thẳng, không có thuật toán tìm đường hay né vật cản.

## Cách thực thi

- `BrainAgent` là host dùng chung, chỉ quản lý schema, binding, context và lifecycle. Ô Brain tham chiếu một `BrainBehaviour`; host gọi factory `CreateRunner(BrainContext)` để lấy `IBrainRunner`. Không có enum hoặc nhánh riêng cho rule-based trong host/editor chung.
- `BrainContext` kiểm tra binding, giữ snapshot state, cung cấp `RefreshState()`, `Prepare(ActionCommand)` và `Execute(ActionCommand)` cho mọi loại brain. `BrainMethods` chỉ khám phá/ghép chữ ký hàm, không biết thuật toán brain.
- `RuleBasedAgent` giữ Check Interval và rule; `RuleBasedAgentEditor` hiển thị condition/command; `RuleBasedRunner` thực hiện thuật toán rule-based. Editor chung tự phát hiện các lớp `BrainBehaviour` cụ thể và nhúng custom editor tương ứng bằng `CreateCachedEditor`.
- Lần Update đầu tiên kiểm tra ngay. Các lần sau cách nhau Check Interval theo thời gian game (`Time.deltaTime`); không chạy bù nhiều lần trong một frame dài.
- Mỗi lần kiểm tra, đọc toàn bộ sensor rồi duyệt rule **từ cuối lên đầu**. Chỉ command của rule khớp đầu tiên trong lượt duyệt này được gọi. Vì vậy **rule cuối danh sách có độ ưu tiên cao nhất**, giúp `stop` thắng `accelerate` khi cùng đúng. Dùng nút ↑/↓ để đổi ưu tiên.
- Command được gọi lại mỗi lần kiểm tra nếu rule tiếp tục thắng. Khi không rule nào đúng, runner không gửi command mới.
- `Accelerate(0.5)` đặt gia tốc liên tục `0.5 đơn vị/giây²`, không cộng trực tiếp `0.5` vào tốc độ mỗi lần gọi. Executor cập nhật vận tốc Rigidbody mỗi FixedUpdate; Unity physics tích phân vị trí. Gia tốc giữ nguyên khi không có command mới, nên agent tiếp tục tăng tốc qua vùng 5–10, rồi giảm tốc khi rule `speed > 10` thắng. `Stop()` đặt cả tốc độ và gia tốc bằng 0. Các so sánh `<`, `>` là nghiêm ngặt.
- Sensor và executor chỉ giao tiếp với model Rigidbody/Transform. Sensor không biết executor; executor không biết sensor, runner, state hoặc schema. FixedUpdate của executor là chuyển động thẳng theo hướng tiến, không mô phỏng lực lái xe đầy đủ.

## Quy ước cho sensor/executor tự viết

- Sensor: hàm instance `public`, không tham số, trả về đúng kiểu của state.
- Executor: hàm instance `public void`, có 0 hoặc nhiều tham số khớp ActionSchema. Không dùng coroutine, generic, `ref` hoặc `out`.
- Kiểu hỗ trợ: Integer → `int`, Float → `float`, Boolean → `bool`, String/Enum → `string`, FloatList → `List<float>`, IntegerList → `List<int>`. Enum là chuỗi thuộc Enum Values của schema.
- Condition gồm đúng một state, một phép so sánh và một giá trị. Chỉ Integer/Float hỗ trợ so sánh thứ tự; các kiểu khác dùng `==`, `!=`. List so sánh theo từng phần tử, có xét thứ tự.
- Giá trị nhập dùng dấu chấm thập phân (`0.5`); list dùng dấu phẩy (`1,2,3`). Float phải hữu hạn. Tên state/action và tên parameter trong một action phải duy nhất, không để trống.
- Schema là asset dùng chung: sửa asset sẽ ảnh hưởng các agent cùng tham chiếu. Tạo asset riêng nếu muốn cấu hình độc lập. Binding hàm được lưu trên từng BrainAgent; rule được lưu trên RuleBasedAgent. Component brain được chọn phải nằm trên cùng GameObject với host. Những component brain khác trên GameObject chỉ được chạy khi host chọn chúng; bản thân BrainBehaviour không tự tick.
- Validate configuration chỉ kiểm tra cấu hình, không gọi sensor/executor. Lỗi lúc khởi chạy hoặc thực thi sẽ ghi Console kèm agent và tắt BrainAgent để tránh lặp lỗi mỗi frame.
- Hàm được gọi qua reflection. Khi build có managed stripping, thêm `[UnityEngine.Scripting.Preserve]` vào các hàm sensor/executor được chọn hoặc bảo toàn chúng qua `link.xml`. Hai file demo đã gắn Preserve.

## Kiểm tra đã chạy

Đã biên dịch runtime/demo và editor với assembly Unity 6000.6.3f1. Harness độc lập với Unity stub đã vượt qua 17 kiểm tra: rule/interval/priority, validation, một loại brain thứ hai chạy qua cùng host/context, lifecycle host, sensor đọc Rigidbody khi không có executor, model bị thay đổi từ bên ngoài và executor thay đổi vận tốc model. Stub kiểm tra logic; không thay thế Play Mode hoặc mô phỏng physics thực tế. Harness nằm trong `Temp/BrainValidation` (không commit). Chưa chạy demo trong Play Mode; scene và các schema/rule demo để người dùng tự cấu hình theo hướng dẫn trên.

## Thêm một loại brain khác

1. Tạo một component kế thừa `BrainBehaviour`, chứa cấu hình riêng.
2. Implement `CreateRunner(BrainContext)` để trả về một `IBrainRunner`. Constructor chỉ kiểm tra/chuẩn bị cấu hình; đọc sensor và thực thi action trong `Tick`.
3. Runner tự quyết định lịch đọc state và cách chọn action. Dùng `context.RefreshState()`, `context.State` và `context.Execute(new ActionCommand(context.ActionSchema, actionName, values))`. Có thể gọi `Prepare` một lần rồi giữ delegate để thực thi nhiều lần.
4. Nếu cần UI riêng, tạo `[CustomEditor(typeof(YourBrain))]`. Editor chung sẽ tự nhúng editor này. Nếu không có custom editor, Unity hiển thị các field serialized mặc định.
5. Component mới tự xuất hiện trong **Add brain...**; không phải sửa `BrainAgent`, `BrainAgentEditor` hay `BrainMethods`.

Ví dụ brain chỉ quan sát state (không ra quyết định), lưu hai class trong file `ObserveBrain.cs`:

```csharp
using BrainSystem.Runtime;
using UnityEngine;

[RequireComponent(typeof(BrainAgent))]
public sealed class ObserveBrain : BrainBehaviour
{
    public override IBrainRunner CreateRunner(BrainContext context)
        => new ObserveRunner(context);
}

public sealed class ObserveRunner : IBrainRunner
{
    private readonly BrainContext context;
    public ObserveRunner(BrainContext context) => this.context = context;
    public void Tick(float deltaTime) => context.RefreshState();
}
```

Nếu đã cấu hình theo phiên bản cũ: thêm/chọn `RuleBasedAgent` và nhập Check Interval/rule trong component đó; hai field này không còn thuộc `BrainAgent`. Demo sensor nay nhận Rigidbody ở ô Model, không nhận executor. Scene và schema người dùng không bị sửa tự động.