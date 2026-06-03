using UnityEngine;

public class ParticleAutoDisable : MonoBehaviour
{
    void OnParticleSystemStopped()
    {
        // Hàm này được Unity tự gọi khi particle dừng
        gameObject.SetActive(false); // hoặc Destroy(gameObject);
    }
}
