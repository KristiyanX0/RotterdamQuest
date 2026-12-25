using UnityEngine;
using UnityEngine.UI;

/// <summary>Opens pages that are prefabs, such as the credits.</summary>
public class Initiate : MonoBehaviour
{
    public static void instantiatePrefabIfNonExisting(GameObject prefab)
    {
        if (GameObject.Find(prefab.name) == null) instantiatePrefab(prefab);
    }

    public static void instantiatePrefab(GameObject prefab)
    {
        GameObject page = Instantiate(prefab);
        page.name = prefab.name;
        foreach (CanvasScaler scaler in page.GetComponentsInChildren<CanvasScaler>(true)) ScreenFit.FitPage(scaler);
    }
}
