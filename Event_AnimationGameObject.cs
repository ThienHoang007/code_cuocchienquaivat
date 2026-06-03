using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class Event_AnimationGameObject : MonoBehaviour
{
    [SerializeField] private Animator amin;
    [HideInInspector] public Tween tweenEffect;

    [Space(10), SerializeField] private ParticleSystem particla;
    public void SetGameObjectIsFalse()
    {
        this.gameObject.SetActive(false);
        this.transform.SetParent(null);
    }
    //public void FronzenAttack() => ItemEventLibrary.Instance.Fronzen();
    public void EventClipEnd()
    {
        amin.SetBool("Idle", true);
        amin.SetBool("Ulti", false);
    }
    public void OnEndPartical()
    {
        if (particla.IsAlive(true))
        {
            this.gameObject.SetActive(false);
        }
    }
    public void OnnEffectEnemyDieEnd()
    {
        if (tweenEffect != null)
        {
            tweenEffect.Kill();
            tweenEffect = null;
        }
        this.gameObject.SetActive(false);
    }
    public void OnDestroyGameObject() => Destroy(this.gameObject);
}
