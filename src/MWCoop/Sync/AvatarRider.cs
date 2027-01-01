using UnityEngine;

namespace MWCoop
{
    public partial class Avatar
    {
        // Le profil conserve la corpulence choisie, meme pendant la tenue temporaire.
        internal static string BodyForSkin(string s)
        {
            int outfit = Uniforms.Identify(s);
            return outfit == Uniforms.Rider17 || outfit == Uniforms.Rider27 ? Looks.JuniorBody : Looks.Parse(s).Body;
        }

        internal bool MatchesBody(string s) { return skin == s || Body == BodyForSkin(s); }

        // Rapport des longueurs d'os de bodymesh_kid et du marcheur (bassin-tete : 60,55 / 70,23 cm).
        // Seules les translations des clips du marcheur sont a adapter, pas le maillage du jeu.
        const float JuniorBones = .862f;
        bool kidMesh;
        bool junior;
        Transform patch;
        static Material compass;

        static Material Compass()
        {
            if (compass != null) return compass;
            var tex = new Texture2D(192, 96, TextureFormat.RGBA32, true);
            var data = new Color32[192 * 96];
            Color32 black = new Color32(20, 25, 23, 255), gold = new Color32(220, 185, 92, 255);
            Color32 green = new Color32(68, 117, 72, 255);
            for (int y = 0; y < 96; y++)
                for (int x = 0; x < 192; x++)
                {
                    int a = Mathf.Abs(x - 96), b = Mathf.Abs(y - 48), r = a*a + b*b;
                    Color32 c = black;
                    if (a > 92 || b > 44) c = green;
                    if (r > 27*27 && r < 31*31 || r > 36*36 && r < 39*39) c = gold;
                    if (a + 5*b < 44 || b + 5*a < 44) c = (x > 96) == (y > 48) ? green : gold;
                    if (Mathf.Abs(a-b) < 2 && r < 25*25) c = green;
                    if ((a-80)*(a-80) + b*b < 64) c = new Color32(54, 59, 48, 255);
                    data[y*192+x] = c;
                }
            string[] glyphs = { "74717","72222","75557","57555","74647","72227","74717","44447","25755","57555","65556" };
            for (int i = 0; i < glyphs.Length; i++)
                for (int y = 0; y < 10; y++)
                    for (int x = 0; x < 6; x++)
                    {
                        if (((glyphs[i][y/2] - '0') & (4 >> (x/2))) == 0) continue;
                        int px = (i < 5 ? 24 + i*8 : 122 + (i-5)*8) + x;
                        data[(52-y)*192+px] = gold;
                    }
            tex.SetPixels32(data);
            tex.Apply(true,true);
            compass = new Material(Shader.Find("Unlit/Texture") ?? Shader.Find("Diffuse")) { mainTexture = tex };
            return compass;
        }

        void RiderGear()
        {
            if (!junior) return;
            Transform shoulder = Bone("shoulder_left"), elbow = Bone("arm_left");
            if (shoulder == null || elbow == null) return;
            if (patch == null)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "RP Stone Island";
                go.layer = shoulder.gameObject.layer;
                Collider col = go.GetComponent<Collider>();
                col.enabled = false;
                Object.Destroy(col);
                go.GetComponent<Renderer>().sharedMaterial = Compass();
                patch = go.transform;
                patch.SetParent(Root.transform,false);
                patch.localScale = new Vector3(.126f,.063f,1) * (kidMesh ? JuniorBones : 1f);
            }
            Vector3 up = (shoulder.position - elbow.position).normalized;
            Vector3 inward = Vector3.ProjectOnPlane(Root.transform.right - .52f * Root.transform.forward,up).normalized;
            if (inward.sqrMagnitude < .5f) inward = Root.transform.forward;
            patch.position = Vector3.Lerp(shoulder.position,elbow.position,.55f) - inward * (kidMesh ? .055f : .093f * Root.transform.localScale.x);
            patch.rotation = Quaternion.LookRotation(inward,up);
        }
    }
}
