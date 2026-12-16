using UnityEngine;

public static class HarbourLight
{
    static Light sun;
    public static int tier;
    public static readonly string[] Names={"СРЕДНЕЕ","ВЫСОКОЕ","УЛЬТРА"};
    public static void Setup(Camera camera){
        sun=new GameObject("Северный порт • солнце").AddComponent<Light>();
        sun.type=LightType.Directional;
        sun.shadowBias=.028f;
        sun.shadowNormalBias=.23f;
        sun.shadowStrength=.82f;
        RenderSettings.sun=sun;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.62f,.71f,.83f);
        RenderSettings.ambientEquatorColor=new Color(.43f,.46f,.49f);
        RenderSettings.ambientGroundColor=new Color(.23f,.22f,.2f);
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        camera.renderingPath=RenderingPath.Forward;
        camera.allowMSAA=true;
        camera.allowDynamicResolution=false;
        Apply(PlayerPrefs.GetInt("HarbourVisuals",Application.isMobilePlatform?0:1));
    }
    public static void Weather(int chapter){
        bool grey=chapter==1;
        sun.color=grey?new Color(.87f,.92f,1):new Color(1,.82f,.61f);
        sun.intensity=grey?.87f:1.42f;
        sun.transform.rotation=Quaternion.Euler(grey?48:26,chapter==2?-52:61,0);
        RenderSettings.fogColor=grey?new Color(.51f,.57f,.61f):new Color(.68f,.72f,.74f);
        RenderSettings.fogDensity=grey?.0084f:.0052f;
    }
    public static void Apply(int value){
        tier=Mathf.Clamp(value,0,2);
        if(Application.isMobilePlatform){
            QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
            QualitySettings.antiAliasing=tier==0?0:2;
            QualitySettings.shadows=tier==0?ShadowQuality.Disable:ShadowQuality.HardOnly;
            QualitySettings.shadowResolution=ShadowResolution.Low;
            QualitySettings.shadowCascades=0;
            QualitySettings.shadowDistance=24;
            sun.shadows=tier==0?LightShadows.None:LightShadows.Hard;
            PortWorld.detailDistance=0;
            PlayerPrefs.SetInt("HarbourVisuals",tier);
            return;
        }
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
        QualitySettings.antiAliasing=2<<tier;
        QualitySettings.globalTextureMipmapLimit=0;
        QualitySettings.shadows=ShadowQuality.All;
        QualitySettings.shadowResolution=tier==2?ShadowResolution.VeryHigh:ShadowResolution.High;
        QualitySettings.shadowCascades=tier==0?2:4;
        QualitySettings.shadowDistance=45+tier*23;
        sun.shadows=tier==0?LightShadows.Hard:LightShadows.Soft;
        PortWorld.detailDistance=15+tier*16;
        PlayerPrefs.SetInt("HarbourVisuals",tier);
    }
}
