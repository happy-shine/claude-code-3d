using UnityEngine;

namespace ClaudeCode3D.Core
{
    public static class MaterialFactory
    {
        static Material baseMaterial;

        public static Material Create(Color color)
        {
            if (baseMaterial == null)
            {
                // Try to load from Resources first (ensures shader is included in build)
                baseMaterial = Resources.Load<Material>("BaseLitMaterial");

                if (baseMaterial == null)
                {
                    // Fallback: try to find a renderer in the scene and clone its material
                    var renderer = Object.FindAnyObjectByType<Renderer>();
                    if (renderer != null && renderer.sharedMaterial != null)
                    {
                        baseMaterial = renderer.sharedMaterial;
                    }
                    else
                    {
                        // Last resort: create with default shader
                        var shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Standard")
                            ?? Shader.Find("Legacy Shaders/Diffuse");
                        baseMaterial = new Material(shader);
                    }
                }
            }

            var mat = new Material(baseMaterial);
            // Set color for both URP and Standard
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);
            mat.color = color;
            return mat;
        }
    }
}
