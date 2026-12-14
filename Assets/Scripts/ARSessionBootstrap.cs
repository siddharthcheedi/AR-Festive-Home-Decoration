using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace FestiveSpaces
{
    /// <summary>Requests camera access and reports the scan hint until at least one plane is found.</summary>
    public class ARSessionBootstrap : MonoBehaviour
    {
        public ARSession session;
        public ARPlaneManager planes;
        public AppNavigation navigation;

        void OnEnable()
        {
            if (planes == null) return;
            planes.trackablesChanged.AddListener(HidePlaneMeshes);
            foreach (ARPlane plane in planes.trackables) HidePlaneMesh(plane);
        }

        void OnDisable()
        {
            if (planes != null) planes.trackablesChanged.RemoveListener(HidePlaneMeshes);
        }

        void Awake()
        {
            // Detect tabletops/floors and upright walls, including in scenes created before this update.
            if (planes != null)
                planes.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
        }

        void HidePlaneMeshes(ARTrackablesChangedEventArgs<ARPlane> changes)
        {
            foreach (ARPlane plane in changes.added) HidePlaneMesh(plane);
            foreach (ARPlane plane in changes.updated) HidePlaneMesh(plane);
        }

        static void HidePlaneMesh(ARPlane plane)
        {
            if (plane == null) return;
            ARPlaneMeshVisualizer visualizer = plane.GetComponent<ARPlaneMeshVisualizer>();
            if (visualizer != null) visualizer.enabled = false;
            MeshRenderer meshRenderer = plane.GetComponent<MeshRenderer>();
            if (meshRenderer != null) meshRenderer.enabled = false;
        }

        IEnumerator Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                Permission.RequestUserPermission(Permission.Camera);
                while (!Permission.HasUserAuthorizedPermission(Permission.Camera)) yield return null;
            }
#endif
            if (session != null) session.enabled = true;
            yield return ARSession.CheckAvailability();
            if (ARSession.state == ARSessionState.NeedsInstall) yield return ARSession.Install();
            bool surfaceWasFound = false;
            while (true)
            {
                bool inArMode = navigation != null && navigation.IsARMode;
                bool surfaceFound = inArMode && planes != null && planes.trackables.count > 0;
                bool estimatedSurface = inArMode && navigation.placement != null && navigation.placement.PreviewIsEstimated;
                bool hasPlacedDecor = inArMode && navigation.placement != null && navigation.placement.HasPlacedObjects;
                if (inArMode)
                {
                    if (ARSession.state == ARSessionState.Unsupported)
                        navigation.SetStatus(UnsupportedARMessage());
                    else if (planes == null)
                        navigation.SetStatus("Surface detection is not configured in this scene.");
                    else if (hasPlacedDecor && navigation.placement != null && navigation.placement.HasUntrackedPlacedAnchors)
                        navigation.SetStatus("A placed decoration is temporarily untracked. Slowly face its original spot so AR can find it again.");
                    else if (ARSession.state != ARSessionState.SessionTracking)
                    {
                        if (hasPlacedDecor)
                            navigation.SetStatus("Tracking is limited. Keep the camera steady and aim at a textured surface to relocalize.");
                        else
                            navigation.SetStatus("Starting AR tracking. Keep the camera pointed at your room.");
                    }
                    else if (ARSession.notTrackingReason != NotTrackingReason.None)
                    {
                        string hint = TrackingHint(ARSession.notTrackingReason);
                        navigation.SetStatus(hasPlacedDecor ? "Tracking is limited. " + hint + " Keep the camera steady to relocalize." : hint);
                    }
                    else if (surfaceFound && !surfaceWasFound)
                        navigation.SetStatus("Tracked surface found. Aim at it for a preview, then tap to place.");
                    else if (estimatedSurface && !hasPlacedDecor)
                        navigation.SetStatus("Approximate preview only. Keep scanning until a surface is tracked, then place.");
                    else if (hasPlacedDecor)
                    {
                        // Keep the placement confirmation visible instead of replacing it with scan tips.
                    }
                    else if (!surfaceFound)
                        navigation.SetStatus(TrackingHint(ARSession.notTrackingReason));
                }
                surfaceWasFound = surfaceFound;
                yield return new WaitForSeconds(1f);
            }
        }

        static string TrackingHint(NotTrackingReason reason)
        {
            switch (reason)
            {
                case NotTrackingReason.InsufficientLight: return "It is too dark to scan. Add light and aim at a surface.";
                case NotTrackingReason.InsufficientFeatures: return "Aim at a textured, non-reflective floor, table, or wall and move slowly.";
                case NotTrackingReason.ExcessiveMotion: return "Hold your phone steadier while scanning the surface.";
                case NotTrackingReason.CameraUnavailable: return "The camera is busy. Close other camera apps and try again.";
                case NotTrackingReason.Relocalizing: return "Reacquiring the room. Move the phone slowly.";
                default: return "Aim at a well-lit floor, table, or wall and move the phone slowly to scan.";
            }
        }

        static string UnsupportedARMessage()
        {
#if UNITY_IOS
            return "ARKit isn't active. In Unity, run Festive Spaces > Configure AR Platforms, then rebuild for an ARKit-supported iPhone.";
#elif UNITY_ANDROID
            return "ARCore isn't active. In Unity, run Festive Spaces > Configure AR Platforms, then rebuild for an ARCore-supported Android phone.";
#else
            return "AR isn't supported in this build. Check that the correct AR provider is enabled for the target device.";
#endif
        }
    }
}
