using UnityEngine;
using System.Collections.Generic;

namespace ClaudeCode3D.Core
{
    public static class ModelLoader
    {
        static readonly Dictionary<string, GameObject> cache = new();

        public static GameObject Instantiate(string modelName, Vector3 position, Transform parent = null)
        {
            if (!cache.TryGetValue(modelName, out var prefab))
            {
                prefab = Resources.Load<GameObject>($"Models/{modelName}");
                if (prefab != null)
                    cache[modelName] = prefab;
            }

            if (prefab == null)
            {
                Debug.LogWarning($"[ModelLoader] Model not found: {modelName}, falling back to cube");
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.transform.position = position;
                if (parent != null) fallback.transform.SetParent(parent);
                return fallback;
            }

            var obj = Object.Instantiate(prefab, position, Quaternion.identity);
            if (parent != null) obj.transform.SetParent(parent);

            // Apply pixel materials to all renderers
            foreach (var r in obj.GetComponentsInChildren<Renderer>())
            {
                // Keep the original mesh but apply our pixel style material
                // Tint based on existing material color if available
                Color originalColor = r.sharedMaterial != null ? r.sharedMaterial.color : Color.white;
                r.material = LowPolyMaterials.Colored(originalColor);
            }

            return obj;
        }

        public static GameObject InstantiateWithMaterial(string modelName, Vector3 position, Material mat, Transform parent = null)
        {
            var obj = Instantiate(modelName, position, parent);
            foreach (var r in obj.GetComponentsInChildren<Renderer>())
                r.material = mat;
            return obj;
        }
    }
}
