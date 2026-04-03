#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ClaudeCode3D.Editor
{
    public static class CreateBaseMaterial
    {
        [MenuItem("ClaudeCode3D/Create Base Material")]
        public static void Create()
        {
            // Ensure Resources folder exists
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            // Find URP Lit shader
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("URP Lit shader not found!");
                return;
            }

            var mat = new Material(shader);
            mat.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(mat, "Assets/Resources/BaseLitMaterial.mat");
            AssetDatabase.SaveAssets();
            Debug.Log("[Editor] Created BaseLitMaterial.mat in Resources");
        }
    }
}
#endif
