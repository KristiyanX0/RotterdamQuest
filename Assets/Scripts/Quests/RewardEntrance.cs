using System.Collections;
using Solo.MOST_IN_ONE;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The reward jumps out of the dark with a flash and sparks every time its page opens.</summary>
[RequireComponent(typeof(Image))]
public class RewardEntrance : MonoBehaviour
{
    private const float Seconds = 0.45f;
    private const float SparksFrom = 260f; // the pictures are as big as the page, the reward itself is smaller

    private void OnEnable() => StartCoroutine(Jump());

    private void OnDisable() => transform.localScale = Vector3.one;

    private IEnumerator Jump()
    {
        bool sparked = false;
        transform.localScale = Vector3.zero;
        for (float time = 0f; time < Seconds; time += Mathf.Min(Time.deltaTime, 0.05f))
        {
            float t = time / Seconds;
            transform.localScale = Vector3.one * WeaponMotion.BackOut(t);
            if (!sparked && t > 0.45f) // it is biggest here
            {
                sparked = true;
                WeaponSpark.Flash(GetComponent<Image>());
                WeaponSpark.Burst((RectTransform)transform, SparksFrom);
                Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.Success);
            }
            yield return null;
        }
        transform.localScale = Vector3.one;
    }
}
