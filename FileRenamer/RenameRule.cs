namespace FileRenamer;

/// <summary>
/// 重命名规则模型 —— 描述一条文件重命名规则
/// </summary>
public class RenameRule
{
    /// <summary>规则类型</summary>
    public RuleType Type { get; set; } = RuleType.Replace;

    /// <summary>要查找的文本（替换模式用）</summary>
    public string FindText { get; set; } = string.Empty;

    /// <summary>替换为的文本</summary>
    public string ReplaceText { get; set; } = string.Empty;

    /// <summary>前缀或后缀文本</summary>
    public string AffixText { get; set; } = string.Empty;

    /// <summary>序号起始值</summary>
    public int StartNumber { get; set; } = 1;

    /// <summary>序号位数（如 3 → 001）</summary>
    public int NumberPadding { get; set; } = 3;

    /// <summary>正则表达式模式</summary>
    public string RegexPattern { get; set; } = string.Empty;

    /// <summary>正则替换表达式</summary>
    public string RegexReplacement { get; set; } = string.Empty;

    /// <summary>是否忽略大小写</summary>
    public bool IgnoreCase { get; set; } = true;

    /// <summary>只替换文件名（不包含扩展名）</summary>
    public bool NameOnly { get; set; } = true;

    /// <summary>
    /// 将规则描述为人类可读的字符串
    /// </summary>
    public override string ToString() => Type switch
    {
        RuleType.Replace => $"替换: \"{FindText}\" → \"{ReplaceText}\"",
        RuleType.AddPrefix => $"添加前缀: \"{AffixText}\"",
        RuleType.AddSuffix => $"添加后缀: \"{AffixText}\"",
        RuleType.NumberSequence => $"序号编号: 从 {StartNumber} 开始，{NumberPadding} 位",
        RuleType.RegexReplace => $"正则替换: /{RegexPattern}/ → \"{RegexReplacement}\"",
        _ => "未知规则"
    };
}

/// <summary>规则类型枚举</summary>
public enum RuleType
{
    Replace,        // 文本替换
    AddPrefix,      // 添加前缀
    AddSuffix,      // 添加后缀
    NumberSequence, // 序号编号
    RegexReplace    // 正则替换
}
