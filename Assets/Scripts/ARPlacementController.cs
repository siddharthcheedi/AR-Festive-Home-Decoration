using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FestiveSpaces
{
    /// <summary>Places the currently selected catalogue item only when a tracked plane is hit.</summary>
    public class ARPlacementController : MonoBehaviour
    {
        public ARRaycastManager raycastManager;
        public Camera arCamera;
        public DecorationManipulator manipulator;
        public AppNavigation navigation;
        public GameObject planeMarker;
        public bool placementEnabled = true;
        static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();
        GameObject currentMarker;
        GameObject selectedObject;
        GameObject previewObject;
        bool previewDismissed;
        bool previewHasPose;
        readonly List<GameObject> placedObjects = new List<GameObject>();

        public bool HasSelectedObject => selectedObject != null;
        public bool PreviewIsEstimated { get; private set; }
        const TrackableType TrackedSurfaceTypes = TrackableType.PlaneWithinPolygon | TrackableType.PlaneWithinBounds;
        public bool HasPlacedObjects
        {
            get
            {
                foreach (GameObject item in placedObjects) if (item != null) return true;
                return false;
            }
        }
        public void SetSelectedObject(GameObject prefab)
        {
            selectedObject = prefab;
            if (previewObject != null) Destroy(previewObject);
            previewObject = null;
            previewDismissed = false;
            previewHasPose = false;
            PreviewIsEstimated = false;
        }

        void Update()
        {
            if (!placementEnabled)
            {
                if (previewObject != null && previewObject.activeSelf) previewObject.SetActive(false);
                return;
            }

            UpdatePreview();
            if (Input.touchCount == 0) return;
            Touch touch = Input.GetTouch(0);
            if (touch.phase != TouchPhase.Began || navigation == null || navigation.IsPointerOverUI(touch.position)) return;

            // A tap on an existing decoration selects it instead of placing a duplicate beneath it.
            if (arCamera != null && Physics.Raycast(arCamera.ScreenPointToRay(touch.position), out RaycastHit objectHit) &&
                objectHit.transform.GetComponentInParent<DecorationInstance>() != null)
            { manipulator.Select(objectHit.transform.GetComponentInParent<DecorationInstance>().gameObject); return; }

            if (selectedObject == null)
            { navigation.SetStatus("Choose a decoration before placing it."); return; }

            if (TrySurfaceRaycast(touch.position))
            {
                Pose pose = GetPlacementPose(Hits[0]);
                if (selectedObject != null)
                {
                    var placed = Instantiate(selectedObject, pose.position, pose.rotation);
                    placed.name = selectedObject.name;
                    placed.hideFlags = HideFlags.None;
                    placed.SetActive(true);
                    Vector3 normal = pose.rotation * Vector3.up;
                    placed.transform.position += normal * SurfaceClearance(placed, normal);
                    placedObjects.Add(placed);
                    manipulator.Select(placed);
                }
                previewDismissed = true;
                if (previewObject != null) previewObject.SetActive(false);
                if (currentMarker == null && planeMarker != null) currentMarker = Instantiate(planeMarker);
                if (currentMarker != null) currentMarker.transform.SetPositionAndRotation(pose.position, pose.rotation);
                navigation.SetStatus("Placed! This copy stays in place. Tap another spot to add one more.");
            }
            else navigation.SetStatus("No detected surface here yet. Scan a floor, tabletop, or wall, then tap its highlight.");
        }

        void UpdatePreview()
        {
            if (previewDismissed)
            {
                if (previewObject != null && previewObject.activeSelf) previewObject.SetActive(false);
                return;
            }

            if (selectedObject == null)
            {
                if (previewObject != null) Destroy(previewObject);
                previewObject = null;
                return;
            }

            if (previewObject == null)
            {
                previewObject = Instantiate(selectedObject);
                previewObject.name = selectedObject.name + " placement preview";
                previewObject.hideFlags = HideFlags.None;
                foreach (Collider itemCollider in previewObject.GetComponentsInChildren<Collider>())
                    itemCollider.enabled = false;
                foreach (Renderer itemRenderer in previewObject.GetComponentsInChildren<Renderer>())
                {
                    foreach (Material material in itemRenderer.materials)
                        MakePreviewMaterial(material);
                }
                previewObject.SetActive(false);
            }

            if (TrySurfaceRaycast(new Vector2(Screen.width * .5f, Screen.height * .5f)))
            {
                PreviewIsEstimated = (Hits[0].hitType & TrackableType.PlaneEstimated) != TrackableType.None;
                Pose pose = GetPlacementPose(Hits[0]);
                Quaternion currentRotation = previewObject.transform.rotation;
                previewObject.transform.rotation = pose.rotation;
                Vector3 normal = pose.rotation * Vector3.up;
                Vector3 targetPosition = pose.position + normal * SurfaceClearance(previewObject, normal);
                float smoothing = 1f - Mathf.Exp(-18f * Time.deltaTime);
                if (!previewHasPose)
                {
                    previewObject.transform.SetPositionAndRotation(targetPosition, pose.rotation);
                    previewHasPose = true;
                }
                else
                {
                    previewObject.transform.rotation = Quaternion.Slerp(currentRotation, pose.rotation, smoothing);
                    previewObject.transform.position = Vector3.Lerp(previewObject.transform.position, targetPosition, smoothing);
                }
                if (!previewObject.activeSelf) previewObject.SetActive(true);
            }
            else
            {
                PreviewIsEstimated = false;
                previewHasPose = false;
                if (previewObject.activeSelf) previewObject.SetActive(false);
            }
        }

        bool TrySurfaceRaycast(Vector2 screenPoint)
        {
            if (raycastManager == null) return false;
            // Prefer a plane ARKit has actually detected; use its estimated plane only as a fallback.
            if (raycastManager.Raycast(screenPoint, Hits, TrackedSurfaceTypes)) return true;
            return raycastManager.Raycast(screenPoint, Hits, TrackableType.PlaneEstimated);
        }

        Pose GetPlacementPose(ARRaycastHit hit)
        {
            Pose pose = hit.pose;
            ARPlaneManager planeManager = raycastManager != null ? raycastManager.GetComponent<ARPlaneManager>() : null;
            ARPlane plane = planeManager != null ? planeManager.GetPlane(hit.trackableId) : null;
            if (plane != null && plane.alignment == PlaneAlignment.Vertical)
            {
                // Keep decorations upright and facing the user when attached to a wall.
                Vector3 normal = pose.rotation * Vector3.up;
                Vector3 toCamera = arCamera != null ? arCamera.transform.position - pose.position : normal;
                if (Vector3.Dot(normal, toCamera) < 0f) normal = -normal;
                pose.rotation = Quaternion.LookRotation(normal, Vector3.up);
            }
            return pose;
        }

        static float SurfaceClearance(GameObject item, Vector3 normal)
        {
            Renderer[] renderers = item.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return .005f;
            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) combined.Encapsulate(renderers[i].bounds);
            Vector3 n = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
            return Vector3.Dot(combined.extents, n) + .005f;
        }

        static void MakePreviewMaterial(Material material)
        {
            if (material == null) return;
            material.SetOverrideTag("RenderType", "Transparent");
            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_AlphaClip", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (material.HasProperty("_Mode")) material.SetFloat("_Mode", 3f);
            if (material.HasProperty("_SrcBlend")) material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            Color tint = material.color;
            tint.a = .45f;
            material.color = tint;
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        public void ClearMarker() { if (currentMarker != null) Destroy(currentMarker); }
        public void ClearPlacedObjects()
        {
            foreach (GameObject item in placedObjects) if (item != null) Destroy(item);
            placedObjects.Clear();
            if (manipulator != null) manipulator.Select(null);
        }
    }
}
