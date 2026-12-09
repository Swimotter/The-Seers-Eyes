using UnityEngine;


[RequireComponent(typeof(Collider))]
public class Dummy : MonoBehaviour, IAttackable, ITargetable
{
  [SerializeField]
  private bool invulnerable = true;
  [SerializeField]
  private int health = 10;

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
    // TODO: Play damage animation
    if (invulnerable)
    {
      return;
    }

    health -= damage;
    if (health <= 0)
    {
      Destroy(this);
    }
  }

  public Vector3 AimPoint => transform.position;

  public bool IsTargetable => true;

  public float Priority => 1;
}
