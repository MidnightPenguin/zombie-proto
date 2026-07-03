using UnityEngine;

/// <summary>
/// Spawns a quick fading line from a start point to an end point — a bullet
/// tracer. Doubles as a debug tool: you can see exactly where each shot went.
/// Self-destructs after it fades.
///
/// Usually you don't add this in the editor; the Gun spawns it in code via
/// BulletTracer.Spawn(...). But it needs a material to draw with (see Gun setup).
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class BulletTracer : MonoBehaviour
{
    private LineRenderer _line;
    private float _life;
    private float _age;
    private Color _startColor;
    private Color _endColor;

    public static BulletTracer Spawn(Material mat, Vector3 from, Vector3 to,
                                     float width = 0.02f, float life = 1f,
                                     Color? color = null)
    {
        var go = new GameObject("BulletTracer");
        // Add BulletTracer first — RequireComponent brings the LineRenderer with it.
        var t = go.AddComponent<BulletTracer>();
        var lr = go.GetComponent<LineRenderer>();
        lr.material = mat;
        lr.widthMultiplier = width;
        lr.positionCount = 2;
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
        lr.numCapVertices = 2;
        lr.textureMode = LineTextureMode.Stretch;

        Color c = color ?? new Color(1f, 0.85f, 0.4f); // warm tracer
        t.Init(c, life);
        return t;
    }

    private void Awake()
    {
        if (_line == null) _line = GetComponent<LineRenderer>();
    }

    private void Init(Color color, float life)
    {
        if (_line == null) _line = GetComponent<LineRenderer>();
        _life = Mathf.Max(0.01f, life);
        _age = 0f;
        _startColor = color;
        _endColor = color;
        Apply(1f);
    }

    private void Update()
    {
        _age += Time.deltaTime;
        float alpha = 1f - (_age / _life);
        if (alpha <= 0f) { Destroy(gameObject); return; }
        Apply(alpha);
    }

    private void Apply(float alpha)
    {
        Color s = _startColor; s.a = alpha;
        Color e = _endColor; e.a = alpha;
        _line.startColor = s;
        _line.endColor = e;
    }
}
