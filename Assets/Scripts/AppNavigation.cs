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
        readonly Color ink = new Color(.12f,.12f,.22f);
        readonly Color cream = new Color(1f,.97f,.91f);
        GraphicRaycaster raycaster;
        Sprite roundedSprite;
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
            Clear(); Backdrop(new Color(.16f,.12f,.27f));
            Label("Festive Spaces", .055f, new Vector2(.5f,.71f), cream, FontStyle.Bold);
            Label("Transform your space,\ncelebrate every season.", .032f, new Vector2(.5f,.62f), new Color(1f,.8f,.55f));
            Label("✦  ✧  ✦  ✧  ✦", .05f, new Vector2(.5f,.83f), new Color(1f,.62f,.2f));
            Button("Start Decorating", new Vector2(.5f,.43f), new Vector2(.78f,.075f), new Color(1f,.55f,.17f), ShowFestivals);
            Button("Saved Designs", new Vector2(.5f,.32f), new Vector2(.68f,.065f), new Color(.36f,.28f,.53f), ShowSaved);
        }

        void ShowFestivals()
        {
            IsARMode=false;
            Clear(); Backdrop(cream); Label("Choose your celebration", .05f, new Vector2(.5f,.88f), ink, FontStyle.Bold);
            Festival[] choices = { Festival.Diwali, Festival.Christmas, Festival.Halloween };
            string[] copy = { "Warm lights & rangoli", "Evergreen & sparkle", "Pumpkins & friendly fright" };
            for (int i=0;i<choices.Length;i++)
            {
                Festival f = choices[i]; float y=.69f-i*.22f;
                ButtonCard(FestivalCatalog.Title(f)+"\n"+copy[i], new Vector2(.5f,y), FestivalCatalog.Accent(f), ()=>OpenCatalog(f));
            }
            Button("Back", new Vector2(.5f,.12f), new Vector2(.36f,.055f), ink, ShowHome);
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
            Clear(); Backdrop(cream); Label(FestivalCatalog.Title(festival)+" decorations", .032f, new Vector2(.5f,.91f), ink, FontStyle.Bold);
            Label("Choose an item, then enter your space", .022f, new Vector2(.5f,.83f), ink);
            var scrollGo = new GameObject("Decoration list", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scrollGo.transform.SetParent(body,false); var sr=scrollGo.GetComponent<RectTransform>(); sr.anchorMin=new Vector2(.08f,.21f); sr.anchorMax=new Vector2(.92f,.77f); sr.offsetMin=sr.offsetMax=Vector2.zero;
            scrollGo.GetComponent<Image>().color = new Color(1,1,1,.32f);
            var viewport=MakeRect("Viewport",scrollGo.transform,new Vector2(0,0),new Vector2(1,1)); viewport.gameObject.AddComponent<RectMask2D>();
            var contentGo=new GameObject("Content",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter)); contentGo.transform.SetParent(viewport,false);
            var content=contentGo.GetComponent<RectTransform>(); content.anchorMin=new Vector2(0,1); content.anchorMax=new Vector2(1,1); content.pivot=new Vector2(.5f,1); content.sizeDelta=new Vector2(0,0);
            var layout=contentGo.GetComponent<VerticalLayoutGroup>(); layout.padding=new RectOffset(14,14,14,14); layout.spacing=12; layout.childForceExpandHeight=false; layout.childForceExpandWidth=true;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            sr.GetComponent<ScrollRect>().viewport=viewport; sr.GetComponent<ScrollRect>().content=content; sr.GetComponent<ScrollRect>().vertical=true; sr.GetComponent<ScrollRect>().horizontal=false;
            for (int i=0;i<items.Length;i++)
            {
                int index=i; var row=Button(items[i].displayName, content, new Vector2(.5f,.5f), new Vector2(0,100), FestivalCatalog.Accent(festival), ()=>SelectItem(index));
                row.GetComponent<LayoutElement>().preferredHeight=108;
                var previewRect=MakeRect("3D decoration preview",row.transform,new Vector2(.09f,.5f),new Vector2(.09f,.5f)); previewRect.sizeDelta=new Vector2(72,72);
                var preview=previewRect.gameObject.AddComponent<RawImage>(); preview.raycastTarget=false;
                RenderDecorationThumbnail(items[i],preview,i);
            }
            statusText=Label(currentTemplate==null?"Choose a decoration, then tap Enter AR.":"Selected: "+items[currentItem].displayName+". In AR, tap a detected surface to place it.",.019f,new Vector2(.5f,.17f),ink);
            Button("Back", new Vector2(.27f,.12f), new Vector2(.37f,.06f), ink, ShowFestivals);
            Button("Enter AR", new Vector2(.72f,.12f), new Vector2(.43f,.06f), FestivalCatalog.Accent(festival), EnterAR);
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
            Label("Scan a surface", .035f, new Vector2(.5f,.93f), Color.white, FontStyle.Bold);
            statusText=Label("Scan a floor, table, or wall; tap the highlighted surface to place.", .021f, new Vector2(.5f,.86f), Color.white);
            Button("Switch decor", new Vector2(.5f,.13f), new Vector2(.42f,.06f), FestivalCatalog.Accent(festival), CycleItem);
            Button("↻ Rotate", new Vector2(.22f,.22f), new Vector2(.34f,.06f), ink, ()=>manipulator.RotateSelected());
            Button("＋ Resize", new Vector2(.60f,.22f), new Vector2(.34f,.06f), ink, ()=>manipulator.ResizeSelected());
            Button("Delete", new Vector2(.22f,.31f), new Vector2(.34f,.06f), new Color(.72f,.2f,.22f), ()=>manipulator.DeleteSelected());
            Button("Done", new Vector2(.70f,.31f), new Vector2(.34f,.06f), new Color(.15f,.57f,.36f), ShowPreview);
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
            Label("Your festive space",.028f,new Vector2(.5f,.93f),Color.white,FontStyle.Bold);
            Label("Tap capture to save a photo to your gallery.",.019f,new Vector2(.5f,.86f),Color.white);
            Button("Capture screenshot",new Vector2(.5f,.17f),new Vector2(.72f,.065f),FestivalCatalog.Accent(festival),()=>screenshots.Capture());
            Button("Choose another festival",new Vector2(.5f,.085f),new Vector2(.72f,.06f),ink,ShowFestivals);
            statusText=Label("",.022f,new Vector2(.5f,.25f),Color.white);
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
            Clear(); Backdrop(cream); Label("Saved designs",.055f,new Vector2(.5f,.88f),ink,FontStyle.Bold);
            Label(saved.Count==0?"Your captured designs will appear here.":"Saved on this device: "+saved.Count,.03f,new Vector2(.5f,.77f),ink);
            for(int i=0;i<Mathf.Min(saved.Count,7);i++)
                Label(System.IO.Path.GetFileName(saved[i]),.019f,new Vector2(.5f,.68f-i*.055f),ink);
            Button("Back",new Vector2(.5f,.14f),new Vector2(.38f,.06f),ink,ShowHome);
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
            var rect=MakeRect(value,body,anchor,anchor); rect.sizeDelta=new Vector2(body.rect.width*.9f,body.rect.height*.12f); rect.anchoredPosition=Vector2.zero;
            var t=rect.gameObject.AddComponent<Text>(); t.text=value; t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize=Mathf.RoundToInt(body.rect.height*normalizedSize); t.alignment=TextAnchor.MiddleCenter; t.color=color; t.fontStyle=style; t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Overflow; return t;
        }

        void Button(string label,Vector2 anchor,Vector2 size,Color color,UnityEngine.Events.UnityAction action)
        {
            // Screen-level button sizes are fractions of the canvas, not pixel dimensions.
            Vector2 canvasSize=body.rect.size;
            Button(label,body,anchor,new Vector2(canvasSize.x*size.x,canvasSize.y*size.y),color,action);
        }
        Button Button(string label,Transform parent,Vector2 anchor,Vector2 size,Color color,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject(label.Replace(" "," "),typeof(RectTransform),typeof(Image),typeof(Button),typeof(LayoutElement)); go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=anchor; rect.sizeDelta=size; rect.anchoredPosition=Vector2.zero;
            var image=go.GetComponent<Image>(); image.sprite=roundedSprite; image.type=Image.Type.Sliced; image.color=color; var button=go.GetComponent<Button>(); button.targetGraphic=image; button.onClick.AddListener(action);
            var textGo=new GameObject("Label",typeof(RectTransform),typeof(Text)); textGo.transform.SetParent(go.transform,false); var tr=textGo.GetComponent<RectTransform>(); tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=tr.offsetMax=Vector2.zero;
            var text=textGo.GetComponent<Text>(); text.text=label;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=Mathf.RoundToInt(body.rect.height*.027f);text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.fontStyle=FontStyle.Bold;
            return button;
        }

        void ButtonCard(string label,Vector2 anchor,Color color,UnityEngine.Events.UnityAction action)
        {
            Button(label,anchor,new Vector2(.82f,.17f),color,action);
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
            const int size=64, radius=15;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false); texture.name="Rounded UI sprite"; texture.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                int cx=x<radius?radius-1-x:(x>=size-radius?x-(size-radius):0);
                int cy=y<radius?radius-1-y:(y>=size-radius?y-(size-radius):0);
                bool corner=(x<radius||x>=size-radius)&&(y<radius||y>=size-radius);
                texture.SetPixel(x,y,!corner||(cx*cx+cy*cy<=radius*radius)?Color.white:new Color(1,1,1,0));
            }
            texture.Apply(); return Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(20,20,20,20));
        }
    }
}
