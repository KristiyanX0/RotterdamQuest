using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fills the white dashes of the route on the map, one after another, as far as the player has walked.
/// The dashes are a part of the map picture, so their places are written down here.
/// </summary>
public class RouteFill : MaskableGraphic
{
    private static readonly Color Pink = new Color(0.925f, 0.15f, 0.55f); // of the hearts

    // Of the width of the map. A dash is 0.0064 wide, and its white edge stays visible.
    private const float Width = 0.0043f;
    private const float Inset = 0.001f;
    private const float LegsPerSecond = 0.35f;

    // The dashes of every leg of QuestRoute: from (x, y) to (z, w), where (0,0) is the bottom left
    // corner of the picture and (1,1) the top right. Measured in Map_MID.png.
    private static readonly Vector4[][] Legs =
    {
        new[]
        {
            new Vector4(0.40732f, 0.50325f, 0.41135f, 0.49164f),
            new Vector4(0.41283f, 0.48882f, 0.41920f, 0.47106f),
            new Vector4(0.42091f, 0.46874f, 0.42728f, 0.45098f),
            new Vector4(0.42934f, 0.44835f, 0.43571f, 0.43058f),
        },
        new[]
        {
            new Vector4(0.44219f, 0.43430f, 0.46131f, 0.43959f),
            new Vector4(0.46435f, 0.44179f, 0.48332f, 0.44724f),
            new Vector4(0.48575f, 0.44936f, 0.50434f, 0.45627f),
            new Vector4(0.50818f, 0.45847f, 0.52715f, 0.46393f),
            new Vector4(0.53022f, 0.46613f, 0.54654f, 0.47065f),
        },
        new[]
        {
            new Vector4(0.55651f, 0.47461f, 0.57468f, 0.47472f),
            new Vector4(0.57895f, 0.47510f, 0.59878f, 0.47535f),
            new Vector4(0.60236f, 0.47524f, 0.60855f, 0.47521f),
        },
        new[]
        {
            new Vector4(0.63344f, 0.43092f, 0.63489f, 0.41209f),
            new Vector4(0.63505f, 0.40922f, 0.63683f, 0.39054f),
            new Vector4(0.63676f, 0.38700f, 0.63705f, 0.36822f),
            new Vector4(0.63854f, 0.35173f, 0.63838f, 0.34320f),
            new Vector4(0.63888f, 0.33886f, 0.64190f, 0.32035f),
            new Vector4(0.64360f, 0.31640f, 0.64825f, 0.29804f),
            new Vector4(0.64851f, 0.29456f, 0.65024f, 0.27837f),
            new Vector4(0.65030f, 0.27250f, 0.65072f, 0.25362f),
        }
    };

    private SequenceManager quest;
    private float shown = -1f;

    /// <summary>How much is filled now: 0 is nothing, 1 the first leg, 4 the whole route.</summary>
    public float Shown => Mathf.Max(0f, shown);

    public static RouteFill Create(Image map, SequenceManager quest)
    {
        var fill = new GameObject("RouteFill", typeof(RectTransform)).AddComponent<RouteFill>();
        fill.quest = quest;
        fill.raycastTarget = false; // the finger moves the map under it
        RectTransform rect = fill.rectTransform;
        rect.SetParent(map.transform, false);
        rect.SetAsFirstSibling(); // the diamonds stay in front
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        return fill;
    }

    private void Update()
    {
        if (quest == null) return;
        int step = quest.getIndex();
        Vector2? position = PlayerLocation.TryGet(out float longitude, out float latitude)
            ? new Vector2(longitude, latitude) : (Vector2?)null;
        float walked = QuestRoute.Walked(step, position);
        // Somebody who steps aside does not lose what is filled, but going back a page does.
        float target = shown < 0f || walked > shown || walked < QuestRoute.Walked(step, null) || shown > QuestRoute.WalkedAtMost(step)
            ? walked : shown;
        float next = shown < 0f ? target : Mathf.MoveTowards(shown, target, LegsPerSecond * Time.unscaledDeltaTime);
        if (Mathf.Approximately(next, shown)) return;
        shown = next;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        for (int leg = 0; leg < Legs.Length && leg < shown; leg++) AddLeg(mesh, Legs[leg], Mathf.Clamp01(shown - leg));
    }

    private void AddLeg(VertexHelper mesh, Vector4[] dashes, float part)
    {
        Rect map = rectTransform.rect;
        float inset = Inset * map.width, half = Width * map.width / 2f;

        float left = 0f;
        foreach (Vector4 dash in dashes) left += Length(dash, map) - 2f * inset;
        left *= part;

        foreach (Vector4 dash in dashes)
        {
            if (left <= 0f) return;
            Vector2 from = Place(dash.x, dash.y, map), to = Place(dash.z, dash.w, map);
            float length = Length(dash, map) - 2f * inset;
            Vector2 along = (to - from).normalized;
            from += along * inset;
            to = from + along * Mathf.Min(left, length);
            left -= length;
            Vector2 side = new Vector2(-along.y, along.x) * half;

            int first = mesh.currentVertCount;
            mesh.AddVert(from - side, Pink, Vector2.zero);
            mesh.AddVert(from + side, Pink, Vector2.zero);
            mesh.AddVert(to + side, Pink, Vector2.zero);
            mesh.AddVert(to - side, Pink, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }

    private static Vector2 Place(float x, float y, Rect map) => map.min + Vector2.Scale(new Vector2(x, y), map.size);

    private static float Length(Vector4 dash, Rect map) => Vector2.Distance(Place(dash.x, dash.y, map), Place(dash.z, dash.w, map));
}
