using UnityEngine;
using UnityEngine.Events;


[RequireComponent(typeof(Collider))]
public class DoorSensor : MonoBehaviour
{
  [SerializeField]
  private Door door;

  [Header("Events")]
  public UnityEvent onPlayerPassed;

  private void OnTriggerEnter(Collider other)
  {
    if (door == null || other.GetComponentInParent<PlayerController>() == null)
    {
      return;
    }

    door.OpenForPlayer();
  }

  private void OnTriggerExit(Collider other)
  {
    if (other.GetComponentInParent<PlayerController>() == null)
    {
      return;
    }

    if (door != null)
    {
      door.Close();
    }

    SwordEnemy.ResetAll();
    onPlayerPassed?.Invoke();
  }
}
