using UnityEngine;

namespace ClaudeCode3D.Core
{
    public static class LowPolyMaterials
    {
        static Material woodMat, metalMat, fabricMat, glassMat, screenMat, floorMat, wallMat, ceilingMat;
        static Material skinMat, suitMat, hoodieMat;
        static bool initialized;

        static void Init()
        {
            if (initialized) return;
            initialized = true;

            // Wood - warm brown, slight smoothness
            woodMat = MakeMat(new Color(0.55f, 0.35f, 0.2f), 0.3f);
            // Metal - dark gray, high smoothness
            metalMat = MakeMat(new Color(0.35f, 0.35f, 0.38f), 0.7f);
            // Fabric - dark blue-gray, low smoothness
            fabricMat = MakeMat(new Color(0.2f, 0.22f, 0.28f), 0.1f);
            // Glass/Screen - very dark, high smoothness
            glassMat = MakeMat(new Color(0.05f, 0.05f, 0.08f), 0.9f);
            // Screen with emission
            screenMat = MakeMat(new Color(0.08f, 0.08f, 0.12f), 0.85f);
            // Floor - warm light gray
            floorMat = MakeMat(new Color(0.78f, 0.74f, 0.68f), 0.2f);
            // Wall - cool light gray
            wallMat = MakeMat(new Color(0.85f, 0.85f, 0.88f), 0.15f);
            // Ceiling
            ceilingMat = MakeMat(new Color(0.92f, 0.92f, 0.94f), 0.1f);
            // Skin
            skinMat = MakeMat(new Color(0.87f, 0.75f, 0.65f), 0.2f);
            // Suit
            suitMat = MakeMat(new Color(0.15f, 0.15f, 0.2f), 0.4f);
            // Hoodie
            hoodieMat = MakeMat(new Color(0.3f, 0.4f, 0.6f), 0.15f);
        }

        static Material MakeMat(Color color, float smoothness)
        {
            var shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
            var mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", smoothness > 0.5f ? 0.3f : 0f);
            return mat;
        }

        public static Material Wood { get { Init(); return new Material(woodMat); } }
        public static Material Metal { get { Init(); return new Material(metalMat); } }
        public static Material Fabric { get { Init(); return new Material(fabricMat); } }
        public static Material Glass { get { Init(); return new Material(glassMat); } }
        public static Material Screen { get { Init(); return new Material(screenMat); } }
        public static Material Floor { get { Init(); return new Material(floorMat); } }
        public static Material Wall { get { Init(); return new Material(wallMat); } }
        public static Material Ceiling { get { Init(); return new Material(ceilingMat); } }
        public static Material Skin { get { Init(); return new Material(skinMat); } }
        public static Material Suit { get { Init(); return new Material(suitMat); } }
        public static Material Hoodie { get { Init(); return new Material(hoodieMat); } }

        public static Material Colored(Color color, float smoothness = 0.2f)
        {
            Init();
            return MakeMat(color, smoothness);
        }

        // Tool station colors with proper materials
        public static Material ToolStation(string toolName)
        {
            Init();
            return toolName switch
            {
                "Read" => MakeMat(new Color(0.25f, 0.5f, 0.85f), 0.3f),
                "Bash" => MakeMat(new Color(0.15f, 0.15f, 0.15f), 0.6f),
                "Edit" => MakeMat(new Color(0.85f, 0.65f, 0.15f), 0.3f),
                "Write" => MakeMat(new Color(0.3f, 0.7f, 0.35f), 0.3f),
                "Glob" => MakeMat(new Color(0.6f, 0.4f, 0.8f), 0.3f),
                "Grep" => MakeMat(new Color(0.8f, 0.3f, 0.3f), 0.3f),
                "Web" => MakeMat(new Color(0.2f, 0.7f, 0.7f), 0.5f),
                "MCP" => MakeMat(new Color(0.5f, 0.5f, 0.55f), 0.6f),
                _ => MakeMat(new Color(0.5f, 0.5f, 0.5f), 0.3f),
            };
        }
    }
}
