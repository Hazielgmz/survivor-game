using UnityEngine;
[RequireComponent(typeof(SpriteRenderer))]
public sealed class SpriteFlipbook : MonoBehaviour
{
    private SpriteRenderer rendererComponent;
    private Sprite[] frames;
    private float fps, elapsed;
    private int index;
    private void Awake() => rendererComponent = GetComponent<SpriteRenderer>();
    private void OnEnable() { elapsed = 0; index = 0; Show(); }
    public void SetFrames(Sprite[] value, float rate)
    {
        frames = value; fps = Mathf.Max(0, rate); elapsed = 0; index = 0; Show();
    }
    private void Show()
    {
        if (rendererComponent == null) rendererComponent = GetComponent<SpriteRenderer>();
        rendererComponent.sprite = frames != null && frames.Length > 0 ? frames[index] : null;
    }
    private void Update()
    {
        if (frames == null || frames.Length < 2 || fps <= 0 || Time.deltaTime <= 0) return;
        elapsed += Time.deltaTime * fps;
        if (elapsed < 1) return;
        int steps = Mathf.FloorToInt(elapsed);
        elapsed -= steps; index = (index + steps) % frames.Length; Show();
    }
}
