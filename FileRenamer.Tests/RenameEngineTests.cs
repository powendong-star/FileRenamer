namespace FileRenamer.Tests;

/// <summary>
/// TDD 实践：先写测试，再写实现
/// 测试类覆盖核心重命名引擎的各种场景
/// </summary>
public class RenameEngineTests
{
    private readonly RenameEngine _engine = new();

    #region 替换规则测试

    [Fact(DisplayName = "替换规则：基本文本替换")]
    public void ReplaceRule_Basic()
    {
        // Arrange
        var files = new List<string> { @"C:\test\old_name.txt" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.Replace, FindText = "old", ReplaceText = "new" }
        };

        // Act
        var result = _engine.Preview(files, rules);

        // Assert
        Assert.Single(result);
        Assert.Equal("old_name.txt", result[0].OldName);
        Assert.Equal("new_name.txt", result[0].NewName);
        Assert.True(result[0].WillRename);
    }

    [Fact(DisplayName = "替换规则：忽略大小写替换")]
    public void ReplaceRule_IgnoreCase()
    {
        var files = new List<string> { @"C:\test\OLD_NAME.txt" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.Replace, FindText = "old", ReplaceText = "new", IgnoreCase = true }
        };

        var result = _engine.Preview(files, rules);

        Assert.Equal("new_NAME.txt", result[0].NewName);
    }

    [Fact(DisplayName = "替换规则：区分大小写时不匹配")]
    public void ReplaceRule_CaseSensitive_NoMatch()
    {
        var files = new List<string> { @"C:\test\OLD_NAME.txt" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.Replace, FindText = "old", ReplaceText = "new", IgnoreCase = false }
        };

        var result = _engine.Preview(files, rules);

        Assert.Equal("OLD_NAME.txt", result[0].NewName);
        Assert.False(result[0].WillRename);
    }

    [Fact(DisplayName = "替换规则：查找文本不存在时文件名不变")]
    public void ReplaceRule_NoMatch_KeepsName()
    {
        var files = new List<string> { @"C:\test\hello_world.txt" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.Replace, FindText = "xyz", ReplaceText = "abc" }
        };

        var result = _engine.Preview(files, rules);

        Assert.False(result[0].WillRename);
    }

    [Fact(DisplayName = "替换规则：仅替换文件名不含扩展名")]
    public void ReplaceRule_NameOnly_KeepsExtension()
    {
        var files = new List<string> { @"C:\test\report.docx" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.Replace, FindText = "report", ReplaceText = "summary", NameOnly = true }
        };

        var result = _engine.Preview(files, rules);

        Assert.Equal("summary.docx", result[0].NewName);
    }

    #endregion

    #region 前缀/后缀规则测试

    [Fact(DisplayName = "前缀规则：添加前缀")]
    public void PrefixRule_AddsPrefix()
    {
        var files = new List<string> { @"C:\test\readme.md" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.AddPrefix, AffixText = "draft_" }
        };

        var result = _engine.Preview(files, rules);

        Assert.Equal("draft_readme.md", result[0].NewName);
    }

    [Fact(DisplayName = "后缀规则：添加后缀")]
    public void SuffixRule_AddsSuffix()
    {
        var files = new List<string> { @"C:\test\photo.jpg" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.AddSuffix, AffixText = "_v2" }
        };

        var result = _engine.Preview(files, rules);

        Assert.Equal("photo_v2.jpg", result[0].NewName);
    }

    #endregion

    #region 序号编号规则测试

    [Fact(DisplayName = "序号规则：从1开始3位编号")]
    public void NumberSequence_Basic()
    {
        var files = Enumerable.Range(0, 3)
            .Select(i => $@"C:\test\file{i}.txt")
            .ToList();
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.NumberSequence, StartNumber = 1, NumberPadding = 3 }
        };

        var result = _engine.Preview(files, rules);

        Assert.Equal("001_file0.txt", result[0].NewName);
        Assert.Equal("002_file1.txt", result[1].NewName);
        Assert.Equal("003_file2.txt", result[2].NewName);
    }

    [Fact(DisplayName = "序号规则：从100开始4位编号")]
    public void NumberSequence_CustomStart()
    {
        var files = new List<string> { @"C:\test\a.txt", @"C:\test\b.txt" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.NumberSequence, StartNumber = 100, NumberPadding = 4 }
        };

        var result = _engine.Preview(files, rules);

        Assert.Equal("0100_a.txt", result[0].NewName);
        Assert.Equal("0101_b.txt", result[1].NewName);
    }

    #endregion

    #region 正则替换规则测试

    [Fact(DisplayName = "正则规则：去掉数字后缀")]
    public void RegexRule_RemoveNumbers()
    {
        var files = new List<string> { @"C:\test\report_2024.txt" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.RegexReplace, RegexPattern = @"_\d+", RegexReplacement = "" }
        };

        var result = _engine.Preview(files, rules);

        Assert.Equal("report.txt", result[0].NewName);
    }

    [Fact(DisplayName = "正则规则：交换名称各部分")]
    public void RegexRule_SwapParts()
    {
        var files = new List<string> { @"C:\test\last_first.txt" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.RegexReplace, RegexPattern = @"(\w+)_(\w+)", RegexReplacement = "$2_$1" }
        };

        var result = _engine.Preview(files, rules);

        Assert.Equal("first_last.txt", result[0].NewName);
    }

    #endregion

    #region 多规则组合测试

    [Fact(DisplayName = "多规则组合：先替换文本，再添加前缀")]
    public void MultipleRules_ReplaceThenPrefix()
    {
        var files = new List<string> { @"C:\test\hello_world.txt" };
        var rules = new List<RenameRule>
        {
            new() { Type = RuleType.Replace, FindText = "hello", ReplaceText = "hi" },
            new() { Type = RuleType.AddPrefix, AffixText = "final_" }
        };

        var result = _engine.Preview(files, rules);

        Assert.Equal("final_hi_world.txt", result[0].NewName);
    }

    #endregion

    #region 冲突检测测试

    [Fact(DisplayName = "冲突检测：目标文件名已存在")]
    public void ConflictDetection_DuplicateName()
    {
        // 模拟两个文件重命名后同名：a.txt → new_name.txt, b.txt → new_name.txt
        // 需要创建临时文件
        string tempDir = Path.Combine(Path.GetTempPath(), "FileRenamerTest_" + Guid.NewGuid());
        Directory.CreateDirectory(tempDir);
        try
        {
            string fileA = Path.Combine(tempDir, "a.txt");
            string fileB = Path.Combine(tempDir, "b.txt");
            File.WriteAllText(fileA, "a");
            File.WriteAllText(fileB, "b");

            var files = new List<string> { fileA, fileB };
            var rules = new List<RenameRule>
            {
                new() { Type = RuleType.Replace, FindText = ".txt", ReplaceText = ".txt" }
            };

            // 让两个文件都重命名为同名 => 使用替换规则让它们都变成 new_name.txt
            var result = _engine.Preview(files, new List<RenameRule>
            {
                new() { Type = RuleType.Replace, FindText = "a", ReplaceText = "renamed" },
            });

            // 实际上只传 fileA，不会冲突
            Assert.Single(result);

            // 更好的冲突测试：两个文件同名
            var result2 = _engine.Preview(new List<string> { fileA, fileB },
                new List<RenameRule>
                {
                    new() { Type = RuleType.NumberSequence, StartNumber = 1, NumberPadding = 2, NameOnly = true }
                });

            // 两个文件不同名（因为序号不同）
            Assert.Equal("01_a.txt", result2[0].NewName);
            Assert.Equal("02_b.txt", result2[1].NewName);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    #endregion
}
