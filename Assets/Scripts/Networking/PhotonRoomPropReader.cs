using System;
using ExitGames.Client.Photon;
using UnityEngine;

/// <summary>Robust decoding of Photon <see cref="Room.CustomProperties"/> values (Photon may send byte/short/long/float tokens).</summary>
public static class PhotonRoomPropReader
{
    public static bool TryReadNonNegativeInt(Hashtable props, string key, out int value)
    {
        value = 0;
        if (props == null || string.IsNullOrEmpty(key))
        {
            return false;
        }

        if (!props.TryGetValue(key, out object o) || o == null)
        {
            return false;
        }

        if (TryCoerceNonNegative(o, out int v))
        {
            value = v;
            return true;
        }

        return false;
    }

    /// <returns>Clamp to &gt;= 0.</returns>
    public static int ReadNonNegativeInt(Hashtable props, string key, int defaultIfMissingOrInvalid)
    {
        return TryReadNonNegativeInt(props, key, out int v) ? v : defaultIfMissingOrInvalid;
    }

    private static bool TryCoerceNonNegative(object o, out int value)
    {
        try
        {
            switch (o)
            {
                case int i:
                    value = Mathf.Max(0, i);
                    return true;
                case byte b:
                    value = b;
                    return true;
                case sbyte sb:
                    value = Mathf.Max(0, sb);
                    return true;
                case short sh:
                    value = Mathf.Max(0, sh);
                    return true;
                case ushort ush:
                    value = ush;
                    return true;
                case uint ui:
                    if (ui <= int.MaxValue)
                    {
                        value = (int)ui;
                        return true;
                    }

                    break;
                case long lng:
                    if (lng >= 0 && lng <= int.MaxValue)
                    {
                        value = (int)lng;
                        return true;
                    }

                    break;
                case float f:
                {
                    if (f >= 0f && f <= int.MaxValue && !float.IsNaN(f))
                    {
                        value = Mathf.RoundToInt(f);
                        return true;
                    }

                    break;
                }
                case double d:
                {
                    if (d >= 0d && d <= int.MaxValue && !double.IsNaN(d))
                    {
                        value = (int)Math.Round(d);
                        return true;
                    }

                    break;
                }
                case string s when int.TryParse(s.Trim(), out int parsed):
                    value = Mathf.Max(0, parsed);
                    return true;
            }

            long convertedLong = Convert.ToInt64(o);
            if (convertedLong >= 0 && convertedLong <= int.MaxValue)
            {
                value = (int)convertedLong;
                return true;
            }
        }
        catch
        {
            // Fall through — invalid token
        }

        value = 0;
        return false;
    }
}
