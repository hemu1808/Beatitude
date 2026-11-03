using Beatitude.Gameplay.Input;
using UnityEngine;

namespace Beatitude.UI.Components
{
    /// <summary>
    /// Visual overlay for <see cref="TouchJoystickInputProvider"/>.
    /// Positions the outer ring at the touch origin and offsets the inner thumb knob by the normalized tilt vector.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VirtualJoystick : MonoBehaviour
    {
        [SerializeField] private float _visualRadiusPixels = 64.0f;

        private TouchJoystickInputProvider _provider;
        private Vector2 _ringPosition;
        private Vector2 _knobOffset;
        private bool _isVisible;

        public bool IsVisible => _isVisible;
        public Vector2 RingPosition => _ringPosition;
        public Vector2 KnobOffset => _knobOffset;

        public void Bind(TouchJoystickInputProvider provider)
        {
            _provider = provider;
        }

        public void SyncVisualState()
        {
            if (_provider == null || !_provider.IsEnabled || !_provider.IsDragging)
            {
                _isVisible = false;
                _knobOffset = Vector2.zero;
                return;
            }

            _isVisible = true;
            _ringPosition = _provider.TouchOrigin;
            _knobOffset = _provider.GetTiltVector() * _visualRadiusPixels;
        }

        private void LateUpdate()
        {
            SyncVisualState();
        }
    }
}
