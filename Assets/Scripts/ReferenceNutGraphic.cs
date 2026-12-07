using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Projects the recovered original nut mesh into Unity UI, with independent
    // lighting and depth ordering. The packaged shape/hole is retained, while
    // interaction and motion belong entirely to this project.
    public sealed class ReferenceNutGraphic : MaskableGraphic
    {
        private sealed class Geometry
        {
            public Vector3[] Vertices, Normals;
            public int[] Triangles;
        }
        private struct Face { public int Offset; public float Depth; }
        private static readonly Dictionary<string, Geometry> Cache = new Dictionary<string, Geometry>();
        private static readonly Vector3 View = new Vector3(0, .46f, .888f).normalized;
        private static readonly Vector3 Light = new Vector3(-.42f, .79f, .52f).normalized;
        public string MeshName = "Nut";
        public float Angle = 15;
        public bool Ghost;
        public int VisibleFaces { get; private set; }
        private Vector3[] _positions, _normals;
        private readonly List<Face> _faces = new List<Face>();
        private readonly UIVertex[] _triangle = new UIVertex[3];
        private float _spinRemaining, _spinSpeed;

        public void Spin(float seconds, float speed)
        { if (!UiMotion.Reduced) { _spinRemaining = seconds; _spinSpeed = speed; } }

        private void Update()
        {
            if (_spinRemaining <= 0) return;
            _spinRemaining -= Time.unscaledDeltaTime;
            Angle = (Angle + _spinSpeed * Time.unscaledDeltaTime) % 360;
            SetVerticesDirty();
        }

        private static Geometry Read(string name)
        {
            Geometry result;
            if (Cache.TryGetValue(name, out result)) return result;
            var model = Resources.Load<GameObject>("ReferenceModels/" + name);
            var filter = model == null ? null : model.GetComponentInChildren<MeshFilter>();
            var mesh = filter == null ? null : filter.sharedMesh;
            if (mesh == null || !mesh.isReadable) { Cache[name] = null; return null; }
            result = new Geometry { Vertices = mesh.vertices, Normals = mesh.normals, Triangles = mesh.triangles };
            Cache[name] = result;
            return result;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            VisibleFaces = 0;
            var mesh = Read(MeshName);
            if (mesh == null) return;
            if (_positions == null || _positions.Length != mesh.Vertices.Length)
            { _positions = new Vector3[mesh.Vertices.Length]; _normals = new Vector3[mesh.Vertices.Length]; }
            var rotation = Quaternion.Euler(0, Angle, 0);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < mesh.Vertices.Length; i++)
            {
                // The recovered OBJ uses Z as its extrusion/bolt axis.
                Vector3 original = mesh.Vertices[i];
                var p = rotation * new Vector3(original.x, original.z, original.y);
                Vector3 n = mesh.Normals.Length == mesh.Vertices.Length ? mesh.Normals[i] : Vector3.up;
                _normals[i] = rotation * new Vector3(n.x, n.z, n.y);
                Vector3 projected = new Vector3(p.x, p.y * View.z - p.z * View.y, Vector3.Dot(p, View));
                _positions[i] = projected;
                min = Vector2.Min(min, projected); max = Vector2.Max(max, projected);
            }
            var rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width / Mathf.Max(.001f, max.x - min.x), rect.height / Mathf.Max(.001f, max.y - min.y)) * .96f;
            Vector2 center = (min + max) * .5f;
            _faces.Clear();
            for (int at = 0; at < mesh.Triangles.Length; at += 3)
            {
                int a = mesh.Triangles[at], b = mesh.Triangles[at + 1], c = mesh.Triangles[at + 2];
                Vector3 normal = (_normals[a] + _normals[b] + _normals[c]).normalized;
                if (Vector3.Dot(normal, View) < .001f) continue;
                _faces.Add(new Face { Offset = at, Depth = (_positions[a].z + _positions[b].z + _positions[c].z) / 3 });
            }
            _faces.Sort((a, b) => a.Depth.CompareTo(b.Depth));
            VisibleFaces = _faces.Count;
            foreach (var face in _faces)
            {
                for (int corner = 0; corner < 3; corner++)
                {
                    int index = mesh.Triangles[face.Offset + corner];
                    Vector3 p = _positions[index];
                    float illumination = .44f + .68f * Mathf.Max(0, Vector3.Dot(_normals[index].normalized, Light));
                    var tint = Ghost ? new Color(.53f, .47f, .62f, .25f) : new Color(Mathf.Min(1, color.r * illumination), Mathf.Min(1, color.g * illumination), Mathf.Min(1, color.b * illumination), color.a);
                    var v = UIVertex.simpleVert;
                    v.position = new Vector3(rect.center.x + (p.x - center.x) * scale, rect.center.y + (p.y - center.y) * scale, 0);
                    v.color = tint;
                    _triangle[corner] = v;
                }
                int first = vh.currentVertCount;
                vh.AddVert(_triangle[0]); vh.AddVert(_triangle[1]); vh.AddVert(_triangle[2]);
                vh.AddTriangle(first, first + 1, first + 2);
            }
        }
    }

    public sealed class ReferenceBoltGraphic : MaskableGraphic
    {
        public bool Ghost;
        private void Quad(VertexHelper vh, float x, float y, float w, float h, Color tint)
        {
            var r = rectTransform.rect; int at = vh.currentVertCount;
            vh.AddVert(new Vector3(r.x + x, r.y + y), tint, Vector2.zero);
            vh.AddVert(new Vector3(r.x + x, r.y + y + h), tint, Vector2.zero);
            vh.AddVert(new Vector3(r.x + x + w, r.y + y + h), tint, Vector2.zero);
            vh.AddVert(new Vector3(r.x + x + w, r.y + y), tint, Vector2.zero);
            vh.AddTriangle(at, at + 1, at + 2); vh.AddTriangle(at, at + 2, at + 3);
        }
        private void Ellipse(VertexHelper vh, float x, float y, float rx, float ry, Color tint)
        {
            var r = rectTransform.rect; int at = vh.currentVertCount;
            vh.AddVert(new Vector3(r.x + x, r.y + y), tint, Vector2.zero);
            for (int i = 0; i <= 40; i++)
            {
                float angle = i * Mathf.PI * 2 / 40;
                vh.AddVert(new Vector3(r.x + x + Mathf.Cos(angle) * rx, r.y + y + Mathf.Sin(angle) * ry), tint, Vector2.zero);
                if (i > 0) vh.AddTriangle(at, at + i, at + i + 1);
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); float w = rectTransform.rect.width, h = rectTransform.rect.height;
            float alpha = Ghost ? .23f : 1;
            Ellipse(vh, w * .5f, 9, w * .51f, 14, new Color(.04f, .02f, .1f, .25f));
            Ellipse(vh, w * .5f, 15, w * .47f, 17, new Color(.57f, .59f, .67f, alpha));
            Ellipse(vh, w * .5f, 21, w * .45f, 15, new Color(.79f, .8f, .84f, alpha));
            float sw = w * .23f, sh = h - 39;
            for (int i = 0; i < 12; i++)
            {
                float q = (i + .5f) / 12, shade = .55f + .34f * Mathf.Sin(q * Mathf.PI);
                Quad(vh, (w - sw) / 2 + sw * i / 12, 25, sw / 12 + .3f, sh, new Color(shade, shade + .02f, shade + .045f, alpha));
            }
            for (float y = 29; y < h - 12; y += 7)
            {
                Ellipse(vh, w * .5f, y, sw / 2, 2.4f, new Color(.39f, .41f, .48f, alpha * .65f));
                Ellipse(vh, w * .49f, y + 1.8f, sw * .45f, 1.6f, new Color(.86f, .87f, .9f, alpha * .8f));
            }
            Ellipse(vh, w * .5f, h - 12, sw / 2, 5, new Color(.87f, .88f, .9f, alpha));
        }
    }
}
