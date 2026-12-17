using UnityEngine;

namespace DinoPark
{
    public enum Place { Nature, City, Ocean, Museum }

    /// <summary>Light, sky, fog and which set is visible. Feeds the DinoPark shaders.</summary>
    
    public class ParkEnvironment : MonoBehaviour
    {
        public Light sun;
        public Texture2D sky;
        public Material skybox;
        public GameObject city, nature, ocean, gallery;
        [Header("Average light of the sky picture (filled in by the builder)")]
        [ColorUsage(false, true)] public Color skyUp, skySide, skyDown;
        public Place place = Place.City;

        Camera cam;
        float density = .021f;

        void OnEnable() => Apply(place);
#if UNITY_EDITOR
        void OnValidate() { if (isActiveAndEnabled) Globals(); }
#endif

        public void Apply(Place p, Camera main = null)
        {
            place = p;
            if (main) cam = main;
            if (city) city.SetActive(p == Place.City);
            if (nature) nature.SetActive(p == Place.Nature);
            if (ocean) ocean.SetActive(p == Place.Ocean);
            if (gallery) gallery.SetActive(p == Place.Museum);
            if (cam)
            {
                cam.clearFlags = p == Place.Museum || p == Place.Ocean ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
                cam.backgroundColor = Hex(p == Place.Ocean ? 0x06394c : 0x14212b);
            }
            if (sun)
            {
                sun.color = Hex(p == Place.Ocean ? 0xa1ebff : 0xffe1ae);
                sun.intensity = (p == Place.Ocean ? 3.8f : 3.2f) / Mathf.PI;
            }
            if (cam && skybox) { var box=cam.GetComponent<Skybox>(); if(!box) box=cam.gameObject.AddComponent<Skybox>(); box.material=skybox; }
            Globals();
        }

        public void SetFogDensity(float d) { density = d; Fog(); }

        void Globals()
        {
            float env = place == Place.Ocean ? .18f : place == Place.Museum ? .13f : .43f;
            Shader.SetGlobalTexture("_SkyTex", sky);
            Shader.SetGlobalFloat("_ParkEnvIntensity", env);
            Shader.SetGlobalVector("_ParkEnvUp", (Vector4)skyUp * env);
            Shader.SetGlobalVector("_ParkEnvSide", (Vector4)skySide * env);
            Shader.SetGlobalVector("_ParkEnvDown", (Vector4)skyDown * env);
            Shader.SetGlobalVector("_ParkHemiSky", Linear(0xe2efff, 1.05f));
            Shader.SetGlobalVector("_ParkHemiGround", Linear(0xe5be96, 1.05f));
            Shader.SetGlobalVector("_ParkRimDir", new Vector4(5, 6, -7, 0));
            Shader.SetGlobalVector("_ParkRimColor", place == Place.Museum ? Linear(0xffcf90, 2.35f) : Vector4.zero);
            Shader.SetGlobalVector("_ParkFillColor", Linear(place == Place.Ocean ? 0x89d5eb : 0xffdeb2, 2.1f));
            Fog();
        }

        void Fog()
        {
            int c = place == Place.Ocean ? 0x10566b : place == Place.Museum ? 0x162633 : place == Place.City ? 0xbdcbd1 : 0xc3b690;
            Vector4 v = Hex(c).linear; v.w = density;
            Shader.SetGlobalVector("_ParkFogColor", v);
        }

        static Vector4 Linear(int hex, float intensity) { Vector4 v = Hex(hex).linear; return v * (intensity / Mathf.PI); }
        public static Color Hex(int h) => new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255);
    }
}


