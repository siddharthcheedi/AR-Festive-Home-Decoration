using System;
using System.Collections.Generic;
using UnityEngine;

namespace FestiveSpaces
{
    public enum Festival { Diwali, Christmas, Halloween }

    [Serializable]
    public class DecorationDefinition
    {
        public string displayName;
        public PrimitiveType shape;
        public Color color;
        public Vector3 scale;
        public bool emissive;
        public string modelResourcePath;

        public DecorationDefinition(string name, PrimitiveType primitive, Color tint, Vector3 size, bool glow = false, string modelPath = null)
        { displayName = name; shape = primitive; color = tint; scale = size; emissive = glow; modelResourcePath = modelPath; }
    }

    /// <summary>Festival catalogue. Imported models are optional so missing assets still get a visible placeholder.</summary>
    public static class FestivalCatalog
    {
        static readonly Dictionary<Color32, Material> FallbackMaterials = new Dictionary<Color32, Material>();

        public static string Title(Festival festival) => festival.ToString();
        public static Color Accent(Festival festival)
        {
            switch (festival)
            {
                case Festival.Diwali: return new Color(1f, .55f, .12f);
                case Festival.Christmas: return new Color(.15f, .67f, .42f);
                default: return new Color(.55f, .32f, .82f);
            }
        }

        public static DecorationDefinition[] Items(Festival festival)
        {
            switch (festival)
            {
                case Festival.Diwali: return new[] {
                    new DecorationDefinition("Clay diya", PrimitiveType.Cylinder, new Color(1f,.49f,.12f), new Vector3(.18f,.055f,.18f), false,
                        "DecorationModels/Diwali/clay-diwali-diya-lamp"),
                    new DecorationDefinition("Sky lantern", PrimitiveType.Cube, new Color(1f,.68f,.15f), new Vector3(.18f,.25f,.18f), false,
                        "DecorationModels/Diwali/Kenney/lantern"),
                    new DecorationDefinition("Marigold flower", PrimitiveType.Sphere, new Color(1f,.47f,.06f), new Vector3(.15f,.2f,.15f), false,
                        "DecorationModels/Diwali/orange-marigold-flower"),
                    new DecorationDefinition("Golden star", PrimitiveType.Sphere, new Color(1f,.78f,.2f), new Vector3(.16f,.16f,.16f), false,
                        "DecorationModels/Shared/christmas-tree-star-topper"),
                    new DecorationDefinition("Kalash", PrimitiveType.Cylinder, new Color(.72f,.19f,.12f), new Vector3(.16f,.18f,.16f), false,
                        "DecorationModels/Diwali/Kalash/source/KALASH"),
                    new DecorationDefinition("Lotus light", PrimitiveType.Sphere, new Color(1f,.28f,.55f), new Vector3(.2f,.08f,.2f), false,
                        "DecorationModels/Diwali/clay-diwali-diya-lamp")
                };
                case Festival.Christmas: return new[] {
                    new DecorationDefinition("Pine tree", PrimitiveType.Cylinder, new Color(.12f,.48f,.25f), new Vector3(.32f,.62f,.32f), false,
                        "DecorationModels/Christmas/PineTree/xmas_tree_3d"),
                    new DecorationDefinition("Gift box", PrimitiveType.Cube, new Color(.85f,.13f,.2f), new Vector3(.23f,.23f,.23f), false,
                        "DecorationModels/Christmas/GiftBox/model"),
                    new DecorationDefinition("Snow pal", PrimitiveType.Sphere, Color.white, new Vector3(.23f,.3f,.23f), false,
                        "DecorationModels/Christmas/Snowpal/model"),
                    new DecorationDefinition("Wreath", PrimitiveType.Cylinder, new Color(.1f,.47f,.23f), new Vector3(.3f,.3f,.08f), false,
                        "DecorationModels/Christmas/Kenney/Models/FBX format/wreath-decorated"),
                    new DecorationDefinition("Bauble", PrimitiveType.Sphere, new Color(.12f,.34f,.88f), new Vector3(.14f,.14f,.14f), false,
                        "DecorationModels/Christmas/Bauble/blue-christmas-ornament"),
                    new DecorationDefinition("Candy cane", PrimitiveType.Capsule, new Color(.86f,.10f,.14f), new Vector3(.09f,.28f,.09f), false,
                        "DecorationModels/Christmas/CandyCane/CandyCane"),
                    new DecorationDefinition("Gold star", PrimitiveType.Sphere, new Color(1f,.72f,.12f), new Vector3(.18f,.18f,.08f), false,
                        "DecorationModels/Shared/christmas-tree-star-topper"),
                    new DecorationDefinition("Holiday lights", PrimitiveType.Sphere, Color.white, new Vector3(.5f,.18f,.05f), false,
                        "DecorationModels/Christmas/Kenney/Models/FBX format/lights-colored")
                };
                default: return new[] {
                    new DecorationDefinition("Pumpkin", PrimitiveType.Sphere, new Color(1f,.34f,.04f), new Vector3(.3f,.25f,.3f), false,
                        "DecorationModels/Halloween/low-poly-jack-o-lantern"),
                    new DecorationDefinition("Friendly ghost", PrimitiveType.Capsule, Color.white, new Vector3(.2f,.32f,.2f), false,
                        "DecorationModels/Halloween/cute-cartoon-ghost"),
                    new DecorationDefinition("Skull", PrimitiveType.Sphere, new Color(.88f,.85f,.75f), new Vector3(.22f,.2f,.2f), false,
                        "DecorationModels/Halloween/cartoon-halloween-skull"),
                    new DecorationDefinition("Plastic spider", PrimitiveType.Sphere, new Color(.12f,.12f,.16f), new Vector3(.22f,.22f,.22f), false,
                        "DecorationModels/Halloween/plastic-spider"),
                    new DecorationDefinition("Witch potion", PrimitiveType.Cylinder, new Color(.32f,.78f,.27f), new Vector3(.13f,.22f,.13f), false,
                        "DecorationModels/Halloween/witch-potion-bottle"),
                    new DecorationDefinition("Brass candle holder", PrimitiveType.Cylinder, new Color(.9f,.77f,.48f), new Vector3(.1f,.22f,.1f), false,
                        "DecorationModels/Halloween/brass-candle-holder"),
                    new DecorationDefinition("Black cat", PrimitiveType.Sphere, new Color(.14f,.12f,.18f), new Vector3(.21f,.18f,.26f), false,
                        "DecorationModels/Halloween/black-cat-figurine")
                };
            }
        }

        public static GameObject CreateDecoration(DecorationDefinition item)
        {
            if (!string.IsNullOrEmpty(item.modelResourcePath))
            {
                var model = Resources.Load<GameObject>(item.modelResourcePath);
                if (model != null) return CreateImportedDecoration(item, model);
                Debug.LogWarning("Decoration model was not found at Resources/" + item.modelResourcePath + ". " +
                    "Run Festive Spaces > Create Starter AR Scene to generate a usable fallback prefab for " + item.displayName + ".");
            }

            string key = item.displayName.Replace(" ", "");
            var prefab = Resources.Load<GameObject>("Decorations/" + key);
            if (prefab != null)
            {
                var instance = UnityEngine.Object.Instantiate(prefab);
                if (instance.GetComponent<DecorationInstance>() == null) instance.AddComponent<DecorationInstance>();
                return instance;
            }
            return CreatePrimitiveDecoration(item);
        }

        static GameObject CreateImportedDecoration(DecorationDefinition item, GameObject modelAsset)
        {
            // A wrapper keeps selection and placement consistent for OBJ/FBX roots with arbitrary hierarchies.
            var root = new GameObject(item.displayName);
            root.AddComponent<DecorationInstance>();
            var model = UnityEngine.Object.Instantiate(modelAsset, root.transform, false);
            model.name = modelAsset.name;
            ApplyFallbackMaterials(model, item.color);

            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogWarning("Decoration model " + item.modelResourcePath + " has no renderers; using the primitive fallback for " + item.displayName + ".");
                UnityEngine.Object.Destroy(root);
                return CreatePrimitiveDecoration(item);
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            Vector3 size = bounds.size;
            if (size.x < .001f || size.y < .001f || size.z < .001f)
            {
                UnityEngine.Object.Destroy(root);
                return CreatePrimitiveDecoration(item);
            }

            // Fit within the requested physical dimensions without stretching the model.
            float uniformScale = Mathf.Min(item.scale.x / size.x, item.scale.y / size.y, item.scale.z / size.z);
            model.transform.localScale = Vector3.one * uniformScale;
            model.transform.localPosition = new Vector3(-bounds.center.x * uniformScale, -bounds.min.y * uniformScale, -bounds.center.z * uniformScale);

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            var selectionCollider = root.AddComponent<BoxCollider>();
            selectionCollider.center = bounds.center;
            selectionCollider.size = new Vector3(Mathf.Max(bounds.size.x, .025f), Mathf.Max(bounds.size.y, .025f), Mathf.Max(bounds.size.z, .025f));
            return root;
        }

        /// <summary>
        /// Some downloaded models arrive with a generic white/gray material or no material.
        /// Tint only those untextured defaults so real model textures and colored materials survive.
        /// </summary>
        static void ApplyFallbackMaterials(GameObject model, Color fallbackColor)
        {
            foreach (Renderer itemRenderer in model.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = itemRenderer.sharedMaterials;
                // FBX imports often split one gray/default model material across several slots.
                // Tint the renderer when every slot is untextured and low-saturation.
                bool allSlotsUntexturedNeutral = materials.Length > 0;
                for (int i = 0; i < materials.Length && allSlotsUntexturedNeutral; i++)
                    allSlotsUntexturedNeutral = IsUntexturedNeutral(materials[i]);
                bool changed = false;

                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    bool missingMaterial = material == null;
                    bool genericUntexturedMaterial = material != null &&
                        !HasAlbedoTexture(material) && IsGenericMaterialName(material.name);

                    bool neutralModelMaterial = allSlotsUntexturedNeutral && material != null && !HasAlbedoTexture(material);
                    if (missingMaterial || genericUntexturedMaterial || neutralModelMaterial)
                    {
                        Color tint = material == null || genericUntexturedMaterial
                            ? fallbackColor
                            : PreserveMaterialShade(GetMaterialColor(material), fallbackColor);
                        materials[i] = GetFallbackMaterial(tint);
                        changed = true;
                    }
                }

                if (materials.Length == 0)
                {
                    itemRenderer.sharedMaterial = GetFallbackMaterial(fallbackColor);
                }
                else if (changed)
                {
                    itemRenderer.sharedMaterials = materials;
                }
            }
        }

        static bool HasAlbedoTexture(Material material)
        {
            return (material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") != null) ||
                   (material.HasProperty("_MainTex") && material.GetTexture("_MainTex") != null) ||
                   (material.HasProperty("_BaseColorMap") && material.GetTexture("_BaseColorMap") != null);
        }

        static bool IsUntexturedNeutral(Material material)
        {
            if (material == null || HasAlbedoTexture(material)) return false;
            Color.RGBToHSV(GetMaterialColor(material), out _, out float saturation, out _);
            return saturation < .25f;
        }

        static Color GetMaterialColor(Material material)
        {
            return material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") :
                material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
        }

        static Color PreserveMaterialShade(Color source, Color festivalTint)
        {
            Color.RGBToHSV(festivalTint, out float hue, out float saturation, out _);
            Color.RGBToHSV(source, out _, out _, out float value);
            // Retain dark/light details while replacing the unwanted gray hue.
            return Color.HSVToRGB(hue, saturation, Mathf.Clamp(value, .22f, 1f));
        }

        static bool IsGenericMaterialName(string materialName)
        {
            if (string.IsNullOrWhiteSpace(materialName)) return true;
            string name = materialName.Trim().ToLowerInvariant();
            return name.StartsWith("default") || name == "material" || name.StartsWith("material.") ||
                   name.StartsWith("material_") || name.StartsWith("material ") || name == "mat" ||
                   name.StartsWith("mat.") || name.StartsWith("mat_") || name == "lambert1" ||
                   name.StartsWith("lambert");
        }

        static Material GetFallbackMaterial(Color color)
        {
            Color32 key = color;
            if (FallbackMaterials.TryGetValue(key, out Material existing) && existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null)
            {
                Debug.LogWarning("Could not find a supported shader for a decoration's fallback color.");
                return null;
            }

            var material = new Material(shader) { name = "Festive decoration fallback material" };
            material.color = color;
            FallbackMaterials[key] = material;
            return material;
        }

        public static GameObject CreatePrimitiveDecoration(DecorationDefinition item)
        {
            var root = GameObject.CreatePrimitive(item.shape);
            root.name = item.displayName;
            root.transform.localScale = item.scale;
            var renderer = root.GetComponent<Renderer>();
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            material.color = item.color;
            if (item.emissive && material.HasProperty("_EmissionColor"))
            { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", item.color * .65f); }
            renderer.material = material;
            root.AddComponent<DecorationInstance>();
            return root;
        }
    }

    public class DecorationInstance : MonoBehaviour
    {
        const float MinScaleFactor = .3f;
        const float MaxScaleFactor = 3.5f;
        Vector3 originalScale;
        float scaleFactor = 1f;
        bool scaleInitialized;

        void Awake()
        {
            originalScale = transform.localScale;
            scaleInitialized = true;
        }

        /// <summary>Scales the whole decoration proportionally, preserving its original dimensions.</summary>
        public void ScaleBy(float multiplier)
        {
            if (multiplier <= 0f) return;
            if (!scaleInitialized)
            {
                originalScale = transform.localScale;
                scaleInitialized = true;
            }

            scaleFactor = Mathf.Clamp(scaleFactor * multiplier, MinScaleFactor, MaxScaleFactor);
            transform.localScale = originalScale * scaleFactor;
        }
    }
}
