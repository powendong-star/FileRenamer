namespace FileRenamer;

/// <summary>
/// 撤销管理器 —— 记录重命名操作并提供一键撤销
/// 设计：栈结构，支持连续撤销最近 N 次操作
/// </summary>
public class UndoManager
{
    private readonly Stack<UndoItem> _undoStack = new();

    /// <summary>可撤销次数</summary>
    public int UndoCount => _undoStack.Count;

    /// <summary>是否有操作可撤销</summary>
    public bool CanUndo => _undoStack.Count > 0;

    /// <summary>
    /// 记录一次已执行的重命名操作
    /// </summary>
    public void Record(string oldPath, string newPath)
    {
        _undoStack.Push(new UndoItem
        {
            OldPath = oldPath,
            NewPath = newPath
        });
    }

    /// <summary>
    /// 撤销最近一次重命名
    /// </summary>
    /// <returns>是否成功撤销</returns>
    public bool UndoLast()
    {
        if (_undoStack.Count == 0) return false;

        var item = _undoStack.Pop();

        try
        {
            // 检查撤销目标是否存在
            if (!File.Exists(item.NewPath))
                return false;

            File.Move(item.NewPath, item.OldPath);
            return true;
        }
        catch (IOException)
        {
            // 文件被占用等异常情况
            return false;
        }
    }

    /// <summary>
    /// 清除所有撤销记录
    /// </summary>
    public void Clear()
    {
        _undoStack.Clear();
    }
}

/// <summary>撤销记录项</summary>
public class UndoItem
{
    public string OldPath { get; set; } = string.Empty;
    public string NewPath { get; set; } = string.Empty;
}
