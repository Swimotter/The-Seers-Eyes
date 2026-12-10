using UnityEngine;


[RequireComponent(typeof(Collider))]
public class SpawnPoint : MonoBehaviour
{
  public static SpawnPoint Current { get; private set; }

  public Vector3 Position => transform.position;
  public Quaternion Rotation => transform.rotation;

  private void OnTriggerEnter(Collider other)
  {
    if (other.GetComponentInParent<PlayerController>() != null)
    {
      Current = this;
    }
  }

  private void OnDestroy()
  {
    if (Current == this)
    {
      Current = null;
    }
  }
}
