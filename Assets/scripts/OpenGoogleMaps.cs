using System.Globalization;
using UnityEngine;

public class OpenGoogleMaps : MonoBehaviour
{
    public float latitude = 51.91706f;
    public float longitude = 4.47339f;

    public void OpenMaps() => Application.OpenURL(BuildUrl(latitude, longitude));

    public static string BuildUrl(float latitude, float longitude)
    {
        // Phones in Bulgarian or Dutch write 51,917 with a comma, which breaks the link.
        string lat = latitude.ToString("0.######", CultureInfo.InvariantCulture);
        string lon = longitude.ToString("0.######", CultureInfo.InvariantCulture);
        return $"https://www.google.com/maps/search/?api=1&query={lat},{lon}";
    }
}
