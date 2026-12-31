using System.Collections.Generic;
using MWCoop.Net;
using UnityEngine;

namespace MWCoop
{
    // Une décoration par partie. Le réseau ne transporte que deux indices et une ligne.
    static class VanPaint
    {
        public const int Limit = 24;
        public static readonly Color32[] Colors = {
            new Color32(245,244,236,255), new Color32(28,30,33,255), new Color32(114,123,132,255),
            new Color32(170,34,40,255), new Color32(239,101,32,255), new Color32(241,196,40,255),
            new Color32(92,101,65,255), new Color32(27,125,86,255), new Color32(29,165,175,255),
            new Color32(38,87,166,255), new Color32(109,64,155,255), new Color32(231,111,152,255)
        };
        public static string Model { get { return Game.Msc ? "Hayosiko" : "Bachglotz"; } }
        public static int Revision { get; private set; }
        public static int Paint { get { return colour < 0 ? 0 : colour; } }
        public static int Ink { get { return ink; } }
        public static string Text { get { return text; } }
        static int colour = -1, ink = 1;
        static string text = "";
        static bool pending;
        static float nextApply;
        static Transform van;
        static Material source, finish;
        static Texture2D surface;
        static readonly List<Renderer> panels = new List<Renderer>();

        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var b = new System.Text.StringBuilder(Limit);
            foreach (char c in s)
            {
                if (b.Length >= Limit) break;
                if (char.IsLetterOrDigit(c) || " .,-+!?№#&'’/():_".IndexOf(c) >= 0) b.Append(c);
            }
            return b.ToString().Trim();
        }

        static NetWriter Message()
        {
            return new NetWriter(Msg.VanPaint).U8(colour + 1).U8(ink).Str(text);
        }

        public static void Snapshot(Peer p)
        {
            if (Session.IsHost) Session.T.SendReliable(p, Message().ToArray());
        }

        public static void Receive(NetReader r)
        {
            if (Session.IsHost) return;
            int c = r.U8() - 1, i = r.U8();
            string s = r.Str();
            if (c >= Colors.Length || i >= Colors.Length || s.Length > Limit || s != Clean(s) ||
                s.Length > 0 && (c < 0 || c == i)) return;
            Change(c, i, s);
        }

        public static void Commit(int c, int i, string s)
        {
            if (!Session.Active || !Session.IsHost || Replay.Depth != 0 || c < -1 || c >= Colors.Length ||
                i < 0 || i >= Colors.Length || Time.realtimeSinceStartup < nextApply) return;
            if (c < 0) { i = 1; s = ""; }
            if (s.Length != 0 && i == c) return;
            if (Change(c, i, Clean(s)))
            {
                Session.Broadcast(Message(), true);
                nextApply = Time.realtimeSinceStartup + .6f;
            }
            else Revision++;
        }

        static bool Change(int c, int i, string s)
        {
            if (colour == c && ink == i && s == text) return false;
            colour = c; ink = i; text = s;
            Revision++;
            pending = true;
            return true;
        }

        public static void OnLevelLoaded()
        {
            Restore();
            if (!PlayerSync.InGame || !Session.Active)
            {
                colour = -1; ink = 1; text = "";
            }
            pending = colour >= 0;
            nextApply = 0;
            Revision++;
        }

        static void Restore()
        {
            foreach (Renderer r in panels)
            {
                if (r == null || source == null) continue;
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] == finish) mats[i] = source;
                r.sharedMaterials = mats;
            }
            panels.Clear();
            if (surface != null) Object.Destroy(surface);
            if (finish != null) Object.Destroy(finish);
            surface = null; source = finish = null; van = null;
        }

        public static void Update()
        {
            if (!PlayerSync.InGame || !Session.Active) return;
            if (!pending && (colour < 0 || van != null)) return;
            if (colour < 0) { Restore(); pending = false; return; }
            if (Time.realtimeSinceStartup < retry) return;
            retry = Time.realtimeSinceStartup + .5f;
            Transform root = VehicleSync.VanRoot();
            if (root == null) return;
            Restore();
            van = root;
            string key = Game.Msc ? "van_color" : "bachglotz_paint";
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer r in renderers)
            {
                if (r.name != "body") continue;
                foreach (Material m in r.sharedMaterials)
                    if (m != null && (m.name == key || m.name == key + " (Instance)")) { source = m; break; }
                if (source == null || source.mainTexture == null) continue;
                pending = false;
                Color32[] pixels;
                surface = Repaint(source.mainTexture, Colors[colour], out pixels);
                if (text.Length > 0) VanLettering.Print(r, root, surface, pixels, text, Colors[ink]);
                surface.SetPixels32(pixels);
                surface.Apply(true, true);
                finish = new Material(source) { name = key + " RP", mainTexture = surface };
                break;
            }
            if (finish == null) return;
            foreach (MeshRenderer r in renderers)
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int j = 0; j < mats.Length; j++)
                    if (mats[j] == source) { mats[j] = finish; changed = true; }
                if (!changed) continue;
                panels.Add(r);
                r.sharedMaterials = mats;
            }
            Log.Info("fourgon : peinture appliquée sur " + panels.Count + " éléments de " + Model);
        }
        static float retry;

        // Copie lisible d'une texture compressée du jeu.
        static Texture2D Read(Texture src, int w, int h)
        {
            RenderTexture prev = RenderTexture.active, rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, true);
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                return copy;
            }
            finally { RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
        }

        static Texture2D Repaint(Texture src, Color32 tint, out Color32[] pixels)
        {
            int w = Mathf.Clamp(src.width, 1024, 2048), h = Mathf.Clamp(w * src.height / src.width, 512, 2048);
            Texture2D dst = Read(src, w, h);
            pixels = dst.GetPixels32();
            // Les reliefs, les ombres et l'alpha de la peinture restent ceux du jeu.
            int[] histogram = new int[256];
            for (int j = 0; j < pixels.Length; j += 7)
            {
                Color32 p = pixels[j];
                histogram[System.Math.Max(p.r, System.Math.Max(p.g, p.b))]++;
            }
            int peak = 255, samples = 0;
            while (peak > 65 && (samples += histogram[peak]) < pixels.Length / 35) peak--;
            int[] red = new int[256], green = new int[256], blue = new int[256];
            for (int i = 0; i < 256; i++)
            {
                int highlight = System.Math.Max(i - peak, 0) / 2;
                red[i] = System.Math.Min(255, tint.r * i / peak + highlight);
                green[i] = System.Math.Min(255, tint.g * i / peak + highlight);
                blue[i] = System.Math.Min(255, tint.b * i / peak + highlight);
            }
            for (int j = 0; j < pixels.Length; j++)
            {
                Color32 p = pixels[j];
                int lum = System.Math.Max(p.r, System.Math.Max(p.g, p.b));
                if (lum < 28) continue;
                pixels[j] = new Color32((byte)red[lum], (byte)green[lum], (byte)blue[lum], p.a);
            }
            return dst;
        }
    }
}
