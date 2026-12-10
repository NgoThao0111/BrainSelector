using System.Collections.Generic;
using BrainFrameWork;
using UnityEngine;

namespace TwoWayTraffic
{
    [RequireComponent(typeof(Rigidbody), typeof(BrainRuntime))]
    public sealed class TrafficVehicle : MonoBehaviour
    {
        private enum PredictionMode { None, Level0, LevelKMinus1 }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Brain<BrainContext, Vector3>[] PredictionBrains =
        {
            new AStarBrain(), new BoidBrain(), new SfmBrain()
        };

        [SerializeField] private Transform destination;
        [SerializeField] private TrafficSensor sensor = new();
        [SerializeField] private PredictionMode predictionMode;
        [SerializeField] private string scopeId = "two-way-traffic";
        [SerializeField, Min(0f)] private float maxSpeed = 6f;
        // Nửa đường chéo của đáy collider 1 × 2 trên mặt phẳng XZ.
        [SerializeField, Min(0.1f)] private float vehicleRadius = 1.1181f;
        [SerializeField, Min(0.1f)] private float arrivalDistance = 0.8f;
        [SerializeField, Min(0f)] private float turnSpeed = 360f;
        [SerializeField] private bool debug = false;

        [Header("Brain Colors")]
        [SerializeField] private Color aStarColor = new(0.2f, 0.5f, 1f);
        [SerializeField] private Color boidColor = new(0.2f, 0.85f, 0.35f);
        [SerializeField] private Color sfmColor = new(1f, 0.5f, 0.1f);
        [SerializeField] private Color ruleBasedColor = new(0.75f, 0.3f, 0.95f);

        private Rigidbody body;
        private MeshRenderer vehicleRenderer;
        private MaterialPropertyBlock bodyMaterialProperties;
        private string displayedBrainId;
        private BrainScope<BrainContext, Vector3> scope;
        private TrafficMode? spawnedMode;
        private long step;

        // Cấu hình instance sau khi tạo và trước khi Start chạy.
        public void ConfigureSpawn(float speed, TrafficMode mode, Transform target = null)
        {
            maxSpeed = Mathf.Max(0f, speed);
            if (target != null)
                destination = target;
            spawnedMode = mode;
            if (scope != null)
                scope.RegisterSelector(new TrafficSelector(mode).Select);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (transform.childCount > 0)
                vehicleRenderer = transform.GetChild(0).GetComponent<MeshRenderer>();
            if (vehicleRenderer && vehicleRenderer.sharedMaterial &&
                vehicleRenderer.sharedMaterial.HasProperty(BaseColorId))
                bodyMaterialProperties = new MaterialPropertyBlock();
            // Giữ xe không nghiêng, vẫn cho phép quay quanh trục X, Y.
            body.constraints |= RigidbodyConstraints.FreezeRotationZ;
        }

        private void Start()
        {
            // BrainRuntime đăng ký các scope trong Awake trước khi xe lấy scope.
            scope = GetComponent<BrainRuntime>().GetScope<BrainContext, Vector3>(scopeId);
            if (spawnedMode.HasValue)
                scope.RegisterSelector(new TrafficSelector(spawnedMode.Value).Select);
        }

        private void FixedUpdate()
        {
            if (!destination)
            {
                ApplyVelocity(Vector3.zero);
                return;
            }
            if (debug)
                Debug.Log($"Trước Step: {body.linearVelocity}");
            Vector3 position = TrafficSnapshot.Flat(body.position);
            // Mỗi brain hướng tới vạch Z tại vị trí X hiện tại của xe.
            Vector3 goal = new Vector3(position.x, 0f, destination.position.z);
            // Xe đến đích khi tới vạch Z, bất kể vị trí X của xe.
            float distance = Mathf.Abs(goal.z - position.z);
            if (distance <= arrivalDistance)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 forward = TrafficSnapshot.Flat(body.rotation * Vector3.forward).normalized;
            if (forward == Vector3.zero)
                forward = (goal - position).normalized;

            var contacts = sensor.Scan(body, forward, predictionMode == PredictionMode.LevelKMinus1);
            string snapshotId = $"{GetEntityId()}:{++step}";
            Vector3 currentVelocity = TrafficSnapshot.Flat(body.linearVelocity);
            TrafficSnapshot Capture() => new(snapshotId, position, forward, currentVelocity, goal,
                vehicleRadius, maxSpeed, contacts);

            if (predictionMode == PredictionMode.Level0)
                PredictContacts(contacts, 0, snapshotId, null);

            // Giới hạn bước dịch chuyển gần đích và giữ nguyên vận tốc Y của Rigidbody.
            float speedLimit = Mathf.Min(maxSpeed, distance / Time.fixedDeltaTime);
            var snapshot = Capture();
            var report = predictionMode == PredictionMode.LevelKMinus1
                ? scope.StepSnapshot(snapshot, createBrainSnapshot: brainId =>
                {
                    int level = brainId switch
                    {
                        nameof(TrafficMode.AStar) => 0,
                        nameof(TrafficMode.Boid) => 1,
                        nameof(TrafficMode.Sfm) => 2,
                        nameof(TrafficMode.RuleBased) => 3,
                        _ => -1
                    };
                    if (level < 0)
                        return snapshot;

                    PredictContacts(contacts, level, snapshotId, new());
                    return Capture();
                })
                : scope.StepSnapshot(snapshot);
            UpdateBrainColor(report.BrainId);
            Vector3 velocity = report.HasResult ? report.Result : Vector3.zero;
            ApplyVelocity(Vector3.ClampMagnitude(velocity, speedLimit));
            if (debug)
                Debug.Log($"Sau ApplyVelocity: {body.linearVelocity}, yêu cầu: {velocity}");
        }

        private static void PredictContacts(List<TrafficContact> contacts, int level, string snapshotId,
            Dictionary<(TrafficVehicle, int), Vector3> predictions)
        {
            for (int i = 0; i < contacts.Count; i++)
            {
                var contact = contacts[i];
                if (!contact.IsVehicle)
                    continue;

                Vector3 velocity = contact.Velocity;
                if (level > 0 && contact.Vehicle)
                {
                    var key = (contact.Vehicle, level);
                    if (!predictions.TryGetValue(key, out velocity))
                    {
                        velocity = contact.Vehicle.PredictVelocity(level, snapshotId, predictions);
                        predictions.Add(key, velocity);
                    }
                }

                Vector3 nextPosition = contact.Position + velocity * Time.fixedDeltaTime;
                contacts[i] = new TrafficContact(nextPosition, velocity, contact.Radius, true);
            }
        }

        private Vector3 PredictVelocity(int level, string snapshotId,
            Dictionary<(TrafficVehicle, int), Vector3> predictions)
        {
            if (!destination)
                return Vector3.zero;

            Vector3 position = TrafficSnapshot.Flat(body.position);
            Vector3 goal = new(position.x, 0f, destination.position.z);
            float distance = Mathf.Abs(goal.z - position.z);
            if (distance <= arrivalDistance)
                return Vector3.zero;

            Vector3 forward = TrafficSnapshot.Flat(body.rotation * Vector3.forward).normalized;
            if (forward == Vector3.zero)
                forward = (goal - position).normalized;

            var contacts = sensor.Scan(body, forward, level > 1);
            // Mỗi brain giả lập tiếp tục dự đoán các xe mà nó thấy ở level thấp hơn một bậc.
            PredictContacts(contacts, level - 1, snapshotId, predictions);
            var snapshot = new TrafficSnapshot(snapshotId, position, forward,
                TrafficSnapshot.Flat(body.linearVelocity), goal, vehicleRadius, maxSpeed, contacts);
            var context = new BrainContext(snapshot, snapshotId);
            try
            {
                Vector3 velocity = PredictionBrains[level - 1].Evaluate(context);
                return Vector3.ClampMagnitude(velocity, Mathf.Min(maxSpeed, distance / Time.fixedDeltaTime));
            }
            finally
            {
                context.Close();
            }
        }

        private void UpdateBrainColor(string brainId)
        {
            if (bodyMaterialProperties == null || displayedBrainId == brainId)
                return;

            Color color;
            switch (brainId)
            {
                case nameof(TrafficMode.AStar): color = aStarColor; break;
                case nameof(TrafficMode.Boid): color = boidColor; break;
                case nameof(TrafficMode.Sfm): color = sfmColor; break;
                case nameof(TrafficMode.RuleBased): color = ruleBasedColor; break;
                default: return;
            }

            vehicleRenderer.GetPropertyBlock(bodyMaterialProperties, 0);
            bodyMaterialProperties.SetColor(BaseColorId, color);
            vehicleRenderer.SetPropertyBlock(bodyMaterialProperties, 0);
            displayedBrainId = brainId;
        }

        private void ApplyVelocity(Vector3 velocity)
        {
            body.linearVelocity = new Vector3(velocity.x, body.linearVelocity.y, velocity.z);
            if (velocity.sqrMagnitude > 0.001f)
                body.MoveRotation(Quaternion.RotateTowards(body.rotation,
                    Quaternion.LookRotation(velocity), turnSpeed * Time.fixedDeltaTime));
        }
    }
}
