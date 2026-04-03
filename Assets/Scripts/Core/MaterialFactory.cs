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
                // Project uses Built-in Render Pipeline (Standard shader)
                var shader = Shader.Find("Standard");
                if (shader == null)
                    shader = Shader.Find("Legacy Shaders/Diffuse");
                baseMaterial = new Material(shader);
            }

            var mat = new Material(baseMaterial);
            mat.color = color;
            return mat;
        }
    }
}
