using UnityEngine;

namespace ClaudeCode3D.Tools
{
    public class ToolStation : MonoBehaviour
    {
        public string ToolName { get; set; }
        public Vector3 WorkPosition => transform.position + Vector3.forward * -1.5f;
        public bool IsOccupied { get; set; }
    }
}
