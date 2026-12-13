# Festive Spaces

Festive Spaces is a mobile, markerless augmented-reality decoration game made with Unity 6, C#, and AR Foundation. Choose **Diwali**, **Christmas**, or **Halloween**, scan a real space, place and arrange themed 3D decorations, and capture the finished view.

The same Unity project supports **iPhone/iPad through ARKit** and **Android through ARCore**. The person testing the repository can use either platform; enable the matching XR provider for the device they have. AR Foundation provides the shared Unity interface, with a separate provider plug-in for each platform ([AR Foundation](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.0/manual/index.html), [ARKit](https://docs.unity3d.com/Packages/com.unity.xr.arkit@6.0/manual/index.html), [ARCore](https://docs.unity3d.com/Packages/com.unity.xr.arcore@6.0/manual/index.html)).

## What is included

- Responsive home screen, saved designs, festival selection, and themed decoration catalogues.
- Diwali, Christmas, and Halloween model collections, with fallbacks if a model cannot be loaded.
- AR camera, horizontal and vertical plane tracking, a decoration preview, and placement on tracked surfaces using AR anchors.
- Multiple placed objects, selection, drag, pinch-to-resize, twist-to-rotate, rotate/resize controls, and delete.
- Final camera preview and screenshot capture. Screenshots are saved to the device gallery/Photos when supported and to the app's local storage.

## Try the project in Unity

### Requirements

- Unity **6000.0.32f1** (Unity 6) is the project editor version.
- Git, to clone the repository.
- For live AR testing, an ARCore-supported Android device or an ARKit-supported iPhone/iPad. The Unity Editor can be used to inspect the UI and project, but AR tracking requires a supported device.
- Unity's matching platform module and XR provider for the device you choose. iOS builds require macOS and Xcode; Android builds require Android Build Support.

### Open and prepare

1. Clone the repository:

   ```sh
   git clone https://github.com/siddharthcheedi/AR-Festive-Home-Decoration.git
   cd AR-Festive-Home-Decoration
   ```

2. Open the repository folder in Unity Hub using Unity **6000.0.32f1**. Let the Package Manager finish resolving dependencies from `Packages/manifest.json`.
3. Wait for scripts to compile. In Unity's top menu, select **Festive Spaces → Create Starter AR Scene**.
4. The command creates `Assets/Scenes/FestiveSpaces.unity`, the detected-plane prefab, decoration prefabs, and the scene entry in Build Settings. It also creates and connects the AR Session, XR Origin, camera, managers, UI and app scripts. The command opens a new scene; save any scene work before running it.
5. Use **File → Build Profiles** and **Edit → Project Settings → XR Plug-in Management** to select the platform and provider that match your device: **ARKit for iOS** or **ARCore for Android**. Build and run using Unity's normal workflow for that platform.

Run **Create Starter AR Scene** again after adding or changing decoration model files so the generated scene/prefabs are refreshed.

## Use the app

1. Tap **Start Decorating**, choose a festival, then select a decoration.
2. Enter AR and move the phone slowly over a well-lit, textured floor, table, or wall. The decoration preview follows the center of the screen while you aim.
3. Wait for a tracked surface and tap it to place the decoration. Tap additional tracked spots to place more copies. Estimated surfaces can guide the preview, but permanent placement requires a tracked plane.
4. Tap a placed decoration to select it. Drag with one finger to move it; pinch and twist with two fingers to resize and rotate it. Use the on-screen controls to rotate, resize, delete, or finish.
5. Tap **Done**, capture a screenshot, or return to choose another festival.

The plane mesh highlights are intentionally hidden to keep the camera view clear. Plane detection and raycasts remain active. Tracking quality depends on the device and surroundings; move steadily and use an area with good lighting and visible texture. AR can drift if the device loses tracking.

## Unity packages

Package versions are pinned in `Packages/manifest.json` so a fresh Unity checkout can resolve the same dependencies.

| Package | Version |
|---|---:|
| AR Foundation | 6.0.6 |
| Google ARCore XR Plug-in | 6.0.6 |
| Apple ARKit XR Plug-in | 6.0.6 |
| XR Plug-in Management | 4.5.0 |
| Unity UI (UGUI) | 2.0.0 |
| Image Conversion, Screen Capture | Built-in modules, 1.0.0 |

AR Foundation is markerless in this project: it detects real-world planes rather than printed image markers. The linked Unity Learn [marker-based AR course](https://learn.unity.com/project/create-a-marker-based-ar-app) is a general learning reference; its image-marker setup is not used here.

## Project structure

```text
Assets/
  Editor/              Scene/prefab generator and iOS build settings
  Plugins/iOS/         Native iOS Photos screenshot saver
  Prefabs/             Generated detected-plane prefab
  Resources/
    DecorationModels/  Imported models and per-festival attribution files
    Decorations/       Generated decoration prefabs
  Scenes/              Generated FestiveSpaces scene
  Scripts/             UI, festival catalogue, AR, manipulation, screenshots
  UI/Resources/        Fonts, icons, and festival artwork
Packages/              Unity package manifest and lock file
ProjectSettings/       Unity editor and player settings
```

### Main scripts

- `Assets/Editor/FestiveSpacesSetup.cs` — adds the **Create Starter AR Scene** menu command; it is an Editor utility, not a GameObject component.
- `Assets/Scripts/AppNavigation.cs` — creates the runtime UI and handles screen navigation.
- `Assets/Scripts/FestivalCatalog.cs` — festival catalogue, decoration data, model loading, and fallback colors.
- `Assets/Scripts/ARSessionBootstrap.cs` — starts AR, configures plane detection, hides plane meshes, and displays scanning guidance.
- `Assets/Scripts/ARPlacementController.cs` — preview, tracked-plane raycasts, placement, and anchors.
- `Assets/Scripts/DecorationManipulator.cs` — selection and touch manipulation.
- `Assets/Scripts/ScreenshotService.cs` — screenshot capture and saving.
- `Assets/Editor/IOSBuildSettings.cs` and `Assets/Plugins/iOS/FestivePhotoSaver.mm` — iOS privacy descriptions and Photos export.

The scene generator attaches the runtime scripts to `XR Origin (AR)` and assigns their references. It adds `ARSession` to `AR Session`, and `ARCameraManager`/`ARCameraBackground` to the `AR Camera` under the XR Origin. The generated scene's `ARPlaneManager` detects horizontal and vertical planes and uses the hidden `DetectedPlane` prefab. No scripts need to be attached manually for the generated scene.

## Models, credits, and licenses

The model paths and attribution notes are stored alongside the assets in `Assets/Resources/DecorationModels/*/ATTRIBUTION.md`.

- **Christmas:** [Candy Cane (Poly Pizza)](https://poly.pizza/m/7DbOKA1uXfK), [Christmas Presents (Poly Pizza)](https://poly.pizza/m/cpgfk22tPRp), [Snowman (Poly Pizza)](https://poly.pizza/m/cKYkfU3kdWC), [Xmas Tree (Poly Pizza)](https://poly.pizza/m/VoKNTP6RVt), [Kenney Holiday Kit](https://kenney.nl/assets/holiday-kit), [Blue Christmas Ornament](https://mint.gg/free-3d-models/blue-christmas-ornament).
- **Shared star:** [Christmas Tree Star Topper](https://mint.gg/free-3d-models/christmas-tree-star-topper), used in the Christmas and Diwali catalogues.
- **Diwali:** [Clay Diya](https://mint.gg/free-3d-models/clay-diwali-diya-lamp), [Orange Marigold](https://mint.gg/free-3d-models/orange-marigold-flower), and a lantern from the [Kenney Holiday Kit](https://kenney.nl/assets/holiday-kit). The included Kalash archive did not provide license/source details; confirm permission before redistributing that model.
- **Halloween:** [Spider](https://mint.gg/free-3d-models/plastic-spider), [Candle Holder](https://mint.gg/free-3d-models/brass-candle-holder), [Potion Bottle](https://mint.gg/free-3d-models/witch-potion-bottle), [Black Cat](https://mint.gg/free-3d-models/black-cat-figurine), [Skull](https://mint.gg/free-3d-models/cartoon-halloween-skull), [Ghost](https://mint.gg/free-3d-models/cute-cartoon-ghost), and [Jack-o'-Lantern](https://mint.gg/free-3d-models/low-poly-jack-o-lantern).

The attribution files identify the Poly Pizza models as CC BY and the Kenney/Mint models as CC0. Keep those files with the project and review the original source page before reusing individual assets elsewhere.

To add or replace a decoration, place the model and any textures beneath `Assets/Resources/DecorationModels/<Festival>/`, then update its `modelResourcePath` entry in `FestivalCatalog.cs` (the path is relative to `Resources` and has no file extension). Keep the model's source/license details in the appropriate `ATTRIBUTION.md` and run the scene generator again.

## Troubleshooting

- **The scene is missing or Build Profiles has no app scene:** run **Festive Spaces → Create Starter AR Scene** and wait for Unity to finish importing.
- **The camera is black or permission is denied:** allow camera access in the device settings and relaunch the app. On iOS, build through Xcode on macOS; on Android, grant the camera permission when prompted.
- **No surface is found:** verify the correct ARKit/ARCore provider is enabled for the target, then scan a bright, non-reflective, textured surface slowly. Plain, dark, glossy, or distant surfaces can be difficult to track.
- **A model is missing:** confirm its file is under `Assets/Resources/DecorationModels/` and that the path in `FestivalCatalog.cs` matches the folder/file name. The catalogue uses a simple fallback if the model cannot be loaded.
- **A model appears without its expected colors:** keep its texture and material files beside the model and check the Unity Model Importer material settings. Generic untextured materials receive a festival-color fallback.
- **iOS build/signing fails:** iOS device builds require macOS, Xcode, an iOS build module, and valid Xcode signing settings. This repository does not contain signing credentials or prebuilt app binaries.

## License and redistribution

Source code is provided for this project. Model assets retain their individual licenses and credits listed above and in the attribution files. The Kalash asset's license has not been established; remove it or verify permission before distributing a build or repository containing it.
