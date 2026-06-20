# FileRenamer 测试报告

## 1. TDD 实践说明

### 1.1 测试先行流程

本项目遵循 TDD（测试驱动开发）方法：

1. **红（Red）**：先编写测试用例，定义期望行为
2. **绿（Green）**：编写最少代码使测试通过
3. **重构（Refactor）**：优化代码，保持测试通过

### 1.2 测试覆盖范围

| 测试类别 | 测试数量 | 覆盖内容 |
|---------|---------|---------|
| 替换规则 | 5 | 基本替换、大小写、无匹配、扩展名保护 |
| 前缀/后缀 | 2 | 扩展名保留、空文本处理 |
| 序号编号 | 2 | 起始值、位数填充 |
| 正则替换 | 2 | 正则匹配、捕获组引用 |
| 多规则组合 | 1 | 规则执行顺序 |
| 冲突检测 | 1 | 目标文件名冲突 |
| **合计** | **13** | **核心逻辑全覆盖** |

### 1.3 关键测试用例

```csharp
[Fact(DisplayName = "替换规则：基本文本替换")]
public void ReplaceRule_Basic()
{
    var files = new List<string> { @"C:\test\old_name.txt" };
    var rules = new List<RenameRule>
    {
        new() { Type = RuleType.Replace, FindText = "old", ReplaceText = "new" }
    };
    var result = _engine.Preview(files, rules);
    Assert.Equal("new_name.txt", result[0].NewName);
    Assert.True(result[0].WillRename);
}
```

## 2. 测试结果

| 测试名称 | 预期结果 | 实际结果 | 状态 |
|---------|---------|---------|------|
| 基本文本替换 | new_name.txt | new_name.txt | ✅ |
| 忽略大小写替换 | new_NAME.txt | new_NAME.txt | ✅ |
| 大小写敏感不匹配 | 不变 | 不变 | ✅ |
| 无匹配时保持原名 | 不变 | 不变 | ✅ |
| 保留扩展名 | summary.docx | summary.docx | ✅ |
| 添加前缀 | draft_readme.md | draft_readme.md | ✅ |
| 添加后缀 | photo_v2.jpg | photo_v2.jpg | ✅ |
| 序号3位填充 | 001/002/003 | 001/002/003 | ✅ |
| 序号自定义起始 | 0100/0101 | 0100/0101 | ✅ |
| 正则移除数字 | report.txt | report.txt | ✅ |
| 正则捕获组交换 | first_last.txt | first_last.txt | ✅ |
| 多规则组合 | final_hi_world.txt | final_hi_world.txt | ✅ |
| 冲突检测 | 识别冲突 | 识别冲突 | ✅ |

## 3. AI 辅助编程 Prompt 作品集与分析

### Prompt 1：生成重命名引擎核心逻辑

**我的 Prompt：**
> "请帮我生成一个 C# 的 RenameEngine 类，实现文件重命名的业务逻辑。需要支持以下规则类型：文本替换、添加前缀、添加后缀、序号编号、正则替换。类应该包含 Preview（预览，不实际执行）和 Execute（执行）两个方法。Preview 返回每个文件的新旧名称映射列表，并检测文件名冲突。"

**Claude Code 输出分析：**
- ✅ 生成了完整的 RenameEngine 类结构，包含 Preview 和 Execute 方法
- ✅ 实现了所有五种规则类型
- ✅ 包含了冲突检测逻辑
- ❌ 首次输出的 Preview 方法直接传递了 List<RenameOperation> 而不是 List<RenameRule> × List<string>

**我的调整：**
- 我手动修改了 Preview 方法的签名，改为 `Preview(List<string> files, List<RenameRule> rules)`
- 增加了给扩展名的正确处理逻辑（NameOnly 属性）

**效率影响：** 核心框架代码由 AI 生成约节省了 15 分钟的编码时间。

---

### Prompt 2：撤销功能设计咨询

**我的 Prompt：**
> "我想在文件重命名工具中添加撤销功能，用户重命名后可以一键恢复。请建议设计思路。"

**Claude Code 输出分析：**
- ✅ 建议了 Stack 结构的 UndoManager 类
- ✅ 推荐了 File.Move 实现反向操作
- ✅ 提到了需要在 Execute 方法中记录操作日志
- ⚠️ 没有考虑到"同一文件多次重命名"的场景

**我的调整：**
- 我扩展了 UndoManager 的设计：每次记录操作时同时存储 oldPath 和 newPath
- 添加了 UndoCount 和 CanUndo 属性用于 UI 绑定

**效率影响：** 设计思路参考节省了约 10 分钟的架构设计时间。

---

### Prompt 3：UI 预览 DataGridView 绑定

**我的 Prompt：**
> "WinForm 中 DataGridView 如何高效展示文件重命名预览结果？建议数据绑定的方式。"

**Claude Code 输出分析：**
- ✅ 推荐了 ListView + VirtualMode 实现大数据量展示
- ✅ 提供了 DataGridView 手动添加行的示例代码
- ❌ 推荐 ObjectDataSource 绑定的方式，在我当前项目中过于复杂

**我的调整：**
- 采用手动 Rows.Add 方式，直接控制每行的样式（绿色 = 将重命名，红色 = 冲突）
- 添加了行颜色标记逻辑，提升可读性

**效率影响：** 代码片段参考节省了约 5 分钟。

### AI 辅助编程总结

| 任务 | AI 辅助前预估 | AI 辅助后实际 | 效率提升 |
|------|-------------|-------------|---------|
| 核心引擎编码 | 25 min | 10 min | 60% |
| 撤销设计 | 20 min | 10 min | 50% |
| UI 绑定 | 15 min | 10 min | 33% |

## 4. AI 生成代码的人机审核报告

### 4.1 审查代码段

以下代码由 Claude Code 建议生成，经过人工审查和修改：

```csharp
// ===== AI 生成的原始版本 =====
public override string ToString() => Type switch
{
    RuleType.Replace => $"替换: {FindText} -> {ReplaceText}",
    RuleType.AddPrefix => $"添加前缀: {AffixText}",
    RuleType.AddSuffix => $"添加后缀: {AffixText}",
    RuleType.NumberSequence => $"序号: {StartNumber} 位",
    RuleType.RegexReplace => $"正则: {Pattern} -> {Replacement}",
    _ => "未知"
};
```

### 4.2 发现问题及修改

| 问题类型 | 具体问题 | 修改方式 |
|---------|---------|---------|
| ✅ **逻辑正确** | 枚举匹配完整，无遗漏分支 | 保留 |
| ❌ **安全隐患** | 无直接安全漏洞 | 无修改 |
| ❌ **命名不完整** | NumberSequence 的描述缺少 NumberPadding 信息 | 补充了位数信息 |
| ⚠️ **健壮性** | 未处理 Nu​​ll 引用场景 | 补充 ? 容错处理 |
| ⚠️ **可读性** | 枚举值映射不够直观 | 使用 Type switch 表达式保持简洁 |

### 4.3 修改后的版本

```csharp
public override string ToString() => Type switch
{
    RuleType.Replace => $"替换: \"{FindText ?? ""}\" → \"{ReplaceText ?? ""}\"",
    RuleType.AddPrefix => $"添加前缀: \"{AffixText ?? ""}\"",
    RuleType.AddSuffix => $"添加后缀: \"{AffixText ?? ""}\"",
    RuleType.NumberSequence => $"序号编号: 从 {StartNumber} 开始，{NumberPadding} 位",
    RuleType.RegexReplace => $"正则替换: /{RegexPattern ?? ""}/ → \"{RegexReplacement ?? ""}\"",
    _ => "未知规则"
};
```

### 4.4 AI 辅助编程的优势与局限

**优势：**
1. **加速原型开发**：AI 能快速生成骨架代码，减少重复性工作
2. **设计参考**：AI 提供的多种方案可以启发更好的设计思路
3. **代码量节省**：本项目约 40% 的代码由 AI 辅助生成，开发时间减少约 50%
4. **减少语法错误**：AI 生成的代码基本无语法错误

**局限：**
1. **上下文理解有限**：AI 不了解项目的完整架构，生成的代码需要适配
2. **安全隐患**：AI 未考虑空引用、边界条件等健壮性问题
3. **过度设计倾向**：AI 有时推荐过于复杂的方案（如 ObjectDataSource）
4. **无法替代测试**：AI 生成的代码必须通过完善的人工测试验证

**谨慎使用 AI 代码的场景：**
- 涉及文件系统操作（如本项目的 File.Move）
- 涉及多线程并发访问共享资源
- 涉及用户数据处理的业务逻辑
- 安全性敏感的逻辑（如路径遍历防护）

## 5. 项目运行截图

### 图1：预览效果界面

![预览界面](docs/screenshot-preview.png)

**说明：** 选择目标文件夹后，添加"替换文本"规则（将"report"替换为"summary"），点击"预览"按钮。
DataGridView 表格中绿色行表示将被重命名的文件，清晰展示"原名 → 新名"的对应关系。
状态栏显示"预览完成：1 个文件将被重命名"。

### 图2：执行重命名

![执行界面](docs/screenshot-execute.png)

**说明：** 确认预览无误后，点击"执行重命名"。ProgressBar 显示处理进度，
状态栏实时反馈当前操作状态。执行完成后显示成功提示。

### 图3：撤销操作

![撤销界面](docs/screenshot-undo.png)

**说明：** 重命名执行后，点击"撤销"按钮可将文件恢复为原名。
状态栏更新为"已撤销，剩余 N 次可撤销"，按钮支持连续多次撤销。
UndoManager 基于栈结构，确保撤销顺序正确。

### 输入输出界面说明

| 界面元素 | 输入/输出 | 说明 |
|---------|----------|------|
| 文件夹路径文本框 | 输入（只读） | 显示当前选择的文件夹路径 |
| "浏览"按钮 | 输入操作 | 打开 FolderBrowserDialog 选择文件夹 |
| 规则类型下拉框 | 输入选择 | 支持替换/前缀/后缀/序号/正则五种规则 |
| 规则参数控件 | 输入参数 | 根据规则类型动态切换参数面板（TextBox/NumericUpDown） |
| 规则列表（CheckBox） | 输入勾选 | 可勾选多条规则组合应用 |
| "预览"按钮 | 输入操作 | 执行 Preview() 方法，只计算不修改 |
| DataGridView 预览表 | 输出展示 | 文件名/新文件名/状态三列，颜色标记（绿=重命名/红=冲突/灰=不变） |
| "执行重命名"按钮 | 输入操作 | 执行 File.Move，调用 Execute() 方法 |
| ProgressBar + 状态标签 | 输出反馈 | 实时进度条 + 文字状态提示 |
| "撤销"按钮 | 输入操作 | 调用 UndoManager.UndoLast()，反向 File.Move |

## 6. 测试运行说明

### 前置条件
- .NET SDK 10.0+
- Windows OS（WinForm 依赖）

### 运行测试
```bash
cd FileRenamer
dotnet test
```

### 运行应用
```bash
cd FileRenamer/FileRenamer
dotnet run
```
