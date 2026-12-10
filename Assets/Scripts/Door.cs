using UnityEngine;
using UnityEngine.Events;


public class Door : MonoBehaviour
{
  // Local space
  [SerializeField]
  private Vector3 openOffset = new(2.5f, 0f, 0f);
  // Slow, for VR comfort
  [SerializeField]
  private float slideTime = 1.5f;
  [SerializeField]
  private bool startOpen;
  [SerializeField]
  private bool startLocked;

  [Header("Events")]
  public UnityEvent onOpened;
  public UnityEvent onClosed;

  private Vector3 closedPosition;
  private Vector3 openPosition;
  private bool isOpen;
  private bool locked;
  private bool arrivalReported = true;

  public bool IsOpen => isOpen;
  public bool IsLocked => locked;

  public void Lock()
  {
    locked = true;
    Close();
  }

  public void OpenForPlayer()
  {
    if (locked)
    {
      return;
    }

    Open();
  }

  public void Open()
  {
    locked = false;
    if (isOpen)
    {
      return;
    }

    isOpen = true;
    arrivalReported = false;
  }

  public void Close()
  {
    if (!isOpen)
    {
      return;
    }

    isOpen = false;
    arrivalReported = false;
  }

  private void Awake()
  {
    closedPosition = transform.localPosition;
    openPosition = closedPosition + openOffset;
    isOpen = startOpen;
    locked = startLocked;
    transform.localPosition = isOpen ? openPosition : closedPosition;
  }

  private void Update()
  {
    if (arrivalReported)
    {
      return;
    }

    Vector3 goal = isOpen ? openPosition : closedPosition;
    float speed = openOffset.magnitude / slideTime;
    transform.localPosition = Vector3.MoveTowards(transform.localPosition, goal, speed * Time.deltaTime);
    if (transform.localPosition != goal)
    {
      return;
    }

    arrivalReported = true;
    if (isOpen)
    {
      onOpened?.Invoke();
    }
    else
    {
      onClosed?.Invoke();
    }
  }
}
