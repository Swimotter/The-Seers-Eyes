using UnityEngine;
using UnityEngine.Events;


public class PlateLock : MonoBehaviour
{
  [SerializeField]
  private PressurePlate[] plates;
  // Stay solved so a watcher walking off can't close a door on the player
  [SerializeField]
  private bool latch = true;

  [Header("Events")]
  public UnityEvent onSolved;
  public UnityEvent onUnsolved;

  private bool solved;

  public bool IsSolved => solved;

  private void OnEnable()
  {
    foreach (PressurePlate plate in plates)
    {
      if (plate == null)
      {
        continue;
      }

      plate.onPressed.AddListener(Evaluate);
      plate.onReleased.AddListener(Evaluate);
    }
  }

  private void OnDisable()
  {
    foreach (PressurePlate plate in plates)
    {
      if (plate == null)
      {
        continue;
      }

      plate.onPressed.RemoveListener(Evaluate);
      plate.onReleased.RemoveListener(Evaluate);
    }
  }

  private void Evaluate()
  {
    if (solved && latch)
    {
      return;
    }

    // An empty plate list never solves
    bool allPressed = plates.Length > 0;
    foreach (PressurePlate plate in plates)
    {
      if (plate == null || !plate.IsPressed)
      {
        allPressed = false;
        break;
      }
    }

    if (allPressed && !solved)
    {
      solved = true;
      onSolved?.Invoke();
    }
    else if (!allPressed && solved)
    {
      solved = false;
      onUnsolved?.Invoke();
    }
  }
}
