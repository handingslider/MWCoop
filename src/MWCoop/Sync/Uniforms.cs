using MWCoop.Net;
using UnityEngine;

namespace MWCoop
{
    // Tenues temporaires : le profil partagé suffit, sans modifier les préférences du lanceur.
    static class Uniforms
    {
        public const int Offnik = 2, Rider17 = 3, Rider27 = 4;
        static readonly string[] shirts = { "rp_tck_field", "rp_tck_winter", "rp_offnik", "rp_pit17", "rp_pit27" };
        static readonly string[] pants = System.Array.ConvertAll(shirts, s => s + "_pants");
        static readonly string[] prefixes = System.Array.ConvertAll(shirts, s => s + "|");
        static readonly Material[] cache = new Material[shirts.Length * 2];
        public static int Count { get { return shirts.Length; } }
        static string oldShirt, oldPants;

        public static int Current { get { return Identify(Session.Me.Skin); } }
        public static int Identify(string s)
        {
            if (string.IsNullOrEmpty(s) || !s.StartsWith("rp_", System.StringComparison.Ordinal)) return -1;
            for (int i = 0; i < Count; i++)
                if (s == shirts[i] || s.StartsWith(prefixes[i], System.StringComparison.Ordinal)) return i;
            return -1;
        }

        public static void Wear(int index)
        {
            if (!Session.Active || Replay.Depth != 0 || index < -1 || index >= Count || index == Current) return;
            Looks.Look look = Looks.Parse(Session.Me.Skin);
            if (Current < 0) { oldShirt = look.Shirt; oldPants = look.Pants; }
            look.Shirt = index < 0 ? oldShirt ?? Looks.DefaultShirt : shirts[index];
            look.Pants = index < 0 ? oldPants ?? "" : pants[index];
            Session.Me.Skin = Looks.Compose(look);
            Session.SendProfile();
        }

        static readonly Color32[] field = {
            new Color32(103,108,67,255), new Color32(76,81,51,255), new Color32(153,145,100,255),
            new Color32(55,60,42,255), new Color32(120,107,74,255) };
        static readonly Color32[] winter = {
            new Color32(209,215,208,255), new Color32(167,177,174,255), new Color32(228,232,226,255),
            new Color32(87,100,101,255), new Color32(141,151,153,255) };

        // Motif numérique déterministe et écusson sur le devant de l'atlas 512 x 512.
        static readonly string[] badge = {
            "11111010001010001", "00100010001010010", "00100010001011100",
            "00100010001010010", "00100011111010001", "00000000001000000" };

        static void Camouflage(Color32[] pixels, int index)
        {
            Color32[] palette = index % 2 == 0 ? field : winter;
            var random = new System.Random(725 + index);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = palette[0];
            for (int i = 0; i < 1200; i++)
            {
                int x = random.Next(128), y = random.Next(128);
                Color32 tone = palette[random.Next(5)];
                for (int j = 0; j < 6; j++)
                {
                    x = (x + random.Next(-2, 3)) & 127;
                    y = (y + random.Next(-2, 3)) & 127;
                    for (int v = 0; v < 8; v++)
                        for (int u = 0; u < 8; u++)
                            pixels[((y * 4 + v) & 511) * 512 + ((x * 4 + u) & 511)] = tone;
                }
            }
            if (index < 2)
            {
                Color32 dark = new Color32(32,38,31,255), light = new Color32(236,229,196,255);
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 112; x++)
                    {
                        Color32 c = dark;
                        if (x >= 5 && x < 34 && y >= 6 && y < 26)
                            c = y < 16 ? new Color32(25,104,192,255) : new Color32(255,209,41,255);
                        if (x >= 39 && x < 107 && y >= 4 && y < 28 && badge[(y - 4) / 4][(x - 39) / 4] == '1') c = light;
                        pixels[(511 - 315 - y) * 512 + 131 + x] = c;
                    }
            }
        }

        public static Color32 RiderColor(int id)
        {
            return id == Rider17 ? new Color32(252, 75, 20, 255) : new Color32(0, 188, 222, 255);
        }

        static readonly int[] one = { 4, 12, 28, 4, 4, 4, 31 };
        static readonly int[] two = { 30, 3, 3, 6, 12, 24, 31 };
        static readonly int[] seven = { 31, 3, 6, 6, 12, 12, 12 };

        // Numéro sur la cuisse. Coordonnées depuis le haut de l'atlas.
        static void Number(Color32[] pixels, int id, int cx, int cy, int size)
        {
            for (int y = 0; y < size * 7; y++)
                for (int x = 0; x < size * 11; x++)
                {
                    int col = x / size, row = y / size;
                    if (col == 5) continue;
                    int[] digit = col > 5 ? seven : id == Rider17 ? one : two;
                    if ((digit[row] & (16 >> (col % 6))) == 0) continue;
                    int at = (511 - cy - y + size * 7 / 2) * 512 + cx + x - size * 11 / 2 + size - y / 4;
                    pixels[at - 1022] = new Color32(6, 10, 20, 255);
                    pixels[at] = new Color32(250, 248, 234, 255);
                }
        }

        static void Sportswear(Color32[] pixels, int id, bool trousers)
        {
            Color32 ink = new Color32(19, 22, 29, 255), white = new Color32(226, 230, 224, 255);
            Color32 mid = new Color32(41, 49, 61, 255), red = new Color32(141, 32, 47, 255);
            Color32 accent = RiderColor(id);
            Color32 cotton = id == Rider17 ? new Color32(49, 50, 54, 255) : new Color32(90, 96, 66, 255);
            for (int y = 0; y < 512; y++)
                for (int x = 0; x < 512; x++)
                {
                    int side = System.Math.Abs(x - 256);
                    int panel = side + y / 5;
                    Color32 c = ink;
                    if (id == Offnik)
                    {
                        int stripe = trousers ? side + y / 5 : y;
                        if (!trousers && (y > 292 && y < 335 || y > 140 && y < 180)) c = red;
                        int edge = trousers ? 152 : y > 245 ? 292 : 140;
                        if (stripe >= edge && stripe < edge + 13 && (stripe - edge) % 8 < 5) c = white;
                        // Sangle et sac en bandoulière.
                        if (!trousers && y > 247 && y < 452)
                        {
                            int d = System.Math.Abs(x - 278 + (y - 247));
                            if (d < 11) c = d < 8 ? mid : ink;
                            if (x > 77 && x < 180 && y > 370 && y < 432)
                                c = y < 375 || y > 427 || x < 82 || x > 175 ? ink : y == 388 ? white : mid;
                        }
                    }
                    else if (!trousers)
                    {
                        // Sweat en molleton, bord-côte, cordons et poche kangourou.
                        int dx = System.Math.Abs(x - 186);
                        int shade = ((x * 13 ^ y * 31 ^ x * y) & 7) - 3;
                        if (y > 450 && x < 342 || x < 68 && y < 123) shade -= x % 4 < 2 ? 10 : 4;
                        if (y > 365 && y < 438 && dx < System.Math.Min(89, 51 + y - 365))
                            shade -= y < 369 || y > 433 || dx > 47 + y - 365 ? 17 : 5;
                        c = new Color32((byte)(cotton.r + shade), (byte)(cotton.g + shade), (byte)(cotton.b + shade), 255);
                        if (y >= 280 && y < 343 && System.Math.Abs(dx - 20 - (y - 280) / 9) < 2)
                            c = y > 336 ? white : ink;
                    }
                    else
                    {
                        if ((panel & 127) < 60) c = mid;
                        if ((panel & 127) < 26 || side > 120 && y < 190) c = accent;
                        if ((panel & 127) >= 31 && (panel & 127) < 35) c = white;
                        if (y > 255 && y < 369 && side < 123)
                            c = y % 17 < 4 ? ink : mid;
                        if (x > 135 && x < 233 && y > 169 && y < 234) c = ink;
                    }
                    pixels[(511 - y) * 512 + x] = c;
                }
            if (id != Offnik && trousers) Number(pixels, id, 184, 201, 7);
        }

        static Texture2D Fabric(int id, bool trousers, string name)
        {
            var pixels = new Color32[512 * 512];
            if (id < Offnik) Camouflage(pixels, id + (trousers ? 2 : 0));
            else Sportswear(pixels, id, trousers);
            var texture = new Texture2D(512, 512, TextureFormat.RGBA32, true);
            texture.name = name;
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        public static Material Find(string name)
        {
            int id = System.Array.IndexOf(shirts, name);
            bool trousers = id < 0;
            if (trousers) id = System.Array.IndexOf(pants, name);
            if (id < 0) return null;
            int i = id + (trousers ? Count : 0);
            if (cache[i] != null) return cache[i];
            Material tpl = Avatar.FindMaterial(trousers ? "char_pants01" : "char_shirt01");
            if (tpl == null) return null;
            return cache[i] = new Material(tpl) { name = name, mainTexture = Fabric(id, trousers, name) };
        }
    }
}
