using UnityEngine;

namespace Apex.Racing
{
    /// <summary>
    /// Closed Catmull-Rom spline with arc-length parameterisation. Pure math — EditMode tests cover it.
    /// </summary>
    public sealed class RacingSpline
    {
        private readonly Vector3[] _points;
        private readonly float[] _segmentLengths;
        private readonly float _totalLength;
        private const int SamplesPerSegment = 24;

        public float Length => _totalLength;
        public int ControlPointCount => _points.Length;

        public RacingSpline(Vector3[] controlPoints)
        {
            if (controlPoints == null || controlPoints.Length < 4)
                throw new System.ArgumentException("Closed spline requires at least 4 control points.", nameof(controlPoints));
            _points = (Vector3[])controlPoints.Clone();
            _segmentLengths = new float[_points.Length];
            for (int i = 0; i < _points.Length; i++)
            {
                Vector3 a = _points[i];
                Vector3 b = _points[(i + 1) % _points.Length];
                _segmentLengths[i] = Vector3.Distance(a, b);
                _totalLength += _segmentLengths[i];
            }
        }

        private Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * ((2f * p1)
                + (-p0 + p2) * t
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private Vector3 PointAtSegment(int i, float t)
        {
            int n = _points.Length;
            return CatmullRom(_points[(i - 1 + n) % n], _points[i], _points[(i + 1) % n], _points[(i + 2) % n], t);
        }

        /// <summary>Evaluate the spline at normalized parameter t in [0,1).</summary>
        public Vector3 Sample(float t)
        {
            t = Mathf.Repeat(t, 1f);
            float target = t * _totalLength;
            float acc = 0f;
            for (int i = 0; i < _segmentLengths.Length; i++)
            {
                float seg = _segmentLengths[i];
                if (acc + seg >= target)
                {
                    float local = seg <= 1e-5f ? 0f : (target - acc) / seg;
                    return PointAtSegment(i, local);
                }
                acc += seg;
            }
            return _points[0];
        }

        public Vector3 Tangent(float t)
        {
            float d = 0.0015f;
            return (Sample(t + d) - Sample(t - d)).normalized;
        }

        /// <summary>Curvature estimate (1/turn radius) at t via tangent change. Used for AI braking zones.</summary>
        public float Curvature(float t)
        {
            Vector3 t0 = Tangent(t - 0.004f);
            Vector3 t1 = Tangent(t + 0.004f);
            float angle = Vector3.Angle(t0, t1) * Mathf.Deg2Rad;
            float arc = 0.008f * _totalLength;
            return arc <= 1e-5f ? 0f : angle / arc;
        }

        /// <summary>Closest spline parameter to a world position (coarse + refine).</summary>
        public float ClosestParameter(Vector3 position, int iterations = 48)
        {
            float bestT = 0f, bestDist = float.MaxValue;
            for (int i = 0; i < iterations; i++)
            {
                float t = (float)i / iterations;
                float d = (Sample(t) - position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; bestT = t; }
            }
            // Refine around bestT
            float step = 1f / iterations;
            for (int pass = 0; pass < 3; pass++)
            {
                step *= 0.5f;
                for (int i = -4; i <= 4; i++)
                {
                    float t = Mathf.Repeat(bestT + i * step, 1f);
                    float d = (Sample(t) - position).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; bestT = t; }
                }
            }
            return bestT;
        }

        public Vector3 PointAtDistance(float distance) => Sample(Mathf.Repeat(distance / Mathf.Max(1f, _totalLength), 1f));
    }
}
