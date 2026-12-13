using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

namespace FestiveSpaces
{
    /// <summary>Builds the complete lightweight UI at runtime so the generated scene needs no hand-authored canvases.</summary>
    public class AppNavigation : MonoBehaviour
    {
        public ARPlacementController placement;
        public DecorationManipulator manipulator;
        public ScreenshotService screenshots;
        Canvas canvas;
        RectTransform body;
        Text statusText;
        Festival festival;
        DecorationDefinition[] items;
        int currentItem;
        GameObject currentTemplate;
        readonly List<string> saved = new List<string>();
        readonly Color ink = new Color(.125f, .165f, .149f);
        readonly Color cream = new Color(.969f, .961f, .941f);
        static readonly Color SecondaryText = new Color(.451f, .486f, .463f);
        static readonly Color PrimaryAction = new Color(.137f, .282f, .227f);
        static readonly Color SurfaceWhite = new Color(1f, 1f, 1f);
        static readonly Color BorderSubtle = new Color(.890f, .894f, .871f);
        static readonly Color SurfaceMuted = new Color(.937f, .925f, .894f);
        static readonly Color GoldAccent = new Color(.773f, .608f, .345f);
        static readonly Color DiwaliAccent = new Color(.839f, .604f, .208f);
        static readonly Color ChristmasAccent = new Color(.196f, .388f, .310f);
        static readonly Color HalloweenAccent = new Color(.784f, .420f, .212f);
        static readonly Color DestructiveAction = new Color(.725f, .290f, .282f);
        static readonly Color HudSurface = new Color(.102f, .129f, .118f, .82f);
        static readonly Color HudBorder = new Color(1f, 1f, 1f, .18f);
        GraphicRaycaster raycaster;
        Sprite roundedSprite;
        Sprite pillSprite;
        Sprite borderSprite;
        Sprite pillBorderSprite;
        Sprite shadowSprite;
        Sprite gradientSprite;
        Font sansRegularFont;
        Font sansMediumFont;
        Font sansSemiBoldFont;
        Font serifDisplayFont;
        readonly Dictionary<string, Texture2D> loadedTextures = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, Sprite> loadedSprites = new Dictionary<string, Sprite>();
        readonly List<GameObject> thumbnailObjects = new List<GameObject>();
        readonly List<RenderTexture> thumbnailTargets = new List<RenderTexture>();
        Camera thumbnailMaskCamera;
        int thumbnailOriginalMask;
        const int ThumbnailLayer = 31;
        public bool IsARMode { get; private set; }
        public string CurrentDecorationName => items != null && currentItem >= 0 && currentItem < items.Length ? items[currentItem].displayName : "decoration";

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            BuildCanvas();
            if(screenshots!=null) screenshots.uiCanvas=canvas;
            string screenshotDirectory=System.IO.Path.Combine(Application.persistentDataPath,"Screenshots");
            if(System.IO.Directory.Exists(screenshotDirectory))
            {
                saved.AddRange(System.IO.Directory.GetFiles(screenshotDirectory,"*.png"));
                saved.Sort((a,b)=>System.IO.File.GetLastWriteTime(b).CompareTo(System.IO.File.GetLastWriteTime(a)));
            }
            ShowHome();
            if (screenshots != null) screenshots.Completed += OnScreenshot;
        }

        void BuildCanvas()
        {
            var go = new GameObject("Festive Spaces UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20; raycaster = go.GetComponent<GraphicRaycaster>();
            roundedSprite = MakeRoundedSprite();
            InitVisualTheme();
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = .5f;
            body = MakeRect("Body", canvas.transform, new Vector2(0,0), new Vector2(1,1));
            Rect safe = Screen.safeArea;
            body.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            body.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            body.offsetMin = body.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
        }

        public bool IsPointerOverUI(Vector2 position)
        {
            if (raycaster == null || EventSystem.current == null) return false;
            var data = new PointerEventData(EventSystem.current) { position = position };
            var results = new List<RaycastResult>(); raycaster.Raycast(data, results); return results.Count > 0;
        }

        public void SetStatus(string text) { if (statusText != null) statusText.text = text; }
        void Clear()
        {
            for (int i=body.childCount-1;i>=0;i--) Destroy(body.GetChild(i).gameObject);
            statusText = null;
            ClearThumbnails();
        }

        void ShowHome()
        {
            IsARMode=false;
            Clear(); Backdrop(cream);

            // Editorial top brand eyebrow
            AddIconImage(body, "Icons/icon_sparkle", GoldAccent, new Vector2(.5f, .942f), 26f);
            var eyebrow = Label("AUGMENTED REALITY ATELIER", .0135f, new Vector2(.5f, .908f), SecondaryText, FontStyle.Normal);
            eyebrow.font = sansSemiBoldFont;
            eyebrow.raycastTarget = false;

            // Framed interior hero showcase
            var heroCard = MakeRect("Hero Frame", body, new Vector2(.07f, .445f), new Vector2(.93f, .878f));
            AddCardSurface(heroCard, SurfaceWhite, BorderSubtle, true, roundedSprite, borderSprite);
            var heroMaskRect = MakeRect("Hero Photo", heroCard, new Vector2(0f, 0f), new Vector2(1f, 1f));
            heroMaskRect.offsetMin = new Vector2(14f, 14f);
            heroMaskRect.offsetMax = new Vector2(-14f, -14f);
            var heroMaskImg = heroMaskRect.gameObject.AddComponent<Image>();
            heroMaskImg.sprite = roundedSprite;
            heroMaskImg.type = Image.Type.Sliced;
            heroMaskImg.color = SurfaceMuted;
            heroMaskImg.raycastTarget = false;
            var heroMask = heroMaskRect.gameObject.AddComponent<Mask>();
            heroMask.showMaskGraphic = true;

            Texture2D heroTex = LoadUITexture("Images/home_hero");
            if (heroTex != null)
            {
                var photoRect = MakeRect("Hero Artwork", heroMaskRect, new Vector2(.5f, .5f), new Vector2(.5f, .5f));
                var raw = photoRect.gameObject.AddComponent<RawImage>();
                raw.texture = heroTex;
                raw.color = Color.white;
                raw.raycastTarget = false;
                var fitter = photoRect.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = 4f / 3f;
            }

            // Subtle floating decorative badge inside hero frame
            var badgeRect = MakeRect("Hero Badge", heroMaskRect, new Vector2(.05f, .05f), new Vector2(.58f, .14f));
            var badgeBg = badgeRect.gameObject.AddComponent<Image>();
            badgeBg.sprite = pillSprite;
            badgeBg.type = Image.Type.Sliced;
            badgeBg.color = new Color(1f, 1f, 1f, .92f);
            badgeBg.raycastTarget = false;
            AddIconImage(badgeRect, "Icons/icon_ar", PrimaryAction, new Vector2(.11f, .5f), 26f);
            var badgeLabel = CreateStyledLabel(badgeRect, "LIVE ROOM PREVIEW", .0135f, new Vector2(.57f, .5f), Vector2.zero, ink, sansSemiBoldFont, FontStyle.Normal, TextAnchor.MiddleCenter);
            badgeLabel.rectTransform.anchorMin = new Vector2(.19f, 0f);
            badgeLabel.rectTransform.anchorMax = new Vector2(.95f, 1f);
            badgeLabel.rectTransform.sizeDelta = Vector2.zero;

            // Editorial title & tagline
            var title = Label("Festive Spaces", .052f, new Vector2(.5f, .365f), ink, FontStyle.Bold);
            title.font = serifDisplayFont;
            title.fontStyle = FontStyle.Normal;

            var subtitle = Label("Transform your space,\ncelebrate every season.", .023f, new Vector2(.5f, .285f), SecondaryText);
            subtitle.font = sansRegularFont;
            subtitle.lineSpacing = 1.28f;

            // Subtle horizontal hairline divider
            AddHairline(body, new Vector2(.38f, .225f), new Vector2(.62f, .225f), GoldAccent, 2f);

            // Original primary & secondary buttons with preserved callbacks
            var startBtn = CreateStyledButton("Start Decorating", body, new Vector2(.5f, .145f), new Vector2(.86f, .068f), PrimaryAction, SurfaceWhite, ShowFestivals, pillSprite, Color.clear, true);
            AddButtonIcon(startBtn, "Icons/icon_chevron_right", SurfaceWhite, false, 26f);

            var savedBtn = CreateStyledButton("Saved Designs", body, new Vector2(.5f, .062f), new Vector2(.86f, .058f), SurfaceWhite, ink, ShowSaved, pillSprite, BorderSubtle, false);
            savedBtn.GetComponentInChildren<Text>().font = sansMediumFont;
            AddButtonIcon(savedBtn, "Icons/icon_gallery", SecondaryText, true, 26f);
        }

        void ShowFestivals()
        {
            IsARMode=false;
            Clear(); Backdrop(cream);

            var eyebrow = Label("CURATED COLLECTIONS", .014f, new Vector2(.5f, .94f), GoldAccent, FontStyle.Bold);
            eyebrow.font = sansSemiBoldFont;
            eyebrow.fontStyle = FontStyle.Normal;

            var heading = Label("Choose your celebration", .038f, new Vector2(.5f, .885f), ink, FontStyle.Bold);
            heading.font = serifDisplayFont;
            heading.fontStyle = FontStyle.Normal;

            Festival[] choices = { Festival.Diwali, Festival.Christmas, Festival.Halloween };
            string[] copy = { "Warm lights & rangoli", "Evergreen & sparkle", "Pumpkins & friendly fright" };
            for (int i=0;i<choices.Length;i++)
            {
                Festival f = choices[i]; float y=.71f-i*.215f;
                ButtonCard(FestivalCatalog.Title(f)+"\n"+copy[i], new Vector2(.5f,y), FestivalCatalog.Accent(f), ()=>OpenCatalog(f));
            }
            var backBtn = CreateStyledButton("Back", body, new Vector2(.5f, .085f), new Vector2(.46f, .056f), SurfaceWhite, ink, ShowHome, pillSprite, BorderSubtle, false);
            backBtn.GetComponentInChildren<Text>().font = sansMediumFont;
            AddButtonIcon(backBtn, "Icons/icon_arrow_left", SecondaryText, true, 24f);
        }

        void OpenCatalog(Festival selectedFestival)
        {
            if (placement != null) placement.ClearPlacedObjects();
            if (currentTemplate != null) Destroy(currentTemplate);
            currentTemplate=null;
            if (placement != null) placement.SetSelectedObject(null);
            festival = selectedFestival; items = FestivalCatalog.Items(festival); currentItem=0;
            ShowCatalog();
        }

        void ShowCatalog()
        {
            IsARMode=false;
            Clear(); Backdrop(cream);

            Color festivalTint = FestivalPresentationAccent(festival);
            var eyebrow = Label("CURATED COLLECTION", .0135f, new Vector2(.5f, .945f), festivalTint, FontStyle.Bold);
            eyebrow.font = sansSemiBoldFont;
            eyebrow.fontStyle = FontStyle.Normal;

            var heading = Label(FestivalCatalog.Title(festival)+" decorations", .035f, new Vector2(.5f,.895f), ink, FontStyle.Bold);
            heading.font = serifDisplayFont;
            heading.fontStyle = FontStyle.Normal;

            var sub = Label("Choose an item, then enter your space", .0195f, new Vector2(.5f,.845f), SecondaryText);
            sub.font = sansRegularFont;

            AddHairline(body, new Vector2(.07f, .805f), new Vector2(.93f, .805f), BorderSubtle, 2f);

            var scrollGo = new GameObject("Decoration list", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scrollGo.transform.SetParent(body,false); var sr=scrollGo.GetComponent<RectTransform>(); sr.anchorMin=new Vector2(.06f,.22f); sr.anchorMax=new Vector2(.94f,.795f); sr.offsetMin=sr.offsetMax=Vector2.zero;
            scrollGo.GetComponent<Image>().color = Color.clear;
            var viewport=MakeRect("Viewport",scrollGo.transform,new Vector2(0,0),new Vector2(1,1)); viewport.gameObject.AddComponent<RectMask2D>();
            var contentGo=new GameObject("Content",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter)); contentGo.transform.SetParent(viewport,false);
            var content=contentGo.GetComponent<RectTransform>(); content.anchorMin=new Vector2(0,1); content.anchorMax=new Vector2(1,1); content.pivot=new Vector2(.5f,1); content.sizeDelta=new Vector2(0,0);
            var layout=contentGo.GetComponent<VerticalLayoutGroup>(); layout.padding=new RectOffset(8,8,10,16); layout.spacing=14; layout.childForceExpandHeight=false; layout.childForceExpandWidth=true;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            sr.GetComponent<ScrollRect>().viewport=viewport; sr.GetComponent<ScrollRect>().content=content; sr.GetComponent<ScrollRect>().vertical=true; sr.GetComponent<ScrollRect>().horizontal=false;
            for (int i=0;i<items.Length;i++)
            {
                int index=i; var row=Button(items[i].displayName, content, new Vector2(.5f,.5f), new Vector2(0,124), SurfaceWhite, ()=>SelectItem(index));
                row.GetComponent<LayoutElement>().preferredHeight=124;

                var rowRect = row.GetComponent<RectTransform>();
                var rowImg = row.GetComponent<Image>();
                rowImg.color = SurfaceWhite;
                AddCardBorderAndAccent(rowRect, BorderSubtle, festivalTint);

                var rowLabel = row.GetComponentInChildren<Text>();
                rowLabel.font = sansSemiBoldFont;
                rowLabel.fontSize = Mathf.RoundToInt(body.rect.height * .0225f);
                rowLabel.color = ink;
                rowLabel.alignment = TextAnchor.MiddleLeft;
                rowLabel.fontStyle = FontStyle.Normal;
                var labelRect = rowLabel.rectTransform;
                labelRect.anchorMin = new Vector2(0f, 0f);
                labelRect.anchorMax = new Vector2(1f, 1f);
                labelRect.offsetMin = new Vector2(138f, 12f);
                labelRect.offsetMax = new Vector2(-64f, -12f);

                // Subtle neutral studio pedestal behind the 3D thumbnail
                var thumbStage = MakeRect("Thumbnail Stage", row.transform, new Vector2(0f, .5f), new Vector2(0f, .5f));
                thumbStage.sizeDelta = new Vector2(92f, 92f);
                thumbStage.anchoredPosition = new Vector2(72f, 0f);
                var stageImg = thumbStage.gameObject.AddComponent<Image>();
                stageImg.sprite = roundedSprite;
                stageImg.type = Image.Type.Sliced;
                stageImg.color = cream;
                stageImg.raycastTarget = false;
                AddBorderOverlay(thumbStage, BorderSubtle, roundedSprite);

                var previewRect=MakeRect("3D decoration preview",row.transform,new Vector2(0f,.5f),new Vector2(0f,.5f)); previewRect.sizeDelta=new Vector2(80,80); previewRect.anchoredPosition=new Vector2(72f,0f);
                var preview=previewRect.gameObject.AddComponent<RawImage>(); preview.raycastTarget=false;
                RenderDecorationThumbnail(items[i],preview,i);

                AddIconImage(rowRect, "Icons/icon_chevron_right", SecondaryText, new Vector2(.94f, .5f), 22f);
            }

            // Selection status pill
            var statusPill = MakeRect("Status Surface", body, new Vector2(.07f, .148f), new Vector2(.93f, .202f));
            var statusBg = statusPill.gameObject.AddComponent<Image>();
            statusBg.sprite = roundedSprite;
            statusBg.type = Image.Type.Sliced;
            statusBg.color = SurfaceMuted;
            statusBg.raycastTarget = false;
            AddBorderOverlay(statusPill, BorderSubtle, roundedSprite);

            statusText=Label(currentTemplate==null?"Choose a decoration, then tap Enter AR.":"Selected: "+items[currentItem].displayName+". In AR, tap a detected surface to place it.",.0165f,new Vector2(.5f,.175f),ink);
            statusText.font = sansMediumFont;
            statusText.rectTransform.sizeDelta = new Vector2(body.rect.width * .80f, body.rect.height * .05f);
            statusText.raycastTarget = false;

            var backBtn = CreateStyledButton("Back", body, new Vector2(.26f, .085f), new Vector2(.37f, .06f), SurfaceWhite, ink, ShowFestivals, pillSprite, BorderSubtle, false);
            backBtn.GetComponentInChildren<Text>().font = sansMediumFont;
            AddButtonIcon(backBtn, "Icons/icon_arrow_left", SecondaryText, true, 24f);

            var enterArBtn = CreateStyledButton("Enter AR", body, new Vector2(.71f, .085f), new Vector2(.45f, .06f), PrimaryAction, SurfaceWhite, EnterAR, pillSprite, Color.clear, true);
            AddButtonIcon(enterArBtn, "Icons/icon_ar", SurfaceWhite, true, 24f);
        }

        void RenderDecorationThumbnail(DecorationDefinition item, RawImage target, int index)
        {
            var model=FestivalCatalog.CreateDecoration(item);
            model.name=item.displayName+" thumbnail";
            model.hideFlags=HideFlags.HideAndDontSave;

            // Keep preview meshes outside the AR view and on a private render layer.
            Vector3 previewOrigin=new Vector3(10000f+index*4f,10000f,10000f);
            model.transform.position=previewOrigin;
            SetLayerRecursively(model.transform,ThumbnailLayer);
            Renderer[] renderers=model.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length==0)
            {
                Destroy(model);
                target.color=item.color;
                return;
            }

            Bounds bounds=renderers[0].bounds;
            for(int i=1;i<renderers.Length;i++) bounds.Encapsulate(renderers[i].bounds);
            float largestDimension=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));

            var cameraObject=new GameObject(item.displayName+" thumbnail camera",typeof(Camera));
            cameraObject.hideFlags=HideFlags.HideAndDontSave;
            Camera previewCamera=cameraObject.GetComponent<Camera>();
            previewCamera.enabled=false;
            previewCamera.orthographic=true;
            previewCamera.orthographicSize=Mathf.Max(largestDimension*.76f,.08f);
            previewCamera.aspect=1f;
            previewCamera.nearClipPlane=.01f;
            previewCamera.farClipPlane=Mathf.Max(largestDimension*6f,3f);
            previewCamera.clearFlags=CameraClearFlags.SolidColor;
            previewCamera.backgroundColor=cream;
            previewCamera.cullingMask=1<<ThumbnailLayer;
            previewCamera.allowHDR=false;
            previewCamera.allowMSAA=false;

            Vector3 cameraOffset=new Vector3(largestDimension*1.3f,largestDimension*.8f,-largestDimension*1.8f);
            previewCamera.transform.position=bounds.center+cameraOffset;
            previewCamera.transform.LookAt(bounds.center,Vector3.up);

            var texture=new RenderTexture(128,128,16,RenderTextureFormat.ARGB32);
            texture.name=item.displayName+" thumbnail texture";
            texture.Create();
            previewCamera.targetTexture=texture;
            target.texture=texture;
            target.color=Color.white;

            thumbnailObjects.Add(model);
            thumbnailObjects.Add(cameraObject);
            thumbnailTargets.Add(texture);

            Camera arCamera=placement!=null&&placement.arCamera!=null?placement.arCamera:Camera.main;
            if(arCamera!=null&&thumbnailMaskCamera==null)
            {
                thumbnailMaskCamera=arCamera;
                thumbnailOriginalMask=arCamera.cullingMask;
                arCamera.cullingMask&=~(1<<ThumbnailLayer);
            }

            previewCamera.enabled=true;
            StartCoroutine(DisableThumbnailCameraAfterFrame(previewCamera));
        }

        IEnumerator DisableThumbnailCameraAfterFrame(Camera previewCamera)
        {
            // Let Unity render the thumbnail once, then stop the extra camera.
            yield return new WaitForEndOfFrame();
            if(previewCamera!=null) previewCamera.enabled=false;
        }

        static void SetLayerRecursively(Transform root,int layer)
        {
            root.gameObject.layer=layer;
            for(int i=0;i<root.childCount;i++) SetLayerRecursively(root.GetChild(i),layer);
        }

        void ClearThumbnails()
        {
            if(thumbnailMaskCamera!=null) thumbnailMaskCamera.cullingMask=thumbnailOriginalMask;
            thumbnailMaskCamera=null;

            foreach(GameObject item in thumbnailObjects) if(item!=null) Destroy(item);
            thumbnailObjects.Clear();
            foreach(RenderTexture texture in thumbnailTargets)
            {
                if(texture==null) continue;
                texture.Release();
                Destroy(texture);
            }
            thumbnailTargets.Clear();
        }

        void SelectItem(int index)
        {
            currentItem=index;
            if (currentTemplate != null) Destroy(currentTemplate);
            currentTemplate=FestivalCatalog.CreateDecoration(items[index]); currentTemplate.SetActive(false);
            currentTemplate.hideFlags=HideFlags.HideAndDontSave;
            if (placement != null) placement.SetSelectedObject(currentTemplate);
            SetStatus("Selected: "+items[index].displayName+". Tap Enter AR, then tap a detected surface to place it.");
        }

        void EnterAR()
        {
            IsARMode=true;
            SetPlaneVisualsVisible(false);
            if (items == null || items.Length==0) return;
            if (placement != null) { if (!placement.HasSelectedObject) SelectItem(currentItem); placement.placementEnabled=true; }
            if (EventSystem.current == null) gameObject.AddComponent<EventSystem>();
            Clear();

            // Translucent dark neutral top instruction pill (non-interactive so AR touches pass through)
            var hudTop = MakeRect("AR Scan Pill", body, new Vector2(.06f, .825f), new Vector2(.94f, .96f));
            var hudTopImg = hudTop.gameObject.AddComponent<Image>();
            hudTopImg.sprite = roundedSprite;
            hudTopImg.type = Image.Type.Sliced;
            hudTopImg.color = HudSurface;
            hudTopImg.raycastTarget = false;
            AddBorderOverlay(hudTop, HudBorder, roundedSprite);

            var scanHeading = Label("Scan a surface", .026f, new Vector2(.5f,.925f), SurfaceWhite, FontStyle.Bold);
            scanHeading.font = serifDisplayFont;
            scanHeading.fontStyle = FontStyle.Normal;
            scanHeading.raycastTarget = false;

            statusText=Label("Scan a floor, table, or wall; tap the highlighted surface to place.", .017f, new Vector2(.5f,.86f), new Color(.94f, .95f, .94f, .92f));
            statusText.font = sansRegularFont;
            statusText.rectTransform.sizeDelta = new Vector2(body.rect.width * .80f, body.rect.height * .075f);
            statusText.raycastTarget = false;

            // Preserve the exact 5 button anchors, sizes, and callbacks so AR touch hitboxes remain unchanged
            var switchBtn = CreateStyledButton("Switch decor", body, new Vector2(.5f,.13f), new Vector2(.42f,.06f), HudSurface, SurfaceWhite, CycleItem, pillSprite, new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, .65f), false);
            AddButtonIcon(switchBtn, "Icons/icon_ar", GoldAccent, true, 24f);

            var rotateBtn = CreateStyledButton("↻ Rotate", body, new Vector2(.22f,.22f), new Vector2(.34f,.06f), HudSurface, SurfaceWhite, ()=>manipulator.RotateSelected(), pillSprite, HudBorder, false);
            rotateBtn.GetComponentInChildren<Text>().text = "Rotate";
            AddButtonIcon(rotateBtn, "Icons/icon_rotate", SurfaceWhite, true, 22f);

            var resizeBtn = CreateStyledButton("＋ Resize", body, new Vector2(.60f,.22f), new Vector2(.34f,.06f), HudSurface, SurfaceWhite, ()=>manipulator.ResizeSelected(), pillSprite, HudBorder, false);
            resizeBtn.GetComponentInChildren<Text>().text = "Resize";
            AddButtonIcon(resizeBtn, "Icons/icon_resize", SurfaceWhite, true, 22f);

            var deleteBtn = CreateStyledButton("Delete", body, new Vector2(.22f,.31f), new Vector2(.34f,.06f), new Color(DestructiveAction.r, DestructiveAction.g, DestructiveAction.b, .92f), SurfaceWhite, ()=>manipulator.DeleteSelected(), pillSprite, new Color(1f, 1f, 1f, .18f), false);
            AddButtonIcon(deleteBtn, "Icons/icon_trash", SurfaceWhite, true, 22f);

            var doneBtn = CreateStyledButton("Done", body, new Vector2(.70f,.31f), new Vector2(.34f,.06f), PrimaryAction, SurfaceWhite, ShowPreview, pillSprite, new Color(1f, 1f, 1f, .22f), true);
            AddButtonIcon(doneBtn, "Icons/icon_check", SurfaceWhite, true, 22f);
        }

        void CycleItem()
        {
            currentItem=(currentItem+1)%items.Length;
            if (currentTemplate != null) Destroy(currentTemplate);
            currentTemplate=FestivalCatalog.CreateDecoration(items[currentItem]); currentTemplate.SetActive(false);
            currentTemplate.hideFlags=HideFlags.HideAndDontSave;
            if (placement != null) placement.SetSelectedObject(currentTemplate);
            SetStatus(items[currentItem].displayName+" selected. Tap a scanned floor, table, or wall to place it.");
        }

        void ShowPreview()
        {
            if (placement != null && !placement.HasPlacedObjects)
            {
                SetStatus("Place a decoration first: scan for a surface, then tap it.");
                return;
            }
            IsARMode=false;
            if (placement != null) { placement.placementEnabled=false; placement.ClearMarker(); }
            SetPlaneVisualsVisible(false);
            Clear();

            // Minimal floating header pill keeping camera feed unobstructed
            var previewTop = MakeRect("Preview Header", body, new Vector2(.08f, .83f), new Vector2(.92f, .96f));
            var previewTopImg = previewTop.gameObject.AddComponent<Image>();
            previewTopImg.sprite = roundedSprite;
            previewTopImg.type = Image.Type.Sliced;
            previewTopImg.color = HudSurface;
            previewTopImg.raycastTarget = false;
            AddBorderOverlay(previewTop, HudBorder, roundedSprite);

            var heading = Label("Your festive space",.026f,new Vector2(.5f,.92f),SurfaceWhite,FontStyle.Bold);
            heading.font = serifDisplayFont;
            heading.fontStyle = FontStyle.Normal;
            heading.raycastTarget = false;

            var subtitle = Label("Tap capture to save a photo to your gallery.",.017f,new Vector2(.5f,.86f),new Color(.94f,.95f,.94f,.88f));
            subtitle.font = sansRegularFont;
            subtitle.raycastTarget = false;

            var captureBtn = CreateStyledButton("Capture screenshot",body,new Vector2(.5f,.165f),new Vector2(.76f,.066f),PrimaryAction,SurfaceWhite,()=>screenshots.Capture(),pillSprite,new Color(1f,1f,1f,.2f),true);
            AddButtonIcon(captureBtn, "Icons/icon_camera", SurfaceWhite, true, 26f);

            var switchFestBtn = CreateStyledButton("Choose another festival",body,new Vector2(.5f,.082f),new Vector2(.76f,.058f),HudSurface,SurfaceWhite,ShowFestivals,pillSprite,HudBorder,false);
            switchFestBtn.GetComponentInChildren<Text>().font = sansMediumFont;

            statusText=Label("",.020f,new Vector2(.5f,.245f),SurfaceWhite);
            statusText.font = sansSemiBoldFont;
            statusText.raycastTarget = false;
            var statusShadow = statusText.gameObject.AddComponent<Shadow>();
            statusShadow.effectColor = new Color(0f, 0f, 0f, .7f);
            statusShadow.effectDistance = new Vector2(0f, -2f);
        }

        void OnScreenshot(string location)
        {
            if(statusText!=null) statusText.text="Saved to your device.";
            string directory=System.IO.Path.Combine(Application.persistentDataPath,"Screenshots");
            if(System.IO.Directory.Exists(directory)) { saved.Clear(); saved.AddRange(System.IO.Directory.GetFiles(directory,"*.png")); saved.Sort((a,b)=>System.IO.File.GetLastWriteTime(b).CompareTo(System.IO.File.GetLastWriteTime(a))); }
        }

        void ShowSaved()
        {
            IsARMode=false;
            Clear(); Backdrop(cream);

            var eyebrow = Label("YOUR ARCHIVE", .014f, new Vector2(.5f, .94f), GoldAccent, FontStyle.Bold);
            eyebrow.font = sansSemiBoldFont;
            eyebrow.fontStyle = FontStyle.Normal;

            var heading = Label("Saved designs",.040f,new Vector2(.5f,.885f),ink,FontStyle.Bold);
            heading.font = serifDisplayFont;
            heading.fontStyle = FontStyle.Normal;

            if (saved.Count == 0)
            {
                var emptyCard = MakeRect("Empty State Card", body, new Vector2(.10f, .44f), new Vector2(.90f, .70f));
                AddCardSurface(emptyCard, SurfaceWhite, BorderSubtle, true, roundedSprite, borderSprite);

                var iconBadge = MakeRect("Empty Icon Badge", emptyCard, new Vector2(.5f, .67f), new Vector2(.5f, .67f));
                iconBadge.sizeDelta = new Vector2(96f, 96f);
                var badgeImg = iconBadge.gameObject.AddComponent<Image>();
                badgeImg.sprite = pillSprite;
                badgeImg.type = Image.Type.Sliced;
                badgeImg.color = SurfaceMuted;
                badgeImg.raycastTarget = false;
                AddIconImage(iconBadge, "Icons/icon_gallery", SecondaryText, new Vector2(.5f, .5f), 42f);

                var emptyCopy = Label("Your captured designs will appear here.", .020f, new Vector2(.5f, .51f), SecondaryText);
                emptyCopy.font = sansMediumFont;
                emptyCopy.rectTransform.sizeDelta = new Vector2(body.rect.width * .68f, body.rect.height * .08f);
                emptyCopy.raycastTarget = false;
            }
            else
            {
                var countBadge = MakeRect("Saved Count Pill", body, new Vector2(.24f, .775f), new Vector2(.76f, .825f));
                var countImg = countBadge.gameObject.AddComponent<Image>();
                countImg.sprite = pillSprite;
                countImg.type = Image.Type.Sliced;
                countImg.color = SurfaceMuted;
                countImg.raycastTarget = false;
                AddBorderOverlay(countBadge, BorderSubtle, pillSprite);

                var countLabel = Label("Saved on this device: "+saved.Count,.018f,new Vector2(.5f,.80f),ink);
                countLabel.font = sansMediumFont;
                countLabel.raycastTarget = false;

                for(int i=0;i<Mathf.Min(saved.Count,7);i++)
                {
                    float rowY = .705f - i * .078f;
                    var entryCard = MakeRect("Saved Entry Card", body, new Vector2(.08f, rowY - .031f), new Vector2(.92f, rowY + .031f));
                    AddCardSurface(entryCard, SurfaceWhite, BorderSubtle, false, roundedSprite, borderSprite);
                    AddIconImage(entryCard, "Icons/icon_gallery", GoldAccent, new Vector2(.08f, .5f), 26f);

                    var fileLabel = CreateStyledLabel(entryCard, System.IO.Path.GetFileName(saved[i]), .017f, new Vector2(.55f, .5f), Vector2.zero, ink, sansMediumFont, FontStyle.Normal, TextAnchor.MiddleLeft);
                    fileLabel.rectTransform.anchorMin = new Vector2(.15f, 0f);
                    fileLabel.rectTransform.anchorMax = new Vector2(.95f, 1f);
                    fileLabel.rectTransform.sizeDelta = Vector2.zero;
                }
            }

            var backBtn = CreateStyledButton("Back",body,new Vector2(.5f,.095f),new Vector2(.46f,.058f),SurfaceWhite,ink,ShowHome,pillSprite,BorderSubtle,false);
            backBtn.GetComponentInChildren<Text>().font = sansMediumFont;
            AddButtonIcon(backBtn, "Icons/icon_arrow_left", SecondaryText, true, 24f);
        }

        void Backdrop(Color color)
        {
            var bg=MakeRect("Background",body,new Vector2(0,0),new Vector2(1,1)); var image=bg.gameObject.AddComponent<Image>(); image.color=color; bg.SetAsFirstSibling();
        }

        void SetPlaneVisualsVisible(bool visible)
        {
            ARPlaneManager manager = FindFirstObjectByType<ARPlaneManager>();
            if (manager == null) return;
            foreach (ARPlane plane in manager.trackables)
            {
                ARPlaneMeshVisualizer visualizer = plane.GetComponent<ARPlaneMeshVisualizer>();
                if (visualizer != null) visualizer.enabled = visible;
                MeshRenderer meshRenderer = plane.GetComponent<MeshRenderer>();
                if (meshRenderer != null) meshRenderer.enabled = visible;
            }
            // Keep ARPlaneManager enabled for raycasts; hide only its translucent mesh renderers.
        }

        Text Label(string value,float normalizedSize,Vector2 anchor,Color color,FontStyle style=FontStyle.Normal)
        {
            EnsureThemeLoaded();
            var rect=MakeRect(value,body,anchor,anchor); rect.sizeDelta=new Vector2(body.rect.width*.88f,body.rect.height*.12f); rect.anchoredPosition=Vector2.zero;
            var t=rect.gameObject.AddComponent<Text>(); t.text=value; t.font=sansRegularFont; t.fontSize=Mathf.RoundToInt(body.rect.height*normalizedSize); t.alignment=TextAnchor.MiddleCenter; t.color=color; t.fontStyle=style; t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Overflow; return t;
        }

        void Button(string label,Vector2 anchor,Vector2 size,Color color,UnityEngine.Events.UnityAction action)
        {
            // Screen-level button sizes are fractions of the canvas, not pixel dimensions.
            Vector2 canvasSize=body.rect.size;
            Button(label,body,anchor,new Vector2(canvasSize.x*size.x,canvasSize.y*size.y),color,action);
        }
        Button Button(string label,Transform parent,Vector2 anchor,Vector2 size,Color color,UnityEngine.Events.UnityAction action)
        {
            EnsureThemeLoaded();
            var go=new GameObject(label.Replace(" "," "),typeof(RectTransform),typeof(Image),typeof(Button),typeof(LayoutElement)); go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=anchor; rect.sizeDelta=size; rect.anchoredPosition=Vector2.zero;
            var image=go.GetComponent<Image>(); image.sprite=roundedSprite; image.type=Image.Type.Sliced; image.color=color; var button=go.GetComponent<Button>(); button.targetGraphic=image; button.onClick.AddListener(action);
            var textGo=new GameObject("Label",typeof(RectTransform),typeof(Text)); textGo.transform.SetParent(go.transform,false); var tr=textGo.GetComponent<RectTransform>(); tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=tr.offsetMax=Vector2.zero;
            var text=textGo.GetComponent<Text>(); text.text=label;text.font=sansSemiBoldFont;text.fontSize=Mathf.RoundToInt(body.rect.height*.021f);text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.fontStyle=FontStyle.Normal;text.raycastTarget=false;
            return button;
        }

        void ButtonCard(string label,Vector2 anchor,Color color,UnityEngine.Events.UnityAction action)
        {
            EnsureThemeLoaded();
            Vector2 canvasSize = body.rect.size;
            Vector2 cardSize = new Vector2(canvasSize.x * .86f, canvasSize.y * .185f);
            var cardBtn = Button(label, body, anchor, cardSize, SurfaceWhite, action);
            var cardRect = cardBtn.GetComponent<RectTransform>();

            var cardImg = cardBtn.GetComponent<Image>();
            cardImg.sprite = roundedSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = SurfaceWhite;

            // Subtle drop shadow beneath editorial card
            AddDropShadow(cardRect, roundedSprite);

            // Clipped editorial photography surface (non-interactive)
            var photoClip = MakeRect("Card Media", cardRect, Vector2.zero, Vector2.one);
            photoClip.offsetMin = new Vector2(2f, 2f);
            photoClip.offsetMax = new Vector2(-2f, -2f);
            var clipImg = photoClip.gameObject.AddComponent<Image>();
            clipImg.sprite = roundedSprite;
            clipImg.type = Image.Type.Sliced;
            clipImg.color = ink;
            clipImg.raycastTarget = false;
            var clipMask = photoClip.gameObject.AddComponent<Mask>();
            clipMask.showMaskGraphic = true;

            string[] parts = label.Split('\n');
            string titleStr = parts.Length > 0 ? parts[0] : label;
            string copyStr = parts.Length > 1 ? parts[1] : "";
            string texPath = "Images/festival_diwali";
            Color accentColor = DiwaliAccent;
            if (titleStr == FestivalCatalog.Title(Festival.Christmas)) { texPath = "Images/festival_christmas"; accentColor = ChristmasAccent; }
            else if (titleStr == FestivalCatalog.Title(Festival.Halloween)) { texPath = "Images/festival_halloween"; accentColor = HalloweenAccent; }

            Texture2D cardTex = LoadUITexture(texPath);
            if (cardTex != null)
            {
                var artRect = MakeRect("Festival Artwork", photoClip, new Vector2(.5f, .5f), new Vector2(.5f, .5f));
                var raw = artRect.gameObject.AddComponent<RawImage>();
                raw.texture = cardTex;
                raw.color = Color.white;
                raw.raycastTarget = false;
                var fitter = artRect.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = 16f / 9f;
            }

            // Editorial scrim for guaranteed legibility over photography
            var scrimRect = MakeRect("Editorial Scrim", photoClip, Vector2.zero, Vector2.one);
            var scrimImg = scrimRect.gameObject.AddComponent<Image>();
            scrimImg.sprite = gradientSprite;
            scrimImg.color = new Color(.08f, .10f, .09f, .82f);
            scrimImg.raycastTarget = false;

            // Left festival accent stripe
            var stripe = MakeRect("Festival Accent", photoClip, new Vector2(0f, .16f), new Vector2(0f, .84f));
            stripe.sizeDelta = new Vector2(7f, 0f);
            stripe.anchoredPosition = new Vector2(26f, 0f);
            var stripeImg = stripe.gameObject.AddComponent<Image>();
            stripeImg.sprite = pillSprite;
            stripeImg.type = Image.Type.Sliced;
            stripeImg.color = accentColor;
            stripeImg.raycastTarget = false;

            // Repurpose default button label for editorial title and add subtitle
            var titleText = cardBtn.GetComponentInChildren<Text>();
            titleText.text = titleStr;
            titleText.font = serifDisplayFont;
            titleText.fontSize = Mathf.RoundToInt(body.rect.height * .033f);
            titleText.alignment = TextAnchor.LowerLeft;
            titleText.color = SurfaceWhite;
            titleText.fontStyle = FontStyle.Normal;
            var titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, .44f);
            titleRect.anchorMax = new Vector2(.80f, .86f);
            titleRect.offsetMin = new Vector2(46f, 0f);
            titleRect.offsetMax = Vector2.zero;
            titleText.transform.SetAsLastSibling();

            if (!string.IsNullOrEmpty(copyStr))
            {
                var copyLabel = CreateStyledLabel(cardRect, copyStr, .0175f, new Vector2(.5f, .25f), Vector2.zero, new Color(.95f, .94f, .90f, .90f), sansRegularFont, FontStyle.Normal, TextAnchor.UpperLeft);
                copyLabel.rectTransform.anchorMin = new Vector2(0f, .14f);
                copyLabel.rectTransform.anchorMax = new Vector2(.80f, .42f);
                copyLabel.rectTransform.offsetMin = new Vector2(46f, 0f);
                copyLabel.rectTransform.offsetMax = Vector2.zero;
            }

            // Frosted circular chevron indicator on card right
            var arrowPill = MakeRect("Card Chevron", cardRect, new Vector2(.90f, .5f), new Vector2(.90f, .5f));
            arrowPill.sizeDelta = new Vector2(54f, 54f);
            var arrowBg = arrowPill.gameObject.AddComponent<Image>();
            arrowBg.sprite = pillSprite;
            arrowBg.type = Image.Type.Sliced;
            arrowBg.color = new Color(1f, 1f, 1f, .20f);
            arrowBg.raycastTarget = false;
            AddIconImage(arrowPill, "Icons/icon_chevron_right", SurfaceWhite, new Vector2(.52f, .5f), 24f);

            AddBorderOverlay(cardRect, new Color(1f, 1f, 1f, .25f), roundedSprite);
        }

        RectTransform MakeRect(string name,Transform parent,Vector2 anchorMin,Vector2 anchorMax)
        {
            var rectObject=new GameObject(name,typeof(RectTransform));
            rectObject.transform.SetParent(parent,false);
            var rect=rectObject.GetComponent<RectTransform>();
            rect.anchorMin=anchorMin;
            rect.anchorMax=anchorMax;
            rect.offsetMin=Vector2.zero;
            rect.offsetMax=Vector2.zero;
            return rect;
        }

        Sprite MakeRoundedSprite()
        {
            return MakeSDFRoundedSprite(128, 28, false, 0f);
        }

        // Purely visual presentation helpers below

        void InitVisualTheme()
        {
            var fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            sansRegularFont = Resources.Load<Font>("Fonts/Inter-Regular") ?? fallback;
            sansMediumFont = Resources.Load<Font>("Fonts/Inter-Medium") ?? sansRegularFont;
            sansSemiBoldFont = Resources.Load<Font>("Fonts/Inter-SemiBold") ?? sansMediumFont;
            serifDisplayFont = ResolveSerifDisplayFont(sansSemiBoldFont);

            pillSprite = MakeSDFRoundedSprite(128, 63, false, 0f);
            borderSprite = MakeSDFRoundedSprite(128, 28, true, 2.2f);
            pillBorderSprite = MakeSDFRoundedSprite(128, 63, true, 2.2f);
            shadowSprite = MakeSoftShadowSprite();
            gradientSprite = MakeVerticalGradientSprite();
        }

        void EnsureThemeLoaded()
        {
            if (sansRegularFont == null) InitVisualTheme();
        }

        static Font ResolveSerifDisplayFont(Font fallback)
        {
            string[] preferred = { "Georgia", "Palatino", "Baskerville", "Cambria", "Times New Roman", "Noto Serif", "Droid Serif" };
            string[] installed = Font.GetOSInstalledFontNames();
            if (installed != null && installed.Length > 0)
            {
                var available = new HashSet<string>(installed, System.StringComparer.OrdinalIgnoreCase);
                foreach (string name in preferred)
                {
                    if (available.Contains(name))
                    {
                        Font dynamicSerif = Font.CreateDynamicFontFromOSFont(name, 56);
                        if (dynamicSerif != null) return dynamicSerif;
                    }
                }
            }
            return fallback;
        }

        Texture2D LoadUITexture(string resourcePath)
        {
            if (loadedTextures.TryGetValue(resourcePath, out Texture2D cached) && cached != null) return cached;
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null) loadedTextures[resourcePath] = tex;
            return tex;
        }

        Sprite LoadUISprite(string resourcePath)
        {
            if (loadedSprites.TryGetValue(resourcePath, out Sprite cached) && cached != null) return cached;
            Texture2D tex = LoadUITexture(resourcePath);
            if (tex == null) return null;
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            loadedSprites[resourcePath] = sprite;
            return sprite;
        }

        Button CreateStyledButton(string label, Transform parent, Vector2 anchor, Vector2 normalizedSize, Color fillColor, Color textColor, UnityEngine.Events.UnityAction action, Sprite shapeSprite, Color borderColor, bool elevated)
        {
            Vector2 canvasSize = body.rect.size;
            var btn = Button(label, parent, anchor, new Vector2(canvasSize.x * normalizedSize.x, canvasSize.y * normalizedSize.y), fillColor, action);
            var rect = btn.GetComponent<RectTransform>();
            var img = btn.GetComponent<Image>();
            img.sprite = shapeSprite != null ? shapeSprite : roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = fillColor;
            var txt = btn.GetComponentInChildren<Text>();
            txt.color = textColor;
            if (elevated) AddDropShadow(rect, img.sprite);
            if (borderColor.a > 0f) AddBorderOverlay(rect, borderColor, shapeSprite == pillSprite ? pillBorderSprite : borderSprite);
            return btn;
        }

        void AddButtonIcon(Button btn, string iconResource, Color tint, bool leftSide, float sizePx)
        {
            Sprite icon = LoadUISprite(iconResource);
            if (icon == null || btn == null) return;
            var rect = btn.GetComponent<RectTransform>();
            var iconRect = MakeRect("Icon", rect, new Vector2(leftSide ? .15f : .88f, .5f), new Vector2(leftSide ? .15f : .88f, .5f));
            iconRect.sizeDelta = new Vector2(sizePx, sizePx);
            var img = iconRect.gameObject.AddComponent<Image>();
            img.sprite = icon;
            img.color = tint;
            img.preserveAspect = true;
            img.raycastTarget = false;

            var txt = btn.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.rectTransform.offsetMin = new Vector2(leftSide ? sizePx * 1.95f : 16f, 0f);
                txt.rectTransform.offsetMax = new Vector2(leftSide ? -16f : -sizePx * 1.95f, 0f);
            }
        }

        void AddIconImage(Transform parent, string iconResource, Color tint, Vector2 anchor, float sizePx)
        {
            Sprite icon = LoadUISprite(iconResource);
            if (icon == null) return;
            var iconRect = MakeRect("Decorative Icon", parent, anchor, anchor);
            iconRect.sizeDelta = new Vector2(sizePx, sizePx);
            var img = iconRect.gameObject.AddComponent<Image>();
            img.sprite = icon;
            img.color = tint;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        Text CreateStyledLabel(Transform parent, string value, float normalizedSize, Vector2 anchor, Vector2 size, Color color, Font font, FontStyle style, TextAnchor alignment)
        {
            var rect = MakeRect(value, parent, anchor, anchor);
            rect.sizeDelta = size;
            var t = rect.gameObject.AddComponent<Text>();
            t.text = value;
            t.font = font != null ? font : sansRegularFont;
            t.fontSize = Mathf.RoundToInt(body.rect.height * normalizedSize);
            t.alignment = alignment;
            t.color = color;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        void AddCardSurface(RectTransform rect, Color fill, Color border, bool elevated, Sprite shape, Sprite outline)
        {
            if (elevated) AddDropShadow(rect, shape);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = shape;
            img.type = Image.Type.Sliced;
            img.color = fill;
            img.raycastTarget = false;
            AddBorderOverlay(rect, border, outline);
        }

        void AddCardBorderAndAccent(RectTransform rect, Color border, Color accent)
        {
            AddBorderOverlay(rect, border, borderSprite);
            var accentBar = MakeRect("Accent Rule", rect, new Vector2(0f, .24f), new Vector2(0f, .76f));
            accentBar.sizeDelta = new Vector2(5f, 0f);
            accentBar.anchoredPosition = new Vector2(10f, 0f);
            var barImg = accentBar.gameObject.AddComponent<Image>();
            barImg.sprite = pillSprite;
            barImg.type = Image.Type.Sliced;
            barImg.color = accent;
            barImg.raycastTarget = false;
        }

        void AddBorderOverlay(RectTransform parent, Color borderColor, Sprite outlineSprite)
        {
            if (outlineSprite == null) return;
            var border = MakeRect("Hairline Border", parent, Vector2.zero, Vector2.one);
            var img = border.gameObject.AddComponent<Image>();
            img.sprite = outlineSprite;
            img.type = Image.Type.Sliced;
            img.color = borderColor;
            img.raycastTarget = false;
        }

        void AddDropShadow(RectTransform target, Sprite shape)
        {
            if (shadowSprite == null || target == null || target.parent == null) return;
            var shadow = MakeRect("Soft Shadow", target.parent, target.anchorMin, target.anchorMax);
            shadow.sizeDelta = target.sizeDelta;
            shadow.anchoredPosition = target.anchoredPosition;
            shadow.offsetMin = target.offsetMin + new Vector2(-10f, -14f);
            shadow.offsetMax = target.offsetMax + new Vector2(10f, 4f);
            var img = shadow.gameObject.AddComponent<Image>();
            img.sprite = shadowSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(.08f, .10f, .09f, .14f);
            img.raycastTarget = false;
            shadow.SetSiblingIndex(target.GetSiblingIndex());
        }

        void AddHairline(Transform parent, Vector2 min, Vector2 max, Color color, float thickness)
        {
            var line = MakeRect("Divider", parent, min, max);
            line.sizeDelta = new Vector2(0f, thickness);
            var img = line.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        static Color FestivalPresentationAccent(Festival f)
        {
            switch (f)
            {
                case Festival.Diwali: return DiwaliAccent;
                case Festival.Christmas: return ChristmasAccent;
                default: return HalloweenAccent;
            }
        }

        static Sprite MakeSDFRoundedSprite(int size, int radius, bool outlineOnly, float borderWidth)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = outlineOnly ? "Rounded UI Border" : "Rounded UI Sprite";
            texture.wrapMode = TextureWrapMode.Clamp;
            float half = size * .5f;
            float innerHalf = half - radius;
            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Max(Mathf.Abs((y + .5f) - half) - innerHalf, 0f);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs((x + .5f) - half) - innerHalf, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    float alpha;
                    if (outlineOnly)
                    {
                        float outerA = Mathf.Clamp01(.5f - dist);
                        float innerA = Mathf.Clamp01(.5f - (dist + borderWidth));
                        alpha = Mathf.Clamp01(outerA - innerA);
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(.5f - dist);
                    }
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            int slice = Mathf.Min(radius + 4, size / 2 - 2);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
        }

        static Sprite MakeSoftShadowSprite()
        {
            const int size = 128, radius = 34;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Soft Shadow Sprite";
            texture.wrapMode = TextureWrapMode.Clamp;
            float half = size * .5f;
            float innerHalf = half - radius;
            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Max(Mathf.Abs((y + .5f) - half) - innerHalf, 0f);
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs((x + .5f) - half) - innerHalf, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float t = Mathf.Clamp01(1f - dist / radius);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, t * t));
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(42, 42, 42, 42));
        }

        static Sprite MakeVerticalGradientSprite()
        {
            const int w = 4, h = 64;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.name = "Editorial Scrim";
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float t = 1f - (float)y / (h - 1);
                float alpha = Mathf.Lerp(.38f, .88f, t * t);
                Color c = new Color(1f, 1f, 1f, alpha);
                for (int x = 0; x < w; x++) texture.SetPixel(x, y, c);
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100);
        }
    }
}
