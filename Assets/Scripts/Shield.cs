using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static IShieldInteractable;


[RequireComponent(typeof(Collider))]
public class Shield : MonoBehaviour
{
  [SerializeField]
  private float objectCooldown;

  public GameObject Owner { get; private set; }

  private bool isStunned;

  private Coroutine stunCoroutine;

  private readonly Dictionary<IShieldInteractable, float> lastReflectTimes = new();

  private void OnTriggerEnter(Collider other)
  {
    if (isStunned)
    {
      return;
    }

    if (other.TryGetComponent<IShieldInteractable>(out var shieldInteractable))
    {
      switch (shieldInteractable.InteractionType)
      {
        case ShieldInteractionType.Reflect:
          // Prevent double trigger
          if (lastReflectTimes.TryGetValue(shieldInteractable, out float lastTime) && Time.time - lastTime < objectCooldown)
          {
            return;
          }

          lastReflectTimes[shieldInteractable] = Time.time;
          shieldInteractable.OnReflected(-other.transform.forward, Owner);
          break;

        case ShieldInteractionType.Block:
          shieldInteractable.OnBlocked();
          break;

        case ShieldInteractionType.StunShield:
          shieldInteractable.OnBlocked();
          Stun(shieldInteractable.StunDuration);
          break;
      }
    }
  }

  private void Stun(float duration)
  {
    if (stunCoroutine != null)
    {
      StopCoroutine(stunCoroutine);
    }
    stunCoroutine = StartCoroutine(StunRoutine(duration));
  }

  private IEnumerator StunRoutine(float duration)
  {
    isStunned = true;

    lastReflectTimes.Clear();

    yield return new WaitForSeconds(duration);

    isStunned = false;
  }
}
