using UnityEngine;

namespace ClaudeCode3D.Data
{
    public enum FileCategory { Read, Edit, Other }

    public class FileInfoComponent : MonoBehaviour
    {
        public string toolName;
        public string filePath;
        public string content; // tool result or formatted diff
        public FileCategory category;
        public Texture2D imageTexture;
        public bool hasImage;
    }
}
