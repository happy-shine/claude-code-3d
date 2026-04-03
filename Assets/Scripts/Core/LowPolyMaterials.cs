using UnityEngine;

namespace ClaudeCode3D.Core
{
    public static class LowPolyMaterials
    {
        static bool initialized;
        // cached base materials
        static Material _wood, _metal, _fabric, _glass, _screen, _floor, _wall, _ceiling;
        static Material _skin, _suit, _hoodie;

        static void Init()
        {
            if (initialized) return;
            initialized = true;

            _wood = MakePixelMat(GenerateWoodTexture());
            _metal = MakePixelMat(GenerateMetalTexture());
            _fabric = MakePixelMat(GenerateFabricTexture());
            _glass = MakePixelMat(GenerateGlassTexture());
            _screen = MakePixelMat(GenerateScreenTexture());
            _floor = MakePixelMat(GenerateFloorTexture());
            _wall = MakePixelMat(GenerateWallTexture());
            _ceiling = MakePixelMat(GenerateCeilingTexture());
            _skin = MakePixelMat(GenerateSolidTexture(new Color(0.87f, 0.72f, 0.58f)));
            _suit = MakePixelMat(GenerateSolidTexture(new Color(0.12f, 0.12f, 0.18f)));
            _hoodie = MakePixelMat(GenerateFabricTexture(new Color(0.3f, 0.4f, 0.65f), new Color(0.25f, 0.35f, 0.55f)));
        }

        static Material MakePixelMat(Texture2D tex)
        {
            tex.filterMode = FilterMode.Point; // CRITICAL: pixel look
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();

            var shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
            var mat = new Material(shader);
            mat.mainTexture = tex;
            mat.SetFloat("_Glossiness", 0.1f);
            mat.SetFloat("_Metallic", 0f);
            // Scale the texture tiling so pixels are visible
            mat.mainTextureScale = new Vector2(2, 2);
            return mat;
        }

        // Generate 8x8 wood grain texture
        static Texture2D GenerateWoodTexture()
        {
            int s = 8;
            var tex = new Texture2D(s, s);
            Color dark = new Color(0.45f, 0.28f, 0.14f);
            Color light = new Color(0.6f, 0.4f, 0.22f);
            Color grain = new Color(0.38f, 0.22f, 0.1f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Color c = (y % 3 == 0) ? grain : ((x + y) % 4 < 2 ? dark : light);
                tex.SetPixel(x, y, c);
            }
            return tex;
        }

        // Generate 8x8 metal texture with dot pattern
        static Texture2D GenerateMetalTexture()
        {
            int s = 8;
            var tex = new Texture2D(s, s);
            Color main = new Color(0.4f, 0.4f, 0.42f);
            Color highlight = new Color(0.55f, 0.55f, 0.58f);
            Color shadow = new Color(0.3f, 0.3f, 0.32f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Color c = main;
                if ((x + y * 3) % 5 == 0) c = highlight;
                if ((x * 2 + y) % 7 == 0) c = shadow;
                tex.SetPixel(x, y, c);
            }
            return tex;
        }

        // Generate fabric crosshatch
        static Texture2D GenerateFabricTexture(Color? c1 = null, Color? c2 = null)
        {
            int s = 8;
            var tex = new Texture2D(s, s);
            Color a = c1 ?? new Color(0.18f, 0.2f, 0.28f);
            Color b = c2 ?? new Color(0.22f, 0.24f, 0.32f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                tex.SetPixel(x, y, (x + y) % 2 == 0 ? a : b);
            }
            return tex;
        }

        static Texture2D GenerateGlassTexture()
        {
            int s = 8;
            var tex = new Texture2D(s, s);
            Color main = new Color(0.15f, 0.18f, 0.25f);
            Color edge = new Color(0.25f, 0.28f, 0.35f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                bool isEdge = x == 0 || y == 0 || x == s-1 || y == s-1;
                tex.SetPixel(x, y, isEdge ? edge : main);
            }
            return tex;
        }

        static Texture2D GenerateScreenTexture()
        {
            int s = 16;
            var tex = new Texture2D(s, s);
            Color bg = new Color(0.05f, 0.08f, 0.12f);
            Color scanline = new Color(0.08f, 0.12f, 0.18f);
            Color pixel = new Color(0.1f, 0.3f, 0.15f); // green terminal dots
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                Color c = (y % 2 == 0) ? scanline : bg;
                if (x % 3 == 1 && y % 4 == 2) c = pixel; // scattered green dots
                tex.SetPixel(x, y, c);
            }
            return tex;
        }

        static Texture2D GenerateFloorTexture()
        {
            int s = 16;
            var tex = new Texture2D(s, s);
            Color tile1 = new Color(0.75f, 0.7f, 0.62f);
            Color tile2 = new Color(0.72f, 0.67f, 0.59f);
            Color grout = new Color(0.6f, 0.58f, 0.52f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                bool isGrout = (x % 8 == 0) || (y % 8 == 0);
                Color c = isGrout ? grout : ((x / 8 + y / 8) % 2 == 0 ? tile1 : tile2);
                tex.SetPixel(x, y, c);
            }
            return tex;
        }

        static Texture2D GenerateWallTexture()
        {
            int s = 8;
            var tex = new Texture2D(s, s);
            Color main = new Color(0.82f, 0.82f, 0.85f);
            Color accent = new Color(0.78f, 0.78f, 0.82f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                tex.SetPixel(x, y, (y % 4 < 1) ? accent : main);
            }
            return tex;
        }

        static Texture2D GenerateCeilingTexture()
        {
            int s = 8;
            var tex = new Texture2D(s, s);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
                tex.SetPixel(x, y, new Color(0.9f, 0.9f, 0.92f));
            return tex;
        }

        static Texture2D GenerateSolidTexture(Color color)
        {
            int s = 4;
            var tex = new Texture2D(s, s);
            // Add very slight variation for pixel feel
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float v = ((x + y) % 2 == 0) ? 0.02f : -0.02f;
                tex.SetPixel(x, y, new Color(
                    Mathf.Clamp01(color.r + v),
                    Mathf.Clamp01(color.g + v),
                    Mathf.Clamp01(color.b + v)));
            }
            return tex;
        }

        // Public accessors - return new Material instances so each object can have unique tiling
        public static Material Wood { get { Init(); return new Material(_wood); } }
        public static Material Metal { get { Init(); return new Material(_metal); } }
        public static Material Fabric { get { Init(); return new Material(_fabric); } }
        public static Material Glass { get { Init(); return new Material(_glass); } }
        public static Material Screen { get { Init(); return new Material(_screen); } }
        public static Material Floor { get { Init(); return new Material(_floor); } }
        public static Material Wall { get { Init(); return new Material(_wall); } }
        public static Material Ceiling { get { Init(); return new Material(_ceiling); } }
        public static Material Skin { get { Init(); return new Material(_skin); } }
        public static Material Suit { get { Init(); return new Material(_suit); } }
        public static Material Hoodie { get { Init(); return new Material(_hoodie); } }

        public static Material Colored(Color color, float smoothness = 0.1f)
        {
            Init();
            var tex = GenerateSolidTexture(color);
            var mat = MakePixelMat(tex);
            mat.SetFloat("_Glossiness", smoothness);
            return mat;
        }

        public static Material ToolStation(string toolName)
        {
            Init();
            Color c = toolName switch
            {
                "Read" => new Color(0.25f, 0.5f, 0.85f),
                "Bash" => new Color(0.15f, 0.15f, 0.15f),
                "Edit" => new Color(0.85f, 0.65f, 0.15f),
                "Write" => new Color(0.3f, 0.7f, 0.35f),
                "Glob" => new Color(0.6f, 0.4f, 0.8f),
                "Grep" => new Color(0.8f, 0.3f, 0.3f),
                "Web" => new Color(0.2f, 0.7f, 0.7f),
                "MCP" => new Color(0.5f, 0.5f, 0.55f),
                _ => new Color(0.5f, 0.5f, 0.5f),
            };
            return Colored(c);
        }
    }
}
