using UnityEngine;
using System.Collections;

public class BeeWander : MonoBehaviour
{
    [Header("Vùng hoạt động")]
    public Transform center;          // Tâm vùng (để trống = vị trí ban đầu)
    public float wanderRadius = 1.5f; // Bán kính ong được phép bay

    [Header("Di chuyển")]
    public float moveSpeed = 1.4f;          // tốc độ cơ bản
    public float turnSmooth = 6f;           // càng cao càng mượt khi đổi hướng
    public float arriveDistance = 0.12f;    // coi như tới đích nếu nhỏ hơn ngưỡng này
    public Vector2 pauseTimeRange = new Vector2(0.2f, 0.8f);  // thời gian lơ lửng giữa các điểm

    [Header("Tự nhiên hơn")]
    public float perlinDriftStrength = 0.6f; // độ lệch do Perlin
    public float perlinDriftSpeed = 0.7f;    // tốc độ thay đổi Perlin
    public float bobAmplitude = 0.1f;        // lắc lư nhẹ trục Y
    public float bobFrequency = 3f;

    [Header("Giữ trong vùng (an toàn)")]
    public float boundaryPush = 1.2f; // khi ra mép, lực đẩy về tâm

    Vector3 _centerPos;
    Vector3 _targetPos;
    Vector3 _vel;
    float _seedX, _seedY;
    bool _isPausing;

    void Start()
    {
        _centerPos = center ? center.position : transform.position;
        _targetPos = transform.position;
        _seedX = Random.value * 100f;
        _seedY = Random.value * 100f;

        PickNewTarget();
    }

    void LateUpdate()
    {
        if (center) _centerPos = center.position; // nếu tâm di chuyển, ong bám vùng mới
    }

    void Update()
    {
        if (_isPausing) return;

        // Hướng tới mục tiêu
        Vector3 toTarget = (_targetPos - transform.position);
        Vector3 dir = toTarget.normalized;

        // Nhiễu Perlin để không bay thẳng băng
        float nx = (Mathf.PerlinNoise(_seedX, Time.time * perlinDriftSpeed) - 0.5f) * 2f;
        float ny = (Mathf.PerlinNoise(_seedY, Time.time * perlinDriftSpeed) - 0.5f) * 2f;
        Vector3 drift = new Vector3(nx, ny, 0f) * perlinDriftStrength;

        // Nếu áp sát biên, đẩy nhẹ về tâm
        Vector3 fromCenter = transform.position - _centerPos;
        float distFromCenter = fromCenter.magnitude;
        Vector3 push = Vector3.zero;
        if (distFromCenter > wanderRadius * 0.9f)
        {
            push = (-fromCenter.normalized) * boundaryPush;
        }

        // Vận tốc mục tiêu
        Vector3 desiredVel = (dir * moveSpeed) + drift + push;

        // Mượt đổi hướng
        _vel = Vector3.Lerp(_vel, desiredVel, 1f - Mathf.Exp(-turnSmooth * Time.deltaTime));
        transform.position += _vel * Time.deltaTime;

        // Bob (lơ lửng)
        float bob = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        transform.position += new Vector3(0f, bob, 0f) * Time.deltaTime;

        // Tới đích => nghỉ một chút rồi chọn mục tiêu mới
        if (toTarget.sqrMagnitude <= arriveDistance * arriveDistance)
        {
            StartCoroutine(PauseThenPick());
        }
    }

    IEnumerator PauseThenPick()
    {
        _isPausing = true;
        float t = Random.Range(pauseTimeRange.x, pauseTimeRange.y);
        yield return new WaitForSeconds(t);
        PickNewTarget();
        _isPausing = false;
    }

    void PickNewTarget()
    {
        // Chọn điểm ngẫu nhiên trong hình tròn (phân bố đều)
        Vector2 rnd = Random.insideUnitCircle * wanderRadius;
        _targetPos = _centerPos + new Vector3(rnd.x, rnd.y, 0f);

        // Đảm bảo mục tiêu khác vị trí hiện tại một chút
        if ((transform.position - _targetPos).sqrMagnitude < 0.05f)
        {
            _targetPos += (Vector3)(Random.insideUnitCircle.normalized * 0.2f);
        }
    }
}
