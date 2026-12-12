using System;
using System.Collections.Generic;
using UnityEngine;


[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class Sword : MonoBehaviour
{
  [Serializable]
  public struct AttackPoint
  {
    public Transform point;
    [Min(0f)]
    public float damageMultiplier;
  }

  [Header("Damage Settings")]
  [SerializeField]
  private int baseDamage;
  [SerializeField]
  private float speedDamageMultiplyer;
  [SerializeField]
  private float minSwingSpeed;
  [SerializeField]
  private float hitCooldown;

  [Header("Attack Points")]
  [SerializeField]
  private AttackPoint[] attackPoints;

  private Rigidbody rb;
  private readonly Dictionary<IAttackable, float> lastHitTimes = new();

  private void Awake()
  {
    rb = GetComponent<Rigidbody>();
  }

  private void OnTriggerEnter(Collider other)
  {
    TryHit(other);
  }

  // A swing that speeds up while already touching an enemy still counts
  private void OnTriggerStay(Collider other)
  {
    TryHit(other);
  }

  private void TryHit(Collider other)
  {
    IAttackable attackable = other.GetComponentInParent<IAttackable>();
    if (attackable == null)
    {
      return;
    }

    // Prevent multiple hits on same enemy in one swing
    if (lastHitTimes.TryGetValue(attackable, out float lastHitTime) && Time.time - lastHitTime < hitCooldown)
    {
      return;
    }

    Vector3 hitPosition = other.ClosestPoint(transform.position);
    (float swingSpeed, float pointMultiplier) = GetSwingData(hitPosition);
    if (swingSpeed < minSwingSpeed)
    {
      return;
    }

    lastHitTimes[attackable] = Time.time;
    float totalDamage = (baseDamage + (swingSpeed * speedDamageMultiplyer)) * pointMultiplier;
    attackable.Attack(Mathf.RoundToInt(totalDamage));
  }

  // NOTE: Assumes hitPosition is on the collider
  private (float speed, float multiplier) GetSwingData(Vector3 hitPosition)
  {
    // Use the closest attack point, if any
    if (attackPoints?.Length > 0)
    {
      // Slow, but likely fine for only 3-5 attack points
      AttackPoint closestPoint = attackPoints[0];
      float shortestSqrDist = (attackPoints[0].point.position - hitPosition).sqrMagnitude;

      for (int i = 1; i < attackPoints.Length; i++)
      {
        float sqrDist = (attackPoints[i].point.position - hitPosition).sqrMagnitude;
        if (sqrDist < shortestSqrDist)
        {
          shortestSqrDist = sqrDist;
          closestPoint = attackPoints[i];
        }
      }

      return (rb.GetPointVelocity(closestPoint.point.position).magnitude, closestPoint.damageMultiplier);
    }

    // Fallback to the exact impact position on the collider
    return (rb.GetPointVelocity(hitPosition).magnitude, 0.8f);
  }
}
