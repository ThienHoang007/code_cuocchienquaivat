using UnityEngine;
using DG.Tweening;
using System.Collections.Generic;

public class WereWolf : Character
{
    [Space(10)]
    [SerializeField] private SpriteRenderer damageArea;

    [Header("Attack config")]
    private float scaleDamageAttack_3 = 0.8f;
    [SerializeField] private int CountAttack_1;
    private bool isStrengthen = false;

    [SerializeField] private float percent;
    public override void Atack(Enemy targetEnemy)
    {
        this.targetEnemy = targetEnemy;
        Attack_2(this.CountAttack_1);
    }

    public void OnAttack_1()
    {
        eventAttack?.Invoke();
        OnAttack(IncreaseAttackByPercent());

        if (targetEnemy.HPCurrent <= 0)
            Strengthen();
    }

    public void OnAttack_3()
    {
        eventAttack?.Invoke();

        OnAttackArea(IncreaseAttackByPercent() * scaleDamageAttack_3, damageArea, (e) =>
        {
            if (e.HPCurrent <= 0)
                Strengthen();
        });

        SimpleAudio.Instance.PlaySFX(this.Sound_Attack);
    }

    protected override void Event_Star2() => ScaleBaseStat(scale_Star2);
    protected override void Event_Star3()
    {
        ScaleBaseStat(scale_Star3);
        isStrengthen = true;
    }

    // ====== POP SCALE (đẹp & đột ngột) ======
    [Header("Scale pop settings")]
    [SerializeField] private Transform visualRoot;          // Kéo Sprite/Model root vào đây. Nếu để trống sẽ dùng transform
    [SerializeField, Range(0f, 0.5f)] private float growthPerStack = 0.08f; // mỗi kill to thêm 8%
    [SerializeField, Range(0f, 0.6f)] private float popOvershoot = 0.18f;   // pop vọt thêm 18% rồi hạ
    [SerializeField] private float popUpDuration = 0.06f;   // thời gian nhảy vọt
    [SerializeField] private float settleDuration = 0.12f;  // thời gian hạ về kích cỡ mới

    private Vector3 baseScale;
    private int countScale;
    private Tween scaleTween;
    private Vector3 scaleMax = new Vector3(3.5f, 3.5f, 3.5f);

    protected override void Awake()
    {
        base.Awake();
        
        if (visualRoot == null) visualRoot = transform;
        baseScale = new Vector3(1.4f, 1.4f, 1.4f);
    }

    void Strengthen()
    {
        if (!isStrengthen) return;

        OnTakeHealth(100);      // hồi máu khi cường hoá
        countScale++;           // +1 stack
        if(this.transform.localScale.x <= scaleMax.x) PlayPopScale();         // hiệu ứng pop
    }

    public float IncreaseAttackByPercent()
    {
        return Attack + Attack * percent * countScale;
    }

    private void PlayPopScale()
    {
        var t = visualRoot;

        // Scale mục tiêu (tăng vĩnh viễn theo số stack)
        Vector3 targetScale = baseScale * (1f + growthPerStack * countScale);

        // Hủy tween cũ nếu có để không chồng tween
        if (scaleTween != null && scaleTween.IsActive()) scaleTween.Kill(false);

        // Sequence: nhảy vọt -> hạ về kích thước mục tiêu
        var seq = DOTween.Sequence();
        // Set ngay về kích thước mới trước (để tăng vĩnh viễn)
        t.localScale = targetScale;

        // Pop vọt (đột ngột), rồi hạ mượt về targetScale
        seq.Append(t.DOScale(targetScale * (1f + popOvershoot), popUpDuration).SetEase(Ease.OutExpo));
        seq.Append(t.DOScale(targetScale,            settleDuration).SetEase(Ease.OutBack));

        scaleTween = seq;
    }
}
