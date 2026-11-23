using System.Collections.Generic;
using UnityEngine;

internal sealed class MapLandmark : MonoBehaviour
{
    internal enum Kind { Chest, Jackpot, Blessing, Boss, Portal, FreeChest }

    private static readonly HashSet<MapLandmark> active = new();
    private MonoBehaviour source;

    internal static IReadOnlyCollection<MapLandmark> Active => active;
    internal Kind Icon { get; private set; }

    internal bool Available => isActiveAndEnabled && source != null && (source switch
    {
        ChestInteraction chest => !chest.Opened,
        BlessingAltar altar => !altar.Used,
        MinotaurAltar boss => !boss.Summoned,
        _ => true
    });

    internal static void Track(MonoBehaviour source, Kind icon)
    {
        if (!source.TryGetComponent<MapLandmark>(out var location))
            location = source.gameObject.AddComponent<MapLandmark>();
        location.source = source;
        location.Icon = icon;
    }

    private void OnEnable() => active.Add(this);
    private void OnDisable() => active.Remove(this);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => active.Clear();
}
