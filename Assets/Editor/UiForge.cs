using UnityEditor;
using UnityEngine;

namespace Y2555.EditorTools
{
    /// <summary>Zeichnet die Formen und Symbole des HUD.</summary>
    public static class UiForge
    {
        delegate float Sdf(Vector2 p);   // p in -1..1, Rückgabe: Deckung 0..1

        static float Aa(float d, float px) => Mathf.Clamp01(0.5f - d / px);
        static float Circle(Vector2 p, float r) => p.magnitude - r;
        static float Box(Vector2 p, Vector2 b, float round)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + Vector2.one * round;
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
        }
        static float Segment(Vector2 p, Vector2 a, Vector2 b, float w)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
            return (pa - ba * h).magnitude - w;
        }

        static Sprite Make(string name, int size, Sdf f, Vector4 border = default, int height = 0)
        {
            int h = height > 0 ? height : size;
            var tex = new Texture2D(size, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / h * 2f - 1f);
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(f(p))));
            }
            tex.Apply();
            string path = $"{Forge.Textures}/UI/{name}.png";
            Forge.EnsureFolder(Forge.Textures + "/UI");
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.spriteBorder = border;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var lib = LibraryForge.Get();
            lib.SetSprite(name, sprite);
            EditorUtility.SetDirty(lib);
            return sprite;
        }

        [MenuItem("Y2555/Oberfläche erzeugen")]
        public static void BuildAll()
        {
            float px = 2f / 256f;
            Make("Ring", 256, p => Aa(Mathf.Abs(Circle(p, 0.955f)) - 0.028f, px));
            Make("Scheibe", 256, p => Aa(Circle(p, 0.98f), px));
            Make("Punkt", 32, p => Aa(Circle(p, 0.8f), 2f / 32f));
            Make("Kachel", 64, p => Aa(Box(p, new Vector2(0.94f, 0.94f), 0.3f), 2f / 64f), new Vector4(20, 20, 20, 20));
            Make("Pille", 64, p => Aa(Box(p, new Vector2(0.96f, 0.96f), 0.96f), 2f / 64f), new Vector4(30, 30, 30, 30));
            Make("Vignette", 256, p =>
            {
                float d = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) * 0.6f + p.magnitude * 0.4f;
                return Mathf.Pow(Mathf.Clamp01((d - 0.55f) / 0.5f), 1.8f);
            });
            Make("Pfeil", 64, p =>
            {
                // Spielerpfeil der Minimap
                float d = Mathf.Max(Mathf.Abs(p.x) * 1.5f + p.y * 0.75f - 0.62f, -p.y - 0.62f + Mathf.Abs(p.x) * -0.9f);
                float notch = -(Mathf.Abs(p.x) * 1.2f + (p.y + 0.62f) * -1.5f - 0.02f);
                return Aa(Mathf.Max(d, -p.y - 0.7f + (0.5f - Mathf.Abs(p.x)) * 0.6f), 2f / 64f);
            });
            Make("Raute", 32, p => Aa(Mathf.Abs(p.x) + Mathf.Abs(p.y) - 0.82f, 2f / 32f));
            Make("Dreieck", 32, p => Aa(Mathf.Max(Mathf.Abs(p.x) * 1.7f + p.y - 0.75f, -p.y - 0.7f), 2f / 32f));
            Make("Quadrat", 32, p => Aa(Box(p, new Vector2(0.72f, 0.72f), 0.12f), 2f / 32f));

            float ip = 2f / 96f;
            // Hand: Ring mit Punkt – "hier geht etwas"
            Make("Symbol Hand", 96, p => Mathf.Max(Aa(Mathf.Abs(Circle(p, 0.72f)) - 0.07f, ip), Aa(Circle(p, 0.2f), ip)));
            // Erhobene Hände
            Make("Symbol Haende", 96, p =>
            {
                float a = 0f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 c = new Vector2(s * 0.42f, 0.05f);
                    a = Mathf.Max(a, Aa(Box(p - c - new Vector2(0, -0.2f), new Vector2(0.2f, 0.26f), 0.1f), ip));
                    for (int k = -1; k <= 2; k++)
                        a = Mathf.Max(a, Aa(Segment(p, c + new Vector2(k * 0.11f - 0.05f, 0f), c + new Vector2(k * 0.13f - 0.06f, 0.52f - Mathf.Abs(k - 0.5f) * 0.08f), 0.045f), ip));
                    a = Mathf.Max(a, Aa(Segment(p, c + new Vector2(-s * 0.2f, -0.2f), c + new Vector2(-s * 0.36f, 0.06f), 0.05f), ip));
                }
                return a;
            });
            // Sitz
            Make("Symbol Sitz", 96, p =>
            {
                float a = Aa(Box(p - new Vector2(-0.3f, 0.15f), new Vector2(0.11f, 0.6f), 0.1f), ip);
                a = Mathf.Max(a, Aa(Box(p - new Vector2(0.1f, -0.2f), new Vector2(0.5f, 0.12f), 0.1f), ip));
                a = Mathf.Max(a, Aa(Segment(p, new Vector2(0.45f, -0.3f), new Vector2(0.45f, -0.75f), 0.07f), ip));
                a = Mathf.Max(a, Aa(Segment(p, new Vector2(-0.3f, -0.4f), new Vector2(-0.3f, -0.75f), 0.07f), ip));
                return a;
            });
            // Kapsel
            Make("Symbol Kapsel", 96, p =>
            {
                float body = Aa(Box(p, new Vector2(0.3f, 0.66f), 0.3f), ip);
                float band = Aa(Box(p, new Vector2(0.4f, 0.09f), 0.02f), ip);
                return Mathf.Max(body * (1f - Aa(Box(p, new Vector2(0.4f, 0.16f), 0.02f), ip)), band);
            });
            // Luke
            Make("Symbol Luke", 96, p =>
            {
                float frame = Aa(Mathf.Abs(Box(p, new Vector2(0.6f, 0.7f), 0.25f)) - 0.06f, ip);
                float arrow = Mathf.Max(Aa(Segment(p, new Vector2(0, -0.3f), new Vector2(0, 0.3f), 0.06f), ip),
                    Mathf.Max(Aa(Segment(p, new Vector2(0, 0.3f), new Vector2(-0.22f, 0.05f), 0.06f), ip), Aa(Segment(p, new Vector2(0, 0.3f), new Vector2(0.22f, 0.05f), 0.06f), ip)));
                return Mathf.Max(frame, arrow);
            });
            // Roboterkopf (Freund ansprechen)
            Make("Symbol Roboter", 96, p =>
            {
                float head = Aa(Mathf.Abs(Box(p - new Vector2(0, -0.08f), new Vector2(0.56f, 0.44f), 0.16f)) - 0.06f, ip);
                float eye = Aa(Circle(p - new Vector2(0.14f, -0.06f), 0.16f), ip);
                float ant = Aa(Segment(p, new Vector2(-0.2f, 0.4f), new Vector2(-0.34f, 0.8f), 0.05f), ip);
                return Mathf.Max(head, Mathf.Max(eye, ant));
            });
            // Fahrzeug
            Make("Symbol Fahrzeug", 96, p =>
            {
                float body = Aa(Box(p - new Vector2(0, 0.05f), new Vector2(0.7f, 0.2f), 0.18f), ip);
                float w1 = Aa(Circle(p - new Vector2(-0.42f, -0.32f), 0.2f), ip), w2 = Aa(Circle(p - new Vector2(0.42f, -0.32f), 0.2f), ip);
                return Mathf.Max(body, Mathf.Max(w1, w2));
            });
            // Sonnenaufgang: halbe Sonne über dem Horizont (bis zum Morgen schlafen)
            Make("Symbol Morgen", 96, p =>
            {
                Vector2 c = new Vector2(0, -0.22f);
                float a = p.y > c.y ? Aa(Circle(p - c, 0.34f), ip) : 0f;
                a = Mathf.Max(a, Aa(Segment(p, new Vector2(-0.8f, -0.3f), new Vector2(0.8f, -0.3f), 0.05f), ip));
                a = Mathf.Max(a, Aa(Segment(p, new Vector2(-0.45f, -0.56f), new Vector2(0.45f, -0.56f), 0.04f), ip));
                for (int k = 0; k < 5; k++)
                {
                    float ang = (30f + k * 30f) * Mathf.Deg2Rad;
                    Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    a = Mathf.Max(a, Aa(Segment(p, c + d * 0.5f, c + d * 0.74f, 0.045f), ip));
                }
                return a;
            });
            // Mittagssonne: volle Sonne im Strahlenkranz (bis zum Mittag schlafen)
            Make("Symbol Mittag", 96, p =>
            {
                float a = Aa(Circle(p, 0.33f), ip);
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * 45f * Mathf.Deg2Rad;
                    Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    a = Mathf.Max(a, Aa(Segment(p, d * 0.5f, d * 0.8f, 0.05f), ip));
                }
                return a;
            });
            // Drohne: Rumpf mit vier Auslegern und Hubringen
            Make("Symbol Drohne", 96, p =>
            {
                float a = Aa(Box(p, new Vector2(0.2f, 0.36f), 0.18f), ip);
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        a = Mathf.Max(a, Aa(Segment(p, new Vector2(sx * 0.1f, sy * 0.12f), new Vector2(sx * 0.5f, sy * 0.48f), 0.055f), ip));
                        a = Mathf.Max(a, Aa(Mathf.Abs(Circle(p - new Vector2(sx * 0.55f, sy * 0.52f), 0.2f)) - 0.045f, ip));
                    }
                return a;
            });
            // Zuhause für die Karte
            Make("Symbol Haus", 64, p =>
            {
                float a = Aa(Box(p - new Vector2(0, -0.3f), new Vector2(0.5f, 0.36f), 0.04f), 2f / 64f);
                a = Mathf.Max(a, Aa(Mathf.Max(Mathf.Abs(p.x) * 0.95f + (p.y - 0.05f) - 0.62f, -(p.y - 0.02f)), 2f / 64f));
                return a;
            });
            // Vorposten: Wachturm auf gespreizten Beinen
            Make("Symbol Vorposten", 64, p =>
            {
                float a = Aa(Box(p - new Vector2(0, 0.38f), new Vector2(0.42f, 0.22f), 0.03f), 2f / 64f);
                // zwei Beine, nach unten gespreizt
                float leg = Mathf.Abs(Mathf.Abs(p.x) - Mathf.Lerp(0.2f, 0.62f, Mathf.InverseLerp(0.2f, -0.8f, p.y))) - 0.085f;
                leg = Mathf.Max(leg, Mathf.Max(p.y - 0.2f, -0.8f - p.y));
                a = Mathf.Max(a, Aa(leg, 2f / 64f));
                // Querstrebe
                a = Mathf.Max(a, Aa(Box(p - new Vector2(0, -0.3f), new Vector2(0.4f, 0.05f), 0.01f), 2f / 64f));
                return a;
            });
            // Fabrik und Wahrzeichen für die Karte
            Make("Symbol Fabrik", 64, p =>
            {
                float a = Aa(Box(p - new Vector2(0, -0.35f), new Vector2(0.75f, 0.3f), 0.02f), 2f / 64f);
                a = Mathf.Max(a, Aa(Box(p - new Vector2(-0.45f, 0.2f), new Vector2(0.14f, 0.55f), 0.02f), 2f / 64f));
                a = Mathf.Max(a, Aa(Box(p - new Vector2(0.05f, 0.05f), new Vector2(0.14f, 0.4f), 0.02f), 2f / 64f));
                return a;
            });
            Make("Symbol Ort", 64, p => Mathf.Max(Aa(Mathf.Abs(Mathf.Abs(p.x) + Mathf.Abs(p.y) - 0.7f) - 0.09f, 2f / 64f), Aa(Circle(p, 0.16f), 2f / 64f)));

            var lib = LibraryForge.Get();
            lib.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Game/Art/Fonts/Rajdhani-Medium.ttf");
            lib.fontBold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Game/Art/Fonts/Rajdhani-Bold.ttf");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Forge.Log("Oberfläche erzeugt");
        }
    }
}
