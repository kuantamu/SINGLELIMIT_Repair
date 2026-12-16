using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Read-only preflight checks for an AI-assisted Unity workflow.
/// This window never saves scenes, changes play mode, runs tests, or starts a build.
/// </summary>
public sealed class AIValidationPreflightWindow : EditorWindow
{
    private const string TestFrameworkPackage = "com.unity.test-framework";
    private readonly List<Row> rows = new List<Row>();
    private readonly Dictionary<string, TestDiscovery> testDiscovery = new Dictionary<string, TestDiscovery>();
    private Vector2 scrollPosition;
    private string startStatus = "未確認";
    private readonly List<string> stopReasons = new List<string>();
    private readonly List<string> unresolved = new List<string>();
    private int errorCount;
    private int warningCount;
    private bool consoleReadSucceeded;
    private bool compilationFailed;
    private bool hasDirtyScene;
    private bool editorBusy;

    [MenuItem("Tools/AI Validation/Preflight")]
    private static void Open()
    {
        AIValidationPreflightWindow window = GetWindow<AIValidationPreflightWindow>("AI Preflight");
        window.minSize = new Vector2(720f, 480f);
    }

    private void OnEnable()
    {
        Refresh();
        EditorApplication.update += Repaint;
    }

    private void OnDisable()
    {
        EditorApplication.update -= Repaint;
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("AI Validation Preflight", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "読み取り専用です。Sceneの保存・破棄・切替、Play Mode移行、テスト実行、Buildは行いません。",
            MessageType.Info);

        if (GUILayout.Button("状態を再確認"))
            Refresh();

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        DrawTable();
        DrawSummary();
        EditorGUILayout.EndScrollView();
    }

    private void Refresh()
    {
        rows.Clear();
        stopReasons.Clear();
        unresolved.Clear();
        testDiscovery.Clear();

        bool isEditor = Application.isEditor;
        bool isCompiling = EditorApplication.isCompiling;
        bool isUpdating = EditorApplication.isUpdating;
        bool isPlaying = EditorApplication.isPlaying;
        bool isChangingPlayMode = EditorApplication.isPlayingOrWillChangePlaymode;
        bool isEditorReady = isEditor && !isCompiling && !isUpdating;
        editorBusy = !isEditorReady || isChangingPlayMode;
        compilationFailed = EditorUtility.scriptCompilationFailed;

        Add("Editor利用可否", isEditor ? "利用可能" : "利用不可",
            isEditor ? "Unity Editor内でこのウィンドウが実行されています。" : "Editor外では実行できません。");
        Add("Editor状態", isEditorReady ? "Ready" : "Busy",
            "compiling=" + isCompiling + ", updating=" + isUpdating +
            ", playMode=" + (isPlaying ? "Playing" : "Stopped") +
            ", playModeTransition=" + isChangingPlayMode);
        Add("コンパイル状態", isCompiling ? "コンパイル中" : "待機中",
            "EditorApplication.isCompiling=" + isCompiling);
        Add("コンパイル失敗", compilationFailed ? "あり" : "なし",
            "EditorUtility.scriptCompilationFailed=" + compilationFailed);

        if (!isEditor) stopReasons.Add("Unity Editorが利用できません。");
        if (isCompiling || isUpdating || isChangingPlayMode)
            stopReasons.Add("Editorがコンパイル、更新、またはPlay Mode遷移中です。");
        if (isPlaying) stopReasons.Add("Play Mode中です。");
        if (compilationFailed) stopReasons.Add("スクリプトのコンパイル失敗が報告されています。");

        ReadScenes();
        ReadConsole();
        ReadTests();
        ReadBuildSettings();

        startStatus = stopReasons.Count == 0 ? "可能" : "不可";
        if (!consoleReadSucceeded)
        {
            unresolved.Add("Console件数を読み取れなかったため、エラー有無を確認できません。");
            stopReasons.Add("Consoleのエラー件数を確認できません。");
        }
        else if (errorCount > 0)
            stopReasons.Add("ConsoleにErrorが" + errorCount + "件あります。");

        // Re-evaluate after console inspection, which adds a blocking condition.
        startStatus = stopReasons.Count == 0 ? "可能" : "不可";
        Repaint();
    }

    private void ReadScenes()
    {
        int count = SceneManager.sceneCount;
        Scene activeScene = SceneManager.GetActiveScene();
        hasDirtyScene = false;
        List<string> details = new List<string>();
        for (int i = 0; i < count; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            bool isActive = scene == activeScene;
            bool dirty = scene.isDirty;
            hasDirtyScene |= dirty;
            details.Add((isActive ? "[Active] " : "") + scene.name +
                        " (" + (string.IsNullOrEmpty(scene.path) ? "未保存" : scene.path) +
                        ", loaded=" + scene.isLoaded + ", dirty=" + dirty + ")");
        }

        Add("開いているScene", count == 0 ? "なし" : count + "件",
            details.Count == 0 ? "開いているSceneはありません。" : string.Join("\n", details));
        Add("Active Scene", activeScene.IsValid() ? activeScene.name : "なし",
            activeScene.IsValid() ? activeScene.path : "有効なActive Sceneがありません。");
        Add("Dirty Scene", hasDirtyScene ? "警告" : "なし",
            hasDirtyScene
                ? "未保存変更があります。自動保存・破棄・Scene切替・Play Mode移行は行いません。"
                : "DirtyなSceneはありません。");

        if (hasDirtyScene)
            stopReasons.Add("DirtyなSceneがあります。状態を保護するため作業開始を停止してください。");
    }

    private void ReadConsole()
    {
        errorCount = 0;
        warningCount = 0;
        consoleReadSucceeded = false;
        try
        {
            Assembly editorAssembly = typeof(EditorApplication).Assembly;
            Type entriesType = editorAssembly.GetType("UnityEditor.LogEntries");
            Type entryType = editorAssembly.GetType("UnityEditor.LogEntry");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Instance |
                                       BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo start = entriesType == null ? null : entriesType.GetMethod("StartGettingEntries", flags);
            MethodInfo end = entriesType == null ? null : entriesType.GetMethod("EndGettingEntries", flags);
            MethodInfo getCount = entriesType == null ? null : entriesType.GetMethod("GetCount", flags);
            MethodInfo getEntry = entriesType == null ? null : entriesType.GetMethod("GetEntryInternal", flags);
            FieldInfo modeField = entryType == null ? null : entryType.GetField("mode", flags);
            if (start == null || end == null || getCount == null || getEntry == null || modeField == null)
                throw new MissingMethodException("Unity Consoleの内部APIを取得できません。");

            start.Invoke(null, null);
            try
            {
                int count = (int)getCount.Invoke(null, null);
                object entry = Activator.CreateInstance(entryType);
                for (int i = 0; i < count; i++)
                {
                    getEntry.Invoke(null, new[] { (object)i, entry });
                    int mode = (int)modeField.GetValue(entry);
                    if (IsConsoleError(mode)) errorCount++;
                    else if (IsConsoleWarning(mode)) warningCount++;
                }
                consoleReadSucceeded = true;
            }
            finally
            {
                end.Invoke(null, null);
            }
        }
        catch (Exception exception)
        {
            unresolved.Add("Console読取に失敗: " + exception.GetBaseException().Message);
        }

        Add("Console Error", consoleReadSucceeded ? errorCount + "件" : "取得不可",
            consoleReadSucceeded ? "Unity Consoleの現在のError件数。" : "内部Console APIを利用できませんでした。");
        Add("Console Warning", consoleReadSucceeded ? warningCount + "件" : "取得不可",
            consoleReadSucceeded ? "Unity Consoleの現在のWarning件数。" : "内部Console APIを利用できませんでした。");
    }

    private static bool IsConsoleError(int mode)
    {
#if UNITY_6000_0_OR_NEWER
        const int errorBit = 1 << 8;
#else
        const int errorBit = 1 << 0;
#endif
        const int assertBit = 1 << 1;
        const int exceptionBit = 1 << 4;
        return (mode & (errorBit | assertBit | exceptionBit)) != 0;
    }

    private static bool IsConsoleWarning(int mode)
    {
#if UNITY_6000_0_OR_NEWER
        const int warningBit = 1 << 9;
#else
        const int warningBit = 1 << 2;
#endif
        return (mode & warningBit) != 0;
    }

    private void ReadTests()
    {
        bool packageInstalled = false;
        try
        {
            foreach (UnityEditor.PackageManager.PackageInfo package in
                     UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())
            {
                if (package.name == TestFrameworkPackage)
                {
                    packageInstalled = true;
                    break;
                }
            }
        }
        catch (Exception exception)
        {
            unresolved.Add("Test Frameworkパッケージ状態を取得できません: " + exception.GetBaseException().Message);
        }

        Add("Unity Test Framework", packageInstalled ? "利用可能" : "未設定",
            packageInstalled ? "Package Managerに" + TestFrameworkPackage + "が登録されています。"
                             : "Package Manager上でパッケージを確認できません。");
        if (!packageInstalled)
        {
            SetTestStatus("EditMode", "未設定", "Test Frameworkが利用できません。");
            SetTestStatus("PlayMode", "未設定", "Test Frameworkが利用できません。");
            unresolved.Add("Unity Test Frameworkが未設定のため、テストの発見状況を確認できません。");
            return;
        }

        StartTestDiscovery("EditMode");
        StartTestDiscovery("PlayMode");
    }

    private void StartTestDiscovery(string modeName)
    {
        testDiscovery[modeName] = new TestDiscovery { status = "取得中", detail = "テスト一覧を読み取っています。テスト自体は実行しません。" };
        try
        {
            Type apiType = Type.GetType("UnityEditor.TestTools.TestRunner.Api.TestRunnerApi, UnityEditor.TestRunner");
            Type adaptorType = Type.GetType("UnityEditor.TestTools.TestRunner.Api.ITestAdaptor, UnityEditor.TestRunner");
            Type modeType = Type.GetType("UnityEditor.TestTools.TestRunner.Api.TestMode, UnityEditor.TestRunner");
            if (apiType == null || adaptorType == null || modeType == null)
                throw new TypeLoadException("Test Runner APIをロードできません。");

            ScriptableObject api = CreateInstance(apiType);
            MethodInfo retrieve = apiType.GetMethod("RetrieveTestList", BindingFlags.Instance | BindingFlags.Public,
                null, new[] { modeType, typeof(Action<>).MakeGenericType(adaptorType) }, null);
            if (retrieve == null)
                throw new MissingMethodException("RetrieveTestList APIを取得できません。");

            Action<object> callbackTarget = root => OnTestsRetrieved(modeName, root);
            Type callbackType = typeof(Action<>).MakeGenericType(adaptorType);
            Delegate callback = Delegate.CreateDelegate(callbackType, callbackTarget.Target, callbackTarget.Method);
            object mode = Enum.Parse(modeType, modeName);
            retrieve.Invoke(api, new[] { mode, callback });
        }
        catch (Exception exception)
        {
            SetTestStatus(modeName, "取得失敗", exception.GetBaseException().Message);
            unresolved.Add(modeName + "テストの発見に失敗しました。");
        }
    }

    private void OnTestsRetrieved(string modeName, object root)
    {
        if (root == null)
        {
            SetTestStatus(modeName, "未設定", "テスト一覧が空です。");
            unresolved.Add(modeName + "テストが未設定です。");
            return;
        }
        PropertyInfo countProperty = root.GetType().GetProperty("TestCaseCount");
        if (countProperty == null)
        {
            SetTestStatus(modeName, "取得失敗", "テスト件数を取得するAPIがありません。");
            unresolved.Add(modeName + "テスト件数を取得できません。");
            return;
        }
        int count = Convert.ToInt32(countProperty.GetValue(root, null));
        SetTestStatus(modeName, count > 0 ? "発見" : "未設定",
            count > 0 ? count + "件のテストケースを発見しました。テストは実行していません。"
                      : "テストケースが見つかりません。");
        if (count == 0)
            unresolved.Add(modeName + "テストが未設定です。");
    }

    private void SetTestStatus(string modeName, string status, string detail)
    {
        testDiscovery[modeName] = new TestDiscovery { status = status, detail = detail };
        RebuildTestRows();
        Repaint();
    }

    private void RebuildTestRows()
    {
        rows.RemoveAll(row => row.item == "EditModeテスト" || row.item == "PlayModeテスト");
        AddTestRow("EditMode");
        AddTestRow("PlayMode");
    }

    private void AddTestRow(string modeName)
    {
        TestDiscovery state;
        if (!testDiscovery.TryGetValue(modeName, out state))
            state = new TestDiscovery { status = "未確認", detail = "発見状況は未取得です。" };
        Add(modeName + "テスト", state.status, state.detail);
    }

    private void ReadBuildSettings()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        List<string> enabledScenes = new List<string>();
        foreach (EditorBuildSettingsScene scene in scenes)
        {
            if (scene.enabled) enabledScenes.Add(scene.path);
        }
        Add("Build対象Scene", enabledScenes.Count == 0 ? "未設定" : enabledScenes.Count + "件",
            enabledScenes.Count == 0 ? "有効なBuild対象Sceneがありません。" : string.Join("\n", enabledScenes));

        BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
        string supportDetail = "Active Build Target=" + target;
        string buildConfigStatus = scenes.Length > 0 ? "設定あり" : "未設定";
        try
        {
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            bool supported = BuildPipeline.IsBuildTargetSupported(group, target);
            supportDetail += ", targetSupported=" + supported;
            if (!supported) unresolved.Add("Active Build Targetのビルドモジュール対応を確認できません。");
        }
        catch (Exception exception)
        {
            supportDetail += ", targetSupported=取得不可 (" + exception.GetBaseException().Message + ")";
            unresolved.Add("ビルドターゲット対応状況は未確認です。");
        }
        Add("Build設定", buildConfigStatus, supportDetail);
        Add("Build可能性", "未確認", "Buildは実行していません。Scene設定とターゲット情報のみを確認しました。コンパイル、依存アセット、実際のBuild成功可否は未確認です。");
        if (enabledScenes.Count == 0)
            unresolved.Add("有効なBuild対象Sceneがありません。");
    }

    private void DrawTable()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        GUILayout.Label("検証項目", GUILayout.Width(150));
        GUILayout.Label("結果", GUILayout.Width(90));
        GUILayout.Label("詳細", GUILayout.ExpandWidth(true));
        EditorGUILayout.EndHorizontal();
        foreach (Row row in rows)
        {
            EditorGUILayout.BeginHorizontal("box");
            GUILayout.Label(row.item, GUILayout.Width(150));
            GUILayout.Label(row.result, GUILayout.Width(90));
            GUILayout.Label(row.detail, EditorStyles.wordWrappedLabel, GUILayout.ExpandWidth(true));
            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawSummary()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("作業開始可能か", startStatus, EditorStyles.boldLabel);
        EditorGUILayout.LabelField("作業を停止すべき理由", stopReasons.Count == 0 ? "なし" : string.Join("\n", stopReasons));
        EditorGUILayout.LabelField("未解決の問題", unresolved.Count == 0 ? "なし" : string.Join("\n", unresolved));
    }

    private void Add(string item, string result, string detail)
    {
        rows.Add(new Row { item = item, result = result, detail = detail });
    }

    private sealed class Row
    {
        public string item;
        public string result;
        public string detail;
    }

    private sealed class TestDiscovery
    {
        public string status;
        public string detail;
    }
}
