using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class NMenuManager : MonoBehaviour
{
    public static NMenuManager instance;

    public NMenu[] menus;

    void Awake()
    {
        instance = this;
    }

    public void OpenMenu(string menuName)
    {
        for (int i = 0; i < menus.Length; i++)
        {
            if (menus[i].menuName == menuName)
            {
                menus[i].Open();
            }
            else if (menus[i].isOpen)
            {
                CloseMenu(menus[i]);
            }
        }
    }

    public void OpenMenu(NMenu menu)
    {
        for (int i = 0; i < menus.Length; i++)
        {
            if (menus[i].isOpen)
            {
                CloseMenu(menus[i]);
            }
        }

        menu.Open();
    }

    public void CloseMenu(NMenu menu)
    {
        menu.Close();
    }
}