using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EvoIPD.Visualization
{
    /// <summary>
    /// One robot on the arena. It only knows its size and its color,
    /// and moves smoothly towards them every frame.
    /// </summary>
    public class RobotView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Renderer body;
        [SerializeField] private int[] coloredParts; // material slots that change color
        [SerializeField] private float smoothSpeed = 8f;

        [Header("Size = score")]
        [SerializeField] private float minSize = 1.1f;
        [SerializeField] private float maxSize = 2.4f;

        [Header("Color = behavior")]
        [SerializeField] private Color newbornColor = Color.gray;
        [SerializeField] private Color defectColor = new Color(0.9f, 0.1f, 0.1f);
        [SerializeField] private Color cooperateColor = new Color(0.1f, 0.85f, 0.2f);

        public event Action Clicked;

        private Material[] _materials;
        private float _targetSize;
        private Color _targetColor;
        private Color _currentColor;

        private void Awake()
        {
            _materials = body.materials; // own copy, so each robot has its own color
            _currentColor = newbornColor;
            _targetColor = newbornColor;
            transform.localScale = Vector3.zero;
        }

        // born: small and gray, because it did not play yet
        public void ShowNewborn()
        {
            _targetSize = minSize;
            _targetColor = newbornColor;
        }

        // after playing: both values are from 0 to 1
        public void ShowResult(float score, float coopRate)
        {
            _targetSize = Mathf.Lerp(minSize, maxSize, score);
            _targetColor = Color.Lerp(defectColor, cooperateColor, coopRate);
        }

        public void Hide()
        {
            _targetSize = 0f;
        }

        // called by the EventSystem (needs the collider here and the PhysicsRaycaster on the camera)
        public void OnPointerClick(PointerEventData eventData)
        {
            Clicked?.Invoke();
        }

        private void Update()
        {
            float t = smoothSpeed * Time.deltaTime;

            float size = Mathf.Lerp(transform.localScale.x, _targetSize, t);
            transform.localScale = Vector3.one * size;

            _currentColor = Color.Lerp(_currentColor, _targetColor, t);
            foreach (int part in coloredParts)
                _materials[part].color = _currentColor;
        }

        private void OnDestroy()
        {
            if (_materials == null) return;

            foreach (Material material in _materials)
                Destroy(material);
        }
    }
}
