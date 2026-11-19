using System.Collections;
using UnityEngine;

public sealed class ChestInteraction : MonoBehaviour
{
    private static int lastOpenFrame = -1;
    private ChestSpawner spawner;
    private Animator animator;
    private Transform player;
    private bool paid, opened;
    public bool Paid => paid;
    public bool Opened => opened;
    public void Initialize(ChestSpawner owner, bool isPaid)
    {
        spawner = owner; paid = isPaid;
        animator = GetComponentInChildren<Animator>(true);
        if (animator != null) animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        var gamePlayer = GameObject.FindGameObjectWithTag("Player");
        player = gamePlayer != null ? gamePlayer.transform : null;
        Play(paid ? "CrownedChest_Intro_ANIM" : "EpicChest_Intro_ANIM");
        StartCoroutine(IdleAfterIntro());
    }
    private IEnumerator IdleAfterIntro()
    {
        yield return new WaitForSecondsRealtime(Duration(paid ? "CrownedChest_Intro_ANIM" : "EpicChest_Intro_ANIM"));
        if (!opened) Play(paid ? "CrownedChest_Idle_ANIM" : "EpicChest_Idle_ANIM");
    }
    private void Update()
    {
        if (opened || player == null || PauseManager.IsPaused) return;
        if ((player.position - transform.position).sqrMagnitude > 12.25f) return;
        if (MinotaurAltar.InteractPressed() && lastOpenFrame != Time.frameCount)
        {
            if (spawner.TryOpen(this)) lastOpenFrame = Time.frameCount;
        }
    }
    public void Open(ChestItemData reward)
    {
        opened = true;
        AudioManager.PlayUi(SoundCue.Chest, .84f);
        Play(paid ? "CrownedChest_Opening_ANIM" : "EpicChest_Open_ANIM");
        StartCoroutine(PickupAfterOpening());
        Debug.Log($"Cofre: {reward.displayName} ({reward.rarity})", this);
    }
    private IEnumerator PickupAfterOpening()
    {
        yield return new WaitForSecondsRealtime(Duration(paid ? "CrownedChest_Opening_ANIM" : "EpicChest_Open_ANIM"));
        Play(paid ? "CrownedChest_Pickup_ANIM" : "EpicChest_Pickup_ANIM");
        yield return new WaitForSecondsRealtime(Duration(paid ? "CrownedChest_Pickup_ANIM" : "EpicChest_Pickup_ANIM"));
        gameObject.SetActive(false);
    }
    private void Play(string state) { if (animator != null) animator.Play(state, 0, 0); }
    private float Duration(string name)
    {
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name == name) return clip.length;
        return 1f;
    }
}
