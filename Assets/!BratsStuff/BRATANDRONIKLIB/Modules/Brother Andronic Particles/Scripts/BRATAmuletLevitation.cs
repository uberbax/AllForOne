using UnityEngine;

namespace BRATANDRONIKLIB
{
    [DisallowMultipleComponent]
    public sealed class BRATAmuletLevitation : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float amplitude = 6f;
        [SerializeField, Min(0.1f)] private float period = 2.8f;

        private Vector3 restPosition;
        private float phase;

        private void OnEnable()
        {
            restPosition = transform.localPosition;
            phase = 0f;
        }

        private void LateUpdate()
        {
            phase = Mathf.Repeat(phase + Time.unscaledDeltaTime / Mathf.Max(0.1f, period), 1f);
            float offset = amplitude * Mathf.Sin(phase * 2f * Mathf.PI);
            var parent = transform.parent;
            // Amplitude is measured in the local UI units of the world-space canvas.
            Vector3 localUp = parent ? parent.InverseTransformDirection(Vector3.up) : Vector3.up;
            transform.localPosition = restPosition + localUp * offset;
        }

        private void OnDisable()
        {
            transform.localPosition = restPosition;
        }
    }
}

