using UnityEngine;

/// <summary>Hides test buttons from players. They stay visible in the Editor and in development builds.</summary>
public class DeveloperOnly : MonoBehaviour
{
    void Awake()
    {
        if (!Application.isEditor && !Debug.isDebugBuild) gameObject.SetActive(false);
    }
}
