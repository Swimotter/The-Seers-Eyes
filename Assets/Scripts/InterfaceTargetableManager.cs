using System.Collections.Generic;
using UnityEngine;


public class InterfaceTargetableManager : MonoBehaviour
{
  public static InterfaceTargetableManager Instance { get; private set; }

  public IReadOnlyList<ITargetable> Targets => entries;

  private readonly List<ITargetable> entries = new();

  public void Register(ITargetable target)
  {
    if (target == null)
    {
      return;
    }

    // Should be fine for the number of entries we have
    for (int i = 0; i < entries.Count; i++)
    {
      if (entries[i] == target)
      {
        return;
      }

    }

    entries.Add(target);
  }

  public void Unregister(ITargetable target)
  {
    // Should be fine for the number of entries we have
    for (int i = entries.Count - 1; i >= 0; i--)
    {
      if (entries[i] == target)
      {
        entries.RemoveAt(i);
        return;
      }
    }
  }

  private void Awake()
  {
    if (Instance != null)
    {
      Destroy(gameObject);
      return;
    }
    Instance = this;
  }
}