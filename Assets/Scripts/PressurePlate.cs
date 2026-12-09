using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;


[RequireComponent(typeof(Collider))]
public class PressurePlate : MonoBehaviour
{
  [Header("Events")]
  public UnityEvent onPressed;
  public UnityEvent onReleased;

  private readonly HashSet<WatcherStatue> occupants = new();

  public bool IsPressed => occupants.Count > 0;

  private void OnTriggerEnter(Collider other)
  {
    // Only watchers press it, the player does nothing
    WatcherStatue watcher = other.GetComponentInParent<WatcherStatue>();
    if (watcher == null)
    {
      return;
    }

    if (occupants.Add(watcher) && occupants.Count == 1)
    {
      onPressed?.Invoke();
    }
  }

  private void OnTriggerExit(Collider other)
  {
    WatcherStatue watcher = other.GetComponentInParent<WatcherStatue>();
    if (watcher == null)
    {
      return;
    }

    if (occupants.Remove(watcher) && occupants.Count == 0)
    {
      onReleased?.Invoke();
    }
  }
}
