# Festive Spaces (Unity 6 AR MVP)

This is a Unity 6 cross-platform AR Foundation project for Android (ARCore) and iPhone/iPad (ARKit). It contains a runtime UI, three festival catalogues with imported 3D decoration models and model previews, AR plane detection and placement, touch manipulation, and screenshot capture.

## First launch

1. Open this folder in Unity **6000.0.32f1** or a compatible Unity 6 editor and let Package Manager resolve the manifest.
2. Wait for scripts to compile, then choose **Festive Spaces → Create Starter AR Scene**. This creates the launch scene, plane prefab, model-backed decoration prefabs where models are available, fallback prefabs for missing models, and adds the scene to Build Settings. Run it again after adding or changing model files.
3. In **File → Build Profiles**, choose the target device. Install the corresponding Unity platform module in Unity Hub: Android Build Support (SDK/NDK and OpenJDK) or iOS Build Support.
4. In **Edit → Project Settings → XR Plug-in Management**, enable **ARCore** for Android or **ARKit** for iOS. Unity requires an XR provider enabled for each build target. See [Unity XR project configuration](https://docs.unity3d.com/Manual/configuring-project-for-xr.html).
5. Set the app's package/bundle identifier. For Android, choose **ARM64** and build to an ARCore-supported phone. For iPhone, build an Xcode project, open it on a Mac with Xcode, set your Apple development team for signing, then run it on an ARKit-supported iPhone. App Store/TestFlight distribution requires Apple's signing setup.

## Play flow

- Start Decorating → choose Diwali, Christmas, or Halloween → select a decoration → Enter AR.
- Move the phone slowly until the decoration preview appears on a tracked surface. Tap to place multiple anchored copies.
- Tap an existing decoration to select it. Drag with one finger to move; twist or pinch with two fingers to rotate and resize. The controls also offer rotate, resize, delete, and Done.
- Done keeps the live camera view for final preview. Capture screenshot saves a PNG to Android Pictures/FestiveSpaces or iOS Photos, and also keeps a private app copy. Saved Designs lists captures stored by the app.

## Project layout

- `Assets/Scripts`: navigation, catalogue, AR session, placement, manipulation, and screenshot code.
- `Assets/Editor/FestiveSpacesSetup.cs`: one-click scene and prefab generator.
- `Assets/Plugins/iOS/FestivePhotoSaver.mm` and `Assets/Editor/IOSBuildSettings.cs`: iOS Photos export and privacy strings.
- `Assets/Resources/DecorationModels`: imported festival models and their credits. `Assets/UI/Resources`: the runtime UI's fonts, icons, and festival artwork. `Assets/Resources/Decorations`, `Assets/Prefabs`, `Assets/Materials`, `Assets/Models`, `Assets/Textures`, and `Assets/Scenes`: generated or ready-to-fill assets.
- `Packages/manifest.json`: AR Foundation, ARCore, ARKit, XR Management, and UGUI dependencies.

To add or replace art, place model assets under `Assets/Resources/DecorationModels` and update the matching `modelResourcePath` in `FestivalCatalog.cs`. Keep each source's license and attribution details with the model files.

## Publish the project to GitHub

The `.gitignore` excludes Unity's generated `Library`, build, and IDE files. From this project folder, after creating an empty GitHub repository, run:

```sh
git init
git add .gitignore README.md Assets Packages ProjectSettings
git commit -m "Initial Festive Spaces AR MVP"
git branch -M main
git remote add origin https://github.com/siddharthcheedi/AR-Festive-Home-Decoration.git
git push -u origin main
```
