#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.IO;
using System.Collections;
using UnityEngine;

namespace VampireHunter.Crypt
{
    public static class CryptWallTorchBuildReview
    {
        public static IEnumerator Capture(CryptChapter chapter,string output)
        {
            Directory.CreateDirectory(output);var driver=chapter.GetComponent<CryptCombatDriver>();driver.Automated=true;driver.Capture(false);
            chapter.SetPreset(0);chapter.elite.enabled=false;chapter.Warp(new Vector3(-4.1f,0,17.9f));yield return View(driver,300,20,3.8f);Save(driver.Arena.view,Path.Combine(output,"04-reading-area.png"));
            chapter.Warp(new Vector3(-6.1f,0,18.2f));yield return View(driver,270,23,3.2f);Save(driver.Arena.view,Path.Combine(output,"04-wall-torch-close.png"));
            chapter.SetPreset(1);chapter.elite.enabled=false;chapter.Warp(new Vector3(-9.2f,0,48.2f));yield return View(driver,270,20,3.6f);Save(driver.Arena.view,Path.Combine(output,"05-wall-torch.png"));
            chapter.Warp(new Vector3(0,0,43));yield return View(driver,0,30,9);Save(driver.Arena.view,Path.Combine(output,"05-hall.png"));
        }
        static IEnumerator View(CryptCombatDriver driver,float yaw,float pitch,float distance)
        {
            driver.Arena.yaw=yaw;driver.Arena.pitch=pitch;driver.Arena.distance=distance;driver.Arena.CameraRig.Reset();
            for(int i=0;i<24;i++){driver.Arena.TickChapterCamera(.03f);yield return null;}
        }
        static void Save(Camera camera,string path)
        {
            var target=new RenderTexture(1600,1000,24);var previous=camera.targetTexture;var active=RenderTexture.active;
            camera.targetTexture=target;camera.Render();RenderTexture.active=target;var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
            camera.targetTexture=previous;RenderTexture.active=active;Object.Destroy(image);target.Release();Object.Destroy(target);
        }
    }
}
#endif
