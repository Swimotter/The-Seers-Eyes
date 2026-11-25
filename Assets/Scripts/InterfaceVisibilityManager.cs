using System.Collections.Generic;
using UnityEngine;


public class InterfaceVisibilityManager : MonoBehaviour
{
    public static InterfaceVisibilityManager Instance { get; private set; }

    [SerializeField]
    private Camera targetCamera;
    [SerializeField]
    private LayerMask occlusionMask = ~0;

    private struct TrackedEntry
    {
        public IViewTrackable Target;
        public bool WasInView;
    }

    private readonly List<TrackedEntry> entries = new();
    private readonly Plane[] frustumPlanes = new Plane[6];

    public void Register(IViewTrackable target)
    {
        if (target == null)
        {
            return;
        }

        // Should be fine for the number of entries we have
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Target == target)
            {
                return;
            }

        }

        entries.Add(new TrackedEntry { Target = target, WasInView = false });
    }

    public void Unregister(IViewTrackable target)
    {
        // Should be fine for the number of entries we have
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (entries[i].Target == target)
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
    private void LateUpdate()
    {
        if (entries.Count == 0 || targetCamera == null)
        {
            return;
        }

        GeometryUtility.CalculateFrustumPlanes(targetCamera, frustumPlanes);
        Vector3 camPos = targetCamera.transform.position;

        for (int i = entries.Count - 1; i >= 0; i--)
        {
            TrackedEntry entry = entries[i];

            if (entry.Target is Object obj && obj == null)
            {
                entries.RemoveAt(i);
                continue;
            }

            Bounds bounds = entry.Target.ViewBounds;

            // Check frustum planes and occluding objects
            bool isInView = GeometryUtility.TestPlanesAABB(frustumPlanes, bounds) &&
                !Physics.Linecast(camPos, bounds.center, occlusionMask, QueryTriggerInteraction.Ignore);

            // Either moved into or out of view
            if (isInView != entry.WasInView)
            {
                entry.WasInView = isInView;
                entries[i] = entry;

                if (isInView)
                {
                    entry.Target.OnEnterView();
                }
                else
                {
                    entry.Target.OnExitView();
                }
            }

            // Call continuous methods
            if (isInView)
            {
                entry.Target.WhileInView();
            }
            else
            {
                entry.Target.WhileNotInView();
            }
        }
    }
}
