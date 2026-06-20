using System.Text.RegularExpressions;

namespace FileRenamer;

/// <summary>
/// 重命名引擎 —— 核心业务逻辑
/// 职责：根据规则生成新文件名，执行重命名，支持预览
/// 设计原则：与 UI 解耦，可独立测试（TDD）
/// </summary>
public class RenameEngine
{
    /// <summary>
    /// 预览重命名结果 —— 不实际执行，返回每个文件的新旧名称映射
    /// </summary>
    /// <param name="files">文件完整路径列表</param>
    /// <param name="rules">要应用的规则列表（按顺序依次处理）</param>
    /// <returns>操作项列表</returns>
    public List<RenameOperation> Preview(List<string> files, List<RenameRule> rules)
    {
        var operations = new List<RenameOperation>();

        for (int i = 0; i < files.Count; i++)
        {
            string filePath = files[i];
            string dir = Path.GetDirectoryName(filePath)!;
            string oldName = Path.GetFileName(filePath);
            string newName = oldName;

            foreach (var rule in rules)
            {
                newName = ApplyRule(newName, rule, i);
            }

            // 如果文件名没变，跳过
            if (newName == oldName)
            {
                operations.Add(new RenameOperation
                {
                    FilePath = filePath,
                    OldName = oldName,
                    NewName = newName,
                    WillRename = false
                });
                continue;
            }

            // 检查目标文件是否已存在
            string newPath = Path.Combine(dir, newName);
            bool conflict = File.Exists(newPath) && newPath != filePath;

            operations.Add(new RenameOperation
            {
                FilePath = filePath,
                OldName = oldName,
                NewName = newName,
                WillRename = true,
                IsConflict = conflict
            });
        }

        return operations;
    }

    /// <summary>
    /// 执行重命名 —— 返回实际执行的操作列表
    /// </summary>
    public List<RenameOperation> Execute(List<RenameOperation> operations)
    {
        var executed = new List<RenameOperation>();

        foreach (var op in operations)
        {
            if (!op.WillRename || op.IsConflict) continue;

            string newPath = Path.Combine(
                Path.GetDirectoryName(op.FilePath)!,
                op.NewName);

            // 如果目标文件已存在（相同路径不同文件），跳过
            if (File.Exists(newPath) && newPath != op.FilePath)
                continue;

            File.Move(op.FilePath, newPath);
            op.Executed = true;
            executed.Add(op);
        }

        return executed;
    }

    /// <summary>
    /// 对单个文件名应用一条规则
    /// </summary>
    private string ApplyRule(string fileName, RenameRule rule, int index)
    {
        string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
        string extension = Path.GetExtension(fileName);

        // 判断是操作完整文件名还是仅操作名称部分
        string target = rule.NameOnly ? nameWithoutExt : fileName;
        string result;
        switch (rule.Type)
        {
            case RuleType.Replace:
                result = target.Replace(
                    rule.FindText,
                    rule.ReplaceText,
                    rule.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
                break;

            case RuleType.AddPrefix:
                result = rule.AffixText + target;
                break;

            case RuleType.AddSuffix:
                result = target + rule.AffixText;
                break;

            case RuleType.NumberSequence:
                // 序号规则：将整个文件名替换为序号
                string numberStr = (rule.StartNumber + index)
                    .ToString($"D{rule.NumberPadding}");
                result = $"{numberStr}_{target}";
                break;

            case RuleType.RegexReplace:
                var opts = rule.IgnoreCase
                    ? RegexOptions.IgnoreCase
                    : RegexOptions.None;
                result = Regex.Replace(target, rule.RegexPattern, rule.RegexReplacement, opts);
                break;

            default:
                result = target;
                break;
        };

        // 还原扩展名
        return rule.NameOnly ? result + extension : result;
    }
}

/// <summary>
/// 重命名操作项 —— 记录一次文件重命名的前后信息
/// </summary>
public class RenameOperation
{
    public string FilePath { get; set; } = string.Empty;
    public string OldName { get; set; } = string.Empty;
    public string NewName { get; set; } = string.Empty;
    public bool WillRename { get; set; }
    public bool IsConflict { get; set; }
    public bool Executed { get; set; }

    public string DirectoryPath =>
        Path.GetDirectoryName(FilePath) ?? string.Empty;

    public string OldPath => FilePath;
    public string NewPath => Path.Combine(DirectoryPath, NewName);
}
