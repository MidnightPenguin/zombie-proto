using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal; // DecalProjector lives here (URP)

/// <summary>
/// Spawns URP decal projectors at a surface point — blood on the wall behind
/// the shot. Randomises rotation and size (and picks from several textures) so
/// repeated hits don't look like the same sticker stamped over and over.
///
/// Put this on any always-present object (the Player, or an empty "World").
/// PlayerShooter finds it automatically. Assign one Material per blood texture.
/// </summary>
public class BloodDecalSpawner : MonoBehaviour
{
    [Header("Decal materials (one per blood texture)")]
    [Tooltip("Materials using the Shader Graphs/Decal shader, each with a different blood Base Map.")]
    [SerializeField] private Material[] bloodMaterials;

    [Header("Size (metres)")]
    [SerializeField] private float minSize = 0.4f;
    [SerializeField] private float maxSize = 0.9f;
    [Tooltip("How far the decal projects into the surface. Keep small.")]
    [SerializeField] private float projectionDepth = 0.2f;

    [Header("Placement")]
    [Tooltip("Nudge off the surface so the projection box straddles it.")]
    [SerializeField] private float surfaceOffset = 0.05f;

    [Header("Housekeeping")]
    [Tooltip("Oldest decals are removed once this many exist. 0 = unlimited.")]
    [SerializeField] private int maxDecals = 80;

    private readonly Queue<GameObject> _live = new();

    /// <summary>Paint a blood decal flush against a surface at 'point' facing 'normal'.</summary>
    public void SpawnAt(Vector3 point, Vector3 normal)
    {
        if (bloodMaterials == null || bloodMaterials.Length == 0) return;

        var go = new GameObject("BloodDecal");
        // Sit just off the surface, projecting INTO it (forward = -normal),
        // with a random roll around that axis so each splatter is oriented differently.
        go.transform.position = point + normal * surfaceOffset;
        go.transform.rotation = Quaternion.LookRotation(-normal) *
                                Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        var projector = go.AddComponent<DecalProjector>();
        projector.material = bloodMaterials[Random.Range(0, bloodMaterials.Length)];

        float s = Random.Range(minSize, maxSize);
        // x,y = decal footprint on the wall; z = projection depth.
        projector.size = new Vector3(s, s, projectionDepth);
        projector.pivot = new Vector3(0f, 0f, projectionDepth * 0.5f);

        Track(go);
    }

    private void Track(GameObject go)
    {
        if (maxDecals <= 0) return;
        _live.Enqueue(go);
        while (_live.Count > maxDecals)
        {
            var old = _live.Dequeue();
            if (old != null) Destroy(old);
        }
    }
}
