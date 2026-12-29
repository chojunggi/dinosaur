using UnityEngine;
namespace HanbitPlans {
[ExecuteAlways,RequireComponent(typeof(Camera))]
public sealed class GalleryReflection:MonoBehaviour {
 public Renderer tiles,northTiles;
 Camera mirror;
 RenderTexture target;
 MaterialPropertyBlock props;
 void OnDisable(){
    if(tiles)tiles.SetPropertyBlock(null);
    if(northTiles)northTiles.SetPropertyBlock(null);
    if(mirror)Dispose(mirror.gameObject);
    if(target){target.Release();Dispose(target);}
 }
 static void Dispose(Object item){
    if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);
 }
 void OnPreCull(){
    var cam=GetComponent<Camera>();
    float z=cam.transform.position.z;
    if(z< -8.5f||z>42||cam.stereoEnabled)return;
    var floorRenderer=z>12?northTiles:tiles;
    if(!floorRenderer)return;
    if(!mirror){
        var go=new GameObject("Gallery reflection",typeof(Camera));
        go.hideFlags=HideFlags.HideAndDontSave;
        mirror=go.GetComponent<Camera>();mirror.enabled=false;
        props=new MaterialPropertyBlock();
    }
    int width=Application.isMobilePlatform?320:640;
    int height=Mathf.Clamp(Mathf.RoundToInt(width/cam.aspect),128,1024);
    if(!target||target.height!=height||target.width!=width){
        if(target){target.Release();Dispose(target);}
        target=new RenderTexture(width,height,16,RenderTextureFormat.DefaultHDR){
          hideFlags=HideFlags.HideAndDontSave,useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear};
    }
    mirror.CopyFrom(cam);mirror.enabled=false;mirror.targetTexture=target;
    mirror.allowMSAA=false;mirror.useOcclusionCulling=false;mirror.renderingPath=RenderingPath.Forward;
    const float floor=.008f;
    var mat=Matrix4x4.Translate(Vector3.up*2*floor)*Matrix4x4.Scale(new Vector3(1,-1,1));
    mirror.transform.position=mat.MultiplyPoint(cam.transform.position);
    mirror.worldToCameraMatrix=cam.worldToCameraMatrix*mat;
    var normal=mirror.worldToCameraMatrix.MultiplyVector(Vector3.up);
    var pos=mirror.worldToCameraMatrix.MultiplyPoint(new Vector3(0,.034f,0));
    mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(normal,pos)));
    bool old=GL.invertCulling;
    try{GL.invertCulling=!old;mirror.Render();}finally{GL.invertCulling=old;}
    props.SetTexture("_Mirror",target);floorRenderer.SetPropertyBlock(props);
 }
}
}
