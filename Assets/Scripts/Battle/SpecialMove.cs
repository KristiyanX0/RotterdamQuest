using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One special move: the beer, the bomb or the rock. A photo that is taken while its magic is on the
/// screen dazes the Scholar. Afterwards the move rests, whether the photo was taken or not.
/// </summary>
[Serializable]
public class SpecialMove
{
    [Serializable]
    public struct Show
    {
        public Animator animator;
        public string state;
    }

    public string name;
    public Button button;
    public Show[] shows;
    [Tooltip("How many times the sword can hit him before he wakes up.")]
    public int hits = 2;
    public float secondsDazed = 4f;
    public float cooldown = 10f;

    private float readyAt = float.NegativeInfinity;

    public void Use(float now) => readyAt = now + cooldown;

    public bool IsReady(float now) => now >= readyAt;

    public float SecondsLeft(float now) => Mathf.Max(0f, readyAt - now);

    /// <summary>1 when it was just used, 0 when it is ready.</summary>
    public float PartLeft(float now) => cooldown <= 0f ? 0f : Mathf.Clamp01(SecondsLeft(now) / cooldown);

    /// <summary>The reward for a shield that is raised in the last moment.</summary>
    public void Hasten(float seconds) => readyAt -= seconds;
}
