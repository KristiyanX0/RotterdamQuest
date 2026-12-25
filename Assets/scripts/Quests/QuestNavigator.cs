using Solo.MOST_IN_ONE;
using UnityEngine;

/// <summary>
/// Turns the page of the quest when the player reaches the place it leads to.
/// The arrows keep working, so nobody gets stuck where the GPS is weak.
/// </summary>
[RequireComponent(typeof(SequenceManager))]
public class QuestNavigator : MonoBehaviour
{
    [Tooltip("Time to read a page before it can turn by itself.")]
    [SerializeField] private float minimumReadingSeconds = 8f;

    // Between high buildings phones are 30-50 m unsure. With only the approximate location it is kilometres.
    private const float WorstAccuracyMeters = 60f;

    private SequenceManager sequence;
    private ArrowController tutorialHand;
    private int shownStep = -1;
    private int furthestStep = -1;
    private float shownSince;

    void Awake()
    {
        sequence = GetComponent<SequenceManager>();
        tutorialHand = FindAnyObjectByType<ArrowController>(FindObjectsInactive.Include);
    }

    void Update()
    {
        int step = sequence.getIndex();
        if (step != shownStep)
        {
            shownStep = step;
            shownSince = Time.time;
        }
        // Whoever goes back to read a page again is not pushed forward.
        if (step < furthestStep) return;
        furthestStep = step;

        // The tutorial hides the arrows while its hand points at something: wait for the player too.
        if (tutorialHand != null && tutorialHand.gameObject.activeInHierarchy) return;
        if (GameDialog.IsOpen || Time.time - shownSince < minimumReadingSeconds) return;
        if (!PlayerLocation.TryGet(out float longitude, out float latitude)) return;
        if (!HasArrived(step, longitude, latitude, PlayerLocation.Accuracy)) return;

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        Most_HapticFeedback.Generate(Most_HapticFeedback.HapticTypes.Success);
#endif
        sequence.GoForward();
    }

    public static bool HasArrived(int step, float longitude, float latitude, float accuracy)
    {
        Vector2? end = QuestRoute.EndOf(step);
        return end.HasValue && accuracy <= WorstAccuracyMeters
            && QuestRoute.MetersBetween(new Vector2(longitude, latitude), end.Value) <= QuestRoute.ArrivalMeters;
    }
}
