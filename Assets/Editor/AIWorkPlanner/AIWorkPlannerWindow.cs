using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Read-only, heuristic planning aid. It does not edit assets, invoke tests, or build.
/// </summary>
public sealed class AIWorkPlannerWindow : EditorWindow
{
    private const int MaxScannedFiles = 6000;
    private const int MaxFileBytes = 1024 * 1024;
    private const int MaxCandidatesPerKind = 6;

    private static readonly string[] AssetExtensions =
    {
        ".cs", ".unity", ".prefab", ".asset", ".playable", ".mat", ".controller", ".anim", ".asmdef"
    };

    private static readonly DomainRule[] Rules =
    {
        new DomainRule("Player", new[] { "プレイヤー", "player", "武器", "回避", "コンボ" },
            new[] { "Player", "Weapon", "Attack", "Movement", "CharactorStatus", "TimelineAction" }),
        new DomainRule("Enemy / AI", new[] { "敵", "enemy", "ボス", "boss", "敵AI", "enemy ai", "EnemyAI" },
            new[] { "Enemy", "Skeleton", "Boss", "Targeting", "TimelineAction" }),
        new DomainRule("Timeline / Animation", new[] { "timeline", "タイムライン", "animation", "アニメーション", "モーション", "再生" },
            new[] { "Timeline", "Animation", "BlendTree", "ActionEvent", "Playable" }),
        new DomainRule("VFX / Effect", new[] { "vfx", "エフェクト", "effect", "particle", "パーティクル", "斬撃", "爆発", "煙", "派手" },
            new[] { "VFX", "Effect", "Particle", "ActionEvent", "Timeline" }),
        new DomainRule("Material / Shader", new[] { "material", "マテリアル", "shader", "シェーダー", "色", "発光", "光らせ", "見た目" },
            new[] { "Material", "Shader", "Renderer", "VFX", "Prefab" }),
        new DomainRule("Scene / Environment", new[] { "scene", "シーン", "背景", "地形", "ステージ", "環境", "建物" },
            new[] { "Scene", "Environment", "MapObject", "Lighting", "Camera" }),
        new DomainRule("Camera / Targeting", new[] { "camera", "カメラ", "target", "ターゲット", "ロックオン" },
            new[] { "Camera", "Target", "Targeting", "Player", "Enemy" }),
        new DomainRule("Combat / Status", new[] { "攻撃", "防御", "ダメージ", "damage", "attack", "guard", "buff", "debuff", "バフ", "デバフ", "死亡" },
            new[] { "Attack", "HitBox", "HurtBox", "Status", "Buff", "TimelineAction" }),
        new DomainRule("UI / Shop", new[] { "ui", "画面", "表示", "ショップ", "shop", "ボタン", "hp", "体力" },
            new[] { "UI", "Shop", "HP", "DamagePopup", "BuffPopup" }),
        new DomainRule("Input", new[] { "input", "入力", "操作", "キー", "ボタン操作" },
            new[] { "Input", "PlayerController", "Camera" })
    };

    private Vector2 scroll;
    private string request = string.Empty;
    private string generatedPlan = string.Empty;

    [MenuItem("Tools/SINGLELIMIT/AI Work Planner")]
    private static void Open()
    {
        GetWindow<AIWorkPlannerWindow>("AI Work Planner").minSize = new Vector2(680f, 560f);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("AI 依頼分析・作業計画", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "読み取り専用のルールベース試作です。Unityアセット、Scene、Prefab、コードは変更せず、テスト・Buildも実行しません。曖昧な依頼は未確定として表示します。",
            MessageType.Info);

        EditorGUILayout.LabelField("依頼文");
        request = EditorGUILayout.TextArea(request, GUILayout.MinHeight(90f));

        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(request)))
        {
            if (GUILayout.Button("プロジェクトを調査して計画を表示"))
            {
                try { generatedPlan = GeneratePlan(request); }
                catch (Exception exception)
                {
                    generatedPlan = "計画生成に失敗しました。プロジェクトは変更していません。\n" + exception.GetBaseException().Message;
                }
            }
        }

        if (!string.IsNullOrEmpty(generatedPlan))
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("作業計画（未実行）", EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.TextArea(generatedPlan, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }
    }

    private static string GeneratePlan(string userRequest)
    {
        var output = new StringBuilder();
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        List<ProjectFile> files = ScanProject(projectRoot);
        List<DomainRule> domains = Rules.Where(rule => rule.RequestTerms.Any(term => Contains(userRequest, term))).ToList();
        List<string> searchTerms = domains.SelectMany(rule => rule.SearchTerms).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        List<ProjectFile> matches = FindMatches(files, searchTerms);

        WriteSection(output, "依頼内容", userRequest.Trim());
        WriteSection(output, "目的", domains.Count == 0
            ? "依頼文だけでは作業領域を特定できません。対象機能と期待する結果を確認してください。"
            : "「" + string.Join("、", domains.Select(domain => domain.Name)) + "」に関係する対象を調べ、依頼の実現方法を計画します。具体的な変更意図は依頼文の範囲を超えて補いません。");

        output.AppendLine("## 調査対象候補");
        AppendCandidates(output, "Scene", matches.Where(file => file.Extension == ".unity"));
        AppendSerializedNames(output, matches.Where(file => file.Extension == ".unity" || file.Extension == ".prefab"));
        AppendCandidates(output, "Prefab", matches.Where(file => file.Extension == ".prefab"));
        AppendCandidates(output, "Script", matches.Where(file => file.Extension == ".cs"));
        AppendCandidates(output, "その他のAsset", matches.Where(file => file.Extension != ".unity" && file.Extension != ".prefab" && file.Extension != ".cs"));

        output.AppendLine("## 関連依存関係（静的な文字列・GUID参照候補）");
        List<string> dependencies = FindGuidDependencies(projectRoot, files, matches);
        output.AppendLine(dependencies.Count == 0
            ? "- 確認できる参照候補なし。Unity上の実際のBinding・Inspector接続は未確認です。"
            : string.Join("\n", dependencies.Select(path => "- " + path)));
        output.AppendLine("- これはファイル本文上の参照候補です。実行時呼び出しやScene上の有効なBindingを保証しません。");

        WriteSection(output, "変更予定ファイル", matches.Count == 0
            ? "確定できません。調査対象が特定できていないため、変更対象も未確定です。"
            : "確定変更ファイルはありません（このWindowは計画表示のみ）。調査候補: " + string.Join(", ", matches.Take(MaxCandidatesPerKind * 3).Select(file => file.ProjectPath)) + (matches.Count > MaxCandidatesPerKind * 3 ? " ほか" : "") + "。実装前に対象を絞り、変更範囲を提示してください。");

        WriteSection(output, "変更禁止範囲", string.Join("\n", new[]
        {
            "- 依頼で明示されていないScene、Prefab、ScriptableObject、Timeline、Material、ProjectSettings、Package設定。",
            "- 依頼の対象外にある既存アセットと、参照関係が確認できていないファイル。",
            "- Timeline関連作業で必要性が確認されていないTimelineActionSystem Runtimeコード。既存システムを重複実装・置換しない。"
        }));

        output.AppendLine("## 不明点・未決仕様");
        if (domains.Count == 0)
            output.AppendLine("- 対象となる機能・アセットが不明です。Scene名、GameObject名、Prefab/Assetのパス、期待する変化を確認してください。");
        else
            output.AppendLine("- 対象のGameObject/Asset、変更量、数値・見た目の合格基準は依頼文から確定できません。候補を確認してから決めてください。");
        output.AppendLine("- 依頼に記載のない仕様、既存データの意図、UnityEventやInspectorの未確認接続は不明のまま扱います。");

        output.AppendLine("## 合格条件（案・依頼者確認が必要）");
        output.AppendLine("- 対象と変更範囲が依頼者に確認され、予定外のファイル変更がない。");
        output.AppendLine("- 既存参照とTimelineActionSystemの契約が維持される。");
        output.AppendLine("- 依頼に合った検証を行い、実施結果と未確認事項を区別して報告できる。");
        output.AppendLine("- 見た目の依頼では、具体的な確認対象・期待する表示が事前に合意されている。");

        output.AppendLine("## 検証方法（実行はしていません）");
        output.AppendLine("- 実装前に既存の Tools > AI Validation > Preflight を利用し、Preflight機能を重複実装しない。");
        output.AppendLine("- 変更後はGit差分と対象アセット参照を確認する。コード変更時のテスト実行は依頼・計画に含まれる場合に限定する。");
        output.AppendLine("- 視覚変更は対象Scene/Game View等で確認する。Buildは明示的に計画・依頼された場合だけ行う。");

        output.AppendLine("## 作業を停止する条件");
        output.AppendLine("- 対象が特定できない、または必要な仕様が未決で、変更判断に影響する。");
        output.AppendLine("- Dirty Scene、コンパイル中、Play Mode中などEditor状態が安全な作業開始条件を満たさない。開始前に既存Preflightで確認する。");
        output.AppendLine("- 予定外のファイル差分、既存参照の破損、Console Error、検証失敗が発生する。");
        output.AppendLine("- TimelineActionSystem Runtimeや本番データの変更が不可避だが、その理由・影響・許可範囲が確認されていない。");

        output.AppendLine("\n## この計画器の限界");
        output.AppendLine("- Unity内のLLM連携ではありません。キーワード辞書、ファイル名/本文、YAML内GUIDの一致による候補抽出です。");
        output.AppendLine("- 候補の漏れ・誤検出があります。Hierarchy構造、Prefabの完全なシリアライズ状態、動的依存関係、実行時挙動は解析しません。");
        output.AppendLine("- AssetDatabaseやPrefabUtilityによるPrefabロードを避け、ファイルを静的に読みます。依頼分析結果は実装許可ではありません。");

        return output.ToString();
    }

    private static List<ProjectFile> ScanProject(string projectRoot)
    {
        string assetsRoot = Path.Combine(projectRoot, "Assets");
        var files = new List<ProjectFile>();
        string[] roots = { "Main", "TimelineActionSystem", "Editor", "Tests", "Asset_Management" };
        foreach (string rootName in roots)
        {
            string root = Path.Combine(assetsRoot, rootName);
            if (!Directory.Exists(root)) continue;
            foreach (string path in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                if (files.Count >= MaxScannedFiles) break;
                string extension = Path.GetExtension(path).ToLowerInvariant();
                if (!AssetExtensions.Contains(extension)) continue;
                try
                {
                    var info = new FileInfo(path);
                    string content = info.Length <= MaxFileBytes ? File.ReadAllText(path) : string.Empty;
                    files.Add(new ProjectFile(ToProjectPath(projectRoot, path), extension, content));
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        foreach (string relativePath in new[] { "AGENTS.md", "Docs/Project/PROJECT_OVERVIEW.md", "Docs/Project/ARCHITECTURE.md", "Docs/Project/DEVELOPMENT_STATUS.md", "Docs/Project/ROADMAP.md", "Docs/Project/DESIGN_DECISIONS.md" })
        {
            string path = Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path)) continue;
            try { files.Add(new ProjectFile(relativePath.Replace('\\', '/'), Path.GetExtension(path).ToLowerInvariant(), File.ReadAllText(path))); }
            catch (IOException) { }
        }
        return files;
    }

    private static List<ProjectFile> FindMatches(List<ProjectFile> files, List<string> terms)
    {
        if (terms.Count == 0) return new List<ProjectFile>();
        return files.Select(file => new { File = file, Score = Score(file, terms) })
            .Where(item => item.Score > 0)
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.File.ProjectPath, StringComparer.OrdinalIgnoreCase)
            .Take(MaxCandidatesPerKind * 6)
            .Select(item => item.File)
            .ToList();
    }

    private static int Score(ProjectFile file, List<string> terms)
    {
        int score = 0;
        foreach (string term in terms)
        {
            if (Contains(file.ProjectPath, term)) score += 3;
            if (Contains(file.Content, term)) score++;
        }
        return score;
    }

    private static List<string> FindGuidDependencies(string projectRoot, List<ProjectFile> files, List<ProjectFile> matches)
    {
        var guidToPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string assetsRoot = Path.Combine(projectRoot, "Assets");
        try
        {
            foreach (string metaPath in Directory.EnumerateFiles(assetsRoot, "*.meta", SearchOption.AllDirectories))
            {
                try
                {
                    Match match = Regex.Match(File.ReadAllText(metaPath), @"(?m)^guid:\s*([a-fA-F0-9]{32})\s*$");
                    if (match.Success)
                        guidToPath[match.Groups[1].Value] = ToProjectPath(projectRoot, metaPath.Substring(0, metaPath.Length - 5));
                }
                catch (IOException) { }
            }
        }
        catch (IOException) { return new List<string>(); }

        var candidatePaths = new HashSet<string>(matches.Select(file => file.ProjectPath), StringComparer.OrdinalIgnoreCase);
        var dependencies = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ProjectFile file in matches.Where(file => file.ProjectPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)))
        {
            foreach (Match guidMatch in Regex.Matches(file.Content, @"guid:\s*([a-fA-F0-9]{32})"))
            {
                if (guidToPath.TryGetValue(guidMatch.Groups[1].Value, out string path) && !candidatePaths.Contains(path))
                    dependencies.Add(path);
            }
        }
        foreach (ProjectFile file in matches.Where(file => file.Extension == ".cs"))
        {
            foreach (Match classMatch in Regex.Matches(file.Content, @"\bclass\s+(\w+)"))
            {
                string symbol = classMatch.Groups[1].Value;
                foreach (ProjectFile other in files.Where(other => other.Extension == ".cs" && other != file))
                {
                    if (Regex.IsMatch(other.Content, @"\b" + Regex.Escape(symbol) + @"\b"))
                        dependencies.Add(other.ProjectPath + " (型名 " + symbol + " の文字列参照候補)");
                }
            }
        }
        return dependencies.Take(24).ToList();
    }

    private static void AppendCandidates(StringBuilder output, string label, IEnumerable<ProjectFile> candidates)
    {
        List<ProjectFile> list = candidates.Take(MaxCandidatesPerKind).ToList();
        output.AppendLine("- " + label + ": " + (list.Count == 0 ? "該当候補を確認できません。" : string.Join("、", list.Select(file => file.ProjectPath))));
    }

    private static void AppendSerializedNames(StringBuilder output, IEnumerable<ProjectFile> candidates)
    {
        List<string> entries = new List<string>();
        foreach (ProjectFile file in candidates.Take(MaxCandidatesPerKind))
        {
            List<string> names = Regex.Matches(file.Content, @"(?m)^\s*m_Name:\s*(.+?)\s*$")
                .Cast<Match>()
                .Select(match => match.Groups[1].Value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(12)
                .ToList();
            if (names.Count > 0)
                entries.Add(file.ProjectPath + ": " + string.Join("、", names));
        }
        output.AppendLine("- GameObject名候補（Scene/Prefab YAML内のm_Name。Hierarchyとしての解析ではありません）: " +
            (entries.Count == 0 ? "確認できません。" : string.Join("\n  ", entries)));
    }

    private static void WriteSection(StringBuilder output, string title, string text)
    {
        output.AppendLine("## " + title);
        output.AppendLine(text);
    }

    private static bool Contains(string value, string term)
    {
        if (string.IsNullOrEmpty(value)) return false;
        if (term.Length <= 3 && term.All(char.IsLetterOrDigit) && term.All(character => character < 128))
        {
            return Regex.IsMatch(value,
                @"(?<![A-Za-z0-9_])" + Regex.Escape(term) + @"(?![A-Za-z0-9_])",
                RegexOptions.IgnoreCase);
        }
        return value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string ToProjectPath(string projectRoot, string absolutePath)
    {
        return absolutePath.Substring(projectRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('\\', '/');
    }

    private sealed class DomainRule
    {
        public readonly string Name;
        public readonly string[] RequestTerms;
        public readonly string[] SearchTerms;
        public DomainRule(string name, string[] requestTerms, string[] searchTerms)
        {
            Name = name;
            RequestTerms = requestTerms;
            SearchTerms = searchTerms;
        }
    }

    private sealed class ProjectFile
    {
        public readonly string ProjectPath;
        public readonly string Extension;
        public readonly string Content;
        public ProjectFile(string projectPath, string extension, string content)
        {
            ProjectPath = projectPath;
            Extension = extension;
            Content = content;
        }
    }
}
