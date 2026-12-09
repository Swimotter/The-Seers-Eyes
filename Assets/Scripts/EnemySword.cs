using UnityEngine;
using static IShieldInteractable;


[RequireComponent(typeof(Collider), typeof(Rigidbody))]
public class EnemySword : MonoBehaviour, IShieldInteractable
{
  private SwordEnemy owner;
  private Collider swordCollider;

  private bool active;
  private bool hitThisSwing;
  private bool blocked;
  private IAttackable pendingTarget;

  public ShieldInteractionType InteractionType => ShieldInteractionType.Block;

  public float StunDuration => 0f;

  private void Awake()
  {
    owner = GetComponentInParent<SwordEnemy>();
    Init();
  }

  private void FixedUpdate()
  {
    if (pendingTarget == null)
    {
      return;
    }

    IAttackable attackable = pendingTarget;
    pendingTarget = null;
    if (blocked || hitThisSwing)
    {
      return;
    }

    hitThisSwing = true;
    attackable.Attack(owner.Damage);
  }

  private void Init()
  {
    if (swordCollider != null)
    {
      return;
    }

    swordCollider = GetComponent<Collider>();
    swordCollider.isTrigger = true;
    GetComponent<Rigidbody>().isKinematic = true;
  }

  public void SetActive(bool value)
  {
    Init();
    active = value;
    swordCollider.enabled = value;

    if (value)
    {
      hitThisSwing = false;
      pendingTarget = null;
      blocked = false;
    }
  }

  private void OnTriggerEnter(Collider other)
  {
    if (!active || hitThisSwing || pendingTarget != null)
    {
      return;
    }

    // Only hurt the player
    if (other.GetComponentInParent<PlayerController>() == null)
    {
      return;
    }

    IAttackable attackable = other.GetComponentInParent<IAttackable>();
    if (attackable != null)
    {
      // Handle in fixed update; we don't know when this will get called in relation
      pendingTarget = attackable;
    }
  }

  public void OnBlocked()
  {
    if (!active)
    {
      return;
    }

    blocked = true;
    pendingTarget = null;
    owner.OnSwordBlocked();
  }
}
