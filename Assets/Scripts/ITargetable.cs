using UnityEngine;


public interface ITargetable
{
  Vector3 AimPoint { get; }
  bool IsTargetable { get; }
  float Priority { get; }
}