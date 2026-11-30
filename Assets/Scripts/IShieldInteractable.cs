using UnityEngine;


public interface IShieldInteractable
{
  public enum ShieldInteractionType
  {
    Block,
    Reflect,
    StunShield
  }

  ShieldInteractionType InteractionType { get; }
  float StunDuration { get; }

  void OnReflected(Vector3 newDirection, GameObject newOwner) { }
  void OnBlocked() { }
}
