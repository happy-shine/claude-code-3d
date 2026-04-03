using UnityEngine;
using ClaudeCode3D.Agents;

namespace ClaudeCode3D.Interaction
{
    public class CameraController : MonoBehaviour
    {
        public enum CameraMode { Free, Follow, Closeup }

        [Header("Settings")]
        public float panSpeed = 20f;
        public float rotateSpeed = 150f;
        public float zoomSpeed = 10f;
        public float minZoom = 5f;
        public float maxZoom = 80f;
        public float flyToSpeed = 5f;

        public CameraMode mode = CameraMode.Free;
        public Transform followTarget;

        float distance = 40f;
        float yaw = 45f;
        float pitch = 45f;
        Vector3 focusPoint = Vector3.zero;
        Vector3 flyToTarget;
        bool isFlying;

        void Start()
        {
            distance = 60f;
            pitch = 55f;
            yaw = 0f;
            focusPoint = new Vector3(0, 0, 0);
            UpdateCameraPosition();
        }

        void LateUpdate()
        {
            if (isFlying)
            {
                transform.position = Vector3.Lerp(transform.position, flyToTarget, flyToSpeed * Time.deltaTime);
                if (Vector3.Distance(transform.position, flyToTarget) < 0.5f)
                    isFlying = false;
                transform.LookAt(focusPoint + Vector3.up * 2f);
                return;
            }

            switch (mode)
            {
                case CameraMode.Free:
                    HandleFreeCam();
                    break;
                case CameraMode.Follow:
                    HandleFollowCam();
                    break;
                case CameraMode.Closeup:
                    HandleFreeCam(); // Allow manual control in closeup
                    break;
            }

            UpdateCameraPosition();
        }

        void HandleFreeCam()
        {
            // Right-click drag to rotate
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * rotateSpeed * Time.deltaTime;
                pitch -= Input.GetAxis("Mouse Y") * rotateSpeed * Time.deltaTime;
                pitch = Mathf.Clamp(pitch, 10f, 85f);
            }

            // WASD to pan
            float h = Input.GetAxis("Horizontal");
            float v = Input.GetAxis("Vertical");
            if (h != 0 || v != 0)
            {
                Vector3 forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                focusPoint += (forward * v + right * h) * panSpeed * Time.deltaTime;
            }

            // Scroll to zoom
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0)
            {
                distance -= scroll * zoomSpeed;
                distance = Mathf.Clamp(distance, minZoom, maxZoom);
            }
        }

        void HandleFollowCam()
        {
            if (followTarget != null)
                focusPoint = Vector3.Lerp(focusPoint, followTarget.position, 5f * Time.deltaTime);

            // Still allow rotation
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * rotateSpeed * Time.deltaTime;
                pitch -= Input.GetAxis("Mouse Y") * rotateSpeed * Time.deltaTime;
                pitch = Mathf.Clamp(pitch, 10f, 85f);
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0)
            {
                distance -= scroll * zoomSpeed;
                distance = Mathf.Clamp(distance, minZoom, maxZoom);
            }
        }

        void UpdateCameraPosition()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 offset = rotation * (Vector3.back * distance);
            transform.position = focusPoint + offset;
            transform.LookAt(focusPoint + Vector3.up * 2f);
        }

        public void FlyTo(Vector3 target)
        {
            focusPoint = target;
            distance = 10f;
            isFlying = true;
            flyToTarget = target + Quaternion.Euler(pitch, yaw, 0) * (Vector3.back * distance);
            mode = CameraMode.Closeup;
        }

        public void FollowAgent(AgentController agent)
        {
            if (agent == null) return;
            followTarget = agent.transform;
            mode = CameraMode.Follow;
            distance = 15f;
        }

        public void ResetToFree()
        {
            mode = CameraMode.Free;
            followTarget = null;
            distance = 40f;
        }
    }
}
