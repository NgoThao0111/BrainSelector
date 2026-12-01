# Kế hoạch triển khai giao thông Level-k

## Phạm vi

- Một đoạn đường thẳng có hai làn song song, mỗi làn chạy một chiều và được mô tả bằng một BoxCollider. Xe giữ chiều và làn gốc từ lúc tham gia đến khi qua cuối làn.
- Chướng ngại vật tĩnh dùng layer riêng. Xe có thể mượn làn ngược chiều để vượt xe chậm hoặc tránh chướng ngại vật, rồi quay về làn gốc.
- Scope duy nhất cho đoạn đường, bốn Brain từ L0 đến L3. Selector có một enum trong Inspector và rút ngẫu nhiên một lần cho mỗi xe.

## Thứ tự triển khai

1. [x] Nối `TrafficScope`, `TrafficLevelSelector` và `TrafficL0Brain` vào `BrainRuntime`. L0 theo tâm làn trên đường trống. Khi đường bị chắn, A* tìm đường trên lưới hai làn và trả waypoint đầu tiên trong cửa sổ lập đường.
2. [x] Thu thập trạng thái chung trước mỗi lượt quyết định. Kiểm tra khoảng trống trước khi mượn làn và nhập lại. Xe được vượt giảm tốc và dịch ra mép làn. Xe đối diện đang xung đột dừng và dịch về mép làn của nó.
3. [x] L1 dùng dự đoán L0 với Separation, Alignment và Cohesion. L2 dự đoán L1 và dùng lực tiến, lực tương tác, lực biên và lực giữ làn. L3 dự đoán L2 và chọn theo các quy tắc giao thông đã triển khai. Mỗi lượt dự đoán xét tối đa hai xe gần nhất trong 45 m và mô phỏng ba bước, mỗi bước 0,4 giây.
4. [x] Biên dịch với assemblies của Unity 6000.6.3f1 và kiểm tra mô phỏng chính sách cho L0–L3.
5. [ ] Xác nhận trong Play Mode với BoxCollider và layer thực tế của scene.

## Bước 1. Dựng hai làn

1. Tạo GameObject `LevelK Road` và thêm `TrafficRoad`. Unity tự thêm `BrainRuntime`.
2. Tạo hai GameObject 3D có BoxCollider. Dùng hai hộp nằm ngang, sát nhau, cùng chiều dài và song song theo trục Z cục bộ của collider. Có thể bật `Is Trigger` trên hai collider này vì chúng dùng để mô tả hình học.
3. Với scene thử, đặt tâm hai hộp tại `(0, 0, 75)` và `(4, 0, 75)`, cùng kích thước `(4, 0.2, 150)` và không xoay. Gán hộp tại X=0 vào `Lane 0`, hộp tại X=4 vào `Lane 1`. Làn 0 chạy về +Z, làn 1 chạy về −Z. Nếu xoay cả đoạn đường, chiều làn 0 lấy theo trục +Z của collider `Lane 0`.
4. Tạo layer `TrafficObstacle` và chọn layer này trong `Obstacle Mask`. Gán nó vào GameObject mang collider của vật cản. Collider vật cản dùng chế độ thường để `OverlapBox` và `BoxCast` phát hiện. Đặt sàn, xe và collider mô tả làn ngoài mask. `Obstacle Cast Height` điều chỉnh chiều cao kiểm tra so với mặt đường và pivot xe.

## Bước 2. Chạy Scope, Selector và L0

1. Trong Inspector của `BrainRuntime`, thêm `TrafficScope`. Điền `Scope Id` là `traffic` và dùng cùng giá trị ở `TrafficRoad`.
2. Trong `TrafficScope`, thêm `TrafficL0Brain` với `Brain Id` là `L0`. Gán `TrafficLevelSelector` và chọn `Level` là `L0`.
3. Thêm `TrafficVehicle` vào gốc GameObject xe. Gán `Road`, đặt `Home Lane` là 0 hoặc 1, và nhập `Cruise Speed` theo m/s. `Half Size` là nửa chiều rộng và nửa chiều dài theo mét. Đặt pivot xe gần mặt đường, cho model hướng theo +Z cục bộ và dùng Transform do `TrafficRoad` điều khiển. Nếu prefab có Rigidbody, bật `Is Kinematic` và tắt gravity cho demo.
4. Đặt một xe ở đầu làn 0, bấm Play và kiểm tra xe chạy đến cuối làn rồi bị hủy. Thử thêm xe ở đầu còn lại của làn 1 để kiểm tra chiều ngược lại.
5. Đọc luồng trong code theo thứ tự `TrafficRoad` → `TrafficScope` → `TrafficLevelSelector` → `TrafficL0Brain` → `TrafficRules` và `TrafficPath`. Scope trả `TrafficAction`, sau đó Road kiểm tra bước dịch chuyển trong `FixedUpdate`.

## Bước 3. Thử vượt và né vật cản

| Ca thử | Bố trí trên đoạn 150 m | Kết quả cần quan sát |
|---|---|---|
| Vượt xe | Làn 0 có xe sau tại Z=0 chạy 12 m/s và xe trước tại Z=19 chạy 5 m/s | Xe sau mượn làn, xe trước giảm tốc và dạt ra mép, xe sau trở về làn sau khi đủ khoảng cách |
| Chờ vượt | Bố trí như trên, thêm xe ngược chiều tại Z=35 chạy 8 m/s | Xe sau giữ làn và chờ xe đối diện đi qua |
| Xe đối diện nhường | Bố trí như ca vượt. Đưa xe làn 1 vào tại Z=67 sau khoảng 2 giây | Xe đối diện giảm tốc hoặc dừng và dạt về mép. Xe vượt nhập lại khi đủ khoảng cách |
| Né vật cản | Xe làn 0 chạy 10 m/s. BoxCollider vật cản đặt tại Z=39,5, rộng 3,2 m, dài 3 m, chặn giữa làn 0 | Xe mượn làn trống, qua hết vật cản rồi trở về làn 0 |
| Vật cản và làn đối diện bận | Bố trí như ca né, thêm xe làn 1 tại Z=90 chạy 8 m/s | Xe làn 0 chờ khi đường mượn chưa đủ trống |

Có thể đọc thuộc tính `SelectedBrain`, `Maneuver` và `Speed` từ mã debug. `BrainRuntime` hiện ghi log cho mỗi lượt quyết định.

## Bước 4. Bật L1, L2 và L3

1. Thêm `TrafficL1Brain`, `TrafficL2Brain` và `TrafficL3Brain` dưới cùng Scope. Đặt `Brain Id` lần lượt là `L1`, `L2`, `L3`.
2. Lặp lại các ca thử với từng giá trị `Level`. Trong `TrafficBrains.cs`, `Decide` gọi lần lượt chính sách cấp thấp hơn trên bản sao trạng thái. L1 và L2 tạo thêm ứng viên điều khiển bằng Boids và SFM. L3 chấm các hành động được phép dựa trên quỹ đạo dự đoán của L2.
3. Chọn `Random` để kiểm tra đội xe hỗn hợp. Mỗi xe rút một lần khi tham gia đoạn đường. Selector chọn đều trong các Brain đã đăng ký, nên hãy thêm đủ bốn Brain nếu muốn dùng đủ bốn cấp.

Bản demo dành cho một đoạn đường thẳng, bằng phẳng, có hai làn dài bằng nhau và một lượt mượn làn trên toàn đoạn tại một thời điểm. L0 dùng quy tắc phản xạ chung để vượt, nhường và tránh vật cản. Các cấp cao hơn thêm dự đoán và chọn hành động từ tập ứng viên hữu hạn.
