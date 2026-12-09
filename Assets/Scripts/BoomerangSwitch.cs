using UnityEngine;
using UnityEngine.Events;


[RequireComponent(typeof(Collider))]
public class BoomerangSwitch : MonoBehaviour, IAttackable, ITargetable
{
  [Header("Events")]
  public UnityEvent onHit;

  private bool hit;

  private void OnEnable()
  {
    InterfaceTargetableManager.Instance.Register(this);
  }

  private void OnDisable()
  {
    InterfaceTargetableManager.Instance.Unregister(this);
  }

  public void Attack(int damage)
  {
    if (hit)
    {
      return;
    }

    hit = true;
    onHit?.Invoke();
  }

  public Vector3 AimPoint => transform.position;

  public bool IsTargetable => !hit;

  // Above enemies so the aim assist prefers it
  public float Priority => 2;
}
