using UnityEngine;


[RequireComponent(typeof(Renderer), typeof(Rigidbody))]
public class WatcherStatue : MonoBehaviour, IViewTrackable
{
  [SerializeField]
  private float maxViewDistance = 20;

  [Header("Movement Settings")]
  [SerializeField]
  private float moveSpeed;
  [SerializeField]
  private GameObject target;

  private Renderer _renderer;
  private Rigidbody rb;

  private bool inView = true;

  public Bounds ViewBounds => _renderer.bounds;
  public float MaxViewDistance => maxViewDistance;

  private void Awake()
  {
    _renderer = GetComponent<Renderer>();
    rb = GetComponent<Rigidbody>();
  }

  private void OnEnable()
  {
    InterfaceVisibilityManager.Instance.Register(this);
  }

  private void OnDisable()
  {
    InterfaceVisibilityManager.Instance.Unregister(this);
  }

  private void FixedUpdate()
  {
    if (inView)
    {
      return;
    }

    Vector3 targetPos;
    if (target.TryGetComponent(out PlayerController p))
    {
      targetPos = p.BodyPosition;
    }
    else
    {
      targetPos = target.transform.position;
    }

    Vector3 dir = targetPos - rb.position;
    // Only move on the XZ plane
    dir.y = 0;
    Vector3 vel = dir.normalized * moveSpeed;
    // Don't touch gravity
    vel.y = rb.linearVelocity.y;
    rb.linearVelocity = vel;
  }

  public void OnEnterView()
  {
    inView = true;
    rb.constraints = RigidbodyConstraints.FreezeAll;
    rb.linearVelocity = Vector3.zero;
  }

  public void OnExitView()
  {
    inView = false;
    rb.constraints = RigidbodyConstraints.FreezeRotation;
  }
}
