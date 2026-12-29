using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

[Serializable,PostProcess(typeof(CaveContactRenderer),PostProcessEvent.BeforeStack,"Hanbit/Contact Shadows")]
public sealed class CaveContact : PostProcessEffectSettings {
    public ShaderParameter shader=new ShaderParameter();
    public FloatParameter strength=new FloatParameter {value=.32f};
}
[Serializable] public sealed class ShaderParameter:ParameterOverride<Shader>{}
public sealed class CaveContactRenderer:PostProcessEffectRenderer<CaveContact>{
    public override DepthTextureMode GetCameraFlags()=>DepthTextureMode.Depth;
    public override void Render(PostProcessRenderContext context){
        var sheet=context.propertySheets.Get(settings.shader.value);
        var sun=RenderSettings.sun;
        Vector3 dir=context.camera.worldToCameraMatrix.MultiplyVector(sun?-sun.transform.forward:new Vector3(-.55f,.8f,-.32f));
        sheet.properties.SetVector("_Ray",new Vector4(dir.x,dir.y,dir.z,settings.strength));
        context.command.BlitFullscreenTriangle(context.source,context.destination,sheet,0);
    }
}
