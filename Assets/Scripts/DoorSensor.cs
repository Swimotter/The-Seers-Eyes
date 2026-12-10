using UnityEngine;
using UnityEngine.Events;


[RequireComponent(typeof(Collider))]
public class DoorSensor : MonoBehaviour
{
  [SerializeField]
  private Door door;

  [Header("Events")]
  public UnityEvent onPlayerPassed;

  private int enterSide;

  private int SideOf(Vector3 position)
  {
    Vector3 scale = door.transform.lossyScale;
    Vector3 normal = door.transform.right;
    float smallest = scale.x;
    if (scale.y < smallest)
    {
      normal = door.transform.up;
      smallest = scale.y;
    }

    if (scale.z < smallest)
    {
      normal = door.transform.forward;
    }

    float dot = Vector3.Dot(position - door.transform.position, normal);
    return dot >= 0f ? 1 : -1;
  }

  private void OnTriggerEnter(Collider other)
  {
    if (door == null || other.GetComponentInParent<PlayerController>() == null)
    {
      return;
    }

    enterSide = SideOf(other.transform.position);
    door.OpenForPlayer();
  }

  private void OnTriggerExit(Collider other)
  {
    if (other.GetComponentInParent<PlayerController>() == null)
    {
      return;
    }

    if (door == null)
    {
      return;
    }

    door.Close();
    int exitSide = SideOf(other.transform.position);
    bool crossed = enterSide != 0 && exitSide != enterSide;
    enterSide = 0;
    if (!crossed)
    {
      return;
    }

    SwordEnemy.ResetAll();
    onPlayerPassed?.Invoke();
  }
}
