using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;


[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class Boomerang : MonoBehaviour
{
  enum State { Held, Outbound, Returning, Dropped }

  [SerializeField]
  private int damage = 2;
  // Every hit does at least this much, so enemies with 30 health die in two throws
  [SerializeField]
  private int minHitDamage = 15;

  [Header("Throw")]
  [SerializeField]
  float minThrowSpeed = 2.5f;
  [SerializeField]
  float speedMultiplier = 1.5f;
  [SerializeField]
  float maxThrowSpeed = 25f;
  [SerializeField]
  float minFlightSpeed = 8f;
  [SerializeField]
  float maxFlightSpeed = 16f;
  [SerializeField]
  int velocitySamples = 5;

  [Header("Loop")]
  [SerializeField]
  float loopRadiusMin = 2.5f;
  [SerializeField]
  float loopRadiusMax = 4.5f;
  [SerializeField, Range(0f, 45f)]
  float bankAngle = 20f;
  [SerializeField, Range(0.3f, 1f)]
  float apexSpeedFactor = 0.6f;
  [SerializeField]
  float returnBeginAngle = 120f;
  [SerializeField]
  float maxFlightTime = 8f;
  [SerializeField]
  float hitRadius = 0.15f;
  [SerializeField]
  LayerMask hitMask = ~0;

  [Header("Return Pull")]
  [SerializeField, Range(0f, 1f)]
  float pullStart = 0.6f;
  [SerializeField, Range(0f, 1f)]
  float pullEnd = 0.9f;
  [SerializeField]
  float pullTurnRate = 200f;
  [SerializeField]
  float catchSlowDistance = 2f;
  [SerializeField]
  float catchSpeed = 4f;

  [Header("Aim Assist")]
  [SerializeField]
  float assistAngle = 25f;
  [SerializeField]
  float assistRange = 20f;
  [SerializeField]
  LayerMask lineOfSightMask = ~0;
  [SerializeField]
  float homingRange = 4f;
  [SerializeField]
  float homingTurnRate = 180f;

  [Header("Catch")]
  [SerializeField]
  float catchRadius = 0.35f;
  [SerializeField]
  bool autoCatch = true;

  [Header("Visuals")]
  [SerializeField]
  Transform spinVisual;
  [SerializeField]
  Vector3 spinAxis = Vector3.up;
  [SerializeField]
  float spinSpeed = 1440f;

  [Header("Debug")]
  [SerializeField]
  bool debugPath;

  private const float TwoPi = Mathf.PI * 2f;

  private Rigidbody rb;
  private XRGrabInteractable grab;
  private State state = State.Dropped;

  private IXRSelectInteractor thrower;
  private ITargetable target;
  private Vector3 flightVelocity;
  private Vector3 launchPos;
  private float flightTime;

  // Per-throw loop state
  // Normal direction to flight plane
  private Vector3 loopNormal;
  // Curve left vs right
  private float curveSign;
  private float loopRadius;
  // Launch speed, as slowed by hits
  private float flightSpeed;
  // Radians of current loop travelled
  private float phase;

  readonly List<(Vector3 pos, float time)> samples = new();
  readonly HashSet<IAttackable> hitThisThrow = new();
  readonly RaycastHit[] castHits = new RaycastHit[8];
  readonly Collider[] overlapHits = new Collider[8];

  void Awake()
  {
    rb = GetComponent<Rigidbody>();
    grab = GetComponent<XRGrabInteractable>();
    // We handle throws ourselves
    grab.throwOnDetach = false;
  }

  void OnEnable()
  {
    grab.selectEntered.AddListener(OnGrabbed);
    grab.selectExited.AddListener(OnReleased);
  }

  void OnDisable()
  {
    grab.selectEntered.RemoveListener(OnGrabbed);
    grab.selectExited.RemoveListener(OnReleased);
  }

  void OnGrabbed(SelectEnterEventArgs args)
  {
    state = State.Held;
    target = null;
    samples.Clear();
  }

  void OnReleased(SelectExitEventArgs args)
  {
    if (args.isCanceled)
    {
      Drop(Vector3.zero);
      return;
    }

    thrower = args.interactorObject;
    Vector3 vel = EstimateReleaseVelocity() * speedMultiplier;
    float throwSpeed = vel.magnitude;

    if (throwSpeed < minThrowSpeed)
    {
      Drop(vel);
      return;
    }

    float speed = Mathf.InverseLerp(minThrowSpeed, maxThrowSpeed, throwSpeed);
    flightSpeed = Mathf.Lerp(minFlightSpeed, maxFlightSpeed, speed);
    loopRadius = Mathf.Lerp(loopRadiusMin, loopRadiusMax, speed);
    // Curve depending on which hand threw it
    curveSign = thrower.handedness == InteractorHandedness.Left ? 1 : -1;

    Vector3 dir = vel / throwSpeed;
    Vector3 heading = dir;

    target = FindBestTarget(transform.position, dir);
    if (target != null)
    {
      Vector3 chord = target.AimPoint - transform.position;
      float neededRadius = chord.magnitude * 0.5f * 1.05f;
      if (neededRadius <= loopRadiusMax * 1.25f)
      {
        loopRadius = Mathf.Max(loopRadius, neededRadius);
        heading = SolveAimDirection(dir, chord, loopRadius);
      }
    }

    BuildLoopNormal(heading);
    flightVelocity = heading * flightSpeed;
    launchPos = transform.position;
    flightTime = 0;
    phase = 0;
    hitThisThrow.Clear();

    rb.isKinematic = true;
    rb.interpolation = RigidbodyInterpolation.Interpolate;
    state = State.Outbound;
  }

  void Update()
  {
    // Sample velocity
    if (state == State.Held)
    {
      samples.Add((transform.position, Time.time));
      if (samples.Count > velocitySamples)
      {
        samples.RemoveAt(0);
      }
    }

    if (spinVisual && (state == State.Outbound || state == State.Returning))
    {
      spinVisual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
    }
  }

  Vector3 EstimateReleaseVelocity()
  {
    if (samples.Count < 2)
    {
      return Vector3.zero;
    }

    (Vector3 firstPos, float firstTime) = samples[0];
    (Vector3 lastPos, float lastTime) = samples[^1];
    float dt = lastTime - firstTime;
    return dt > 0f ? (lastPos - firstPos) / dt : Vector3.zero;
  }

  // Up minus the component along dir
  static Vector3 UpPerpendicular(Vector3 dir)
  {
    Vector3 perp = Vector3.up - dir * Vector3.Dot(Vector3.up, dir);
    if (perp.sqrMagnitude < 1e-4f)
    {
      perp = Vector3.forward - dir * Vector3.Dot(Vector3.forward, dir);
    }
    if (perp.sqrMagnitude < 1e-4f)
    {
      perp = Vector3.right - dir * Vector3.Dot(Vector3.right, dir);
    }
    return perp.normalized;
  }

  // Normal of the flight plane for a given direction with a bank
  Vector3 ComputeLoopNormal(Vector3 dir)
  {
    Vector3 upPerp = UpPerpendicular(dir);
    Vector3 side = Vector3.Cross(upPerp, dir) * curveSign;
    float bank = bankAngle * Mathf.Deg2Rad;
    Vector3 center = (side * Mathf.Cos(bank) + upPerp * Mathf.Sin(bank)).normalized;
    return Vector3.Cross(dir, center).normalized;
  }

  void BuildLoopNormal(Vector3 heading)
  {
    loopNormal = ComputeLoopNormal(heading);
  }

  // Solves for a launch heading given a throw direction, chord, and radius
  Vector3 SolveAimDirection(Vector3 throwDir, Vector3 chord, float radius)
  {
    float length = chord.magnitude;
    Vector3 u = chord / length;
    float halfAngle = Mathf.Asin(Mathf.Min(length / (2f * radius), 1)) * Mathf.Rad2Deg;

    Vector3 dir = throwDir;
    // Run a few iterations to find the direction
    for (int i = 0; i < 3; i++)
    {
      Vector3 normal = ComputeLoopNormal(dir);
      Vector3 inPlane = Vector3.ProjectOnPlane(u, normal);
      if (inPlane.sqrMagnitude < 1e-6f)
      {
        break;
      }
      dir = Quaternion.AngleAxis(-halfAngle, normal) * inPlane.normalized;
    }
    return dir;
  }

  void FixedUpdate()
  {
    // Flight
    if (state != State.Outbound && state != State.Returning)
    {
      return;
    }

    float dt = Time.fixedDeltaTime;
    flightTime += dt;
    if (flightTime > maxFlightTime)
    {
      Drop(flightVelocity * 0.3f);
      return;
    }

    Steer(dt);

    if (state == State.Outbound || state == State.Returning)
    {
      Move(dt);
    }
  }

  void Steer(float dt)
  {
    Vector3 home = ReturnPoint();
    Vector3 toHome = home - rb.position;
    float dist = toHome.magnitude;

    if (state == State.Returning && dist <= catchRadius)
    {
      if (TryCatch())
      {
        return;
      }

      // Leave at hand for a while
      flightVelocity = Vector3.zero;
      rb.MovePosition(home);
      return;
    }

    // Stop hovering at hand
    if (flightVelocity.sqrMagnitude < 1e-4f)
    {
      flightVelocity = (dist > 1e-4f ? toHome / dist : transform.forward) * catchSpeed;
    }

    float loopFraction = Mathf.Clamp01(phase / TwoPi);

    // Slow down at the far point, then ease off around hand
    float speed = flightSpeed * Mathf.Lerp(1, apexSpeedFactor, Mathf.Sin(loopFraction * Mathf.PI));
    bool closeIn = state == State.Returning && dist < catchSlowDistance;
    if (closeIn)
    {
      speed = Mathf.Lerp(Mathf.Min(catchSpeed, speed), speed, dist / catchSlowDistance);
      // Try to not overshoot
      speed = Mathf.Min(speed, dist / dt);
    }

    // Solve for turning speed given a constant radius and changing speed
    float omega = speed / loopRadius;
    phase += omega * dt;

    Vector3 heading = flightVelocity.normalized;

    // Fade out loop as hand pull comes in
    float pull = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pullStart, pullEnd, loopFraction));
    heading = Quaternion.AngleAxis(omega * dt * Mathf.Rad2Deg * (1f - pull), loopNormal) * heading;

    // Prevent orbitting hand
    if (closeIn)
    {
      heading = toHome / dist;
    }
    else if (pull > 0 && dist > 1e-4f)
    {
      heading = Vector3.RotateTowards(heading, toHome / dist, pullTurnRate * Mathf.Deg2Rad * pull * dt, 0);
    }

    // Correct small errors on the final approach
    if (target != null && IsAlive(target) && loopFraction < pullStart)
    {
      Vector3 toTarget = target.AimPoint - rb.position;
      float targetDist = toTarget.magnitude;
      if (targetDist < homingRange && targetDist > 1e-4f && Vector3.Dot(heading, toTarget) > 0f)
      {
        heading = Vector3.RotateTowards(heading, toTarget / targetDist, homingTurnRate * Mathf.Deg2Rad * dt, 0f);
      }
    }

    flightVelocity = heading * speed;

    if (state == State.Outbound && phase >= returnBeginAngle * Mathf.Deg2Rad)
    {
      StartReturn();
    }
  }


  void Move(float dt)
  {
    if (flightVelocity.sqrMagnitude > 1e-4f)
    {
      rb.MoveRotation(Quaternion.LookRotation(flightVelocity, loopNormal));
    }

    HitOverlapping();

    Vector3 step = flightVelocity * dt;
    float dist = step.magnitude;
    if (dist <= 0f)
    {
      return;
    }

    Vector3 dir = step / dist;
    int count = Physics.SphereCastNonAlloc(rb.position, hitRadius, dir, castHits, dist, hitMask, QueryTriggerInteraction.Ignore);

    int nearest = -1;
    for (int i = 0; i < count; i++)
    {
      var h = castHits[i];
      // Overlapping
      if (h.distance <= 0f)
      {
        continue;
      }
      // Self collision
      if (h.collider.attachedRigidbody == rb)
      {
        continue;
      }
      var attackable = h.collider.GetComponentInParent<IAttackable>();
      // Pass through
      if (attackable != null && hitThisThrow.Contains(attackable))
      {
        continue;
      }

      if (nearest < 0 || h.distance < castHits[nearest].distance)
      {
        nearest = i;
      }
    }

    if (nearest < 0)
    {
      if (debugPath)
      {
        Debug.DrawLine(rb.position, rb.position + step, Color.cyan, 4f);
      }
      rb.MovePosition(rb.position + step);
      return;
    }

    RaycastHit hit = castHits[nearest];
    if (debugPath)
    {
      Debug.DrawLine(rb.position, rb.position + dir * hit.distance, Color.red, 4f);
    }
    rb.MovePosition(rb.position + dir * hit.distance);
    HandleHit(hit);
  }

  void HitAttackable(IAttackable attackable)
  {
    hitThisThrow.Add(attackable);
    attackable.Attack(Mathf.Max(minHitDamage, Mathf.RoundToInt(damage * flightVelocity.magnitude / maxFlightSpeed * 2f)));
    if (state == State.Outbound)
    {
      StartReturn();
    }
  }

  // A cast that starts inside a collider reports no hit, so targets already touching the boomerang are checked here
  void HitOverlapping()
  {
    int count = Physics.OverlapSphereNonAlloc(rb.position, hitRadius, overlapHits, hitMask, QueryTriggerInteraction.Ignore);
    for (int i = 0; i < count; i++)
    {
      if (overlapHits[i].attachedRigidbody == rb)
      {
        continue;
      }
      var attackable = overlapHits[i].GetComponentInParent<IAttackable>();
      if (attackable != null && !(attackable is PlayerController) && !hitThisThrow.Contains(attackable))
      {
        HitAttackable(attackable);
      }
    }
  }

  void HandleHit(RaycastHit hit)
  {
    var attackable = hit.collider.GetComponentInParent<IAttackable>();

    if (attackable != null)
    {
      HitAttackable(attackable);
      // Keep curving through new targets
      return;
    }

    // Environment
    if (state == State.Outbound)
    {
      Vector3 reflected = Vector3.Reflect(flightVelocity, hit.normal).normalized;
      flightSpeed *= 0.6f;
      flightVelocity = reflected * flightSpeed;
      BuildLoopNormal(reflected);
      // Ensure curve heads home instead of continuing looping
      phase = Mathf.Max(phase, pullStart * TwoPi);
      StartReturn();
    }
    else
    {
      Drop(Vector3.Reflect(flightVelocity, hit.normal) * 0.3f);
    }
  }

  void StartReturn()
  {
    state = State.Returning;
  }

  Vector3 ReturnPoint()
  {
    if (thrower is Object o && o != null)
    {
      return thrower.GetAttachTransform(grab).position;
    }
    return launchPos;
  }

  bool TryCatch()
  {
    if (!autoCatch)
    {
      return false;
    }
    if (!(thrower is Object o && o != null))
    {
      return false;
    }
    if (!thrower.isSelectActive || thrower.hasSelection)
    {
      return false;
    }
    if (grab.interactionManager == null)
    {
      return false;
    }

    grab.interactionManager.SelectEnter(thrower, grab);
    return true;
  }

  void Drop(Vector3 velocity)
  {
    state = State.Dropped;
    target = null;
    rb.isKinematic = false;
    rb.linearVelocity = velocity;
  }

  ITargetable FindBestTarget(Vector3 origin, Vector3 throwDir)
  {
    ITargetable best = null;
    float bestScore = float.MinValue;

    foreach (ITargetable t in InterfaceTargetableManager.Instance.Targets)
    {
      if (!IsAlive(t))
      {
        continue;
      }

      Vector3 to = t.AimPoint - origin;
      float dist = to.magnitude;
      if (dist > assistRange)
      {
        continue;
      }

      float angle = Vector3.Angle(throwDir, to);
      if (angle > assistAngle)
      {
        continue;
      }

      // Check if something is blocking
      if (Physics.Linecast(origin, t.AimPoint, out var los, lineOfSightMask, QueryTriggerInteraction.Ignore) &&
          los.collider.GetComponentInParent<ITargetable>() != t)
      {
        continue;
      }

      float score = (1f - angle / assistAngle) * 2f + (1f - dist / assistRange) + t.Priority;

      if (score > bestScore)
      {
        bestScore = score;
        best = t;
      }
    }

    return best;
  }

  // Fix Unity fake null for destroyed objects
  static bool IsAlive(ITargetable t)
  {
    return t != null && !(t is Object o && o == null) && t.IsTargetable;
  }
}