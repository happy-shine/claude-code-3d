using System.Collections.Generic;
using UnityEngine;

namespace ClaudeCode3D.Scene
{
    public class DeskManager : MonoBehaviour
    {
        public static DeskManager Instance { get; private set; }

        readonly Dictionary<string, DeskInfo> desks = new();
        int deskCount = 0;

        // Layout config
        float startX = -20f;
        float startZ = 0f;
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

            // Desk surface
            var surface = GameObject.CreatePrimitive(PrimitiveType.Cube);
            surface.name = "Surface";
            surface.transform.position = pos + new Vector3(0, 0.4f, 0);
            surface.transform.localScale = new Vector3(3f, 0.1f, 1.5f);
            surface.GetComponent<Renderer>().material = CreateMat(new Color(0.55f, 0.4f, 0.25f));
            surface.transform.SetParent(deskObj.transform);

            // Desk legs
            for (int i = 0; i < 4; i++)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = $"Leg_{i}";
                float lx = (i % 2 == 0 ? -1.3f : 1.3f);
                float lz = (i < 2 ? -0.6f : 0.6f);
                leg.transform.position = pos + new Vector3(lx, 0.2f, lz);
                leg.transform.localScale = new Vector3(0.1f, 0.4f, 0.1f);
                leg.GetComponent<Renderer>().material = CreateMat(new Color(0.3f, 0.3f, 0.3f));
                leg.transform.SetParent(deskObj.transform);
            }

            // Chair
            var chair = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chair.name = "Chair";
            chair.transform.position = pos + new Vector3(0, 0.25f, -1.2f);
            chair.transform.localScale = new Vector3(0.8f, 0.5f, 0.8f);
            chair.GetComponent<Renderer>().material = CreateMat(new Color(0.2f, 0.2f, 0.2f));
            chair.transform.SetParent(deskObj.transform);

            // Monitor
            var monitor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            monitor.name = "Monitor";
            monitor.transform.position = pos + new Vector3(0, 1.1f, 0.5f);
            monitor.transform.localScale = new Vector3(1.5f, 0.9f, 1f);
            monitor.GetComponent<Renderer>().material = CreateMat(new Color(0.1f, 0.1f, 0.15f));
            monitor.transform.SetParent(deskObj.transform);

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
                var grayMat = CreateMat(new Color(0.5f, 0.5f, 0.5f, 0.6f));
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

        static Material CreateMat(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            return mat;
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
