using System;
using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Mechanisms;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Beatitude.Gameplay.Rendering
{
    // A single dynamic mesh for the moving inlays, pearl wake and weather.
    internal sealed class BoardEffects : IDisposable
    {
        private readonly Mesh _mesh;
        private readonly GameObject _root;
        private readonly Material _material;
        private readonly List<Vector3> _points = new List<Vector3>(320);
        private readonly List<Color> _colors = new List<Color>(320);
        private readonly List<int> _indices = new List<int>(480);
        private readonly List<Vector3> _normals = new List<Vector3>(320);
        private static readonly Vector3 RainNormal = new Vector3(0, .045f, -.13f).normalized;
        private static readonly Unity.Profiling.ProfilerMarker UploadMarker =
            new Unity.Profiling.ProfilerMarker("Beatitude.BoardEffects.Upload");
        private int _vertices, _rainVertices;
        private bool _stillValid, _stillHint, _stillPortal;
        private int _stillWind;
        private readonly Vector3[] _tail = new Vector3[12];
        private readonly float[] _times = new float[12];
        private int _head, _size, _world;
        private float _offset;
        private Color _sky, _previous, _accent;
        private float _collected, _time;
        private Vector4 _beacon;
        private bool _contrast, _complete;
        private bool _mobile, _dirty;
        private AdaptiveEffects _quality;
        private EffectCadence _cadence;
        private static readonly int Sun = Shader.PropertyToID("_IslandSun");
        private static readonly int Glow = Shader.PropertyToID("_IslandGlow");
        private static readonly int Beacon = Shader.PropertyToID("_IslandBeacon");
        private UnityEngine.Camera _lens;
        private IReadOnlyList<MazeCell> _route;

        public BoardEffects(Transform parent, Material material)
        {
            _material = material;
            _root = new GameObject("Wind and light");
            _root.transform.SetParent(parent, false);
            _mesh = new Mesh { name = "Sanctuary inlays" };
            _mesh.MarkDynamic();
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _root.AddComponent<MeshRenderer>().sharedMaterial = _material;
        }

        public void Begin(int size, int world, Color sky, int seed, UnityEngine.Camera lens)
        {
            _mobile = Application.isMobilePlatform;
            _lens = lens;
            _previous = lens != null ? lens.backgroundColor : sky;
            _sky = sky;
            _size = size;
            _world = world;
            _accent = world switch
            {
                1 => new Color(.46f, 1f, .65f), 2 => new Color(.44f, .84f, 1f),
                3 => new Color(.76f, .52f, 1f), 4 => new Color(1f, .9f, .72f),
                _ => new Color(1f, .65f, .32f)
            };
            _complete = _contrast = false;
            _time = _collected = 0;
            _beacon = Vector4.zero;
            _offset = (seed & 255) / 256f;
            Light(0, false);
            ResetTrail();
        }

        // The session stops ticking when the results sheet appears. Light the arch immediately.
        public void Respond(float collected, Vector4 beacon, bool contrast, bool complete, bool still)
        {
            if (_collected == collected && _beacon == beacon && _contrast == contrast && _complete == complete) return;
            _collected = collected;
            _beacon = beacon;
            _contrast = contrast;
            _complete = complete;
            _stillValid = false;
            _dirty = true;
            _material.SetVector(Beacon, beacon);
            if (complete) Light(still ? 0 : _time, still);
        }

        public void ResetTrail()
        {
            _stillValid = false;
            _dirty = true;
            for (int i = 0; i < _tail.Length; i++) _times[i] = -10;
            _head = 0;
            _route = null;
        }

        public void Hint(IReadOnlyList<MazeCell> path)
        {
            _route = path;
            _stillValid = false;
            _dirty = true;
        }

        public void Step(float time, Vector3 pearl, RotatingPlatformMechanism wind,
            (MazeCell entry, MazeCell landing)? portal, bool still, int trail, bool hint)
        {
            // Under Reduce motion, pearl lighting is independent of this mesh. Only a hint,
            // a lighting change, a consumed portal or a new wind direction invalidates the cache.
            int windDirection = wind == null ? -1 : (int)wind.CurrentOrientation;
            bool changed = _dirty || _stillHint != hint || _stillPortal != portal.HasValue ||
                _stillWind != windDirection || _stillValid != still;
            if (still && !changed) return;
            // Never throttle the wind direction, a requested route, or a changed game state.
            if (_mobile && !still) _quality.Observe(Time.unscaledDeltaTime);
            if (!_cadence.Due(time, _mobile && wind == null && !hint && !still, changed,
                30 - 8 * _quality.Reduction)) return;
            _dirty = false;
            _stillHint = hint;
            _stillPortal = portal.HasValue;
            _stillWind = windDirection;
            _stillValid = still;
            _points.Clear();
            _colors.Clear();
            int rainVertices = Atmosphere(still ? 0 : time, still);
            if (!still && trail > 0) Wake(time, _root.transform.InverseTransformPoint(pearl), trail);
            else for (int i = 0; i < _times.Length; i++) _times[i] = -10;
            if (portal.HasValue)
            {
                var (entry, landing) = portal.Value;
                float phase = still ? .5f : Mathf.Repeat(time * .64f, 1);
                Portal(Center(entry), true, 1 - phase);
                Portal(Center(landing), false, phase);
            }
            if (wind != null)
            {
                var pivot = Center(wind.Pivot);
                float angle = still ? (int)wind.CurrentOrientation * 90 : wind.CurrentAngleDegrees;
                var dir = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                var side = Vector3.Cross(Vector3.up, dir);
                Diamond(pivot, dir * .42f, side * .36f, new Color(.045f,.42f,.48f));
                pivot.y += .006f;
                Diamond(pivot + dir * .045f, dir * .24f, side * .074f, Color.white);
                Diamond(pivot + dir * .135f + Vector3.up * .004f, dir * .137f, side * .153f, new Color(1,.8f,.29f));
            }
            if (hint && _route != null)
            {
                for (int i = 1; i < Math.Min(LanternField.Reach + 1, _route.Count); i++)
                {
                    var p = Center(_route[i]);
                    var d = (p - Center(_route[i - 1])) * .5f;
                    Jewel(p - d, .096f, time, i - .5f, still);
                    Jewel(p, .13f - .012f * i, time, i, still);
                }
            }

            Upload(rainVertices);
        }

        private void Upload(int rainVertices)
        {
            using var profile = UploadMarker.Auto();
            int count = _points.Count;
            bool resized = count != _vertices;
            if (resized) _mesh.Clear();
            if (count > 0)
            {
                _mesh.SetVertices(_points, 0, count, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
                _mesh.SetColors(_colors);
                if (resized)
                {
                    // Four vertices and six indices per diamond. Retain the largest index buffer.
                    for (int n = _indices.Count / 6 * 4; n < count; n += 4)
                    {
                        _indices.Add(n); _indices.Add(n + 1); _indices.Add(n + 2);
                        _indices.Add(n); _indices.Add(n + 2); _indices.Add(n + 3);
                    }
                    _mesh.SetTriangles(_indices, 0, count / 4 * 6, 0, false);
                    float span = _size * 1.85f + 1;
                    float center = (_size - 1) * .5f;
                    _mesh.bounds = new Bounds(new Vector3(center, 1.5f, center), new Vector3(span, 4, span));
                }
                if (resized || rainVertices != _rainVertices)
                {
                    // Rain is the first batch and tilts in a fixed plane. Every other quad faces up.
                    _normals.Clear();
                    for (int i = 0; i < count; i++) _normals.Add(i < rainVertices ? RainNormal : Vector3.up);
                    _mesh.SetNormals(_normals);
                }
            }
            _vertices = count;
            _rainVertices = rainVertices;
        }

        private static Vector3 Center(MazeCell cell) => new Vector3(cell.X, .042f, cell.Y);

        private void Portal(Vector3 center, bool entry, float phase)
        {
            // Motion flows inward at the entrance and outward on landing. The center
            // stays solid only at the entrance, so the pair is readable when still.
            var violet = new Color(.76f, .48f, 1);
            Diamond(center, Vector3.forward * .4f, Vector3.right * .4f, violet);
            center.y += .004f;
            Diamond(center, Vector3.forward * .32f, Vector3.right * .32f, new Color(.18f, .10f, .30f));
            center.y += .004f;
            float radius = .17f + .11f * phase;
            float strength = Mathf.Sin(phase * Mathf.PI);
            var ring = Color.Lerp(new Color(.18f, .10f, .30f), violet, strength);
            Diamond(center, Vector3.forward * radius, Vector3.right * radius, ring);
            center.y += .004f;
            Diamond(center, Vector3.forward * (radius - .045f), Vector3.right * (radius - .045f),
                new Color(.18f, .10f, .30f));
            if (entry)
                Diamond(center + Vector3.up * .004f, Vector3.forward * .1f, Vector3.right * .1f, Color.white);
        }

        private void Jewel(Vector3 p, float size, float time, float distance, bool still)
        {
            // A single crest travels away from the pearl. Reduced motion keeps each mark steady.
            float pulse = still ? 0 : .5f + .5f * Mathf.Cos(2 * Mathf.PI * (.8f * time - .2f * distance));
            size *= 1 + .18f * pulse;
            p.y = .064f;
            Diamond(p, Vector3.forward * size, Vector3.right * size, new Color(.15f,.12f,.21f));
            Diamond(p + Vector3.up * .007f, Vector3.forward * (size * .72f), Vector3.right * (size * .72f),
                Color.Lerp(new Color(1,.78f,.17f), new Color(1,.98f,.68f), pulse));
        }

        private void Wake(float time, Vector3 position, int trail)
        {
            if ((position - _tail[_head]).sqrMagnitude > 1)
                for (int i = 0; i < _times.Length; i++) _times[i] = -10;
            if (time - _times[_head] > .039f && (position - _tail[_head]).sqrMagnitude > .003f)
            {
                _head = (_head + 1) % _tail.Length;
                _tail[_head] = position;
                _times[_head] = time;
            }
            for (int i = 0; i < _tail.Length; i++)
            {
                float life = 1 - (time - _times[i]) * 2;
                if (life <= 0) continue;
                var p = _tail[i];
                p.y = .06f + (1 - life) * (trail == 2 ? .24f : .04f);
                var color = trail == 1 ? new Color(.69f,.91f,1) : trail == 2 ? new Color(1,.74f,.25f)
                    : trail == 4 ? Color.Lerp(new Color(1,.14f,.08f), new Color(1,.9f,.38f), life)
                    : Color.Lerp(new Color(.81f,.46f,1), new Color(.15f,.98f,.8f), life);
                Diamond(p, Vector3.forward * (.09f * life), Vector3.right * (.09f * life), color);
            }
        }

        private void Light(float t, bool still)
        {
            float night = .5f - .5f * Mathf.Cos(6.283185f * (t / 120 + _offset));
            _time = t;
            float weather = Weather(t);
            float progress = _complete ? 1f : _collected;
            float energy = .09f * progress + .06f * _beacon.z;
            float angle = .05236f * t + _offset * 6.283185f + .52f * progress;
            var sun = new Vector4(-.56f * Mathf.Cos(angle), .9f, -.56f * Mathf.Sin(angle), 1);
            _material.SetVector(Sun, sun);
            var glow = _complete ? new Color(1f, .74f, .29f) : _accent;
            _material.SetVector(Glow, new Vector4(glow.r, glow.g, glow.b, _contrast ? 0 : energy));
            var day = Color.Lerp(_sky, new Color(.97f,.69f,.5f), .18f * weather);
            var sky = Color.Lerp(day, new Color(.073f,.105f,.212f), .76f * night);
            sky = Color.Lerp(sky, glow, energy * 1.65f);
            if (_lens != null) _lens.backgroundColor = still || _complete ? sky : Color.Lerp(_previous, sky, Mathf.SmoothStep(0,1,t / 1.6f));
            _material.SetColor("_Tint", _contrast ? Color.white :
                Color.Lerp(Color.white, new Color(.69f,.76f,.98f), night * (1 - progress * .6f)));
        }

        private float Weather(float t) => .5f + .5f * Mathf.Sin(.17f * t + _world);

        private int Atmosphere(float t, bool still)
        {
            Light(t, still);
            if (still) return 0;
            float weather = Weather(t);
            bool rain = _world == 1 && weather > .46f && _collected < 1;
            float drift = _world == 4 ? .045f : .014f;
            float fall = rain ? .84f : _world == 3 ? -.072f : .085f;
            var color = rain ? new Color(.79f,.94f,1) : Color.Lerp(_accent, Color.white, _collected * .52f);
            float span = _size * 1.85f;
            int count = Mathf.RoundToInt(18 + weather * 26) >> _quality.Reduction;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Repeat(.618034f * i + drift * t + _offset, 1);
                float z = Mathf.Repeat(.414214f * i + .009f * t, 1);
                float y = Mathf.Repeat(.27639f * i - t * fall, 1);
                var pos = new Vector3((x - .5f) * span, .12f + y * 2.6f, (z - .5f) * span);
                pos += new Vector3(_size - 1,0,_size - 1) * .5f;
                // Leave the playable surface clear.
                if (pos.x >= -.6f && pos.z >= -.6f && pos.x < _size - .4f && pos.z < _size - .4f) continue;
                float radius = (.018f + .024f * weather + .016f * _collected) * Mathf.Sin(y * Mathf.PI);
                float length = _world == 2 ? 2.3f : 1f;
                float width = _world == 4 ? 3.5f : 1f;
                Diamond(pos, rain ? Vector3.up * .13f + Vector3.forward * .045f : Vector3.forward * (radius * length),
                    Vector3.right * (rain ? .01f : radius * width), color);
            }
            return rain ? _points.Count : 0;
        }

        private void Diamond(Vector3 p, Vector3 north, Vector3 east, Color color)
        {
            _points.Add(p + north);
            _points.Add(p + east);
            _points.Add(p - north);
            _points.Add(p - east);
            for (int i = 0; i < 4; i++) _colors.Add(color);
        }

        public void Clear()
        {
            _vertices = _rainVertices = 0;
            if (_material != null)
            {
                _material.SetVector(Beacon, Vector4.zero);
                _material.SetVector(Glow, Vector4.zero);
                _material.SetVector(Sun, Vector4.zero);
                _material.SetColor("_Tint", Color.white);
            }
            _stillValid = false;
            _dirty = true;
            if (_mesh != null) _mesh.Clear();
            _route = null;
        }

        public void Dispose()
        {
            if (Application.isPlaying) { Object.Destroy(_mesh); Object.Destroy(_root); }
            else { Object.DestroyImmediate(_mesh); Object.DestroyImmediate(_root); }
        }
    }
}
