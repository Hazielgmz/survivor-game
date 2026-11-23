using UnityEngine;

internal sealed class HealingPotion : MonoBehaviour
{
    internal const int DropPercentage = 3;
    private const float HealFraction = 0.15f;
    private const float FallbackPickupRange = 0.75f;
    private const float HoverHeight = 0.48f;

    private static Sprite artwork;
    private Health player;
    private PlayerStats playerStats;
    private Vector3 groundPosition;
    private float hoverTime;

    internal static void Spawn(Vector3 position, Health target)
    {
        if (artwork == null) artwork = Resources.Load<Sprite>("CrimsonPotion");
        if (artwork == null) return;

        var drop = new GameObject("Poción carmesí");
        drop.transform.position = position + Vector3.up * HoverHeight;
        drop.AddComponent<SpriteRenderer>().sprite = artwork;
        drop.AddComponent<SpriteBillboard>();

        var potion = drop.AddComponent<HealingPotion>();
        potion.player = target;
        potion.playerStats = target.GetComponent<PlayerStats>();
        potion.groundPosition = position;
    }

    private void Update()
    {
        if (PauseManager.IsPaused) return;

        hoverTime += Time.deltaTime;
        transform.position = groundPosition + Vector3.up * (HoverHeight + Mathf.Sin(hoverTime * 4f) * 0.08f);

        if (player == null || !player.isActiveAndEnabled || player.IsDead) return;

        float range = playerStats != null ? Mathf.Max(0f, playerStats.Get(StatType.PickupRange)) : FallbackPickupRange;
        if ((player.transform.position - groundPosition).sqrMagnitude > range * range) return;

        gameObject.SetActive(false);
        player.Heal(player.Max * HealFraction);
        AudioManager.PlayUi(SoundCue.Reward);
        Destroy(gameObject);
    }
}
