using System.Collections.Generic;
using UnityEngine;
using ClaudeCode3D.Core;

namespace ClaudeCode3D.Scene
{
    public class DeskManager : MonoBehaviour
    {
        public static DeskManager Instance { get; private set; }

        readonly Dictionary<string, DeskInfo> desks = new();
        int deskCount = 0;

        // Layout config
        float startX = -12f;
        float startZ = 5f;
        float spacingX = 8f;
        float spacingZ = 6f;
        int desksPerRow = 5;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        public DeskInfo SpawnDesk(string agentId, string agentType)
        {
            int row = deskCount / desksPerRow;
            int col = deskCount % desksPerRow;
            Vector3 pos = new Vector3(startX + col * spacingX, 0, startZ - row * spacingZ);

            var deskObj = new GameObject($"Desk_{agentId}");
            deskObj.transform.position = pos;

            // Desk (Kenney model includes surface + legs)
            var desk = ModelLoader.InstantiateWithMaterial("desk", pos, LowPolyMaterials.Wood, deskObj.transform);
            desk.name = "Surface";
            desk.transform.localScale = new Vector3(2f, 2f, 2f);

            // Chair (Kenney desk chair model)
            var chair = ModelLoader.InstantiateWithMaterial("chairDesk", pos + new Vector3(0, 0, -1.2f), LowPolyMaterials.Fabric, deskObj.transform);
            chair.name = "Chair";
            chair.transform.localScale = new Vector3(2f, 2f, 2f);
            chair.transform.rotation = Quaternion.Euler(0, 180, 0);

            // Monitor (Kenney computer screen model)
            var monitor = ModelLoader.InstantiateWithMaterial("computerScreen", pos + new Vector3(0, 0.8f, 0.4f), LowPolyMaterials.Screen, deskObj.transform);
            monitor.name = "Monitor";
            monitor.transform.localScale = new Vector3(2f, 2f, 2f);

            // Keyboard (Kenney model)
            var keyboard = ModelLoader.InstantiateWithMaterial("computerKeyboard", pos + new Vector3(0, 0.8f, 0.0f), LowPolyMaterials.Colored(new Color(0.12f, 0.12f, 0.12f), 0.5f), deskObj.transform);
            keyboard.name = "Keyboard";
            keyboard.transform.localScale = new Vector3(2f, 2f, 2f);

            // Mouse (Kenney model)
            var mouse = ModelLoader.InstantiateWithMaterial("computerMouse", pos + new Vector3(0.6f, 0.8f, 0.0f), LowPolyMaterials.Colored(new Color(0.12f, 0.12f, 0.12f), 0.5f), deskObj.transform);
            mouse.name = "Mouse";
            mouse.transform.localScale = new Vector3(2f, 2f, 2f);

            // Construction animation: scale from 0
            deskObj.transform.localScale = Vector3.zero;
            StartCoroutine(AnimateConstruction(deskObj.transform));

            var info = new DeskInfo
            {
                agentId = agentId,
                agentType = agentType,
                deskTransform = deskObj.transform,
                monitorTransform = monitor.transform,
                seatPosition = pos + new Vector3(0, 0, -1.2f),
                isRetired = false
            };
            desks[agentId] = info;
            deskCount++;

            Debug.Log($"[DeskManager] Spawned desk for {agentId} ({agentType})");
            return info;
        }

        public void RetireDesk(string agentId)
        {
            if (!desks.TryGetValue(agentId, out var info)) return;
            info.isRetired = true;

            // Turn all renderers gray
            foreach (var r in info.deskTransform.GetComponentsInChildren<Renderer>())
            {
                var grayMat = LowPolyMaterials.Colored(new Color(0.5f, 0.5f, 0.5f), 0.1f);
                r.material = grayMat;
            }

            Debug.Log($"[DeskManager] Retired desk for {agentId}");
        }

        public DeskInfo GetDesk(string agentId)
        {
            desks.TryGetValue(agentId, out var info);
            return info;
        }

        public Vector3 GetNextDeskPosition()
        {
            int row = deskCount / desksPerRow;
            int col = deskCount % desksPerRow;
            return new Vector3(startX + col * spacingX, 0, startZ - row * spacingZ);
        }

        System.Collections.IEnumerator AnimateConstruction(Transform t)
        {
            float duration = 0.5f;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.SmoothStep(0, 1, elapsed / duration);
                t.localScale = Vector3.one * progress;
                yield return null;
            }
            t.localScale = Vector3.one;
        }

    }

    public class DeskInfo
    {
        public string agentId;
        public string agentType;
        public Transform deskTransform;
        public Transform monitorTransform;
        public Vector3 seatPosition;
        public bool isRetired;
    }
}
