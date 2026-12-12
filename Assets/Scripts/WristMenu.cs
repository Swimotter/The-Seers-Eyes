using Unity.XR.CoreUtils;
using UnityEngine;


namespace Swimotter.Seer.Global
{
  [RequireComponent(typeof(SettingsMenuController))]
  public class WristMenu : MonoBehaviour
  {
    [Header("Wrist")]
    [SerializeField]
    private Transform leftController;
    [SerializeField]
    private Vector3 palmLocalNormal = Vector3.right;
    [SerializeField]
    private Vector3 localOffset = new Vector3(0f, 0.15f, 0.05f);

    [Header("Visibility")]
    [SerializeField, Range(0f, 1f)]
    private float showThreshold = 0.6f;
    [SerializeField, Range(0f, 1f)]
    private float hideThreshold = 0.4f;
    [SerializeField]
    private float showBelowHeadDistance = 0.4f;
    [SerializeField]
    private float hideBelowHeadDistance = 0.5f;

    private SettingsMenuController menu;
    private Transform head;
    private bool visible;

    private void Awake()
    {
      menu = GetComponent<SettingsMenuController>();
      if (leftController == null)
      {
        leftController = transform.parent;
      }
    }

    private void Start()
    {
      XROrigin xrOrigin = FindFirstObjectByType<XROrigin>();
      if (xrOrigin != null)
      {
        head = xrOrigin.Camera.transform;
      }
      menu.Hide();
    }

    private void LateUpdate()
    {
      if (head == null || leftController == null)
      {
        return;
      }

      Vector3 toHead = (head.position - leftController.position).normalized;
      Vector3 palmNormal = leftController.TransformDirection(palmLocalNormal).normalized;
      float facing = Vector3.Dot(palmNormal, toHead);
      float belowHead = head.position.y - leftController.position.y;

      if (visible)
      {
        if (facing < hideThreshold || belowHead > hideBelowHeadDistance)
        {
          visible = false;
          menu.Hide();
        }
      }
      else if (facing > showThreshold && belowHead < showBelowHeadDistance)
      {
        visible = true;
        menu.Show();
      }

      if (visible)
      {
        PlaceMenu();
      }
    }

    private void PlaceMenu()
    {
      transform.position = leftController.TransformPoint(localOffset);
      Vector3 away = transform.position - head.position;
      transform.rotation = Quaternion.LookRotation(away, Vector3.up);
    }
  }
}
