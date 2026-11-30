using UnityEngine;
using static IShieldInteractable;


[RequireComponent(typeof(Rigidbody))]
public class BasicProjectile : MonoBehaviour, IShieldInteractable
{
  [Header("Shield Interaction Settings")]
  [SerializeField] private ShieldInteractionType interactionType;
  [SerializeField] private float stunDuration;

  public IShieldInteractable.ShieldInteractionType InteractionType => interactionType;
  public float StunDuration => stunDuration;

  private Rigidbody rb;
  private GameObject owner;

  private void Awake()
  {
    rb = GetComponent<Rigidbody>();
    Initialize(null, Vector3.forward * 2);
  }

  public void Initialize(GameObject projectileOwner, Vector3 velocity)
  {
    owner = projectileOwner;
    rb.linearVelocity = velocity;
    if (velocity != Vector3.zero)
    {
      transform.forward = velocity.normalized;
    }
  }

  public void OnReflected(Vector3 newDirection, GameObject newOwner)
  {
    owner = newOwner;
    float currentSpeed = rb.linearVelocity.magnitude;

    rb.linearVelocity = newDirection.normalized * currentSpeed;
    transform.forward = newDirection.normalized;
  }

  public void OnBlocked()
  {
    // TODO: add VFX/SFX
    Destroy(gameObject);
  }
}
