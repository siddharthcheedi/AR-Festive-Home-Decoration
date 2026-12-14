using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FestiveSpaces
{
    /// <summary>Places the currently selected catalogue item only when a tracked plane is hit.</summary>
    public class ARPlacementController : MonoBehaviour
    {
        public ARRaycastManager raycastManager;
        public ARAnchorManager anchorManager;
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
        Vector3 lastPlacedSurfacePosition;
        const float PreviewRearmDistance = .15f;
        readonly List<GameObject> placedObjects = new List<GameObject>();

        void Awake()
        {
            if (anchorManager == null) anchorManager = GetComponent<ARAnchorManager>();
            // Older generated scenes may not yet contain this manager. Add it to the XR Origin.
            if (anchorManager == null && GetComponent<XROrigin>() != null)
                anchorManager = gameObject.AddComponent<ARAnchorManager>();
        }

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
        public bool HasUntrackedPlacedAnchors
        {
            get
            {
                foreach (GameObject item in placedObjects)
                {
                    if (item == null) continue;
                    ARAnchor anchor = item.GetComponent<ARAnchor>();
                    if (anchor != null && anchor.trackingState != TrackingState.Tracking) return true;
                }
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

            // The preview is aimed with the center-screen ray. Confirm that same visible
            // preview so the placed object cannot appear somewhere different from the ghost.
            if (previewHasPose && !PreviewIsEstimated && TrySurfaceRaycast(CenterScreenPoint, false))
            {
                ARRaycastHit surfaceHit = Hits[0];
                Pose pose = GetPlacementPose(surfaceHit);
                ARPlaneManager planeManager = raycastManager.GetComponent<ARPlaneManager>();
                ARPlane plane = planeManager != null ? planeManager.GetPlane(surfaceHit.trackableId) : null;
                if (anchorManager == null) anchorManager = GetComponent<ARAnchorManager>();
                if (anchorManager == null && transform.GetComponent<XROrigin>() != null)
                    anchorManager = gameObject.AddComponent<ARAnchorManager>();

                if (plane == null || anchorManager == null || !anchorManager.isActiveAndEnabled)
                {
                    navigation.SetStatus("Wait for a tracked surface before placing. Hold your phone steady and scan slowly.");
                    return;
                }

                // ARKit/ARCore update this anchor as they refine their map, keeping the
                // decoration tied to the real surface while the camera moves.
                ARAnchor anchor;
                try
                {
                    anchor = anchorManager.AttachAnchor(plane, pose);
                }
                catch (System.InvalidOperationException exception)
                {
                    Debug.LogWarning("AR anchor creation failed: " + exception.Message);
                    navigation.SetStatus("AR tracking is still starting. Hold steady, keep scanning, and try again.");
                    return;
                }
                if (anchor == null)
                {
                    Debug.LogWarning("AR could not anchor the decoration to the detected plane.");
                    navigation.SetStatus("Couldn't anchor it here. Hold steady and try another tracked surface.");
                    return;
                }

                if (selectedObject != null)
                {
                    var placed = Instantiate(selectedObject, anchor.transform, false);
                    placed.name = selectedObject.name;
                    placed.hideFlags = HideFlags.None;
                    placed.SetActive(true);
                    Vector3 normal = pose.rotation * Vector3.up;
                    placed.transform.position += normal * SurfaceClearance(placed, normal);
                    placedObjects.Add(anchor.gameObject);
                    manipulator.Select(placed);
                    manipulator.IgnoreCurrentGesture();
                }
                previewDismissed = true;
                previewHasPose = false;
                lastPlacedSurfacePosition = pose.position;
                if (previewObject != null) previewObject.SetActive(false);
                if (currentMarker == null && planeMarker != null) currentMarker = Instantiate(planeMarker);
                if (currentMarker != null) currentMarker.transform.SetPositionAndRotation(pose.position, pose.rotation);
                navigation.SetStatus("Placed! Aim the preview at another spot, then tap to add one more.");
            }
            else if (PreviewIsEstimated)
                navigation.SetStatus("The preview is approximate. Keep scanning until it sits on a tracked surface.");
            else navigation.SetStatus("Aim the preview at a tracked floor, table, or wall before placing.");
        }

        void UpdatePreview()
        {
            if (previewDismissed)
            {
                // Hide the ghost where it overlaps the new copy. Show it again once the
                // user aims at a different place, so every next placement is visible.
                if (TrySurfaceRaycast(CenterScreenPoint))
                {
                    Pose candidatePose = GetPlacementPose(Hits[0]);
                    if (Vector3.Distance(candidatePose.position, lastPlacedSurfacePosition) >= PreviewRearmDistance)
                        previewDismissed = false;
                }

                if (previewDismissed)
                {
                    previewHasPose = false;
                    if (previewObject != null && previewObject.activeSelf) previewObject.SetActive(false);
                    return;
                }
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

            if (TrySurfaceRaycast(CenterScreenPoint))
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

        bool TrySurfaceRaycast(Vector2 screenPoint, bool allowEstimated = true)
        {
            if (raycastManager == null) return false;
            // Prefer a tracked plane; allow an estimated hit only for the moving preview.
            if (raycastManager.Raycast(screenPoint, Hits, TrackedSurfaceTypes)) return true;
            return allowEstimated && raycastManager.Raycast(screenPoint, Hits, TrackableType.PlaneEstimated);
        }

        static Vector2 CenterScreenPoint => new Vector2(Screen.width * .5f, Screen.height * .5f);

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
            previewDismissed = false;
            previewHasPose = false;
            if (manipulator != null) manipulator.Select(null);
        }
    }
}
