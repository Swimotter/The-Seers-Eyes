using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;


[RequireComponent(typeof(Rigidbody), typeof(Collider), typeof(NavMeshAgent))]
public class SwordEnemy : MonoBehaviour, IAttackable, ITargetable
{
  private enum State
  {
    Chase,
    Windup,
    Swing,
    Recover,
    Stagger,
  }

  [Header("Stats")]
  [SerializeField]
  private int health = 30;
  [SerializeField]
  private int damage = 1;

  [Header("Movement")]
  [SerializeField]
  private float moveSpeed = 2f;
  [SerializeField]
  private float turnSpeed = 360f;
  [SerializeField]
  private float attackRange = 1.8f;
  [SerializeField]
  private float aggroRange = 12f;
  [SerializeField]
  private float repathInterval = 0.2f;
  [SerializeField]
  private float navSampleRadius = 2f;
  [SerializeField]
  private GameObject target;

  [Header("Attack Timing")]
  [SerializeField]
  private float windupTime = 0.5f;
  [SerializeField]
  private float swingTime = 0.2f;
  [SerializeField]
  private float recoverTime = 0.6f;
  [SerializeField]
  private float staggerTime = 1f;

  [Header("Sword")]
  [SerializeField]
  private Transform swordPivot;
  [SerializeField]
  private EnemySword sword;
  // Pivot pitch
  [SerializeField]
  private float raisedAngle = -70f;
  [SerializeField]
  private float swungAngle = 60f;

  [Header("Visual Feedback")]
  [SerializeField]
  private Renderer bodyRenderer;
  [SerializeField]
  private Color flashColor = Color.white;
  [SerializeField]
  private float flashTime = 0.1f;

  [Header("Events")]
  public UnityEvent onDeath;

  public int Damage => damage;

  private Rigidbody rb;
  private NavMeshAgent agent;
  private State state = State.Chase;
  private float stateTimer;
  private float repathTimer;
  private bool dead;
  private Color baseColor;
  private Vector3 startPosition;
  private Quaternion startRotation;
  private int startHealth;

  private static readonly HashSet<SwordEnemy> registry = new();

  public static void ResetAll()
  {
    foreach (SwordEnemy enemy in new List<SwordEnemy>(registry))
    {
      enemy.ResetToStart();
    }
  }

  public void ResetToStart()
  {
    if (dead)
    {
      return;
    }

    health = startHealth;
    StopAllCoroutines();
    if (bodyRenderer != null)
    {
      bodyRenderer.material.color = baseColor;
    }

    // The agent does not move the transform, so the body is placed directly
    agent.Warp(startPosition);
    agent.ResetPath();
    repathTimer = 0f;
    transform.position = startPosition;
    rb.position = startPosition;
    transform.rotation = startRotation;
    rb.rotation = startRotation;
    rb.linearVelocity = Vector3.zero;
    sword.SetActive(false);
    SetSwordPitch(raisedAngle);
    EnterState(State.Chase);
  }

  public void Attack(int damage)
  {
    if (dead)
    {
      return;
    }

    health -= damage;
    if (health <= 0)
    {
      dead = true;
      onDeath?.Invoke();
      Destroy(gameObject);
      return;
    }

    if (bodyRenderer != null)
    {
      StopAllCoroutines();
      StartCoroutine(Flash());
    }
  }

  public Vector3 AimPoint => transform.position + Vector3.up;
  public bool IsTargetable => true;
  public float Priority => 1;

  private void Awake()
  {
    startPosition = transform.position;
    startRotation = transform.rotation;
    startHealth = health;

    rb = GetComponent<Rigidbody>();
    rb.constraints = RigidbodyConstraints.FreezeRotation;

    agent = GetComponent<NavMeshAgent>();
    agent.updatePosition = false;
    agent.updateRotation = false;
    agent.speed = moveSpeed;
    agent.acceleration = moveSpeed * 8f;

    if (target == null)
    {
      PlayerController player = FindFirstObjectByType<PlayerController>();
      if (player != null)
      {
        target = player.gameObject;
      }
    }

    if (bodyRenderer != null)
    {
      baseColor = bodyRenderer.material.color;
    }

    SetSwordPitch(raisedAngle);
    sword.SetActive(false);
  }

  private void OnEnable()
  {
    registry.Add(this);
    InterfaceTargetableManager.Instance.Register(this);
  }

  private void OnDisable()
  {
    registry.Remove(this);
    InterfaceTargetableManager.Instance.Unregister(this);
  }

  private void FixedUpdate()
  {
    if (target == null)
    {
      return;
    }

    agent.nextPosition = rb.position;

    Vector3 toTarget = TargetPosition() - rb.position;
    toTarget.y = 0f;

    stateTimer += Time.fixedDeltaTime;

    // Enemy FSM
    switch (state)
    {
      case State.Chase:
        UpdateChase(toTarget);
        break;
      case State.Windup:
        // Force player to dodge or block attack
        Face(toTarget);
        SetSwordPitch(Mathf.Lerp(0f, raisedAngle, stateTimer / windupTime));
        if (stateTimer >= windupTime)
        {
          sword.SetActive(true);
          EnterState(State.Swing);
        }
        break;
      case State.Swing:
        SetSwordPitch(Mathf.Lerp(raisedAngle, swungAngle, stateTimer / swingTime));
        if (stateTimer >= swingTime)
        {
          sword.SetActive(false);
          EnterState(State.Recover);
        }
        break;
      case State.Recover:
        SetSwordPitch(Mathf.Lerp(swungAngle, raisedAngle, stateTimer / recoverTime));
        if (stateTimer >= recoverTime)
        {
          EnterState(State.Chase);
        }
        break;
      case State.Stagger:
        if (stateTimer >= staggerTime)
        {
          EnterState(State.Chase);
        }
        break;
    }
  }

  private void UpdateChase(Vector3 toTarget)
  {
    // Idle until the player is close
    if (toTarget.magnitude > aggroRange)
    {
      Halt();
      return;
    }

    repathTimer -= Time.fixedDeltaTime;
    if (repathTimer <= 0f)
    {
      repathTimer = repathInterval;
      // Ensure targetting exact player pos
      if (NavMesh.SamplePosition(TargetPosition(), out NavMeshHit hit, navSampleRadius, NavMesh.AllAreas))
      {
        agent.SetDestination(hit.position);
      }
    }

    // Attack when in range AND there is nothing blocking the attack (path is short)
    bool pathReady = !agent.pathPending && agent.hasPath;
    bool reachable = pathReady && agent.remainingDistance <= attackRange * 1.5f;
    if (toTarget.magnitude <= attackRange && reachable)
    {
      Halt();
      EnterState(State.Windup);
      return;
    }

    Vector3 desired = agent.desiredVelocity;
    desired.y = 0f;
    if (desired.sqrMagnitude < 0.01f)
    {
      Halt();
      return;
    }

    Face(desired);
    Move(desired.normalized);
  }

  private void EnterState(State next)
  {
    state = next;
    stateTimer = 0;
  }

  private Vector3 TargetPosition()
  {
    return target.TryGetComponent(out PlayerController p) ? p.BodyPosition : target.transform.position;
  }

  private void Face(Vector3 dir)
  {
    if (dir.sqrMagnitude < 0.0001f)
    {
      return;
    }

    Quaternion angle = Quaternion.LookRotation(dir.normalized, Vector3.up);
    rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, angle, turnSpeed * Time.fixedDeltaTime));
  }

  private void Move(Vector3 dir)
  {
    Vector3 vel = dir * moveSpeed;
    // Respect gravity
    vel.y = rb.linearVelocity.y;
    rb.linearVelocity = vel;
  }

  private void Halt()
  {
    Vector3 vel = rb.linearVelocity;
    rb.linearVelocity = new Vector3(0, vel.y, 0);
  }

  private void SetSwordPitch(float angle)
  {
    swordPivot.localRotation = Quaternion.Euler(angle, 0f, 0f);
  }

  public void OnSwordBlocked()
  {
    if (state == State.Stagger)
    {
      return;
    }

    sword.SetActive(false);
    Halt();
    SetSwordPitch(raisedAngle);
    EnterState(State.Stagger);
  }

  private IEnumerator Flash()
  {
    bodyRenderer.material.color = flashColor;
    yield return new WaitForSeconds(flashTime);
    bodyRenderer.material.color = baseColor;
  }
}
