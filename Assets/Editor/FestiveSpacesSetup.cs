#if UNITY_EDITOR
using FestiveSpaces;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;

public static class FestiveSpacesSetup
{
    const string ScenePath = "Assets/Scenes/FestiveSpaces.unity";
    const string PlanePrefabPath = "Assets/Prefabs/DetectedPlane.prefab";

    [MenuItem("Festive Spaces/Create Starter AR Scene")]
    public static void CreateStarterScene()
    {
        ConfigureARPlatformLoaders();
        EnsureFolders();
        CreateDecorationPrefabs();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sessionObject = new GameObject("AR Session");
        var session = sessionObject.AddComponent<ARSession>();

        var originObject = new GameObject("XR Origin (AR)");
        var origin = originObject.AddComponent<XROrigin>();
        var cameraObject = new GameObject("AR Camera", typeof(Camera), typeof(AudioListener), typeof(ARCameraManager), typeof(ARCameraBackground));
        cameraObject.tag = "MainCamera";
        ConfigureTrackedPoseDriver(cameraObject);
        var cameraOffset = new GameObject("Camera Offset");
        cameraOffset.transform.SetParent(originObject.transform, false);
        cameraObject.transform.SetParent(cameraOffset.transform, false);
        cameraObject.transform.localPosition = Vector3.zero;
        cameraObject.transform.localRotation = Quaternion.identity;
        var camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        origin.Camera = camera;
        origin.CameraFloorOffsetObject = cameraOffset;
        originObject.AddComponent<ARInputManager>();

        var plane = CreatePlanePrefab();
        var planeManager = originObject.AddComponent<ARPlaneManager>();
        planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
        planeManager.planePrefab = plane;
        var anchorManager = originObject.AddComponent<ARAnchorManager>();
        var raycast = originObject.AddComponent<ARRaycastManager>();

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var controller = originObject.AddComponent<ARPlacementController>();
        var manipulator = originObject.AddComponent<DecorationManipulator>();
        var screenshots = originObject.AddComponent<ScreenshotService>();
        var navigation = originObject.AddComponent<AppNavigation>();
        var bootstrap = originObject.AddComponent<ARSessionBootstrap>();
        controller.raycastManager = raycast; controller.anchorManager = anchorManager; controller.arCamera = camera; controller.manipulator = manipulator; controller.navigation = navigation;
        manipulator.arCamera = camera; manipulator.navigation = navigation;
        navigation.placement = controller; navigation.manipulator = manipulator; navigation.screenshots = screenshots;
        bootstrap.session = session; bootstrap.planes = planeManager; bootstrap.navigation = navigation;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        Debug.Log("Festive Spaces starter AR scene created at " + ScenePath);
    }

    static void ConfigureTrackedPoseDriver(GameObject cameraObject)
    {
        var driver = cameraObject.GetComponent<TrackedPoseDriver>();
        if (driver == null) driver = Undo.AddComponent<TrackedPoseDriver>(cameraObject);

        // Support both XR HMD pose controls and handheld AR pose controls used by phones.
        var position = new InputAction("Position", InputActionType.Value,
            "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
        position.AddBinding("<HandheldARInputDevice>/devicePosition");
        var rotation = new InputAction("Rotation", InputActionType.Value,
            "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
        rotation.AddBinding("<HandheldARInputDevice>/deviceRotation");
        var trackingState = new InputAction("Tracking State", InputActionType.Value,
            "<XRHMD>/trackingState", expectedControlType: "Integer");

        driver.positionInput = new InputActionProperty(position);
        driver.rotationInput = new InputActionProperty(rotation);
        driver.trackingStateInput = new InputActionProperty(trackingState);
        driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        EditorUtility.SetDirty(driver);
    }

    /// <summary>Adds or repairs camera pose tracking in the currently open AR scene.</summary>
    [MenuItem("Festive Spaces/Configure AR Camera Tracking")]
    public static void ConfigureCurrentSceneCameraTracking()
    {
        ARCameraManager cameraManager = Object.FindFirstObjectByType<ARCameraManager>();
        if (cameraManager == null)
        {
            Debug.LogError("Open the Festive Spaces scene first. Its AR Camera must have an AR Camera Manager component.");
            return;
        }

        ConfigureTrackedPoseDriver(cameraManager.gameObject);
        EditorSceneManager.MarkSceneDirty(cameraManager.gameObject.scene);
        if (EditorSceneManager.SaveScene(cameraManager.gameObject.scene))
            Debug.Log("AR camera pose tracking configured and saved. Rebuild and reinstall the app to apply it on the phone.");
    }

    /// <summary>Enables the native AR provider for iOS and Android builds.</summary>
    [MenuItem("Festive Spaces/Configure AR Platforms (iOS + Android)")]
    public static void ConfigureARPlatformLoaders()
    {
        bool iosConfigured = ConfigureARLoader(BuildTargetGroup.iOS, "UnityEngine.XR.ARKit.ARKitLoader");
        bool androidConfigured = ConfigureARLoader(BuildTargetGroup.Android, "UnityEngine.XR.ARCore.ARCoreLoader");
        AssetDatabase.SaveAssets();
        if (iosConfigured && androidConfigured)
            Debug.Log("Festive Spaces ARKit and ARCore providers are enabled. Rebuild the app for the target device.");
    }

    static bool ConfigureARLoader(BuildTargetGroup target, string loaderType)
    {
        XRGeneralSettingsPerBuildTarget settingsPerTarget = GetOrCreateXRSettingsPerBuildTarget();
        if (settingsPerTarget == null) return false;
        if (!settingsPerTarget.HasSettingsForBuildTarget(target))
            settingsPerTarget.CreateDefaultSettingsForBuildTarget(target);
        if (!settingsPerTarget.HasManagerSettingsForBuildTarget(target))
            settingsPerTarget.CreateDefaultManagerSettingsForBuildTarget(target);

        XRManagerSettings manager = settingsPerTarget.ManagerSettingsForBuildTarget(target);
        if (manager == null)
        {
            Debug.LogError("Couldn't create XR Manager settings for " + target + ".");
            return false;
        }

        if (!XRPackageMetadataStore.IsLoaderAssigned(loaderType, target) &&
            !XRPackageMetadataStore.AssignLoader(manager, loaderType, target))
        {
            Debug.LogError("Couldn't enable " + loaderType + " for " + target + ". Confirm its package finished importing, then run Configure AR Platforms again.");
            return false;
        }

        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(settingsPerTarget);
        return true;
    }

    static XRGeneralSettingsPerBuildTarget GetOrCreateXRSettingsPerBuildTarget()
    {
        if (EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                out XRGeneralSettingsPerBuildTarget settingsPerTarget) && settingsPerTarget != null)
            return settingsPerTarget;

        string[] settingsAssets = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
        if (settingsAssets.Length > 1)
        {
            Debug.LogError("Multiple XR platform settings assets were found. Keep one XRGeneralSettingsPerBuildTarget asset and try again.");
            return null;
        }

        if (settingsAssets.Length == 1)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(settingsAssets[0]);
            settingsPerTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(assetPath);
        }
        else
        {
            if (!AssetDatabase.IsValidFolder("Assets/XR"))
                AssetDatabase.CreateFolder("Assets", "XR");

            const string assetPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
            settingsPerTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(settingsPerTarget, assetPath);
        }

        if (settingsPerTarget != null)
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settingsPerTarget, true);
        return settingsPerTarget;
    }

    static GameObject CreatePlanePrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DetectedPlane.mat") != null)
            AssetDatabase.DeleteAsset("Assets/Materials/DetectedPlane.mat");
        var planeShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
        var material = new Material(planeShader);
        material.name = "Plane highlight material";
        material.color = new Color(.15f,.78f,.8f,.2f);
        material.SetOverrideTag("RenderType","Transparent");
        // Configure the selected shader's surface mode before setting its transparent render queue.
        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        if (material.HasProperty("_Mode")) material.SetFloat("_Mode", 3f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite",0); material.DisableKeyword("_ALPHATEST_ON"); material.EnableKeyword("_ALPHABLEND_ON");
        material.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
        AssetDatabase.CreateAsset(material,"Assets/Materials/DetectedPlane.mat");
        var root=new GameObject("Detected Plane",typeof(ARPlane),typeof(MeshFilter),typeof(MeshRenderer),typeof(ARPlaneMeshVisualizer));
        root.GetComponent<MeshRenderer>().sharedMaterial=material;
        // Plane tracking and raycasts remain active; only the large translucent mesh is hidden.
        root.GetComponent<ARPlaneMeshVisualizer>().enabled=false;
        root.GetComponent<MeshRenderer>().enabled=false;
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,PlanePrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void CreateDecorationPrefabs()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Decorations")) AssetDatabase.CreateFolder("Assets/Resources", "Decorations");
        foreach (Festival festival in System.Enum.GetValues(typeof(Festival)))
        foreach (DecorationDefinition item in FestivalCatalog.Items(festival))
        {
            string key = item.displayName.Replace(" ", "");
            string path = "Assets/Resources/Decorations/" + key + ".prefab";
            bool importedModelAvailable = !string.IsNullOrEmpty(item.modelResourcePath) &&
                Resources.Load<GameObject>(item.modelResourcePath) != null;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null && !importedModelAvailable) continue;

            // Save a model-backed prefab when possible. Runtime placement can then use this
            // prefab even if a device cannot resolve a raw FBX/OBJ through Resources.Load.
            GameObject visual = FestivalCatalog.CreateDecoration(item);
            if (visual == null) continue;
            visual.name = key;
            string materialPath="Assets/Materials/"+key+".mat";
            Renderer placeholderRenderer = visual.GetComponent<Renderer>();
            if (placeholderRenderer != null)
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if(material==null)
                {
                    material=new Material(placeholderRenderer.sharedMaterial) { name=key+" material" };
                    AssetDatabase.CreateAsset(material,materialPath);
                }
                placeholderRenderer.sharedMaterial=material;
            }
            PrefabUtility.SaveAsPrefabAsset(visual, path);
            Object.DestroyImmediate(visual);
        }
    }

    static void EnsureFolders()
    {
        foreach(string folder in new[]{"Assets/Scenes","Assets/Prefabs","Assets/Materials","Assets/Models","Assets/Textures","Assets/UI"})
            if(!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets",folder.Substring("Assets/".Length));
    }
}
#endif
