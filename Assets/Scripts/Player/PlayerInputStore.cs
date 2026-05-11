using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Key bindings per player slot (0–3), persisted in <see cref="PlayerPrefs"/> as integer KeyCodes.
/// </summary>
public static class PlayerInputStore
{
    /// <summary>Default layout: P1 WASD+Space+LCtrl; P2 IJKL+T+Y; P3 Arrows+RCtrl+RAlt; P4 numpad 5/1/2/3 + 0 + Enter.</summary>
    private static readonly KeyCode[,] DefaultKeys =
    {
        { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.Space, KeyCode.LeftControl },
        { KeyCode.I, KeyCode.K, KeyCode.J, KeyCode.L, KeyCode.T, KeyCode.Y },
        { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.RightControl, KeyCode.RightAlt },
        { KeyCode.Keypad5, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad0, KeyCode.KeypadEnter }
    };

    private static readonly KeyCode[] KeyPollOrder = BuildKeyPollOrder();

    private static string PrefKey(int slot, PlayerGameAction action)
    {
        return $"TR_bind_s{slot}_a{(int)action}";
    }

    private static KeyCode[] BuildKeyPollOrder()
    {
        var list = new List<KeyCode>(320);
        foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
        {
            if (k <= KeyCode.None)
            {
                continue;
            }

            list.Add(k);
        }

        return list.ToArray();
    }

    public static KeyCode GetBinding(int slot, PlayerGameAction action)
    {
        slot = Mathf.Clamp(slot, 0, 3);
        string key = PrefKey(slot, action);
        if (!PlayerPrefs.HasKey(key))
        {
            return DefaultKeys[slot, (int)action];
        }

        return (KeyCode)PlayerPrefs.GetInt(key, (int)DefaultKeys[slot, (int)action]);
    }

    public static void SetBinding(int slot, PlayerGameAction action, KeyCode code)
    {
        slot = Mathf.Clamp(slot, 0, 3);
        PlayerPrefs.SetInt(PrefKey(slot, action), (int)code);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Assigns <paramref name="code"/> to (<paramref name="slot"/>, <paramref name="action"/>)
    /// if it is not already used by any other binding (including two actions on the same slot).
    /// </summary>
    public static bool TrySetBinding(int slot, PlayerGameAction action, KeyCode code, out string errorMessage)
    {
        errorMessage = null;
        slot = Mathf.Clamp(slot, 0, 3);
        if (code == KeyCode.None)
        {
            errorMessage = "Invalid key.";
            return false;
        }

        if (code == KeyCode.Escape)
        {
            errorMessage = "Escape is reserved to cancel rebinding.";
            return false;
        }

        for (int s = 0; s < 4; s++)
        {
            for (int a = 0; a < 6; a++)
            {
                if (s == slot && a == (int)action)
                {
                    continue;
                }

                if (GetBinding(s, (PlayerGameAction)a) == code)
                {
                    errorMessage = $"That key is already used (Player {s + 1}, {Label((PlayerGameAction)a)}).";
                    return false;
                }
            }
        }

        SetBinding(slot, action, code);
        return true;
    }

    public static void ResetSlotToDefaults(int slot)
    {
        slot = Mathf.Clamp(slot, 0, 3);
        for (int i = 0; i < 6; i++)
        {
            PlayerPrefs.SetInt(PrefKey(slot, (PlayerGameAction)i), (int)DefaultKeys[slot, i]);
        }

        PlayerPrefs.Save();
    }

    public static void ResetAllSlotsToDefaults()
    {
        for (int slot = 0; slot < 4; slot++)
        {
            ResetSlotToDefaults(slot);
        }
    }

    public static bool GetKey(int slot, PlayerGameAction action)
    {
        return Input.GetKey(GetBinding(slot, action));
    }

    public static bool GetKeyDown(int slot, PlayerGameAction action)
    {
        return Input.GetKeyDown(GetBinding(slot, action));
    }

    public static string Label(PlayerGameAction action)
    {
        switch (action)
        {
            case PlayerGameAction.Forward:
                return "Forward";
            case PlayerGameAction.Back:
                return "Back";
            case PlayerGameAction.Left:
                return "Left";
            case PlayerGameAction.Right:
                return "Right";
            case PlayerGameAction.Jump:
                return "Jump";
            case PlayerGameAction.Slide:
                return "Slide";
            default:
                return action.ToString();
        }
    }

    /// <summary>Keys to scan in order when listening for a new binding (avoids per-frame Enum.GetValues allocation).</summary>
    public static IReadOnlyList<KeyCode> PollOrder => KeyPollOrder;
}
