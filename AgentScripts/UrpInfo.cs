using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class UrpInfo
{
    public static string Get()
    {
        var a = (GraphicsSettings.currentRenderPipeline ?? UnityEngine.QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
        if (a == null) return "Ingen URP-asset";
        return $"asset={a.name} renderScale={a.renderScale} upscaling={a.upscalingFilter} hdr={a.supportsHDR} msaa={a.msaaSampleCount} qualityRP={(UnityEngine.QualitySettings.renderPipeline != null ? UnityEngine.QualitySettings.renderPipeline.name : "-")}";
    }
    public static string Fix()
    {
        var a = (GraphicsSettings.currentRenderPipeline ?? UnityEngine.QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
        a.renderScale = 1f;
        a.upscalingFilter = UpscalingFilterSelection.Point;
        a.supportsHDR = false;
        a.msaaSampleCount = 1;
        UnityEditor.EditorUtility.SetDirty(a);
        UnityEditor.AssetDatabase.SaveAssets();
        return Get();
    }
}
