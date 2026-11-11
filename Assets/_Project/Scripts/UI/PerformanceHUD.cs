using TMPro;
using UnityEngine;

public sealed class PerformanceHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text fpsText, enemyText;
    [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;
    private float elapsed;
    private int frames, displayedFps = -1, displayedEnemies = -1;
    private void Update()
    {
        elapsed += Time.unscaledDeltaTime; frames++;
        if (elapsed < refreshInterval) return;
        int fps = Mathf.RoundToInt(frames / elapsed);
        int enemies = EnemyPresence.Count(gameObject.scene);
        elapsed = 0; frames = 0;
        if (fps != displayedFps) { fpsText.SetText("FPS: {0}",fps); displayedFps=fps; }
        if (enemies != displayedEnemies) { enemyText.SetText("Enemigos: {0}",enemies); displayedEnemies=enemies; }
    }
}
