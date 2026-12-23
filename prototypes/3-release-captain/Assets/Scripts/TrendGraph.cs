using UnityEngine;

namespace ReleaseCaptain
{
    /// <summary>A small line graph drawn as a mesh. Add samples; old ones slide off the left edge.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class TrendGraph : MonoBehaviour
    {
        public Vector2 size = new Vector2(0.3f, 0.1f);
        public float maxValue = 100f;
        public float thickness = 0.0022f;
        public int samples = 90;
        public float secondsPerSample = 0.7f;

        float[] values;
        int count;
        float timer;
        Mesh mesh;
        Vector3[] vertices;

        void Awake()
        {
            values = new float[samples];
            mesh = new Mesh { name = "Trend" };
            mesh.MarkDynamic();
            vertices = new Vector3[samples * 2];
            var triangles = new int[(samples - 1) * 6];
            for (int i = 0; i < samples - 1; i++)
            {
                int v = i * 2, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2; triangles[t + 4] = v + 1; triangles[t + 5] = v + 3;
            }
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public void Feed(float value, float dt)
        {
            timer += dt;
            if (count == 0) { count = 1; }
            values[count - 1] = value;
            if (timer >= secondsPerSample)
            {
                timer = 0;
                if (count < samples) { values[count] = value; count++; }
                else { System.Array.Copy(values, 1, values, 0, samples - 1); values[samples - 1] = value; }
            }
            Redraw();
        }

        void Redraw()
        {
            for (int i = 0; i < samples; i++)
            {
                int j = Mathf.Min(i, count - 1);
                float x = (j / (samples - 1f) - 0.5f) * size.x;
                float y = (Mathf.Clamp01(values[j] / maxValue) - 0.5f) * size.y;
                // Offset at right angles to the line, so steep parts stay the same width.
                int n = Mathf.Min(j + 1, count - 1), p = Mathf.Max(j - 1, 0);
                Vector2 d = new Vector2((n - p) / (samples - 1f) * size.x + 1e-5f,
                    (Mathf.Clamp01(values[n] / maxValue) - Mathf.Clamp01(values[p] / maxValue)) * size.y).normalized;
                Vector2 o = new Vector2(-d.y, d.x) * thickness * 0.5f;
                vertices[i * 2] = new Vector3(x - o.x, y - o.y, 0);
                vertices[i * 2 + 1] = new Vector3(x + o.x, y + o.y, 0);
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
        }

        void OnDestroy() => Destroy(mesh);
    }
}
