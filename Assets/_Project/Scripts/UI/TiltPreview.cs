using Beatitude.UI.Screens;
using UnityEngine;
using UnityEngine.UIElements;

namespace Beatitude.UI
{
    /// <summary>Show the final steering signal only while the controls panel is open.</summary>
    internal sealed class TiltPreview
    {
        private readonly VisualElement _row, _dial;
        private readonly Label _direction;
        private readonly CalibrationScreen _calibration;
        private Vector2 _tilt;
        private readonly JourneyLanguage _words;
        private bool _visible;

        public TiltPreview(VisualElement root, CalibrationScreen calibration, JourneyLanguage words)
        {
            _words = words;
            _calibration = calibration;
            _row = root.Q("tilt-preview");
            _dial = _row.Q("tilt-dial");
            _direction = _row.Q<Label>("tilt-direction");
            _dial.generateVisualContent += Draw;
        }

        public void Show(bool visible)
        {
            _visible = visible;
            _row.EnableInClassList("hidden", !visible);
            if (visible)
            {
                _direction.text = string.Empty;
                Tick();
            }
        }

        public void Tick()
        {
            if (!_visible) return;
            var input = _calibration.LiveTiltPreview;
            if (input == _tilt && !string.IsNullOrEmpty(_direction.text)) return;
            _tilt = input;
            _direction.text = input.sqrMagnitude < .0001f ? _words["center"]
                : Mathf.Abs(input.x) > Mathf.Abs(input.y) ? input.x > 0 ? _words["right"] : _words["left"]
                : input.y > 0 ? _words["up"] : _words["down"];
            _dial.MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var rect = _dial.contentRect;
            var center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) * .5f - 3f;
            if (radius <= 6f) return;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(0), Angle.Degrees(360));
            painter.fillColor = new Color(.07f, .25f, .25f);
            painter.Fill();
            painter.strokeColor = new Color(.84f, .91f, .83f, .75f);
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            painter.MoveTo(center - Vector2.right * radius);
            painter.LineTo(center + Vector2.right * radius);
            painter.MoveTo(center - Vector2.up * radius);
            painter.LineTo(center + Vector2.up * radius);
            painter.Stroke();
            var dot = center + new Vector2(_tilt.x, -_tilt.y) * (radius - 6f);
            painter.BeginPath();
            painter.Arc(dot, 5f, Angle.Degrees(0), Angle.Degrees(360));
            painter.fillColor = new Color(1f, .80f, .46f);
            painter.Fill();
        }
    }
}
