using UnityEngine;

namespace MWCoop
{
    // Projection dans les UV du vrai panneau : le texte suit les déformations du fourgon.
    static class VanLettering
    {
        static Font font;
        const int Size = 64;

        internal static byte[] Raster(string text, out int width)
        {
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", Size);
            font.RequestCharactersInTexture(text, Size, FontStyle.Bold);
            var glyphs = new CharacterInfo[text.Length];
            width = 0;
            for (int i = 0; i < text.Length; i++)
            {
                font.GetCharacterInfo(text[i], out glyphs[i], Size, FontStyle.Bold);
                width += glyphs[i].advance;
            }
            if (width <= 0) return null;
            var mask = new byte[width * Size];
            // Rendre le texte avec le shader de sa police. Selon le pilote, une copie brute
            // de l'atlas Alpha8 par Blit donne des rectangles entièrement opaques.
            RenderTexture previous = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(width, Size, 0, RenderTextureFormat.ARGB32);
            Texture2D raster = new Texture2D(width, Size, TextureFormat.RGB24, false);
            GL.PushMatrix();
            try
            {
                RenderTexture.active = rt;
                GL.Clear(false, true, Color.black);
                GL.LoadPixelMatrix(0, width, 0, Size);
                font.material.SetPass(0);
                GL.Begin(GL.QUADS);
                GL.Color(Color.white);
                int pen = 0;
                foreach (CharacterInfo ch in glyphs)
                {
                    int left = pen + ch.minX, right = pen + ch.maxX, bottom = 14 + ch.minY, top = 14 + ch.maxY;
                    GL.TexCoord(ch.uvBottomLeft); GL.Vertex3(left, bottom, 0);
                    GL.TexCoord(ch.uvTopLeft); GL.Vertex3(left, top, 0);
                    GL.TexCoord(ch.uvTopRight); GL.Vertex3(right, top, 0);
                    GL.TexCoord(ch.uvBottomRight); GL.Vertex3(right, bottom, 0);
                    pen += ch.advance;
                }
                GL.End();
                raster.ReadPixels(new Rect(0, 0, width, Size), 0, 0, false);
                Color32[] data = raster.GetPixels32();
                for (int j = 0; j < data.Length; j++) mask[j] = data[j].r;
            }
            finally
            {
                GL.PopMatrix();
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(raster);
            }
            return mask;
        }

        public static void Print(MeshRenderer renderer, Transform root, Texture2D texture, Color32[] pixels, string text, Color32 ink)
        {
            Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            int width;
            byte[] mask = Raster(text, out width);
            if (mask == null || !mesh.isReadable) return;
            Vector3[] points = mesh.vertices;
            Vector2[] uv = mesh.uv;
            int[] triangles = mesh.GetTriangles(0);
            int w = texture.width, h = texture.height;
            Matrix4x4 toCar = root.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = toCar.MultiplyPoint3x4(points[i]);
                uv[i] = new Vector2(uv[i].x * w, uv[i].y * h);
            }
            float midZ = Game.Msc ? -1.27f : -1.65f, midY = Game.Msc ? 1.143f : .355f;
            float scale = Mathf.Min((Game.Msc ? 1.01f : 1.62f) / width, (Game.Msc ? .265f : .25f) / Size);
            float radius = Game.Msc ? .544f : width * scale * .5f;
            Color32 panel = VanPaint.Colors[VanPaint.Paint];
            int painted = 0;
            for (int j = 0; j < triangles.Length; j += 3)
            {
                int a = triangles[j], b = triangles[j + 1], c = triangles[j + 2];
                Vector3 p = points[a], q = points[b], r = points[c];
                if (Mathf.Max(p.z, Mathf.Max(q.z, r.z)) < midZ - radius || Mathf.Min(p.z, Mathf.Min(q.z, r.z)) > midZ + radius ||
                    Mathf.Max(p.y, Mathf.Max(q.y, r.y)) < midY - .20f || Mathf.Min(p.y, Mathf.Min(q.y, r.y)) > midY + .20f) continue;
                Vector2 origin = uv[a], u = uv[b] - origin, v = uv[c] - origin;
                float det = u.x * v.y - u.y * v.x;
                if (Mathf.Abs(det) < .001f) continue;
                int x0 = Mathf.Max(0, (int)Mathf.Min(origin.x, Mathf.Min(uv[b].x, uv[c].x)));
                int x1 = Mathf.Min(w - 1, (int)Mathf.Max(origin.x, Mathf.Max(uv[b].x, uv[c].x)));
                int y0 = Mathf.Max(0, (int)Mathf.Min(origin.y, Mathf.Min(uv[b].y, uv[c].y)));
                int y1 = Mathf.Min(h - 1, (int)Mathf.Max(origin.y, Mathf.Max(uv[b].y, uv[c].y)));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x + .5f - origin.x, dy = y + .5f - origin.y;
                        float s = (dx * v.y - dy * v.x) / det;
                        float t = (dy * u.x - dx * u.y) / det;
                        if (s < 0 || t < 0 || s + t > 1) continue;
                        Vector3 pos = p + (q - p) * s + (r - p) * t;
                        if (Mathf.Abs(pos.x) < (Game.Msc ? .69f : .85f)) continue;
                        // Recouvrir l'ancienne enseigne dans le renfoncement du panneau arrière.
                        if (Game.Msc && Mathf.Abs(pos.z - midZ) <= radius && Mathf.Abs(pos.y - midY) <= .193f)
                        {
                            panel.a = pixels[y*w+x].a;
                            pixels[y*w+x] = panel;
                        }
                        int col = Mathf.FloorToInt((pos.z - midZ) * Mathf.Sign(pos.x) / scale + width * .5f);
                        int row = Mathf.FloorToInt((pos.y - midY) / scale + Size * .5f);
                        if (col < 0 || col >= width || row < 0 || row >= Size) continue;
                        int alpha = mask[row * width + col];
                        if (alpha == 0) continue;
                        int k = y * w + x;
                        ink.a = pixels[k].a;
                        pixels[k] = Color32.Lerp(pixels[k], ink, alpha / 255f);
                        painted++;
                    }
            }
            Log.Info("fourgon : inscription, " + painted + " pixels");
        }
    }
}
