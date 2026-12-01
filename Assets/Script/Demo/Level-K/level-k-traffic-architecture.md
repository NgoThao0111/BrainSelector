# Hybrid Level-k Traffic Behavior Model

## 1. Mục tiêu

Xây dựng mô hình giao thông đa tác tử trên đường hai chiều, kết hợp A*, Boids, Social Force Model (SFM) và Rule-based với cơ chế suy luận chiến lược Level-k.

Mỗi agent cấp k giả định các agent khác sử dụng chính sách cấp k−1, dự đoán hành vi của chúng và lựa chọn phản ứng tốt nhất. Quá trình suy luận kết thúc tại L0.

## 2. Phân cấp hành vi

| Level | Behavior Model | Khả năng chính | Giả định về xe khác |
|---|---|---|---|
| L0 | A* + Path Following | Tìm đường và di chuyển đến đích | Không suy luận chiến lược |
| L1 | Predictive Boids | Tương tác, tránh va chạm và điều chỉnh chuyển động theo xe xung quanh | L0 |
| L2 | Predictive SFM | Tương tác giữa các xe và duy trì làn đường bằng lực ảo | L1 |
| L3 | Predictive Rule-based | Lựa chọn hành động phù hợp với quy tắc giao thông | L2 |

Các cấp độ trên là thiết kế đề xuất, không phải cách phân loại thuật toán bắt buộc của Level-k truyền thống.

### L0 — A* + Path Following

- Tìm đường từ vị trí hiện tại đến đích bằng A*.
- Di chuyển theo waypoint và tốc độ mục tiêu.
- Không mô phỏng quá trình ra quyết định của phương tiện khác.
- A* cần kết hợp Path Following để trở thành chính sách điều khiển hoàn chỉnh.

### L1 — Predictive Boids

- Giả định các xe xung quanh là L0 và mô phỏng quỹ đạo của chúng.
- Sử dụng Separation, Alignment và Cohesion để tạo các phương án di chuyển.
- Đánh giá phương án dựa trên quỹ đạo dự đoán, rồi chọn phản ứng tốt nhất.
- Theo thiết kế này, L1 chưa sử dụng ràng buộc làn đường trong mô hình hành vi.

### L2 — Predictive SFM

- Giả định các xe xung quanh là L1; khi mô phỏng, L1 tiếp tục suy luận về L0.
- Tạo các phương án điều khiển dựa trên tổng lực ảo:

  `F_total = F_goal + F_vehicle + F_boundary + F_lane`

  - `F_goal`: lực hướng về đích.
  - `F_vehicle`: lực tương tác với xe khác.
  - `F_boundary`: lực đẩy khỏi ranh giới đường.
  - `F_lane`: lực hướng về tâm làn phù hợp.
- Đánh giá các phương án dựa trên quỹ đạo L1 và chọn phản ứng tốt nhất.

### L3 — Predictive Rule-based

- Giả định các xe xung quanh là L2, với chuỗi suy luận L2 → L1 → L0.
- Sử dụng quy tắc giao thông để tạo và lọc phương án: giữ làn, giảm tốc, dừng, nhường đường hoặc vượt xe khi hợp lệ.
- Đánh giá các phương án còn lại dựa trên hành vi dự đoán của xe L2 và chọn phản ứng tốt nhất.

## 3. Kiến trúc hệ thống

Tách hệ thống thành ba thành phần chính:

| Thành phần | Trách nhiệm |
|---|---|
| Behavior Model | Tạo phương án điều khiển bằng A*, Boids, SFM hoặc Rule-based |
| Reasoning Model | Mô phỏng đệ quy chính sách cấp thấp hơn và dự đoán quỹ đạo |
| Decision Model | Kiểm tra tính khả thi, đánh giá lợi ích và chọn Best Response |

```mermaid
flowchart TD
    S[Current World State] --> K{Level k}
    K -->|k = 0| B[Base Policy: A* + Path Following]
    K -->|k > 0| P[Level k-1 Predictor]
    P --> T[Predicted Trajectories]
    S --> G[Behavior Model / Candidate Generator]
    T --> G
    G --> E[Feasibility Check + Utility Function]
    T --> E
    E --> R[Best Response Selection]
    B --> X[Safety Check + Execute Action]
    R --> X
```

### Luồng xử lý

1. Thu thập trạng thái hiện tại của môi trường và các xe liên quan.
2. Nếu k = 0, thực hiện chính sách cơ sở.
3. Nếu k > 0, mô phỏng các xe khác theo chính sách cấp k−1 trên bản sao trạng thái.
4. Tạo các phương án hành động bằng Behavior Model tương ứng.
5. Dự đoán kết quả của từng phương án và kiểm tra tính khả thi.
6. Chọn phương án có lợi ích cao nhất trong tập phương án khả thi.
7. Kiểm tra an toàn, thực thi hành động và cập nhật trạng thái.

## 4. Best Response và Utility Function

Chính sách của cấp k được biểu diễn dưới dạng:

$$
\pi_i^{(k)}(s)=\arg\max_{a\in A_k(s)}J_i(s,a,\hat\tau_{-i}^{(k-1)})
$$

Trong đó `s` là trạng thái hiện tại, `A_k(s)` là tập phương án khả thi và `τ̂` là quỹ đạo dự đoán của các xe khác theo cấp k−1.

Hàm lợi ích đề xuất:

$$
J = w_p R_{progress} - w_c C_{collision} - w_s C_{smoothness} - w_l C_{lane} - w_r C_{rule}
$$

| Tiêu chí | Ý nghĩa | L0 | L1 | L2 | L3 |
|---|---|---|---|---|---|
| Progress | Tiến đến đích | ✓ | ✓ | ✓ | ✓ |
| Collision | Nguy cơ va chạm động | — | ✓ | ✓ | ✓ |
| Smoothness | Độ mượt chuyển động | — | ✓ | ✓ | ✓ |
| Lane | Sai lệch hoặc vi phạm làn | — | — | ✓ | ✓ |
| Rule | Vi phạm quy tắc giao thông | — | — | — | ✓ |

L0 sử dụng chính sách cơ sở trực tiếp, không bắt buộc tối ưu hàm lợi ích. Bảng thể hiện các tiêu chí hành vi đề xuất. Ràng buộc an toàn và giới hạn vật lý nên được kiểm tra độc lập ở mọi cấp, không chỉ bằng điểm phạt. Nếu tập phương án được lấy mẫu hữu hạn, kết quả là Best Response xấp xỉ trong tập đó.

## 5. Pseudocode

```text
DecideAction(agent, worldState, k):
    IF k == 0:
        RETURN AStarFollowingPolicy(agent, worldState)

    predictions = []
    FOR each relevant surrounding vehicle:
        trajectory = SimulatePolicy(vehicle, worldState, k - 1)
        predictions.Add(trajectory)

    candidates = GenerateActions(agent, worldState, predictions, k)
    feasible = FilterFeasibleActions(candidates, worldState, predictions)

    IF feasible is empty:
        RETURN SafeFallbackAction(agent, worldState)

    RETURN FindBestResponse(feasible, predictions)
```

`SimulatePolicy()` mô phỏng nhiều bước thời gian trên bản sao trạng thái và gọi `DecideAction()` với cấp độ thấp hơn. `GenerateActions()` sử dụng Boids cho L1, SFM cho L2 và Rule-based cho L3.

Giới hạn số xe liên quan, thời gian dự đoán và tần suất suy luận để kiểm soát chi phí tính toán. Các giới hạn này cần được xác định qua thực nghiệm.

## 6. Ví dụ: vượt xe trên đường hai chiều

Xe A đang chạy sau xe B chậm hơn, trong khi xe C chạy ngược chiều.

| Level của A | Quá trình ra quyết định |
|---|---|
| L0 | Đi theo đường đã lập bằng A*, không suy luận chiến lược về B và C |
| L1 | Dự đoán B và C theo L0, dùng Boids để tạo và đánh giá phương án tránh xung đột |
| L2 | Dự đoán B và C theo L1, dùng SFM để đánh giá chuyển động và duy trì làn |
| L3 | Dự đoán B và C theo L2, áp dụng quy tắc giao thông và chọn phương án hợp lệ tốt nhất |

Các cấp có thể đưa ra cùng một hành động, chẳng hạn giảm tốc và bám đuôi B. Điểm khác biệt là quá trình suy luận, không nhất thiết là kết quả cuối cùng. Không được coi việc xe ngược chiều sẽ nhường đường là bảo đảm an toàn.

## 7. Lộ trình triển khai

1. Xây dựng A* + Path Following (L0).
2. Xây dựng Trajectory Predictor và cơ chế mô phỏng trạng thái.
3. Xây dựng Utility Function, kiểm tra tính khả thi và Best Response.
4. Triển khai Predictive Boids (L1).
5. Triển khai Predictive SFM (L2).
6. Triển khai Predictive Rule-based (L3).
7. Mô phỏng giao thông hỗn hợp với nhiều cấp độ agent.
8. Thực nghiệm, đánh giá và tối ưu hiệu năng.

## 8. Lưu ý nghiên cứu

Mô hình hybrid thay đổi đồng thời thuật toán hành vi, hàm mục tiêu và độ sâu suy luận. Vì vậy, không thể quy toàn bộ sự cải thiện giữa các cấp cho Level-k.

Nên bổ sung nhóm đối chứng giữ nguyên thuật toán điều khiển, hàm mục tiêu, ràng buộc và tập hành động, chỉ thay đổi độ sâu suy luận (ví dụ SFM với k = 0, 1, 2, 3). Chính sách L0 của nhóm đối chứng là SFM không suy luận chiến lược; các cấp cao hơn phản ứng với chính sách cấp thấp hơn.

Có thể đánh giá bằng tỷ lệ va chạm, thời gian đến đích, lưu lượng giao thông, tỷ lệ vi phạm làn/luật, độ mượt và chi phí tính toán.

**Kết luận:** A*, Boids, SFM và Rule-based là các Behavior Model; cơ chế mô phỏng đệ quy và Best Response mới là phần tạo ra Level-k Reasoning. Đây là kiến trúc hybrid đề xuất, chưa phải mô hình đã được kiểm chứng thực nghiệm.
