using UnityEngine;

namespace HanbitMuseum
{
    // Built-in pipeline. The museum also has unlit exhibits, so light the final image
    // inside the beam instead of assuming every renderer accepts additional lights.
    [RequireComponent(typeof(Camera))]
    public sealed class ExplorerLens : MonoBehaviour
    {
        Material lens;
        Light beam;
        Camera view;

        public void Aim(Vector2 screen, float zoom, bool torch)
        {
            if(!view) view=GetComponent<Camera>();
            if(!lens)
            {
                var shader=Resources.Load<Shader>("ExplorerLens");
                if(!shader || !shader.isSupported) return;
                lens=new Material(shader);
            }
            enabled=true;
            var uv=view.ScreenToViewportPoint(screen);
            lens.SetVector("_Focus",new Vector4(uv.x,uv.y,view.aspect,torch?0:zoom));
            if(torch && !beam)
            {
                var go=new GameObject("Explorer light");
                go.transform.SetParent(transform,false);
                beam=go.AddComponent<Light>();
                beam.type=LightType.Spot;
                beam.range=32;
                beam.spotAngle=27;
                beam.intensity=2.2f;
                beam.color=new Color(1,.92f,.74f);
            }
            if(beam)
            {
                beam.enabled=torch;
                if(torch) beam.transform.rotation=Quaternion.LookRotation(view.ScreenPointToRay(screen).direction);
            }
        }

        void OnRenderImage(RenderTexture src,RenderTexture dst)
        {
            if(lens) Graphics.Blit(src,dst,lens);
            else Graphics.Blit(src,dst);
        }

        void OnDisable() { if(beam) beam.enabled=false; }
        void OnDestroy()
        {
            if(lens) Destroy(lens);
            if(beam) Destroy(beam.gameObject);
        }
    }
}
