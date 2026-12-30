using System.IO;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Props.Editor
{
    /// <summary>
    /// Gözle kontrol: her seviye modelini ve dağıtılmış kırık kopyasını yan yana PNG'ye çizer (sahneye dokunmaz).
    /// <c>-executeMethod MrWashee.Props.Editor.TierDebrisPreview.Run -previewOut klasör</c> (<c>-nographics</c> olmadan).
    /// </summary>
    public static class TierDebrisPreview
    {
        [MenuItem("MrWashee/Kurulum/Props (seviye enkazı önizleme)")]
        public static void Run()
        {
            var args = System.Environment.GetCommandLineArgs();
            var at = System.Array.IndexOf(args, "-previewOut");
            var folder = at >= 0 && at + 1 < args.Length ? args[at + 1] : "Temp/TierDebris";
            Directory.CreateDirectory(folder);
            foreach (var model in TierDebrisSetup.Models.Keys)
            {
                Shot(model, Path.Combine(folder, "kirik-" + model + ".png"));
            }

            Debug.Log("[TierDebrisPreview] " + Path.GetFullPath(folder));
        }

        private static void Shot(string model, string file)
        {
            var preview = new PreviewRenderUtility();
            RenderTexture target = null;
            Texture2D image = null;
            try
            {
                var whole = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Project/Systems/Venue/Art/Kit/Models/" + model + ".fbx"));
                var broken = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(TierDebrisSetup.FracturedPath(model)));
                preview.AddSingleGO(whole);
                preview.AddSingleGO(broken);
                whole.transform.position = new Vector3(-1.1f, 0f, 0f);
                broken.transform.position = new Vector3(1.1f, 0f, 0f);
                var middle = broken.transform.position + Vector3.up * 0.45f;
                foreach (Transform piece in broken.transform)
                {
                    piece.position += (piece.position - middle) * 0.35f;
                }

                var camera = preview.camera;
                camera.transform.position = new Vector3(0f, 1.9f, -4.2f);
                camera.transform.LookAt(new Vector3(0f, 0.45f, 0f));
                camera.fieldOfView = 38f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 20f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.55f, 0.55f, 0.55f);
                preview.lights[0].intensity = 1.3f;
                preview.lights[0].transform.rotation = Quaternion.Euler(45f, -30f, 0f);
                preview.ambientColor = new Color(0.45f, 0.45f, 0.45f);
                target = new RenderTexture(1400, 700, 24, RenderTextureFormat.ARGB32);
                preview.BeginPreview(new Rect(0, 0, 1400, 700), GUIStyle.none);
                preview.Render(true);
                var result = preview.EndPreview();
                Graphics.Blit(result, target);
                RenderTexture.active = target;
                image = new Texture2D(1400, 700, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1400, 700), 0, 0);
                File.WriteAllBytes(file, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = null;
                if (target != null) Object.DestroyImmediate(target);
                if (image != null) Object.DestroyImmediate(image);
                preview.Cleanup();
            }
        }
    }
}
