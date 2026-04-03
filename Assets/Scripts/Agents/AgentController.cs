using UnityEngine;
using ClaudeCode3D.Core;
using ClaudeCode3D.Scene;

namespace ClaudeCode3D.Agents
{
    public class AgentController : MonoBehaviour
    {
        public string AgentId { get; private set; }
        public string AgentType { get; private set; }
        public AgentStateMachine StateMachine { get; private set; } = new();
        public DeskInfo AssignedDesk { get; set; }
        public string CurrentToolName { get; set; }

        [Header("Movement")]
        public float moveSpeed = 5f;
        public float rotationSpeed = 720f;

        Vector3 targetPosition;
        bool isMoving;
        System.Action onArrival;

        // Visual references
        Renderer bodyRenderer;
        Material normalMaterial;
        Material errorMaterial;
        GameObject nameLabel;

        public void Initialize(string agentId, string agentType)
        {
            AgentId = agentId;
            AgentType = agentType;
            gameObject.name = $"Agent_{agentId}";

            // Build visual
            var config = AgentAppearance.GetConfig(agentType);

            // Body (capsule) - use type-appropriate material
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform);
            body.transform.localPosition = new Vector3(0, 1f, 0);
            body.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            bodyRenderer = body.GetComponent<Renderer>();

            // Coordinator gets a suit, others get hoodie, then tint with agent color
            bool isCoordinator = agentType?.ToLower() == "coordinator";
            normalMaterial = isCoordinator ? LowPolyMaterials.Suit : LowPolyMaterials.Hoodie;
            // Tint with the agent's configured body color
            normalMaterial.color = Color.Lerp(normalMaterial.color, config.bodyColor, 0.6f);
            bodyRenderer.material = normalMaterial;

            // Head (sphere) - skin tone
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(transform);
            head.transform.localPosition = new Vector3(0, 1.8f, 0);
            head.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            head.GetComponent<Renderer>().material = LowPolyMaterials.Skin;

            // Accent (hat/accessory on head)
            var accent = GameObject.CreatePrimitive(PrimitiveType.Cube);
            accent.name = "Accessory";
            accent.transform.SetParent(head.transform);
            accent.transform.localPosition = new Vector3(0, 0.6f, 0);
            accent.transform.localScale = new Vector3(0.8f, 0.3f, 0.8f);
            accent.GetComponent<Renderer>().material = LowPolyMaterials.Colored(config.accentColor, 0.3f);

            // Error material (red)
            errorMaterial = LowPolyMaterials.Colored(new Color(0.9f, 0.15f, 0.1f), 0.5f);

            // State change handler
            StateMachine.OnStateChanged += OnStateChanged;

            Debug.Log($"[AgentController] Initialized {agentId} ({agentType})");
        }

        void Update()
        {
            if (isMoving)
            {
                Vector3 dir = (targetPosition - transform.position);
                dir.y = 0;
                if (dir.magnitude < 0.2f)
                {
                    transform.position = new Vector3(targetPosition.x, transform.position.y, targetPosition.z);
                    isMoving = false;
                    onArrival?.Invoke();
                    onArrival = null;
                    return;
                }

                transform.position += dir.normalized * moveSpeed * Time.deltaTime;
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }
        }

        public void MoveTo(Vector3 position, System.Action callback = null)
        {
            targetPosition = position;
            isMoving = true;
            onArrival = callback;
        }

        public void MoveToDesk(System.Action callback = null)
        {
            if (AssignedDesk != null)
                MoveTo(AssignedDesk.seatPosition, callback);
        }

        void OnStateChanged(AgentState oldState, AgentState newState)
        {
            switch (newState)
            {
                case AgentState.Error:
                    if (bodyRenderer != null)
                        bodyRenderer.material = errorMaterial;
                    break;

                case AgentState.Completed:
                    // Could add celebration particle here
                    break;

                case AgentState.Killed:
                    StartCoroutine(FadeOut());
                    break;

                default:
                    if (bodyRenderer != null && bodyRenderer.material != normalMaterial)
                        bodyRenderer.material = normalMaterial;
                    break;
            }
        }

        System.Collections.IEnumerator FadeOut()
        {
            float duration = 1f;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float alpha = 1f - (elapsed / duration);
                transform.localScale = Vector3.one * alpha;
                yield return null;
            }
            Destroy(gameObject);
        }

    }
}
