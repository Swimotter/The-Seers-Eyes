using UnityEngine;
using UnityEngine.Events;


[RequireComponent(typeof(Collider))]
public class RoomEncounter : MonoBehaviour
{
  [SerializeField]
  private SwordEnemy[] enemies;

  [Header("Events")]
  public UnityEvent onStarted;
  public UnityEvent onCleared;
  public UnityEvent onAborted;

  private int remaining;
  private bool started;
  private bool cleared;

  public bool IsCleared => cleared;

  private void Awake()
  {
    foreach (SwordEnemy enemy in enemies)
    {
      if (enemy != null)
      {
        remaining++;
      }
    }
  }

  private void OnEnable()
  {
    foreach (SwordEnemy enemy in enemies)
    {
      if (enemy != null)
      {
        enemy.onDeath.AddListener(OnEnemyDied);
      }
    }
  }

  private void OnDisable()
  {
    foreach (SwordEnemy enemy in enemies)
    {
      if (enemy != null)
      {
        enemy.onDeath.RemoveListener(OnEnemyDied);
      }
    }
  }

  private void OnTriggerEnter(Collider other)
  {
    if (started || other.GetComponentInParent<PlayerController>() == null)
    {
      return;
    }

    // Cleared from outside: nothing to seal or clear
    if (cleared)
    {
      started = true;
      return;
    }

    started = true;
    // Sealing hook
    onStarted?.Invoke();

    // An empty room would otherwise seal forever
    if (remaining == 0)
    {
      cleared = true;
      onCleared?.Invoke();
    }
  }

  private void OnEnemyDied()
  {
    remaining--;
    if (remaining > 0)
    {
      return;
    }

    cleared = true;
    onCleared?.Invoke();
  }

  public void ResetIfActive()
  {
    if (!started || cleared)
    {
      return;
    }

    started = false;
    onAborted?.Invoke();
  }
}