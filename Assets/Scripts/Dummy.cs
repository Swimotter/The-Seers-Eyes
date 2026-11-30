using UnityEngine;


[RequireComponent(typeof(Collider))]
public class Dummy : MonoBehaviour, IAttackable
{
  [SerializeField]
  private bool invulnerable = true;
  [SerializeField]
  private int health = 10;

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
}
