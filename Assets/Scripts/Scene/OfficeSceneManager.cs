using UnityEngine;
using ClaudeCode3D.Core;

namespace ClaudeCode3D.Scene
{
    public class OfficeSceneManager : MonoBehaviour
    {
        public static OfficeSceneManager Instance { get; private set; }

        [Header("Office Dimensions")]
        public float floorWidth = 60f;
        public float floorDepth = 80f;
        public float wallHeight = 5f;

        // References to scene areas (set after generation)
        public Transform meetingRoom;
        public Transform coordinatorDesk;
        public Transform workerZone;
        public Transform toolRoom;
        public Transform breakRoom;
        public Transform shredderStation;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            GenerateOffice();
        }

        void GenerateOffice()
        {
            // Floor
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(floorWidth / 10f, 1, floorDepth / 10f);
            floor.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(new Color(0.85f, 0.82f, 0.78f)); // light wood

            // Walls (back, left, right)
            CreateWall("BackWall", new Vector3(0, wallHeight / 2f, floorDepth / 2f),
                new Vector3(floorWidth, wallHeight, 0.2f), new Color(0.9f, 0.9f, 0.92f));
            CreateWall("LeftWall", new Vector3(-floorWidth / 2f, wallHeight / 2f, 0),
                new Vector3(0.2f, wallHeight, floorDepth), new Color(0.88f, 0.88f, 0.9f));
            CreateWall("RightWall", new Vector3(floorWidth / 2f, wallHeight / 2f, 0),
                new Vector3(0.2f, wallHeight, floorDepth), new Color(0.88f, 0.88f, 0.9f));

            // Meeting Room (back area)
            var meetingObj = new GameObject("MeetingRoom");
            meetingObj.transform.position = new Vector3(0, 0, floorDepth / 2f - 8f);
            meetingRoom = meetingObj.transform;

            // Big Screen in meeting room
            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "BigScreen";
            screen.transform.position = new Vector3(0, 3f, floorDepth / 2f - 0.5f);
            screen.transform.localScale = new Vector3(10f, 5.6f, 1f);
            screen.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(new Color(0.1f, 0.1f, 0.15f));
            screen.transform.SetParent(meetingObj.transform);

            // Whiteboard (scratchpad)
            var whiteboard = GameObject.CreatePrimitive(PrimitiveType.Quad);
            whiteboard.name = "Whiteboard";
            whiteboard.transform.position = new Vector3(12f, 3f, floorDepth / 2f - 0.5f);
            whiteboard.transform.localScale = new Vector3(6f, 4f, 1f);
            whiteboard.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(Color.white);
            whiteboard.transform.SetParent(meetingObj.transform);

            // Meeting table
            var meetingTable = GameObject.CreatePrimitive(PrimitiveType.Cube);
            meetingTable.name = "MeetingTable";
            meetingTable.transform.position = new Vector3(0, 0.4f, floorDepth / 2f - 8f);
            meetingTable.transform.localScale = new Vector3(8f, 0.8f, 3f);
            meetingTable.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(new Color(0.4f, 0.3f, 0.2f));
            meetingTable.transform.SetParent(meetingObj.transform);

            // Coordinator Desk (center)
            var coordObj = new GameObject("CoordinatorArea");
            coordObj.transform.position = new Vector3(0, 0, floorDepth / 4f);
            coordinatorDesk = coordObj.transform;

            var coordDeskMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            coordDeskMesh.name = "CoordinatorDesk";
            coordDeskMesh.transform.position = new Vector3(0, 0.4f, floorDepth / 4f);
            coordDeskMesh.transform.localScale = new Vector3(4f, 0.8f, 2f);
            coordDeskMesh.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(new Color(0.3f, 0.25f, 0.2f));
            coordDeskMesh.transform.SetParent(coordObj.transform);

            // Coordinator monitor
            var coordMonitor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            coordMonitor.name = "CoordMonitor";
            coordMonitor.transform.position = new Vector3(0, 1.5f, floorDepth / 4f + 0.8f);
            coordMonitor.transform.localScale = new Vector3(2f, 1.2f, 1f);
            coordMonitor.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(new Color(0.15f, 0.15f, 0.2f));
            coordMonitor.transform.SetParent(coordObj.transform);

            // Inbox on coordinator desk
            var inbox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            inbox.name = "Inbox";
            inbox.transform.position = new Vector3(1.5f, 1f, floorDepth / 4f);
            inbox.transform.localScale = new Vector3(0.6f, 0.4f, 0.8f);
            inbox.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(new Color(0.7f, 0.5f, 0.3f));
            inbox.transform.SetParent(coordObj.transform);

            // Worker Zone (middle area)
            var workerObj = new GameObject("WorkerZone");
            workerObj.transform.position = new Vector3(0, 0, 0);
            workerZone = workerObj.transform;

            // Tool Room (lower area)
            var toolObj = new GameObject("ToolRoom");
            toolObj.transform.position = new Vector3(0, 0, -floorDepth / 4f);
            toolRoom = toolObj.transform;

            CreateToolStations(toolObj.transform);

            // Break Room (bottom left)
            var breakObj = new GameObject("BreakRoom");
            breakObj.transform.position = new Vector3(-floorWidth / 3f, 0, -floorDepth / 2f + 5f);
            breakRoom = breakObj.transform;

            // Coffee machine
            var coffee = GameObject.CreatePrimitive(PrimitiveType.Cube);
            coffee.name = "CoffeeMachine";
            coffee.transform.position = breakObj.transform.position + new Vector3(0, 0.6f, 0);
            coffee.transform.localScale = new Vector3(0.6f, 1.2f, 0.5f);
            coffee.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(new Color(0.2f, 0.15f, 0.1f));
            coffee.transform.SetParent(breakObj.transform);

            // Sofa
            var sofa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sofa.name = "Sofa";
            sofa.transform.position = breakObj.transform.position + new Vector3(3f, 0.3f, 0);
            sofa.transform.localScale = new Vector3(3f, 0.6f, 1.2f);
            sofa.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(new Color(0.3f, 0.5f, 0.7f));
            sofa.transform.SetParent(breakObj.transform);

            // Entrance
            var entrance = new GameObject("Entrance");
            entrance.transform.position = new Vector3(floorWidth / 3f, 0, -floorDepth / 2f + 1f);

            // Lighting
            var lightObj = new GameObject("Directional Light");
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.97f, 0.9f);
            light.intensity = 1.5f;
            lightObj.transform.rotation = Quaternion.Euler(50, -30, 0);

            // Some ceiling lights (point lights)
            for (int i = 0; i < 4; i++)
            {
                var cLight = new GameObject($"CeilingLight_{i}");
                var pl = cLight.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.range = 20f;
                pl.intensity = 0.8f;
                pl.color = new Color(1f, 0.95f, 0.85f);
                float x = (i % 2 == 0 ? -1 : 1) * floorWidth / 4f;
                float z = (i < 2 ? 1 : -1) * floorDepth / 4f;
                cLight.transform.position = new Vector3(x, wallHeight - 0.5f, z);
            }

            Debug.Log("[OfficeScene] Office generated");
        }

        void CreateWall(string name, Vector3 pos, Vector3 scale, Color color)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(color);
        }

        void CreateToolStations(Transform parent)
        {
            string[] toolNames = { "Read", "Bash", "Edit", "Write", "Glob", "Grep", "Web", "MCP" };
            Color[] toolColors = {
                new Color(0.3f, 0.6f, 0.9f),  // Read - blue
                new Color(0.2f, 0.2f, 0.2f),  // Bash - dark
                new Color(0.9f, 0.7f, 0.2f),  // Edit - yellow
                new Color(0.4f, 0.8f, 0.4f),  // Write - green
                new Color(0.7f, 0.5f, 0.9f),  // Glob - purple
                new Color(0.9f, 0.4f, 0.4f),  // Grep - red
                new Color(0.3f, 0.8f, 0.8f),  // Web - cyan
                new Color(0.6f, 0.6f, 0.6f)   // MCP - gray
            };

            float startX = -floorWidth / 3f;
            float spacing = floorWidth / (toolNames.Length + 1) * 0.8f;

            for (int i = 0; i < toolNames.Length; i++)
            {
                var station = GameObject.CreatePrimitive(PrimitiveType.Cube);
                station.name = $"ToolStation_{toolNames[i]}";
                station.transform.position = new Vector3(startX + i * spacing, 0.5f, parent.position.z);
                station.transform.localScale = new Vector3(2f, 1f, 1.5f);
                station.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(toolColors[i]);
                station.transform.SetParent(parent);

                // Label
                var label = new GameObject($"Label_{toolNames[i]}");
                label.transform.position = station.transform.position + Vector3.up * 1.2f;
                label.transform.SetParent(station.transform);
            }

            // Shredder station
            var shredder = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shredder.name = "Shredder";
            shredder.transform.position = new Vector3(startX + toolNames.Length * spacing, 0.4f, parent.position.z);
            shredder.transform.localScale = new Vector3(1f, 0.8f, 0.8f);
            shredder.GetComponent<Renderer>().material = ClaudeCode3D.Core.MaterialFactory.Create(new Color(0.5f, 0.5f, 0.5f));
            shredder.transform.SetParent(parent);
            shredderStation = shredder.transform;
        }
    }
}
