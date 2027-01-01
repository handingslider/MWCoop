using System.IO;
using MWCoop.Net;
using UnityEngine;
using Act = MWCoop.Roleplay.Action;

namespace MWCoop
{
    // Objets F4 : uniquement le rendu, sans reprendre les automates ou les collisions du jeu.
    static class RoleplayItems
    {
        const int Width = 768, Height = 512;
        static Color32[] licence;
        static Mesh policeSign;
        static Material policeMaterial, atlas;
        static readonly Mesh[] meshes = new Mesh[4];
        const string ResourcesPrefix = "MWCoop.roleplay.";

        // Le permis n'existe que dans MainMenu, même quand on choisit Continuer.
        // Garder uniquement une copie du fond vierge, jamais la photo ni la saisie du menu.
        public static void RememberLicence()
        {
            if (licence != null) return;
            GameObject go = Game.FindStatic("Licence/Card/mesh");
            Renderer r = go != null ? go.GetComponent<Renderer>() : null;
            if (r == null || r.sharedMaterial == null || r.sharedMaterial.mainTexture == null) return;
            // Unity 5 peut réutiliser la texture après le changement de scène : conserver les pixels.
            RenderTexture prev = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(Width, Height, 0);
            var copy = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            try
            {
                Graphics.Blit(r.sharedMaterial.mainTexture, rt);
                RenderTexture.active = rt;
                copy.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                licence = copy.GetPixels32();
            }
            catch (System.Exception e) { Log.Warn("fond du permis RP : " + e.Message); }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(copy);
            }
        }

        static bool PoliceSign()
        {
            if (policeSign != null && policeMaterial != null) return true;
            GameObject cops = Game.FindStatic("TRAFFIC/Police/Checkpoints/Cops");
            if (cops == null) return false;
            foreach (MeshFilter mf in cops.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.sharedMesh.name != "sign_police") continue;
                Renderer r = mf.GetComponent<Renderer>();
                if (r == null || r.sharedMaterial == null) continue;
                policeSign = mf.sharedMesh;
                policeMaterial = r.sharedMaterial;
                return true;
            }
            return false;
        }

        // Modèles originaux de run/objets/roleplay.py. Un maillage et une matière partagés par tous les avatars.
        static Material Atlas()
        {
            if (atlas != null) return atlas;
            using (Stream s = typeof(RoleplayItems).Assembly.GetManifestResourceStream(ResourcesPrefix + "items.png"))
            using (var reader = new BinaryReader(s))
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGB24, true);
                texture.LoadImage(reader.ReadBytes((int)s.Length));
                texture.wrapMode = TextureWrapMode.Clamp;
                atlas = new Material(Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Diffuse")) { mainTexture = texture };
            }
            return atlas;
        }

        public static GameObject Create(Act action, Transform parent, int layer)
        {
            var go = new GameObject("RP " + action) { layer = layer };
            go.transform.SetParent(parent, false);
            if (action == Act.Sign && PoliceSign())
            {
                // Le manche pointe vers +Z, la face STOP POLIISI vers -X. Origine dans la poignée.
                var sign = new GameObject("police_stop_sign") { layer = layer };
                sign.transform.SetParent(go.transform, false);
                sign.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.left);
                sign.AddComponent<MeshFilter>().sharedMesh = policeSign;
                sign.AddComponent<MeshRenderer>().sharedMaterial = policeMaterial;
            }
            else
            {
                int i = (int)action - (int)Act.Card;
                string file = action == Act.Sign ? "stop" : action.ToString().ToLowerInvariant();
                if (meshes[i] == null) meshes[i] = SleepingBags.LoadMesh(ResourcesPrefix + file + ".mwm", .001f);
                go.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                go.AddComponent<MeshRenderer>().sharedMaterial = Atlas();
            }
            return go;
        }

        // Les champs du permis sont des TextMesh dans le menu. Inscrire ici le pseudo et le numéro
        // de session déjà connus, sans donnée supplémentaire sur le réseau ni texte riche.
        static void Print(Texture2D t, string text, int x, int y, int maxWidth)
        {
            if (string.IsNullOrEmpty(text)) return;
            int width;
            byte[] mask = VanLettering.Raster(text, out width);
            if (mask == null) return;
            int height = mask.Length / width;
            int w = Mathf.Min(maxWidth, width / 2), h = height / 2;
            Color[] pixels = t.GetPixels(x, y, w, h);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                    pixels[j*w+i] = Color.Lerp(pixels[j*w+i], Color.black, mask[2*j*width+i*width/w] / 255f);
            t.SetPixels(x, y, w, h, pixels);
        }

        static void Portrait(Texture2D t, string skin, string body)
        {
            Avatar a = Avatar.CreatePreview("MWCoop-PhotoPermis", Studio.PreviewLayer, body);
            if (a == null) return;
            RenderTexture prev = RenderTexture.active;
            RenderTexture photo = RenderTexture.GetTemporary(264, 272, 24);
            try
            {
                a.Root.transform.position = Studio.OtherPivot + Vector3.right * 10f;
                a.PreviewSkin(skin);
                a.PoseStanding(0f);
                if (a.HeadBone == null) return;
                Vector3 at = a.HeadBone.position + a.HeadDelta + Vector3.up * .055f;
                if (!Studio.RenderPreview(at + Vector3.forward, at, 28f, .1f, 2f, photo, new Color(.65f, .72f, .77f))) return;
                RenderTexture.active = photo;
                t.ReadPixels(new Rect(0, 0, photo.width, photo.height), 495, 86, false);
            }
            finally
            {
                a.Root.SetActive(false);
                a.Destroy();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(photo);
            }
        }

        // Une seule impression par profil, lors de la première présentation de la carte.
        public static Texture2D Licence(PlayerInfo player, string body, MeshRenderer renderer)
        {
            var card = new Texture2D(Width, Height, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp };
            try
            {
                if (licence != null) card.SetPixels32(licence);
                else
                {
                    var blank = new Color32[Width * Height];
                    for (int i = 0; i < blank.Length; i++) blank[i] = new Color32(255, 220, 220, 255);
                    card.SetPixels32(blank);
                }
                Print(card, player.Name, 146, 403, 330);
                Print(card, (Game.Msc ? "MSCoop" : "MWCoop") + " #" + player.Id, 146, 326, 330);
                Portrait(card, player.Skin, body);
            }
            catch (System.Exception e) { Log.Warn("permis RP : " + e.Message); }
            card.Apply(true, true);
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", card);
            renderer.SetPropertyBlock(block);
            return card;
        }
    }
}
