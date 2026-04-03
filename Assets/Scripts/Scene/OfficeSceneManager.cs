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
            floor.GetComponent<Renderer>().material = LowPolyMaterials.Floor;

            // Walls (back, left, right)
            CreateWall("BackWall", new Vector3(0, wallHeight / 2f, floorDepth / 2f),
                new Vector3(floorWidth, wallHeight, 0.2f));
            CreateWall("LeftWall", new Vector3(-floorWidth / 2f, wallHeight / 2f, 0),
                new Vector3(0.2f, wallHeight, floorDepth));
            CreateWall("RightWall", new Vector3(floorWidth / 2f, wallHeight / 2f, 0),
                new Vector3(0.2f, wallHeight, floorDepth));

            // Meeting Room (back area)
            var meetingObj = new GameObject("MeetingRoom");
            meetingObj.transform.position = new Vector3(0, 0, floorDepth / 2f - 8f);
            meetingRoom = meetingObj.transform;

            // Big Screen in meeting room
            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "BigScreen";
            screen.transform.position = new Vector3(0, 3f, floorDepth / 2f - 0.5f);
            screen.transform.localScale = new Vector3(10f, 5.6f, 1f);
            screen.GetComponent<Renderer>().material = LowPolyMaterials.Screen;
            screen.transform.SetParent(meetingObj.transform);

            // Whiteboard (scratchpad)
            var whiteboard = GameObject.CreatePrimitive(PrimitiveType.Quad);
            whiteboard.name = "Whiteboard";
            whiteboard.transform.position = new Vector3(12f, 3f, floorDepth / 2f - 0.5f);
            whiteboard.transform.localScale = new Vector3(6f, 4f, 1f);
            whiteboard.GetComponent<Renderer>().material = LowPolyMaterials.Colored(Color.white, 0.1f);
            whiteboard.transform.SetParent(meetingObj.transform);

            // Meeting table (Kenney model)
            var meetingTable = ModelLoader.InstantiateWithMaterial("table", new Vector3(0, 0, floorDepth / 2f - 8f), LowPolyMaterials.Wood, meetingObj.transform);
            meetingTable.name = "MeetingTable";
            meetingTable.transform.localScale = new Vector3(4f, 3f, 3f);

            // Coordinator Desk (center)
            var coordObj = new GameObject("CoordinatorArea");
            coordObj.transform.position = new Vector3(0, 0, floorDepth / 4f);
            coordinatorDesk = coordObj.transform;

            // Coordinator desk (Kenney corner desk model)
            var coordDeskMesh = ModelLoader.InstantiateWithMaterial("deskCorner", new Vector3(0, 0, floorDepth / 4f), LowPolyMaterials.Wood, coordObj.transform);
            coordDeskMesh.name = "CoordinatorDesk";
            coordDeskMesh.transform.localScale = new Vector3(2.5f, 2.5f, 2.5f);

            // Coordinator monitor (Kenney computer screen)
            var coordMonitor = ModelLoader.InstantiateWithMaterial("computerScreen", new Vector3(0, 0.8f, floorDepth / 4f + 0.6f), LowPolyMaterials.Screen, coordObj.transform);
            coordMonitor.name = "CoordMonitor";
            coordMonitor.transform.localScale = new Vector3(2.5f, 2.5f, 2.5f);

            // Coordinator desk chair (Kenney model)
            var coordChair = ModelLoader.InstantiateWithMaterial("chairDesk", new Vector3(0, 0, floorDepth / 4f - 1.5f), LowPolyMaterials.Fabric, coordObj.transform);
            coordChair.name = "CoordinatorChair";
            coordChair.transform.localScale = new Vector3(2.5f, 2.5f, 2.5f);
            coordChair.transform.rotation = Quaternion.Euler(0, 180, 0);

            // Inbox on coordinator desk
            var inbox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            inbox.name = "Inbox";
            inbox.transform.position = new Vector3(1.5f, 1f, floorDepth / 4f);
            inbox.transform.localScale = new Vector3(0.6f, 0.4f, 0.8f);
            inbox.GetComponent<Renderer>().material = LowPolyMaterials.Colored(new Color(0.4f, 0.28f, 0.15f), 0.3f); // darker wood
            inbox.transform.SetParent(coordObj.transform);

            // Worker Zone (middle area)
            var workerObj = new GameObject("WorkerZone");
            workerObj.transform.position = new Vector3(0, 0, 0);
            workerZone = workerObj.transform;

            // Carpet under worker zone (dark blue fabric)
            var carpet = GameObject.CreatePrimitive(PrimitiveType.Cube);
            carpet.name = "WorkerCarpet";
            carpet.transform.position = new Vector3(0, 0.01f, 0);
            carpet.transform.localScale = new Vector3(floorWidth * 0.6f, 0.02f, 16f);
            carpet.GetComponent<Renderer>().material = LowPolyMaterials.Colored(new Color(0.12f, 0.15f, 0.25f), 0.05f);
            carpet.transform.SetParent(workerObj.transform);

            // Glass divider/partition between meeting room and worker zone
            var divider = GameObject.CreatePrimitive(PrimitiveType.Cube);
            divider.name = "GlassDivider";
            divider.transform.position = new Vector3(0, wallHeight * 0.4f, floorDepth / 4f + 5f);
            divider.transform.localScale = new Vector3(floorWidth * 0.5f, wallHeight * 0.8f, 0.1f);
            var dividerMat = LowPolyMaterials.Glass;
            // Make the glass semi-transparent
            if (dividerMat.HasProperty("_Mode"))
            {
                dividerMat.SetFloat("_Mode", 3); // Transparent
                dividerMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                dividerMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                dividerMat.SetInt("_ZWrite", 0);
                dividerMat.DisableKeyword("_ALPHATEST_ON");
                dividerMat.DisableKeyword("_ALPHABLEND_ON");
                dividerMat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                dividerMat.renderQueue = 3000;
                var c = dividerMat.color;
                c.a = 0.3f;
                dividerMat.color = c;
            }
            divider.GetComponent<Renderer>().material = dividerMat;

            // Tool Room (lower area)
            var toolObj = new GameObject("ToolRoom");
            toolObj.transform.position = new Vector3(0, 0, -floorDepth / 4f);
            toolRoom = toolObj.transform;

            CreateToolStations(toolObj.transform);

            // Break Room (bottom left)
            var breakObj = new GameObject("BreakRoom");
            breakObj.transform.position = new Vector3(-floorWidth / 3f, 0, -floorDepth / 2f + 5f);
            breakRoom = breakObj.transform;

            // Coffee machine (using cabinetTelevision as placeholder)
            var coffee = ModelLoader.InstantiateWithMaterial("cabinetTelevision", breakObj.transform.position + new Vector3(0, 0, 0), LowPolyMaterials.Metal, breakObj.transform);
            coffee.name = "CoffeeMachine";
            coffee.transform.localScale = new Vector3(2f, 2f, 2f);

            // Sofa (Kenney lounge sofa model)
            var sofa = ModelLoader.InstantiateWithMaterial("loungeSofa", breakObj.transform.position + new Vector3(3f, 0, 0), LowPolyMaterials.Fabric, breakObj.transform);
            sofa.name = "Sofa";
            sofa.transform.localScale = new Vector3(2f, 2f, 2f);

            // Coffee table next to sofa
            var coffeeTable = ModelLoader.InstantiateWithMaterial("tableCoffee", breakObj.transform.position + new Vector3(3f, 0, 1.5f), LowPolyMaterials.Wood, breakObj.transform);
            coffeeTable.name = "CoffeeTable";
            coffeeTable.transform.localScale = new Vector3(2f, 2f, 2f);

            // Bookcase decoration near break room wall
            var bookcase = ModelLoader.InstantiateWithMaterial("bookcaseOpen", breakObj.transform.position + new Vector3(-3f, 0, 0), LowPolyMaterials.Wood, breakObj.transform);
            bookcase.name = "Bookcase";
            bookcase.transform.localScale = new Vector3(2f, 2f, 2f);

            // Books on the coffee table
            var booksDecor = ModelLoader.InstantiateWithMaterial("books", breakObj.transform.position + new Vector3(3f, 0.5f, 1.5f), LowPolyMaterials.Colored(new Color(0.6f, 0.2f, 0.2f)), breakObj.transform);
            booksDecor.name = "Books";
            booksDecor.transform.localScale = new Vector3(2f, 2f, 2f);

            // Floor lamp in break room
            var lamp = ModelLoader.InstantiateWithMaterial("lampSquareFloor", breakObj.transform.position + new Vector3(5.5f, 0, 0), LowPolyMaterials.Metal, breakObj.transform);
            lamp.name = "FloorLamp";
            lamp.transform.localScale = new Vector3(2f, 2f, 2f);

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

        void CreateWall(string name, Vector3 pos, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().material = LowPolyMaterials.Wall;
        }

        void CreateToolStations(Transform parent)
        {
            string[] toolNames = { "Read", "Bash", "Edit", "Write", "Glob", "Grep", "Web", "MCP" };

            float startX = -floorWidth / 3f;
            float spacing = floorWidth / (toolNames.Length + 1) * 0.8f;

            for (int i = 0; i < toolNames.Length; i++)
            {
                var station = GameObject.CreatePrimitive(PrimitiveType.Cube);
                station.name = $"ToolStation_{toolNames[i]}";
                station.transform.position = new Vector3(startX + i * spacing, 0.5f, parent.position.z);
                station.transform.localScale = new Vector3(2f, 1f, 1.5f);
                station.GetComponent<Renderer>().material = LowPolyMaterials.ToolStation(toolNames[i]);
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
            shredder.GetComponent<Renderer>().material = LowPolyMaterials.Metal;
            shredder.transform.SetParent(parent);
            shredderStation = shredder.transform;
        }
    }
}
