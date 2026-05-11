#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-shot generators for scene-built UI (survives exiting Play Mode). Run from the Unity menu with the target scene open, then save the scene.
/// </summary>
public static class ToonRushMenuAndLobbyUIBuilder
{
    private const string MainRootName = "TR_Generated_MainMenu";

    private const string LobbyRootName = "TR_Generated_OfflineLobby";

    [MenuItem("Toon Rush/UI/Generate Main Menu UI", false, 10)]
    public static void GenerateMainMenuUi()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            EditorUtility.DisplayDialog("Toon Rush", "Open 01_MainMenu (or your menu scene) and try again.", "OK");
            return;
        }

        DestroyByName(MainRootName);

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        GameSceneCatalog catalog = FindFirstGameSceneCatalogAsset();

        GameObject root = new GameObject(MainRootName);
        Undo.RegisterCreatedObjectUndo(root, "Create Main Menu UI");
        EditorSceneManager.MoveGameObjectToScene(root, scene);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        StretchRect(root.GetComponent<RectTransform>());

        GameObject mainPanel = CreatePanel(root.transform, "MainPanel", new Color(0.12f, 0.14f, 0.2f, 0.94f), new Vector2(80f, 80f), new Vector2(-80f, -80f));
        VerticalLayoutGroup v = mainPanel.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(32, 32, 28, 28);
        v.spacing = 16f;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlHeight = true;
        v.childForceExpandHeight = false;
        v.childControlWidth = true;
        v.childForceExpandWidth = true;

        AddTmp(mainPanel.transform, "Title", "Toon Rush", 44f, FontStyles.Bold, 72f, font);
        Button solo = AddButton(mainPanel.transform, "Btn_SoloRace", "Race (solo)", font);
        Button local = AddButton(mainPanel.transform, "Btn_LocalMultiplayer", "Local multiplayer", font);
        Button controls = AddButton(mainPanel.transform, "Btn_Controls", "Controls", font);
        Button quit = AddButton(mainPanel.transform, "Btn_Quit", "Quit", font);

        GameObject overlay = CreatePanel(root.transform, "ControlsOverlay", new Color(0.08f, 0.1f, 0.14f, 0.97f), new Vector2(120f, 100f), new Vector2(-120f, -100f));
        overlay.SetActive(false);
        VerticalLayoutGroup ov = overlay.AddComponent<VerticalLayoutGroup>();
        ov.padding = new RectOffset(24, 24, 20, 20);
        ov.spacing = 12f;
        ov.childAlignment = TextAnchor.UpperCenter;
        ov.childControlHeight = true;
        ov.childForceExpandHeight = false;
        ov.childControlWidth = true;
        ov.childForceExpandWidth = true;

        AddTmp(overlay.transform, "CtlTitle", "Control settings", 36f, FontStyles.Bold, 56f, font);

        GameObject tabRow = new GameObject("Tabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        tabRow.transform.SetParent(overlay.transform, false);
        tabRow.AddComponent<LayoutElement>().preferredHeight = 48f;
        HorizontalLayoutGroup h = tabRow.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 8f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childForceExpandWidth = true;
        h.childControlHeight = true;
        h.childForceExpandHeight = true;

        Button[] tabs = new Button[4];
        Image[] tabImgs = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            Button tb = AddButton(tabRow.transform, $"Tab_P{i + 1}", $"P{i + 1}", font);
            tabs[i] = tb;
            tabImgs[i] = tb.GetComponent<Image>();
        }

        Button[] bindBtns = new Button[6];
        TMP_Text[] bindTxts = new TMP_Text[6];
        Image[] bindImgs = new Image[6];
        for (int a = 0; a < 6; a++)
        {
            PlayerGameAction act = (PlayerGameAction)a;
            GameObject row = new GameObject($"Row_{act}", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(overlay.transform, false);
            row.AddComponent<LayoutElement>().preferredHeight = 44f;
            HorizontalLayoutGroup rh = row.GetComponent<HorizontalLayoutGroup>();
            rh.spacing = 10f;
            rh.childAlignment = TextAnchor.MiddleLeft;
            rh.childControlHeight = true;
            rh.childForceExpandHeight = true;

            AddTmp(row.transform, "Lbl", PlayerInputStore.Label(act), 24f, FontStyles.Normal, 180f, font);

            GameObject bindGo = new GameObject("Bind", typeof(RectTransform), typeof(Image), typeof(Button));
            bindGo.transform.SetParent(row.transform, false);
            LayoutElement ble = bindGo.AddComponent<LayoutElement>();
            ble.flexibleWidth = 1f;
            ble.minWidth = 200f;
            Image bimg = bindGo.GetComponent<Image>();
            bimg.color = new Color(0.25f, 0.3f, 0.4f, 1f);
            Button bb = bindGo.GetComponent<Button>();
            bb.targetGraphic = bimg;
            GameObject kt = new GameObject("Key", typeof(RectTransform), typeof(TextMeshProUGUI));
            kt.transform.SetParent(bindGo.transform, false);
            StretchRect(kt.GetComponent<RectTransform>());
            kt.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 2f);
            kt.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, -2f);
            TMP_Text ktmp = kt.GetComponent<TextMeshProUGUI>();
            ApplyFont(ktmp, font);
            ktmp.fontSize = 22f;
            ktmp.alignment = TextAlignmentOptions.Center;
            ktmp.text = "-";

            bindBtns[a] = bb;
            bindTxts[a] = ktmp;
            bindImgs[a] = bimg;
        }

        GameObject stGo = new GameObject("Status", typeof(RectTransform), typeof(TextMeshProUGUI));
        stGo.transform.SetParent(overlay.transform, false);
        stGo.AddComponent<LayoutElement>().preferredHeight = 32f;
        TMP_Text status = stGo.GetComponent<TextMeshProUGUI>();
        ApplyFont(status, font);
        status.fontSize = 20f;
        status.alignment = TextAlignmentOptions.Center;

        Button reset = AddButton(overlay.transform, "Btn_ResetSlot", "Reset this player to defaults", font);
        Button close = AddButton(overlay.transform, "Btn_CloseControls", "Close", font);

        ControlRebindingPanel rebind = overlay.AddComponent<ControlRebindingPanel>();
        SerializedObject rs = new SerializedObject(rebind);
        rs.FindProperty("_panelRoot").objectReferenceValue = overlay;
        rs.FindProperty("_fontOverride").objectReferenceValue = font;
        SetArrayRefs(rs, "_tabButtons", tabs);
        SetArrayRefs(rs, "_tabImages", tabImgs);
        SetArrayRefs(rs, "_bindButtons", bindBtns);
        SetArrayRefs(rs, "_bindKeyTexts", bindTxts);
        SetArrayRefs(rs, "_bindImages", bindImgs);
        rs.FindProperty("_statusLine").objectReferenceValue = status;
        rs.FindProperty("_resetSlotDefaultsButton").objectReferenceValue = reset;
        rs.FindProperty("_closePanelButton").objectReferenceValue = close;
        rs.ApplyModifiedPropertiesWithoutUndo();

        MainMenuController menu = root.AddComponent<MainMenuController>();
        SerializedObject ms = new SerializedObject(menu);
        ms.FindProperty("_sceneCatalog").objectReferenceValue = catalog;
        ms.FindProperty("_soloRaceButton").objectReferenceValue = solo;
        ms.FindProperty("_localMultiplayerButton").objectReferenceValue = local;
        ms.FindProperty("_openControlsButton").objectReferenceValue = controls;
        ms.FindProperty("_controlsOverlayRoot").objectReferenceValue = overlay;
        ms.FindProperty("_rebindingPanel").objectReferenceValue = rebind;
        ms.FindProperty("_quitButton").objectReferenceValue = quit;
        ms.ApplyModifiedPropertiesWithoutUndo();

        EnsureEventSystemInScene();

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log("[Toon Rush] Main menu UI generated under '" + MainRootName + "'. Save the scene.");
    }

    [MenuItem("Toon Rush/UI/Generate Offline Local Lobby UI", false, 11)]
    public static void GenerateOfflineLobbyUi()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            EditorUtility.DisplayDialog("Toon Rush", "Open 02_Lobby and try again.", "OK");
            return;
        }

        DestroyByName(LobbyRootName);

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        GameSceneCatalog catalog = FindFirstGameSceneCatalogAsset();

        GameObject root = new GameObject(LobbyRootName);
        Undo.RegisterCreatedObjectUndo(root, "Create Offline Lobby UI");
        EditorSceneManager.MoveGameObjectToScene(root, scene);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        StretchRect(root.GetComponent<RectTransform>());

        GameObject panel = CreatePanel(root.transform, "LobbyPanel", new Color(0.1f, 0.12f, 0.18f, 0.96f), new Vector2(100f, 80f), new Vector2(-100f, -80f));
        VerticalLayoutGroup v = panel.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(28, 28, 24, 24);
        v.spacing = 14f;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlHeight = true;
        v.childForceExpandHeight = false;
        v.childControlWidth = true;
        v.childForceExpandWidth = true;

        AddTmp(panel.transform, "LobbyTitle", "Local players — press your Forward key to join (in order)", 28f, FontStyles.Bold, 80f, font);

        TMP_Text[] slots = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject sgo = new GameObject($"Slot_{i}", typeof(RectTransform), typeof(TextMeshProUGUI));
            sgo.transform.SetParent(panel.transform, false);
            sgo.AddComponent<LayoutElement>().preferredHeight = 40f;
            TMP_Text st = sgo.GetComponent<TextMeshProUGUI>();
            ApplyFont(st, font);
            st.fontSize = 24f;
            st.alignment = TextAlignmentOptions.MidlineLeft;
            st.text = $"Player {i + 1} — …";
            slots[i] = st;
        }

        GameObject btnRow = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        btnRow.transform.SetParent(panel.transform, false);
        btnRow.AddComponent<LayoutElement>().preferredHeight = 52f;
        HorizontalLayoutGroup h = btnRow.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 16f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childForceExpandWidth = true;

        Button start = AddButton(btnRow.transform, "Btn_Start", "Start race", font);
        Button back = AddButton(btnRow.transform, "Btn_Back", "Back", font);

        OfflineLocalLobbyController lobby = root.AddComponent<OfflineLocalLobbyController>();
        SerializedObject ls = new SerializedObject(lobby);
        ls.FindProperty("_sceneCatalog").objectReferenceValue = catalog;
        ls.FindProperty("_autoJoinPlayer1").boolValue = true;
        ls.FindProperty("_minPlayersToStart").intValue = 2;
        ls.FindProperty("_startButton").objectReferenceValue = start;
        ls.FindProperty("_backButton").objectReferenceValue = back;
        SerializedProperty arr = ls.FindProperty("_slotStatusLines");
        arr.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            arr.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
        }

        ls.ApplyModifiedPropertiesWithoutUndo();

        EnsureEventSystemInScene();

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log("[Toon Rush] Offline lobby UI generated under '" + LobbyRootName + "'. Save the scene.");
    }

    private static void SetArrayRefs<T>(SerializedObject so, string propName, T[] refs)
        where T : Object
    {
        SerializedProperty p = so.FindProperty(propName);
        p.arraySize = refs.Length;
        for (int i = 0; i < refs.Length; i++)
        {
            p.GetArrayElementAtIndex(i).objectReferenceValue = refs[i];
        }
    }

    private static GameSceneCatalog FindFirstGameSceneCatalogAsset()
    {
        string[] guids = AssetDatabase.FindAssets("t:GameSceneCatalog");
        if (guids.Length == 0)
        {
            return null;
        }

        return AssetDatabase.LoadAssetAtPath<GameSceneCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }

    private static void DestroyByName(string objectName)
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] all = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        System.Collections.Generic.List<GameObject> kill = new System.Collections.Generic.List<GameObject>();
        foreach (GameObject go in all)
        {
            if (go != null && go.name == objectName && go.scene == scene)
            {
                kill.Add(go);
            }
        }

        foreach (GameObject go in kill)
        {
            Undo.DestroyObjectImmediate(go);
        }
    }

    private static void EnsureEventSystemInScene()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject es = new GameObject("EventSystem");
        Undo.RegisterCreatedObjectUndo(es, "EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        RectTransform rt = go.GetComponent<RectTransform>();
        StretchRect(rt);
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return go;
    }

    private static void StretchRect(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static void ApplyFont(TMP_Text tmp, TMP_FontAsset font)
    {
        if (tmp != null && font != null)
        {
            tmp.font = font;
        }
    }

    private static TMP_Text AddTmp(Transform parent, string name, string text, float fontSize, FontStyles style, float preferredHeight, TMP_FontAsset font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = preferredHeight;
        TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
        ApplyFont(tmp, font);
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.text = text;
        return tmp;
    }

    private static Button AddButton(Transform parent, string name, string label, TMP_FontAsset font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = 48f;
        Image img = go.GetComponent<Image>();
        img.color = new Color(0.28f, 0.34f, 0.48f, 1f);
        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        GameObject txt = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txt.transform.SetParent(go.transform, false);
        StretchRect(txt.GetComponent<RectTransform>());
        TMP_Text tmp = txt.GetComponent<TextMeshProUGUI>();
        ApplyFont(tmp, font);
        tmp.fontSize = 26f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.text = label;

        return btn;
    }
}
#endif
