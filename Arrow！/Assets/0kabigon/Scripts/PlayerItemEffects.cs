
using System.Collections;
using UnityEngine;

public class PlayerItemEffects : MonoBehaviour
{
    private Yoshida.TestScene.Yoshida_PlayerMove playerMove;

    private Vector3 originalScale;

    public bool IsInvincible { get; private set; }

    private Coroutine speedCoroutine;
    private Coroutine sizeCoroutine;
    private Coroutine invincibleCoroutine;

    private void Awake()
    {
        playerMove = GetComponent<
            Yoshida.TestScene.Yoshida_PlayerMove>();

        originalScale = transform.localScale;
    }

    public void ApplyItem(ItemData data)
    {
        switch (data.EffectType)
        {
            //case InstantEffectType.Speed:
            //    if (speedCoroutine != null)
            //        StopCoroutine(speedCoroutine);

                //speedCoroutine = StartCoroutine(
                //    SpeedEffect(data.Power, data.Duration));
                //break;

            case InstantEffectType.BodySize:
                if (sizeCoroutine != null)
                    StopCoroutine(sizeCoroutine);

                sizeCoroutine = StartCoroutine(
                    SizeEffect(data.Power, data.Duration));
                break;

            case InstantEffectType.Invincible:
                if (invincibleCoroutine != null)
                    StopCoroutine(invincibleCoroutine);

                invincibleCoroutine = StartCoroutine(
                    InvincibleEffect(data.Duration));
                break;
        }
    }

    //private IEnumerator SpeedEffect(float power, float duration)
    //{
    //    playerMove.SetSpeedMultiplier(power);

    //    yield return new WaitForSeconds(duration);

    //    playerMove.SetSpeedMultiplier(1f);
    //    speedCoroutine = null;

    //}

    private IEnumerator SizeEffect(float power, float duration)
    {
        transform.localScale = originalScale * power;

        yield return new WaitForSeconds(duration);

        transform.localScale = originalScale;
        sizeCoroutine = null;
    }

    private IEnumerator InvincibleEffect(float duration)
    {
        IsInvincible = true;

        yield return new WaitForSeconds(duration);

        IsInvincible = false;
        invincibleCoroutine = null;
    }
}
