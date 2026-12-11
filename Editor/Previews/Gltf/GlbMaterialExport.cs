using System;
using GLTFast;
using GLTFast.Export;
using GLTFast.Logging;
using GLTFast.Schema;
using UnityEngine;
using UnityEngine.Rendering;
using Material = GLTFast.Schema.Material;
using Texture = UnityEngine.Texture;

namespace Unity.Pipeline.Editor.Previews
{
    // Converts URP Lit, Built-in Standard and Unlit materials as glTFast's StandardMaterialExport does, with textures
    // baked by GlbTextureBaker; other materials go to glTFast. Unlike glTFast, roughness and metallic are written as
    // the shader reads them, and with a metallic map roughness is 1 - smoothness x scale (URP's _Smoothness, Standard's
    // _GlossMapScale): glTFast read URP's hidden _GlossMapScale, 0, and exported mirrors.
    sealed class GlbMaterialExport : MaterialExportBase
    {
        static readonly int s_BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int s_ColorTexture = Shader.PropertyToID("_ColorTexture");
        static readonly int s_TintColor = Shader.PropertyToID("_TintColor");
        static readonly int s_BumpMap = Shader.PropertyToID("_BumpMap");
        static readonly int s_BumpScale = Shader.PropertyToID("_BumpScale");
        static readonly int s_EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int s_EmissionMap = Shader.PropertyToID("_EmissionMap");
        static readonly int s_OcclusionMap = Shader.PropertyToID("_OcclusionMap");
        static readonly int s_OcclusionStrength = Shader.PropertyToID("_OcclusionStrength");
        static readonly int s_MetallicGlossMap = Shader.PropertyToID("_MetallicGlossMap");
        static readonly int s_Glossiness = Shader.PropertyToID("_Glossiness");
        static readonly int s_GlossMapScale = Shader.PropertyToID("_GlossMapScale");

        readonly GlbExportScope m_Scope;
        readonly GlbTextureBaker m_Baker;
        readonly IMaterialExport m_Fallback = MaterialExport.GetDefaultMaterialExport();

        internal GlbMaterialExport(GlbExportScope scope)
        {
            m_Scope = scope;
            m_Baker = scope.Textures;
        }

        public override bool ConvertMaterial(UnityEngine.Material source, out Material material, IGltfWritable gltf, ICodeLogger logger)
        {
            if (!Handles(source))
                return m_Fallback.ConvertMaterial(source, out material, gltf, logger);

            material = new Material
            {
                name = source.name,
                pbrMetallicRoughness = new PbrMetallicRoughness { metallicFactor = 0, roughnessFactor = 1 },
            };
            SetAlphaMode(source, material);
            material.doubleSided = GlbMaterialConversion.IsDoubleSided(source);
            var usesAlpha = material.GetAlphaMode() != Material.AlphaMode.Opaque;

            var mainTexProperty = source.HasTexture(s_BaseMap) ? s_BaseMap : source.HasTexture(s_ColorTexture) ? s_ColorTexture : MainTexProperty;
            var mainTex = TextureAt(source, mainTexProperty);

            // URP Lit, Built-in Standard and Unlit sample every map with the main texture's tiling and offset.
            ExportEmission(source, material, mainTexProperty, gltf);
            ExportNormal(source, material, mainTexProperty, gltf);

            if (IsUnlit(source))
            {
                gltf.RegisterExtensionUsage(Extension.MaterialsUnlit);
                material.extensions = material.extensions ?? new MaterialExtensions();
                material.extensions.KHR_materials_unlit = new MaterialUnlit();
                if (GetUnlitColor(source, out var color))
                    material.pbrMetallicRoughness.BaseColor = color.linear;
                material.pbrMetallicRoughness.baseColorTexture = TextureInfo(mainTex, mainTex != null ? m_Baker.Color(mainTex, usesAlpha) : null, source, mainTexProperty, gltf);
                return true;
            }

            var pbr = material.pbrMetallicRoughness;
            pbr.BaseColor = BaseColor(source);
            pbr.baseColorTexture = TextureInfo(mainTex, mainTex != null ? m_Baker.Color(mainTex, usesAlpha) : null, source, mainTexProperty, gltf);

            var occlusion = TextureAt(source, s_OcclusionMap);
            if (IsPbrMetallicRoughness(source))
            {
                // A map that can't be read is left out, so its factor stands in rather than a full-intensity channel.
                var metalGloss = HasMetallicGlossMap(source) ? Readable(TextureAt(source, s_MetallicGlossMap)) : null;
                var albedoSmoothness = source.IsKeywordEnabled("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A") ? Readable(mainTex) : null;
                // URP Lit scales a map's smoothness by _Smoothness; Built-in Standard by _GlossMapScale. URP Lit also
                // declares _GlossMapScale, hidden, so _Smoothness is tested first.
                var smoothness = source.HasFloat(SmoothnessProperty) ? source.GetFloat(SmoothnessProperty)
                    : source.HasFloat(s_Glossiness) ? source.GetFloat(s_Glossiness) : 0.5f;
                var smoothnessScale = source.HasFloat(SmoothnessProperty) ? smoothness
                    : source.HasFloat(s_GlossMapScale) ? source.GetFloat(s_GlossMapScale) : 1f;

                pbr.metallicFactor = source.HasFloat(MetallicProperty) ? source.GetFloat(MetallicProperty) : 0;
                pbr.roughnessFactor = 1 - smoothness;
                var orm = metalGloss != null || albedoSmoothness != null
                    ? m_Baker.OcclusionRoughnessMetallic(metalGloss, occlusion, albedoSmoothness, smoothnessScale)
                    : null;
                // Null when its textures could not be read: the factors above stand in.
                if (orm != null)
                {
                    pbr.roughnessFactor = 1;
                    if (metalGloss != null)
                        pbr.metallicFactor = 1;
                    pbr.metallicRoughnessTexture = TextureInfo(metalGloss ?? albedoSmoothness, orm, source, mainTexProperty, gltf);
                    if (occlusion != null)
                        material.occlusionTexture = OcclusionInfo(pbr.metallicRoughnessTexture.index, source, mainTexProperty, gltf);
                    return true;
                }
            }

            var occlusionImage = occlusion != null ? m_Baker.OcclusionRoughnessMetallic(null, occlusion, null, 0) : null;
            if (occlusionImage != null)
                material.occlusionTexture = OcclusionInfo(AddTexture(occlusion, occlusionImage, gltf), source, mainTexProperty, gltf);
            return true;
        }

        Texture Readable(Texture texture) => texture != null && m_Baker.CanRead(texture) ? texture : null;

        // glTFast's SetAlphaModeAndCutoff, reading the threshold under the names Shader Graph gives it too, and checking
        // each property's type: a getter on a property of another type logs an error, which fails the import.
        static void SetAlphaMode(UnityEngine.Material source, Material material)
        {
            switch (source.GetTag("RenderType", false, ""))
            {
                case "TransparentCutout":
                    var cutoff = GlbMaterialConversion.AlphaClipCutoff(source);
                    if (cutoff >= 0f)
                        material.alphaCutoff = cutoff;
                    material.SetAlphaMode(Material.AlphaMode.Mask);
                    break;
                case "Transparent":
                case "Fade":
                    material.SetAlphaMode(Material.AlphaMode.Blend);
                    break;
                default:
                    material.SetAlphaMode(Material.AlphaMode.Opaque);
                    break;
            }
        }

        // glTFast's, with the property types checked.
        protected override bool GetUnlitColor(UnityEngine.Material source, out Color color)
        {
            color = source.HasColor(BaseColorProperty) ? source.GetColor(BaseColorProperty)
                : source.HasColor(ColorProperty) ? source.GetColor(ColorProperty) : Color.magenta;
            return source.HasColor(BaseColorProperty) || source.HasColor(ColorProperty);
        }

        // Materials whose textures sit in the slots this exporter reads. glTFast's own shaders store glTF's layout already.
        static bool Handles(UnityEngine.Material material)
        {
            var shader = material.shader != null ? material.shader.name : "";
            if (shader.StartsWith("Shader Graphs/glTF-", StringComparison.Ordinal) || shader.StartsWith("glTF/", StringComparison.Ordinal))
                return false;
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null && pipeline.GetType().Name.Contains("HDRenderPipeline"))
                return false;
            return material.HasTexture(s_BaseMap) || material.HasTexture(s_ColorTexture) || material.HasTexture(MainTexProperty);
        }

        // Only 2D textures are baked. glTF has no texture arrays: an array exports its first slice.
        Texture TextureAt(UnityEngine.Material source, int property)
        {
            var texture = source.HasTexture(property) ? GlbMaterialConversion.FlattenArray(source.GetTexture(property), m_Scope) : null;
            return texture != null && texture.dimension == TextureDimension.Tex2D ? texture : null;
        }

        static Color BaseColor(UnityEngine.Material source)
        {
            var color = source.HasColor(BaseColorProperty) ? source.GetColor(BaseColorProperty)
                : source.HasColor(ColorProperty) ? source.GetColor(ColorProperty) : Color.white;
            if (source.HasColor(s_TintColor))
            {
                // Particles use _TintColor, scaled by the whiteness of _Color.
                var white = 1f;
                if (source.HasColor(ColorProperty))
                {
                    var c = source.GetColor(ColorProperty);
                    white = (c.r + c.g + c.b) / 3f;
                }
                color = source.GetColor(s_TintColor) * white;
            }
            return color.linear;
        }

        void ExportEmission(UnityEngine.Material source, Material material, int mainTexProperty, IGltfWritable gltf)
        {
            if (!source.IsKeywordEnabled("_EMISSION"))
                return;
            if (source.HasColor(s_EmissionColor))
            {
                // glTF's emissive factor is linear, like the base color, and at most 1.
                var color = source.GetColor(s_EmissionColor).linear;
                var max = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
                if (max > 1f)
                    color = new Color(color.r / max, color.g / max, color.b / max, color.a);
                material.Emissive = color;
            }
            var texture = TextureAt(source, s_EmissionMap);
            if (texture != null)
                material.emissiveTexture = TextureInfo(texture, m_Baker.Color(texture, false), source, mainTexProperty, gltf);
        }

        void ExportNormal(UnityEngine.Material source, Material material, int mainTexProperty, IGltfWritable gltf)
        {
            if (!source.HasTexture(s_BumpMap) || !(source.IsKeywordEnabled("_NORMALMAP") || source.IsKeywordEnabled("_BUMPMAP")))
                return;
            var texture = TextureAt(source, s_BumpMap);
            var image = texture != null ? m_Baker.Normal(texture) : null;
            if (image == null)
                return;
            var info = new NormalTextureInfo { index = AddTexture(texture, image, gltf) };
            if (source.HasFloat(s_BumpScale))
                info.scale = source.GetFloat(s_BumpScale);
            ExportTextureTransform(info, source, mainTexProperty, gltf);
            material.normalTexture = info;
        }

        static OcclusionTextureInfo OcclusionInfo(int textureId, UnityEngine.Material source, int mainTexProperty, IGltfWritable gltf)
        {
            var info = new OcclusionTextureInfo { index = textureId };
            if (source.HasFloat(s_OcclusionStrength))
                info.strength = source.GetFloat(s_OcclusionStrength);
            ExportTextureTransform(info, source, mainTexProperty, gltf);
            return info;
        }

        static TextureInfo TextureInfo(Texture texture, GlbImage image, UnityEngine.Material source, int transformProperty, IGltfWritable gltf)
        {
            if (texture == null || image == null)
                return null;
            var info = new TextureInfo { index = AddTexture(texture, image, gltf) };
            ExportTextureTransform(info, source, transformProperty, gltf);
            return info;
        }

        static int AddTexture(Texture texture, GlbImage image, IGltfWritable gltf)
        {
            var imageId = gltf.AddImage(image);
            var samplerId = gltf.AddSampler(texture.filterMode, texture.wrapModeU, texture.wrapModeV);
            return gltf.AddTexture(imageId, samplerId);
        }

        static bool IsPbrMetallicRoughness(UnityEngine.Material material) =>
            material.HasFloat(MetallicProperty)
            && (HasMetallicGlossMap(material) || material.HasFloat(s_Glossiness) || material.HasFloat(SmoothnessProperty));

        // _METALLICGLOSSMAP for Built-in Standard, _METALLICSPECGLOSSMAP for URP Lit.
        static bool HasMetallicGlossMap(UnityEngine.Material material) =>
            material.IsKeywordEnabled("_METALLICGLOSSMAP") || material.IsKeywordEnabled("_METALLICSPECGLOSSMAP");
    }
}
