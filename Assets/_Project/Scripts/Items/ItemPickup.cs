using UnityEngine;

// Pool-spawned map objects use the same item limits and rewards as level-up cards.
// Banishment intentionally does not affect pickups in the world.
[RequireComponent(typeof(Collider), typeof(PooledObject))]
public sealed class ItemPickup : MonoBehaviour
{
    public ItemData item;
    public UpgradeRarity rarity;
    private bool collected;
    private void OnEnable() => collected=false;
    private void OnTriggerEnter(Collider other)
    {
        if(collected || !other.TryGetComponent<PlayerInventory>(out var inventory)) return;
        if(!inventory.AddItem(item,rarity)) return;
        collected=true;
        AudioManager.PlayUi(SoundCue.Reward);
        var token=GetComponent<PooledObject>();
        if(token.Owner != null) token.Owner.Release(gameObject);
        else gameObject.SetActive(false);
    }
}
