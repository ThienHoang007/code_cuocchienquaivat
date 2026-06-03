using System.Collections;
using UnityEngine;

public class Solider : Character
{
    [SerializeField] private GameObject arrow_Perfab;
    [SerializeField] private Transform posArrow;

    [Header("Double / Triple Shot Settings")]
    [SerializeField] private float delayBetweenShots = 0.3f;   // thời gian giữa các phát
    [SerializeField] private float doubleShotChance = 0.2f;    // tỉ lệ bắn 2 phát (chưa 3 sao)
    [SerializeField] private float tripleShotChance = 0.2f;    // tỉ lệ bắn 3 phát khi đã 3 sao

    private bool starLevel = false; // bạn set chỗ khác khi nhân vật lên sao
    public override void Atack(Enemy targetEnemy)
    {
        this.targetEnemy = targetEnemy;

        Attack_1();
    }
    protected override void Event_Star2()
    {
        ScaleBaseStat(scale_Star2);
    }
    protected override void Event_Star3()
    {
        ScaleBaseStat(scale_Star3);
        starLevel = true;
    }
    public void OnAttack_1()
    {
        // phát đầu luôn bắn
        FireArrow();

        if (starLevel)
        {
            // luôn có phát thứ 2
            StartCoroutine(FireArrowWithDelay(1));

            // có tỉ lệ bắn thêm phát thứ 3
            if (Random.value <= tripleShotChance)
            {
                StartCoroutine(FireArrowWithDelay(2));
            }
        }
        else
        {
            // chưa lên 3 sao → chỉ có 40% cơ hội bắn phát 2
            if (Random.value <= doubleShotChance)
            {
                StartCoroutine(FireArrowWithDelay(1));
            }
        }
    }

    private void FireArrow()
    {
        eventAttack?.Invoke();

        GameUtils.GetFromPool(arrow_Perfab, GameManager.Instance.arrowSolider, posArrow.position, Quaternion.identity, (g) =>
        {
            Bullet_ForCharacter bullet = g.GetComponent<Bullet_ForCharacter>();

            if (bullet != null)
            {
                bullet.InitBulletCharacter(targetEnemy, this, null);
            }
            SimpleAudio.Instance.PlaySFX(Sound_Attack);
        });
    }

    private IEnumerator FireArrowWithDelay(int order)
    {
        yield return new WaitForSeconds(delayBetweenShots * order);
        FireArrow();
    }
}
