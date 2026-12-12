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
        readonly List<GameObject> placedObjects = new List<GameObject>();

        public bool HasSelectedObject => selectedObject != null;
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

            if (raycastManager.Raycast(touch.position, Hits, TrackableType.PlaneWithinPolygon))
            {
                Pose pose = GetPlacementPose(Hits[0]);
                if (selectedObject != null)
                {
                    var placed = Instantiate(selectedObject, pose.position, pose.rotation);
                    placed.name = selectedObject.name;
                    placed.hideFlags = HideFlags.None;
                    placed.SetActive(true);
                    placedObjects.Add(placed);
                    manipulator.Select(placed);
                }
                if (currentMarker == null && planeMarker != null) currentMarker = Instantiate(planeMarker);
                if (currentMarker != null) currentMarker.transform.SetPositionAndRotation(pose.position, pose.rotation);
                navigation.SetStatus("Decoration placed! Tap to add another.");
            }
            else navigation.SetStatus("No detected surface here yet. Scan a floor, tabletop, or wall, then tap its highlight.");
        }

        void UpdatePreview()
        {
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

            if (raycastManager != null && raycastManager.Raycast(new Vector2(Screen.width * .5f, Screen.height * .5f), Hits, TrackableType.PlaneWithinPolygon))
            {
                Pose pose = GetPlacementPose(Hits[0]);
                previewObject.transform.SetPositionAndRotation(pose.position, pose.rotation);
                if (!previewObject.activeSelf) previewObject.SetActive(true);
            }
            else if (previewObject.activeSelf) previewObject.SetActive(false);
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
