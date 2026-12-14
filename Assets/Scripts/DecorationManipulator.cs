using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace FestiveSpaces
{
    /// <summary>Single-finger drag, two-finger twist and pinch, plus simple panel controls.</summary>
    public class DecorationManipulator : MonoBehaviour
    {
        public Camera arCamera;
        public AppNavigation navigation;
        Transform selected;
        Plane dragPlane;
        Vector3 dragOffset;
        float previousPinch;
        float previousAngle;
        bool dragging;
        bool dragPending;
        bool ignoreGestureUntilReleased;
        Vector2 dragStartScreenPosition;
        const float DragStartThresholdPixels = 14f;
        public Transform Selected => selected;

        public void Select(GameObject item)
        {
            selected = item != null ? item.transform : null;
            dragging = false;
            dragPending = false;
        }

        /// <summary>Prevents the placement tap itself from turning into a drag gesture.</summary>
        public void IgnoreCurrentGesture()
        {
            dragging = false;
            dragPending = false;
            ignoreGestureUntilReleased = true;
        }
        public void DeleteSelected()
        {
            if (selected != null)
            {
                ARAnchor anchor = selected.GetComponentInParent<ARAnchor>();
                Destroy(anchor != null ? anchor.gameObject : selected.gameObject);
            }
            selected = null;
        }
        public void RotateSelected(float degrees = 20f) { if (selected != null) selected.Rotate(Vector3.up, degrees, Space.World); }
        public void ResizeSelected(float multiplier = 1.25f)
        {
            if (selected == null) return;
            DecorationInstance decoration = selected.GetComponent<DecorationInstance>();
            if (decoration != null) decoration.ScaleBy(multiplier);
        }

        void Update()
        {
            if (ignoreGestureUntilReleased)
            {
                if (Input.touchCount == 0) ignoreGestureUntilReleased = false;
                return;
            }
            if (Input.touchCount == 0) { dragging = false; dragPending = false; return; }
            if (arCamera == null) return;
            if (Input.touchCount >= 2) { dragging = false; dragPending = false; HandlePinchAndTwist(); return; }
            Touch touch = Input.GetTouch(0);
            if (navigation != null && navigation.IsPointerOverUI(touch.position)) return;
            if (touch.phase == TouchPhase.Began)
            {
                dragging = false;
                Ray ray = arCamera.ScreenPointToRay(touch.position);
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    DecorationInstance decoration = hit.transform.GetComponentInParent<DecorationInstance>();
                    if (decoration == null) return;
                    selected = decoration.transform;
                    dragging = true;
                    dragPending = true;
                    dragStartScreenPosition = touch.position;
                    dragPlane = new Plane(-arCamera.transform.forward, selected.position);
                    if (dragPlane.Raycast(ray, out float distance)) dragOffset = selected.position - ray.GetPoint(distance);
                }
            }
            else if (touch.phase == TouchPhase.Moved && dragging && selected != null)
            {
                if (dragPending && Vector2.Distance(touch.position, dragStartScreenPosition) < DragStartThresholdPixels) return;
                dragPending = false;
                if (dragPlane.Raycast(arCamera.ScreenPointToRay(touch.position), out float distance))
                    selected.position = arCamera.ScreenPointToRay(touch.position).GetPoint(distance) + dragOffset;
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) { dragging = false; dragPending = false; }
        }

        void HandlePinchAndTwist()
        {
            if (selected == null) return;
            Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
            float distance = Vector2.Distance(a.position, b.position);
            float angle = Mathf.Atan2(b.position.y - a.position.y, b.position.x - a.position.x) * Mathf.Rad2Deg;
            if (a.phase == TouchPhase.Began || b.phase == TouchPhase.Began) { previousPinch = distance; previousAngle = angle; return; }
            if (navigation != null && (navigation.IsPointerOverUI(a.position) || navigation.IsPointerOverUI(b.position)))
            {
                // Rebase while over controls so the first gesture after leaving the UI cannot jump.
                previousPinch = distance;
                previousAngle = angle;
                return;
            }

            DecorationInstance decoration = selected.GetComponent<DecorationInstance>();
            if (decoration != null)
                decoration.ScaleBy(distance / Mathf.Max(1f, previousPinch));
            selected.Rotate(Vector3.up, Mathf.DeltaAngle(previousAngle, angle), Space.World);
            previousPinch = distance; previousAngle = angle;
        }
    }
}
