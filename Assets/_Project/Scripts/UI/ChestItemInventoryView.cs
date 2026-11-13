using UnityEngine;

// Shows the uncapped object collection beside the existing four tool slots while paused.
public sealed class ChestItemInventoryView : MonoBehaviour
{
    private Vector2 scroll;
    private PlayerInventory inventory;
    private void OnGUI()
    {
        if (!PauseManager.IsPaused) return;
        var pauseMenu = FindAnyObjectByType<PauseMenu>();
        if (pauseMenu == null || pauseMenu.content == null || !pauseMenu.content.activeSelf) return;
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventory>();
        if (inventory == null) return;
        float width = Mathf.Min(390, Screen.width * .27f);
        float height = Mathf.Min(440, Screen.height * .55f);
        var rect = new Rect(Screen.width - width - 20, Screen.height/2f-height/2f, width, height);
        GUI.Box(rect, "Objetos de cofres");
        var list = new Rect(rect.x+10, rect.y+30, rect.width-20, rect.height-40);
        int count = inventory.ChestItems.Count;
        scroll = GUI.BeginScrollView(list, scroll, new Rect(0,0,list.width-20, Mathf.Max(list.height, count*66)));
        for (int i=0;i<count;i++)
        {
            var entry = inventory.ChestItems[i];
            if (entry.data == null) continue;
            var data = entry.data;
            string label = $"{data.displayName} · {data.rarity} · {entry.count}/{data.maxCopies}\n{data.description}";
            GUI.Label(new Rect(2,i*66,list.width-24,63),label);
        }
        GUI.EndScrollView();
    }
}
