using System;
using UnityEngine;

public class Archer : Character
{
    [SerializeField] private GameObject arrow_Perfab;
    [SerializeField] private Transform posArrow;
    [SerializeField] private GameObject rainArrow_Perfab;

    [SerializeField] private int CountAttack;
    private int arrowCount = 50;
    private Action<Enemy> eventCollisionArrow = null;

    [SerializeField] private AudioClip Sound_RainArrow;

    public override void Atack(Enemy targetEnemy)
    {
        this.targetEnemy = targetEnemy;
        Attack_2(CountAttack);
    }
    public void OnAttack_1()
    {
        FireArrow();
    }
    public void OnAttack_3()
    {
        eventAttack?.Invoke();

        GameUtils.GetFromPool(arrow_Perfab, GameManager.Instance.arrowSolider, posArrow.position, Quaternion.identity, (g) =>
        {
            Bullet_ForCharacter bullet = g.GetComponent<Bullet_ForCharacter>();

            if (bullet != null)
            {
                bullet.InitBulletCharacter(targetEnemy, this, (e) =>
                {
                    e.OnTakeDamage(Attack, TypeDamage.Physical);
                    GameUtils.GetFromPool(rainArrow_Perfab, GameManager.Instance.arrowRains, e.transform.position, Quaternion.identity, (g) =>
                    {
                        g.GetComponent<ArrowRainController>().InitArrowRain(eventCollisionArrow, arrowCount, this, GameManager.Instance.arrowRainPrefab, GameManager.Instance.arrowRainHitEffect);
                        CameraController.Instance.ShakeCamera();
                    });
                });

                SimpleAudio.Instance.PlaySFX(this.Sound_RainArrow);
            }
        });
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
        });

        SimpleAudio.Instance.PlaySFX(this.Sound_Attack);
    }
    protected override void Event_Star2()
    {
        ScaleBaseStat(scale_Star2);
    }

    protected override void Event_Star3()
    {
        ScaleBaseStat(scale_Star3);
        arrowCount += 50;
    }
}
