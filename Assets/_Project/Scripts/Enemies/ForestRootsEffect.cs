using UnityEngine;

// The boss keeps these renderers for its whole lifetime, including pool reuse.
public sealed class ForestRootsEffect
{
    private const int RingPoints = 48;
    private const float EruptionDuration = 0.54f;
    private readonly LineRenderer warning;
    private readonly LineRenderer[] branches = new LineRenderer[7];
    private readonly Vector3[] feet = new Vector3[7];
    private readonly Vector3[] outward = new Vector3[7];
    private float age;
    private bool erupting;

    public ForestRootsEffect(Transform owner, Material material)
    {
        warning = CreateLine(owner, material, "Aviso de raíces", RingPoints, 0.085f);
        warning.loop = true;
        for (int i = 0; i < branches.Length; i++)
            branches[i] = CreateLine(owner, material, "Rama", 4, 0.21f);
    }

    public void Warn(Vector3 center, float radius)
    {
        Hide();
        for (int i = 0; i < RingPoints; i++)
        {
            float angle = i * Mathf.PI * 2 / RingPoints;
            Vector3 point = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            warning.SetPosition(i, Surface(point) + Vector3.up * 0.07f);
        }
        for (int i = 0; i < branches.Length; i++)
        {
            float angle = i * 2.39996f;
            outward[i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            feet[i] = Surface(center + outward[i] * (radius * (0.18f + 0.1f * i)));
        }
        warning.startColor = warning.endColor = new Color(1f, 0.49f, 0.08f);
        warning.enabled = true;
    }

    public void Erupt()
    {
        warning.enabled = false;
        erupting = true;
        age = 0f;
        Step(0f);
    }

    public void Step(float dt)
    {
        if (!erupting)
        {
            if (warning.enabled)
            {
                age += dt;
                warning.widthMultiplier = Mathf.Lerp(0.06f, 0.16f, Mathf.PingPong(age * 4f, 1f));
            }
            return;
        }

        age += dt;
        int frame = (int)(age * 6f / EruptionDuration);
        if (frame >= 6) { Hide(); return; }
        float growth = frame <= 2 ? (frame + 1) / 3f : (6 - frame) / 3f;
        for (int i = 0; i < branches.Length; i++)
        {
            var branch = branches[i];
            float height = (0.8f + i % 3 * 0.38f) * growth;
            Vector3 foot = feet[i];
            Vector3 side = outward[i];
            branch.SetPosition(0, foot);
            branch.SetPosition(1, foot + Vector3.up * (height * 0.48f) + side * (growth * 0.12f));
            branch.SetPosition(2, foot + Vector3.up * (height * 0.81f) + side * (growth * 0.36f));
            branch.SetPosition(3, foot + Vector3.up * height + side * (growth * 0.62f));
            branch.startColor = new Color(0.28f, 0.12f, 0.05f);
            branch.endColor = frame <= 1 ? new Color(1f, 0.69f, 0.24f) : new Color(0.62f, 0.35f, 0.12f);
            branch.enabled = true;
        }
    }

    public void Hide()
    {
        warning.enabled = false;
        foreach (var branch in branches) branch.enabled = false;
        erupting = false;
        age = 0f;
    }

    private static Vector3 Surface(Vector3 point) =>
        BossGround.TrySample(point, out var ground) ? ground : point;

    private static LineRenderer CreateLine(Transform owner, Material material, string name, int points, float width)
    {
        var line = new GameObject(name).AddComponent<LineRenderer>();
        line.transform.SetParent(owner, false);
        line.sharedMaterial = material;
        line.positionCount = points;
        line.startWidth = width;
        line.endWidth = points == RingPoints ? width : 0.035f;
        line.enabled = false;
        return line;
    }
}
