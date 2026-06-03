using DG.Tweening;
using UnityEngine;

public class CharacterSlot : MonoBehaviour
{
    public ParticleSystem particle;
    [HideInInspector] public Character characterCurrent;
    public int row;

    private Material particleMat;
    private Color originalColor;
    private float fadeDuration = 1.5f;

    void Start()
    {
        // Dùng instance riêng để không ảnh hưởng shared material
        particleMat = particle.GetComponent<ParticleSystemRenderer>().material;
        originalColor = particleMat.color;

        particle.Clear();
    }

    public void StopAndFade()
    {
        // Dừng emit, nhưng không clear, để các hạt còn lại tiếp tục hiện
        particle.Stop();

        // Tween alpha từ hiện tại về 0
        particleMat.DOFade(0f, fadeDuration).OnComplete(() =>
        {
            // Khi tween xong, reset hoặc tắt
            particle.Clear();
            particleMat.color = originalColor; // Nếu bạn muốn dùng lại hệ thống
        });
    }
}
