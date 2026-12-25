using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

/// <summary>
/// The battle must not make the player wait until AR finds a surface.
/// The big test runs in the room that Unity simulates for AR: with a floor, walls and furniture, but without a phone.
/// </summary>
public class ArBattleTests
{
    private const string Simulation = "Assets/XR/Loaders/SimulationLoader.asset";

    private static XRManagerSettings Manager =>
        XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone).Manager;

    private static float? Ground(params (float, float)[] surfaces) => BattleGround.Pick(surfaces, 1.5f);

    [Test]
    public void TheGroundIsTheLowestSurfaceThatIsNotACrumb()
    {
        Assert.IsNull(Ground(), "nothing found yet");
        Assert.AreEqual(0f, Ground((0f, 0.15f)), "a small piece of the floor is enough");
        Assert.AreEqual(0f, Ground((0.75f, 1.2f), (0f, 0.5f)), "the table is not the floor");
        Assert.AreEqual(0f, Ground((0f, 4f), (-0.4f, 0.2f)), "a wrong crumb under the floor");
        Assert.IsNull(Ground((1.4f, 3f)), "a shelf next to the phone");
        Assert.IsNull(Ground((-6f, 9f)), "the street seen from a balcony");
        Assert.IsNull(Ground((0f, 0.02f)), "too small to be sure");
    }

    [TestCase(0f, TestName = "The phone looks ahead")]
    [TestCase(50f, TestName = "The phone looks down")]
    [TestCase(90f, TestName = "The phone lies flat")]
    [TestCase(-70f, TestName = "The phone looks at the sky")]
    public void HeStandsInFrontOfThePlayer(float down)
    {
        var phone = new GameObject("phone").transform;
        phone.SetPositionAndRotation(new Vector3(5f, 1.5f, -2f), Quaternion.Euler(down, 40f, 0f));
        Vector3 way = BattleGround.InFrontOf(phone, 0.1f) - phone.position;
        Object.DestroyImmediate(phone.gameObject);
        Assert.AreEqual(-1.4f, way.y, 0.001f);
        way.y = 0f;
        Assert.AreEqual(BattleGround.Distance, way.magnitude, 0.001f);
        Assert.Less(Vector3.Angle(way, Quaternion.Euler(0f, 40f, 0f) * Vector3.forward), 0.1f);
    }

    [Test]
    public void EveryTroubleHasItsAdvice()
    {
        var said = new HashSet<string>();
        foreach (var reason in new[] { NotTrackingReason.InsufficientLight, NotTrackingReason.InsufficientFeatures, NotTrackingReason.ExcessiveMotion, NotTrackingReason.Initializing })
            Assert.IsTrue(said.Add(ARPrefabPlacer.AdviceFor(reason)), reason.ToString());
    }

    // What an earlier version hid: the sign lay exactly over the place it told the player to watch.
    [Test]
    public void TheSignDoesNotCoverTheShadow()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/AR/AR test.unity");
        var sign = (RectTransform)GameObject.Find("Position your phone").transform;
        Assert.Less(sign.anchoredPosition.y + sign.rect.height / 2f, -300f, "it belongs under the shadow");
        SpriteRenderer shadow = Object.FindAnyObjectByType<ARPrefabPlacer>().placementIndicator.GetComponent<SpriteRenderer>();
        Assert.Greater(shadow.color.a, 0.5f);
    }

    [UnityTest]
    public IEnumerator TheBattleBeginsAtOnceAndHeComesToStandOnTheFloor()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/AR/AR test.unity");
        Assert.IsTrue(Manager.TrySetLoaders(new List<XRLoader> { AssetDatabase.LoadAssetAtPath<XRLoader>(Simulation) }));
        yield return new EnterPlayMode();
        yield return null;
        yield return null;

        // From the first moment the shadow is in front of the player, wherever the phone looks.
        yield return Until(() => ARSession.state == ARSessionState.SessionTracking, 10f);
        yield return null;
        yield return null;
        Transform phone = Placer.arCamera.transform;
        Assert.IsEmpty(Object.FindObjectsByType<ARPlane>(), "the test must begin before a surface is known");
        CheckInFront(phone, Placer.placementIndicator.transform.position);

        GameObject.Find("TogglePrefab").GetComponent<Button>().onClick.Invoke();
        yield return null;
        var scholar = Object.FindAnyObjectByType<StandOnGround>();
        Assert.IsNotNull(scholar, "he did not appear");
        CheckInFront(phone, scholar.transform.position);

        // The player looks around. AR finds the floor, and he glides to it.
        Transform hand = GameObject.Find("SimulationCamera").transform;
        Vector3 place = hand.position;
        Quaternion turn = hand.rotation;
        float start = Time.realtimeSinceStartup, end = start + 25f;
        while (Time.realtimeSinceStartup < end && BattleGround.Find(Object.FindAnyObjectByType<ARPlaneManager>(), phone.position.y) == null)
        {
            float t = Time.realtimeSinceStartup - start;
            hand.SetPositionAndRotation(place + new Vector3(Mathf.Sin(t), 0f, Mathf.Cos(t) - 1f) * 0.3f,
                Quaternion.Euler(20f, turn.eulerAngles.y + Mathf.Sin(t * 0.7f) * 40f, 0f));
            yield return null;
        }
        float? floor = BattleGround.Find(Object.FindAnyObjectByType<ARPlaneManager>(), phone.position.y);
        Assert.IsTrue(floor.HasValue, "the simulated room has a floor");
        yield return new WaitForSecondsRealtime(2f);
        floor = BattleGround.Find(Object.FindAnyObjectByType<ARPlaneManager>(), phone.position.y);
        Assert.AreEqual(floor.Value, scholar.GetComponentInChildren<BoxCollider>().bounds.min.y, 0.08f, "his feet are not on the floor");
        yield return new ExitPlayMode();
    }

    private static ARPrefabPlacer Placer => Object.FindAnyObjectByType<ARPrefabPlacer>();

    private static void CheckInFront(Transform phone, Vector3 place)
    {
        Vector3 way = Vector3.ProjectOnPlane(place - phone.position, Vector3.up);
        Assert.AreEqual(BattleGround.Distance, way.magnitude, 0.1f, "too near or too far");
        Assert.Less(Vector3.Angle(way, BattleGround.Ahead(phone)), 3f, "not in front of the player");
    }

    private static IEnumerator Until(System.Func<bool> ready, float seconds)
    {
        for (float end = Time.realtimeSinceStartup + seconds; !ready() && Time.realtimeSinceStartup < end;) yield return null;
        Assert.IsTrue(ready(), "waited too long");
    }

    [UnityTearDown]
    public IEnumerator LeaveTheRoom()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
        Manager.TrySetLoaders(new List<XRLoader>());
    }
}
