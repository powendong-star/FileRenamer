using System.ComponentModel;
using System.Text.RegularExpressions;

namespace FileRenamer;

/// <summary>
/// 主窗体 —— 智能文件批量重命名工具
/// </summary>
public partial class MainForm : Form
{
    // ---- 控件 ----
    private Button btnSelectFolder;
    private Button btnRefresh;
    private TextBox txtFolderPath;
    private Label lblFileCount;
    private CheckedListBox clbRules;
    private ComboBox cmbRuleType;
    private Panel pnlRuleParams;
    private TextBox txtFindText;
    private TextBox txtReplaceText;
    private TextBox txtAffixText;
    private NumericUpDown nudStartNumber;
    private NumericUpDown nudNumberPadding;
    private TextBox txtRegexPattern;
    private TextBox txtRegexReplacement;
    private CheckBox chkIgnoreCase;
    private CheckBox chkNameOnly;
    private Button btnAddRule;
    private Button btnRemoveRule;
    private Button btnPreview;
    private Button btnExecute;
    private Button btnUndo;
    private DataGridView dgvPreview;
    private ProgressBar progressBar;
    private Label lblStatus;
    private FolderBrowserDialog folderDialog;

    // ---- 业务对象 ----
    private readonly RenameEngine _engine = new();
    private readonly UndoManager _undoManager = new();
    private List<string> _files = new();
    private List<RenameOperation> _previewResult = new();

    public MainForm()
    {
        InitializeComponent();
        LoadFolder("");
    }

    private void InitializeComponent()
    {
        this.Text = "智能文件批量重命名工具";
        this.Size = new Size(1000, 700);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.MinimumSize = new Size(800, 500);

        folderDialog = new FolderBrowserDialog();

        // ---- 顶部：文件夹选择 ----
        var panelTop = new Panel
        {
            Dock = DockStyle.Top,
            Height = 80,
            Padding = new Padding(10)
        };

        var lblFolder = new Label
        {
            Text = "目标文件夹：",
            Location = new Point(10, 15),
            Size = new Size(80, 25)
        };

        txtFolderPath = new TextBox
        {
            Location = new Point(95, 12),
            Size = new Size(550, 25),
            ReadOnly = true,
            PlaceholderText = "请选择要处理的文件夹..."
        };

        btnSelectFolder = new Button
        {
            Text = "浏览...",
            Location = new Point(655, 11),
            Size = new Size(80, 28)
        };
        btnSelectFolder.Click += BtnSelectFolder_Click;

        btnRefresh = new Button
        {
            Text = "刷新",
            Location = new Point(745, 11),
            Size = new Size(60, 28)
        };
        btnRefresh.Click += (s, e) => LoadFolder(txtFolderPath.Text);

        lblFileCount = new Label
        {
            Text = "未选择文件夹",
            Location = new Point(95, 45),
            Size = new Size(300, 20),
            ForeColor = Color.Gray
        };

        panelTop.Controls.AddRange([lblFolder, txtFolderPath, btnSelectFolder,
            btnRefresh, lblFileCount]);

        // ---- 中间区域：左侧规则 + 右侧预览 ----
        var splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 350,
            Padding = new Padding(10)
        };

        // === 左侧：规则面板 ===
        var panelLeft = new Panel { Dock = DockStyle.Fill, Padding = new Padding(5) };

        var lblRules = new Label
        {
            Text = "重命名规则",
            Font = new Font("Microsoft YaHei", 10, FontStyle.Bold),
            Location = new Point(5, 5),
            Size = new Size(100, 22)
        };

        // 规则类型选择
        var lblRuleType = new Label
        {
            Text = "规则类型：",
            Location = new Point(5, 35),
            Size = new Size(60, 22)
        };
        cmbRuleType = new ComboBox
        {
            Location = new Point(70, 33),
            Size = new Size(150, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        cmbRuleType.Items.AddRange([
            "替换文本",
            "添加前缀",
            "添加后缀",
            "序号编号",
            "正则替换"
        ]);
        cmbRuleType.SelectedIndex = 0;
        cmbRuleType.SelectedIndexChanged += RuleTypeChanged;

        // 规则参数面板
        pnlRuleParams = new Panel
        {
            Location = new Point(5, 65),
            Size = new Size(330, 120),
            BorderStyle = BorderStyle.FixedSingle
        };

        // 默认显示替换参数
        txtFindText = new TextBox { Location = new Point(10, 10), Size = new Size(140, 25), PlaceholderText = "查找文本" };
        txtReplaceText = new TextBox { Location = new Point(160, 10), Size = new Size(140, 25), PlaceholderText = "替换为" };
        txtAffixText = new TextBox { Location = new Point(10, 10), Size = new Size(140, 25), PlaceholderText = "前缀/后缀文本", Visible = false };
        nudStartNumber = new NumericUpDown { Location = new Point(10, 10), Size = new Size(70, 25), Minimum = 0, Maximum = 9999, Value = 1, Visible = false };
        nudNumberPadding = new NumericUpDown { Location = new Point(100, 10), Size = new Size(70, 25), Minimum = 1, Maximum = 10, Value = 3, Visible = false };
        txtRegexPattern = new TextBox { Location = new Point(10, 10), Size = new Size(140, 25), PlaceholderText = "正则表达式", Visible = false };
        txtRegexReplacement = new TextBox { Location = new Point(160, 10), Size = new Size(140, 25), PlaceholderText = "替换为", Visible = false };

        chkIgnoreCase = new CheckBox { Text = "忽略大小写", Location = new Point(10, 45), Size = new Size(100, 22), Checked = true };
        chkNameOnly = new CheckBox { Text = "仅文件名（不含扩展名）", Location = new Point(120, 45), Size = new Size(180, 22), Checked = true };

        pnlRuleParams.Controls.AddRange([txtFindText, txtReplaceText, txtAffixText,
            nudStartNumber, nudNumberPadding, txtRegexPattern, txtRegexReplacement,
            chkIgnoreCase, chkNameOnly]);

        btnAddRule = new Button { Text = "添加规则 →", Location = new Point(5, 195), Size = new Size(100, 28), BackColor = Color.FromArgb(52, 152, 219), ForeColor = Color.White };
        btnAddRule.Click += BtnAddRule_Click;

        btnRemoveRule = new Button { Text = "删除选中", Location = new Point(115, 195), Size = new Size(100, 28) };
        btnRemoveRule.Click += BtnRemoveRule_Click;

        clbRules = new CheckedListBox
        {
            Location = new Point(5, 230),
            Size = new Size(330, 130),
            BorderStyle = BorderStyle.FixedSingle
        };

        panelLeft.Controls.AddRange([lblRules, lblRuleType, cmbRuleType,
            pnlRuleParams, btnAddRule, btnRemoveRule, clbRules]);

        splitContainer.Panel1.Controls.Add(panelLeft);

        // === 右侧：预览 ===
        var panelRight = new Panel { Dock = DockStyle.Fill, Padding = new Padding(5) };

        dgvPreview = new DataGridView
        {
            Location = new Point(5, 5),
            Size = new Size(610, 380),
            ReadOnly = true,
            AllowUserToAddRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        dgvPreview.Columns.Add("OldName", "原文件名");
        dgvPreview.Columns.Add("NewName", "新文件名");
        dgvPreview.Columns.Add("Status", "状态");
        dgvPreview.Columns["OldName"].Width = 200;
        dgvPreview.Columns["NewName"].Width = 200;
        dgvPreview.Columns["Status"].Width = 80;

        // 预览数据源列
        dgvPreview.AutoGenerateColumns = false;

        panelRight.Controls.Add(dgvPreview);

        splitContainer.Panel2.Controls.Add(panelRight);

        // ---- 底部：操作按钮 + 进度 ----
        var panelBottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 80,
            Padding = new Padding(10)
        };

        btnPreview = new Button { Text = "预览", Location = new Point(10, 10), Size = new Size(80, 32), BackColor = Color.FromArgb(46, 204, 113), ForeColor = Color.White };
        btnPreview.Click += BtnPreview_Click;

        btnExecute = new Button { Text = "执行重命名", Location = new Point(100, 10), Size = new Size(100, 32), BackColor = Color.FromArgb(231, 76, 60), ForeColor = Color.White, Enabled = false };
        btnExecute.Click += BtnExecute_Click;

        btnUndo = new Button { Text = "撤销", Location = new Point(210, 10), Size = new Size(70, 32), Enabled = false };
        btnUndo.Click += BtnUndo_Click;

        progressBar = new ProgressBar
        {
            Location = new Point(10, 50),
            Size = new Size(600, 20),
            Style = ProgressBarStyle.Continuous
        };

        lblStatus = new Label
        {
            Text = "就绪",
            Location = new Point(10, 75),
            Size = new Size(600, 20),
            ForeColor = Color.Gray
        };

        panelBottom.Controls.AddRange([btnPreview, btnExecute, btnUndo, progressBar, lblStatus]);

        // ---- 添加到主窗体 ----
        this.Controls.AddRange([splitContainer, panelTop, panelBottom]);
    }

    /// <summary>
    /// 加载指定文件夹下的所有文件
    /// </summary>
    private void LoadFolder(string folderPath)
    {
        if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
        {
            _files.Clear();
            dgvPreview.Rows.Clear();
            lblFileCount.Text = "未选择文件夹";
            return;
        }

        try
        {
            _files = Directory.GetFiles(folderPath).OrderBy(f => f).ToList();
            txtFolderPath.Text = folderPath;
            lblFileCount.Text = $"共 {_files.Count} 个文件";
            lblStatus.Text = $"已加载 {_files.Count} 个文件";
            dgvPreview.Rows.Clear();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"加载文件失败：{ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 选择文件夹
    /// </summary>
    private void BtnSelectFolder_Click(object? sender, EventArgs e)
    {
        if (folderDialog.ShowDialog() == DialogResult.OK)
        {
            LoadFolder(folderDialog.SelectedPath);
        }
    }

    /// <summary>
    /// 规则类型切换时更新参数面板
    /// </summary>
    private void RuleTypeChanged(object? sender, EventArgs e)
    {
        // 隐藏所有参数控件
        foreach (Control c in pnlRuleParams.Controls)
            c.Visible = false;

        // 根据规则类型显示对应的参数
        switch (cmbRuleType.SelectedIndex)
        {
            case 0: // 替换文本
                txtFindText.Visible = true;
                txtReplaceText.Visible = true;
                break;
            case 1: // 添加前缀
            case 2: // 添加后缀
                txtAffixText.Visible = true;
                txtAffixText.PlaceholderText = cmbRuleType.SelectedIndex == 1 ? "前缀文本" : "后缀文本";
                break;
            case 3: // 序号编号
                nudStartNumber.Visible = true;
                nudNumberPadding.Visible = true;
                break;
            case 4: // 正则替换
                txtRegexPattern.Visible = true;
                txtRegexReplacement.Visible = true;
                break;
        }

        chkIgnoreCase.Visible = true;
        chkNameOnly.Visible = true;
    }

    /// <summary>
    /// 添加规则到规则列表
    /// </summary>
    private void BtnAddRule_Click(object? sender, EventArgs e)
    {
        var rule = new RenameRule
        {
            Type = (RuleType)cmbRuleType.SelectedIndex,
            FindText = txtFindText.Text,
            ReplaceText = txtReplaceText.Text,
            AffixText = txtAffixText.Text,
            StartNumber = (int)nudStartNumber.Value,
            NumberPadding = (int)nudNumberPadding.Value,
            RegexPattern = txtRegexPattern.Text,
            RegexReplacement = txtRegexReplacement.Text,
            IgnoreCase = chkIgnoreCase.Checked,
            NameOnly = chkNameOnly.Checked
        };

        // 简单校验
        if (rule.Type == RuleType.Replace && string.IsNullOrEmpty(rule.FindText))
        {
            MessageBox.Show("请输入查找文本", "提示");
            return;
        }

        clbRules.Items.Add(rule, true);
        lblStatus.Text = $"已添加规则：{rule}";
    }

    /// <summary>
    /// 删除选中的规则
    /// </summary>
    private void BtnRemoveRule_Click(object? sender, EventArgs e)
    {
        if (clbRules.SelectedIndex >= 0)
        {
            clbRules.Items.RemoveAt(clbRules.SelectedIndex);
        }
    }

    /// <summary>
    /// 预览重命名效果
    /// </summary>
    private void BtnPreview_Click(object? sender, EventArgs e)
    {
        if (_files.Count == 0)
        {
            MessageBox.Show("请先选择文件夹", "提示");
            return;
        }

        if (clbRules.CheckedItems.Count == 0)
        {
            MessageBox.Show("请至少添加一条规则并勾选", "提示");
            return;
        }

        var rules = clbRules.CheckedItems.Cast<RenameRule>().ToList();

        try
        {
            _previewResult = _engine.Preview(_files, rules);

            dgvPreview.Rows.Clear();
            int renameCount = 0;

            foreach (var op in _previewResult)
            {
                int rowIdx = dgvPreview.Rows.Add(op.OldName, op.NewName,
                    op.IsConflict ? "⚠ 冲突" :
                    op.WillRename ? "✓ 将重命名" : "— 不变");

                // 冲突行标红
                if (op.IsConflict)
                {
                    dgvPreview.Rows[rowIdx].DefaultCellStyle.BackColor = Color.LightCoral;
                }
                else if (op.WillRename)
                {
                    dgvPreview.Rows[rowIdx].DefaultCellStyle.BackColor = Color.LightGreen;
                }

                if (op.WillRename) renameCount++;
            }

            btnExecute.Enabled = renameCount > 0;
            lblStatus.Text = $"预览完成：{renameCount} 个文件将被重命名，"
                + $"{_previewResult.Count(op => op.IsConflict)} 个冲突";

            progressBar.Value = 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"预览失败：{ex.Message}", "错误",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// 执行重命名
    /// </summary>
    private void BtnExecute_Click(object? sender, EventArgs e)
    {
        var toExecute = _previewResult
            .Where(op => op.WillRename && !op.IsConflict)
            .ToList();

        if (toExecute.Count == 0)
        {
            MessageBox.Show("没有可执行的重命名操作", "提示");
            return;
        }

        var confirm = MessageBox.Show(
            $"确定要重命名 {toExecute.Count} 个文件吗？\n此操作可通过撤销恢复。",
            "确认执行", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes) return;

        progressBar.Maximum = toExecute.Count;
        progressBar.Value = 0;

        var executed = _engine.Execute(toExecute);

        // 记录到撤销管理器
        foreach (var op in executed)
        {
            _undoManager.Record(op.NewPath, op.OldPath);
        }

        btnUndo.Enabled = _undoManager.CanUndo;
        progressBar.Value = executed.Count;
        lblStatus.Text = $"成功重命名 {executed.Count} 个文件";
        btnExecute.Enabled = false;

        // 刷新预览
        LoadFolder(txtFolderPath.Text);
    }

    /// <summary>
    /// 撤销最近一次重命名
    /// </summary>
    private void BtnUndo_Click(object? sender, EventArgs e)
    {
        bool success = _undoManager.UndoLast();
        if (success)
        {
            lblStatus.Text = $"已撤销，剩余 {_undoManager.UndoCount} 次可撤销";
            btnUndo.Enabled = _undoManager.CanUndo;
            LoadFolder(txtFolderPath.Text);
        }
        else
        {
            MessageBox.Show("撤销失败，文件可能已被占用", "提示",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
