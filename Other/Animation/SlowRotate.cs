using UnityEngine;

public class SlowRotate : MonoBehaviour
{
    [Header("Tốc độ quay (độ/giây)")]
    [SerializeField] private float rotateSpeed = 10f; // có thể chỉnh trong Inspector

    void Update()
    {
        // Quay quanh trục Z với tốc độ rotateSpeed (độ/giây)
        transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
    }
}
