using System.Diagnostics;

namespace FilePort;

internal sealed class FilePortForm : Form
{
    private readonly TextBox _pathBox;
    private readonly ListView _items;
    private readonly PrismEditorTextBox _editor;
    private readonly Label _documentLabel;
    private readonly Label _statusLabel;
    private readonly Button _openIdeButton;
    private readonly Button _saveButton;
    private string _currentDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private string? _currentFile;
    private bool _isDirty;
    private bool _loadingDocument;

    public FilePortForm(string? initialPath = null)
    {
        Text = "FilePort - Prism File Manager";
        MinimumSize = new Size(920, 600);
        Size = new Size(1180, 760);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(25, 30, 40);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9);
        KeyPreview = true;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = BackColor
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        Controls.Add(layout);

        var topBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 9, 8, 6),
            WrapContents = false,
            BackColor = Color.FromArgb(32, 39, 51)
        };
        layout.Controls.Add(topBar, 0, 0);

        var registerButton = CreateButton("Set File opening", Color.FromArgb(55, 65, 80), 150);
        registerButton.Click += (_, _) => RegisterFileType();
        topBar.Controls.Add(registerButton);

        var openFileButton = CreateButton("Open Prism File", Color.FromArgb(45, 114, 210), 150);
        openFileButton.Click += (_, _) => PickPrismFile();
        topBar.Controls.Add(openFileButton);

        _openIdeButton = CreateButton("Open Prism IDE", Color.FromArgb(36, 145, 98), 150);
        _openIdeButton.Enabled = false;
        _openIdeButton.Click += (_, _) => OpenCurrentFileInIde();
        topBar.Controls.Add(_openIdeButton);

        var navigation = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            Padding = new Padding(10, 7, 10, 5),
            BackColor = Color.FromArgb(38, 46, 59)
        };
        navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
        navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
        navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
        layout.Controls.Add(navigation, 0, 1);

        var upButton = CreateButton("Up", Color.FromArgb(55, 65, 80), 62);
        upButton.Dock = DockStyle.Fill;
        upButton.Click += (_, _) => NavigateTo(Directory.GetParent(_currentDirectory)?.FullName);
        navigation.Controls.Add(upButton, 0, 0);

        _pathBox = new TextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(18, 22, 29),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10)
        };
        _pathBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                NavigateTo(_pathBox.Text);
                e.SuppressKeyPress = true;
            }
        };
        navigation.Controls.Add(_pathBox, 1, 0);

        var goButton = CreateButton("Go", Color.FromArgb(55, 65, 80), 68);
        goButton.Dock = DockStyle.Fill;
        goButton.Click += (_, _) => NavigateTo(_pathBox.Text);
        navigation.Controls.Add(goButton, 2, 0);

        var refreshButton = CreateButton("Refresh", Color.FromArgb(55, 65, 80), 74);
        refreshButton.Dock = DockStyle.Fill;
        refreshButton.Click += (_, _) => RefreshItems();
        navigation.Controls.Add(refreshButton, 3, 0);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 4, 8, 4),
            WrapContents = false,
            BackColor = Color.FromArgb(38, 46, 59)
        };
        layout.Controls.Add(actions, 0, 2);
        AddActionButton(actions, "New Folder", CreateFolder);
        AddActionButton(actions, "New Prism File", () => CreateSourceFile(".prism"));
        AddActionButton(actions, "New TOML File", () => CreateSourceFile(".toml"));
        AddActionButton(actions, "Rename", RenameSelected);
        AddActionButton(actions, "Delete", DeleteSelected);

        var statusPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(32, 39, 51)
        };
        layout.Controls.Add(statusPanel, 0, 4);
        _statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 5, 6, 2),
            ForeColor = Color.White,
            AutoEllipsis = true
        };
        statusPanel.Controls.Add(_statusLabel);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Size = new Size(1100, 600),
            SplitterDistance = 400,
            BackColor = Color.FromArgb(25, 30, 40),
            Panel1MinSize = 250,
            Panel2MinSize = 360
        };
        layout.Controls.Add(split, 0, 3);

        _items = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            HideSelection = false,
            MultiSelect = false,
            BackColor = Color.FromArgb(18, 22, 29),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.None,
            OwnerDraw = true
        };
        _items.DrawColumnHeader += DrawColumnHeader;
        _items.DrawItem += DrawItemBackground;
        _items.DrawSubItem += DrawSubItem;
        _items.Columns.Add("Name", 205);
        _items.Columns.Add("Type", 80);
        _items.Columns.Add("Size", 78, HorizontalAlignment.Right);
        _items.Columns.Add("Modified", 120);
        _items.ItemActivate += (_, _) => OpenSelectedItem();
        _items.SelectedIndexChanged += (_, _) => UpdateSelectionStatus();
        _items.KeyDown += HandleListKeyDown;
        _items.ContextMenuStrip = CreateContextMenu();
        split.Panel1.Controls.Add(_items);

        var editorPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(25, 30, 40),
            Padding = new Padding(8),
            ColumnCount = 1,
            RowCount = 2
        };
        editorPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        editorPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        editorPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        split.Panel2.Controls.Add(editorPanel);

        var editorHeader = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(32, 39, 51)
        };
        editorPanel.Controls.Add(editorHeader, 0, 0);

        _documentLabel = new Label
        {
            Text = "Open a .prism or .toml file to edit",
            Dock = DockStyle.Fill,
            Padding = new Padding(9, 10, 4, 3),
            ForeColor = Color.White,
            AutoEllipsis = true
        };
        editorHeader.Controls.Add(_documentLabel);

        _saveButton = CreateButton("Save", Color.FromArgb(45, 114, 210), 76);
        _saveButton.Dock = DockStyle.Right;
        _saveButton.Enabled = false;
        _saveButton.Click += (_, _) => SaveCurrentFile();
        editorHeader.Controls.Add(_saveButton);

        _editor = new PrismEditorTextBox
        {
            Dock = DockStyle.Fill,
            Enabled = false,
            ReadOnly = false,
            BackColor = Color.FromArgb(18, 22, 29),
            ForeColor = Color.White,
            Font = new Font("Consolas", 12),
            TabStop = true,
            Cursor = Cursors.IBeam
        };
        _editor.TextChanged += (_, _) =>
        {
            if (!_loadingDocument && _currentFile is not null)
            {
                SetDirty(true);
            }
        };
        editorPanel.Controls.Add(_editor, 0, 1);

        _currentDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(initialPath))
        {
            var fullPath = Path.GetFullPath(initialPath);
            if (Directory.Exists(fullPath))
            {
                _currentDirectory = fullPath;
            }
            else if (File.Exists(fullPath))
            {
                _currentDirectory = Path.GetDirectoryName(fullPath)!;
            }
        }

        _pathBox.Text = _currentDirectory;
        RefreshItems();
        if (!string.IsNullOrWhiteSpace(initialPath) && File.Exists(initialPath))
        {
            OpenDocument(initialPath);
        }
        KeyDown += HandleFormKeyDown;
        FormClosing += HandleFormClosing;
        Shown += (_, _) =>
        {
            if (_currentFile is not null)
            {
                _editor.Focus();
            }
        };

        AllowDrop = true;
        DragEnter += HandleDragEnter;
        DragDrop += HandleDragDrop;
    }

    private static Button CreateButton(string text, Color background, int width)
    {
        var button = new Button
        {
            Text = text,
            Width = width,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = background,
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 9, 0),
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static void AddActionButton(Control parent, string text, Action action)
    {
        var button = CreateButton(text, Color.FromArgb(48, 57, 72), 100);
        button.Height = 30;
        button.Click += (_, _) => action();
        parent.Controls.Add(button);
    }

    private ContextMenuStrip CreateContextMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => OpenSelectedItem());
        menu.Items.Add("Rename", null, (_, _) => RenameSelected());
        menu.Items.Add("Delete", null, (_, _) => DeleteSelected());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("New Folder", null, (_, _) => CreateFolder());
        menu.Items.Add("New Prism File", null, (_, _) => CreateSourceFile(".prism"));
        menu.Items.Add("New TOML File", null, (_, _) => CreateSourceFile(".toml"));
        return menu;
    }

    private void NavigateTo(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            var fullPath = Path.GetFullPath(path);
            if (!Directory.Exists(fullPath))
            {
                throw new DirectoryNotFoundException($"Folder not found: {fullPath}");
            }
            if (!ConfirmDiscardChanges())
            {
                _pathBox.Text = _currentDirectory;
                return;
            }
            CloseDocument();
            _currentDirectory = fullPath;
            _pathBox.Text = fullPath;
            RefreshItems();
        }
        catch (Exception error)
        {
            ShowError(error, "Could not open folder");
            _pathBox.Text = _currentDirectory;
        }
    }

    private void RefreshItems()
    {
        _items.BeginUpdate();
        _items.Items.Clear();
        try
        {
            foreach (var directory in Directory.EnumerateDirectories(_currentDirectory)
                         .OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase))
            {
                var info = new DirectoryInfo(directory);
                var item = new ListViewItem(info.Name) { Tag = info.FullName, ForeColor = Color.White };
                item.SubItems.Add("Folder");
                item.SubItems.Add("");
                item.SubItems.Add(info.LastWriteTime.ToString("g"));
                _items.Items.Add(item);
            }

            foreach (var file in Directory.EnumerateFiles(_currentDirectory)
                         .OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase))
            {
                var info = new FileInfo(file);
                var extension = info.Extension.ToLowerInvariant();
                var type = extension switch
                {
                    ".prism" => "Prism source",
                    ".toml" => "TOML file",
                    _ => (extension.Length > 0 ? extension[1..] : "File") + " file"
                };
                var item = new ListViewItem(info.Name) { Tag = info.FullName, ForeColor = Color.White };
                item.SubItems.Add(type);
                item.SubItems.Add(FormatSize(info.Length));
                item.SubItems.Add(info.LastWriteTime.ToString("g"));
                _items.Items.Add(item);
            }

            _statusLabel.Text = $"{_items.Items.Count} items";
        }
        catch (Exception error)
        {
            ShowError(error, "Could not list folder");
            _statusLabel.Text = $"Could not read {_currentDirectory}";
        }
        finally
        {
            _items.EndUpdate();
        }
    }

    private static string FormatSize(long size)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var value = (double)size;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return $"{value:0.#} {units[unit]}";
    }

    private static void DrawColumnHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
    {
        if (e.Graphics is not { } graphics || e.Header is not { } header)
        {
            return;
        }
        using var background = new SolidBrush(Color.FromArgb(38, 46, 59));
        graphics.FillRectangle(background, e.Bounds);
        TextRenderer.DrawText(
            graphics,
            header.Text,
            e.Font,
            Rectangle.Inflate(e.Bounds, -6, 0),
            Color.White,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private static void DrawItemBackground(object? sender, DrawListViewItemEventArgs e)
    {
        if (e.Graphics is not { } graphics || e.Item is not { } item)
        {
            return;
        }
        var color = item.Selected ? Color.FromArgb(45, 93, 150) : Color.FromArgb(18, 22, 29);
        using var background = new SolidBrush(color);
        graphics.FillRectangle(background, e.Bounds);
    }

    private static void DrawSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        if (e.Graphics is not { } graphics
            || e.Item is not { } item
            || e.SubItem is not { } subItem
            || e.Header is not { } header)
        {
            return;
        }
        var color = item.Selected ? Color.FromArgb(45, 93, 150) : Color.FromArgb(18, 22, 29);
        using var background = new SolidBrush(color);
        graphics.FillRectangle(background, e.Bounds);

        var alignment = header.TextAlign switch
        {
            HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
            HorizontalAlignment.Right => TextFormatFlags.Right,
            _ => TextFormatFlags.Left
        };
        TextRenderer.DrawText(
            graphics,
            subItem.Text,
            item.Font,
            Rectangle.Inflate(e.Bounds, -6, 0),
            Color.White,
            alignment | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private void PickPrismFile()
    {
        using var picker = new OpenFileDialog
        {
            Title = "Open Prism source file",
            Filter = "Prism source files (*.prism)|*.prism|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false,
            InitialDirectory = Directory.Exists(_currentDirectory) ? _currentDirectory : null
        };
        if (picker.ShowDialog(this) == DialogResult.OK)
        {
            OpenDocument(picker.FileName);
        }
    }

    private void OpenSelectedItem()
    {
        if (_items.SelectedItems.Count == 0 || _items.SelectedItems[0].Tag is not string path)
        {
            return;
        }

        if (Directory.Exists(path))
        {
            NavigateTo(path);
            return;
        }

        if (IsEditableFile(path))
        {
            OpenDocument(path);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception error)
        {
            ShowError(error, "Could not open file");
        }
    }

    private void OpenDocument(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!IsEditableFile(fullPath))
        {
            MessageBox.Show(this, "FilePort edits .prism and .toml files.", "Unsupported file type",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!ConfirmDiscardChanges())
        {
            return;
        }

        try
        {
            var text = File.ReadAllText(fullPath);
            _loadingDocument = true;
            _editor.Text = text;
            _loadingDocument = false;
            _currentFile = fullPath;
            _editor.Enabled = true;
            _saveButton.Enabled = true;
            _documentLabel.Text = fullPath;
            _openIdeButton.Enabled = string.Equals(Path.GetExtension(fullPath), ".prism",
                StringComparison.OrdinalIgnoreCase);
            SetDirty(false);

            _currentDirectory = Path.GetDirectoryName(fullPath)!;
            _pathBox.Text = _currentDirectory;
            RefreshItems();
            foreach (ListViewItem item in _items.Items)
            {
                if (string.Equals(item.Tag as string, fullPath, StringComparison.OrdinalIgnoreCase))
                {
                    item.Selected = true;
                    item.EnsureVisible();
                    break;
                }
            }
            if (Visible && _editor.IsHandleCreated)
            {
                BeginInvoke(_editor.Focus);
            }
        }
        catch (Exception error)
        {
            _loadingDocument = false;
            ShowError(error, "Could not open file");
        }
    }

    private static bool IsEditableFile(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.Equals(".prism", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".toml", StringComparison.OrdinalIgnoreCase);
    }

    private void SaveCurrentFile()
    {
        if (_currentFile is null)
        {
            return;
        }

        try
        {
            File.WriteAllText(_currentFile, _editor.Text);
            SetDirty(false);
            _statusLabel.Text = $"Saved {_currentFile}";
            RefreshItems();
        }
        catch (Exception error)
        {
            ShowError(error, "Could not save file");
        }
    }

    private bool ConfirmDiscardChanges()
    {
        if (!_isDirty)
        {
            return true;
        }

        var choice = MessageBox.Show(this, $"Save changes to {Path.GetFileName(_currentFile)}?",
            "Unsaved changes", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
        if (choice == DialogResult.Cancel)
        {
            return false;
        }
        if (choice == DialogResult.Yes)
        {
            SaveCurrentFile();
            return !_isDirty;
        }
        return true;
    }

    private void CloseDocument()
    {
        _loadingDocument = true;
        _editor.Clear();
        _loadingDocument = false;
        _currentFile = null;
        _editor.Enabled = false;
        _saveButton.Enabled = false;
        _openIdeButton.Enabled = false;
        _documentLabel.Text = "Open a .prism or .toml file to edit";
        SetDirty(false);
    }

    private void SetDirty(bool dirty)
    {
        _isDirty = dirty;
        _documentLabel.Text = _currentFile is null
            ? "Open a .prism or .toml file to edit"
            : $"{_currentFile}{(dirty ? " *" : "")}";
        Text = dirty
            ? $"FilePort - {Path.GetFileName(_currentFile)} *"
            : $"FilePort - {(_currentFile is null ? "Prism File Manager" : Path.GetFileName(_currentFile))}";
    }

    private void OpenCurrentFileInIde()
    {
        if (_currentFile is null || !Path.GetExtension(_currentFile).Equals(".prism", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (_isDirty)
        {
            SaveCurrentFile();
            if (_isDirty)
            {
                return;
            }
        }
        try
        {
            IdeLauncher.OpenInIde(_currentFile);
        }
        catch (Exception error)
        {
            ShowError(error, "Could not open Prism IDE");
        }
    }

    private void CreateFolder()
    {
        var name = PromptForName("New Folder", "Folder name:");
        if (name is null)
        {
            return;
        }
        try
        {
            var path = GetChildPath(name);
            if (Directory.Exists(path) || File.Exists(path))
            {
                throw new IOException($"An item named '{name}' already exists.");
            }
            Directory.CreateDirectory(path);
            RefreshItems();
        }
        catch (Exception error)
        {
            ShowError(error, "Could not create folder");
        }
    }

    private void CreateSourceFile(string extension)
    {
        var name = PromptForName($"New {extension[1..].ToUpperInvariant()} File", $"File name ({extension} is added automatically):");
        if (name is null)
        {
            return;
        }
        if (Path.HasExtension(name))
        {
            name = Path.GetFileNameWithoutExtension(name);
        }
        try
        {
            var path = GetChildPath(name + extension);
            using (new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
            RefreshItems();
            OpenDocument(path);
        }
        catch (Exception error)
        {
            ShowError(error, "Could not create file");
        }
    }

    private string GetChildPath(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".."
            || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || name.Contains(Path.DirectorySeparatorChar)
            || name.Contains(Path.AltDirectorySeparatorChar))
        {
            throw new ArgumentException("Enter a valid name without folder separators.");
        }
        return Path.Combine(_currentDirectory, name);
    }

    private void RenameSelected()
    {
        if (_items.SelectedItems.Count == 0 || _items.SelectedItems[0].Tag is not string oldPath)
        {
            return;
        }
        if (_currentFile is not null && string.Equals(_currentFile, oldPath, StringComparison.OrdinalIgnoreCase)
            && !ConfirmDiscardChanges())
        {
            return;
        }

        var currentName = Path.GetFileName(oldPath);
        var newName = PromptForName("Rename", "New name:", currentName);
        if (newName is null || string.Equals(newName, currentName, StringComparison.Ordinal))
        {
            return;
        }
        try
        {
            var newPath = GetChildPath(newName);
            if (Directory.Exists(oldPath))
            {
                Directory.Move(oldPath, newPath);
            }
            else
            {
                File.Move(oldPath, newPath);
            }
            if (_currentFile is not null && string.Equals(_currentFile, oldPath, StringComparison.OrdinalIgnoreCase))
            {
                CloseDocument();
            }
            RefreshItems();
        }
        catch (Exception error)
        {
            ShowError(error, "Could not rename item");
        }
    }

    private void DeleteSelected()
    {
        if (_items.SelectedItems.Count == 0 || _items.SelectedItems[0].Tag is not string path)
        {
            return;
        }

        var isDirectory = Directory.Exists(path);
        var message = isDirectory
            ? $"Permanently delete the folder and everything inside it?\n\n{path}"
            : $"Permanently delete this file?\n\n{path}";
        if (MessageBox.Show(this, message, "Confirm delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
            != DialogResult.Yes)
        {
            return;
        }
        if (_currentFile is not null && string.Equals(_currentFile, path, StringComparison.OrdinalIgnoreCase))
        {
            CloseDocument();
        }
        try
        {
            if (isDirectory)
            {
                Directory.Delete(path, recursive: true);
            }
            else
            {
                File.Delete(path);
            }
            RefreshItems();
        }
        catch (Exception error)
        {
            ShowError(error, "Could not delete item");
        }
    }

    private static string? PromptForName(string title, string prompt, string initialValue = "")
    {
        using var dialog = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            ClientSize = new Size(420, 132),
            BackColor = Color.FromArgb(32, 39, 51),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9)
        };
        var label = new Label
        {
            Text = prompt,
            Location = new Point(14, 14),
            AutoSize = true
        };
        var input = new TextBox
        {
            Text = initialValue,
            Location = new Point(14, 42),
            Width = 390,
            BackColor = Color.FromArgb(18, 22, 29),
            ForeColor = Color.White
        };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(240, 86), Width = 78 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(326, 86), Width = 78 };
        dialog.Controls.AddRange([label, input, ok, cancel]);
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        input.SelectAll();
        return dialog.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(input.Text)
            ? input.Text.Trim()
            : null;
    }

    private void UpdateSelectionStatus()
    {
        if (_items.SelectedItems.Count == 0 || _items.SelectedItems[0].Tag is not string path)
        {
            return;
        }
        _statusLabel.Text = path;
    }

    private void HandleListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Delete)
        {
            DeleteSelected();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.F2)
        {
            RenameSelected();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Enter)
        {
            OpenSelectedItem();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Back)
        {
            NavigateTo(Directory.GetParent(_currentDirectory)?.FullName);
            e.Handled = true;
        }
    }

    private void HandleFormKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.S)
        {
            SaveCurrentFile();
            e.Handled = true;
        }
        else if (e.Alt && e.KeyCode == Keys.Up)
        {
            NavigateTo(Directory.GetParent(_currentDirectory)?.FullName);
            e.Handled = true;
        }
    }

    private void HandleFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!ConfirmDiscardChanges())
        {
            e.Cancel = true;
        }
    }

    private void HandleDragEnter(object? sender, DragEventArgs e)
    {
        e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private void HandleDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } paths)
        {
            var path = paths[0];
            if (File.Exists(path) && IsEditableFile(path))
            {
                OpenDocument(path);
            }
            else if (Directory.Exists(path))
            {
                NavigateTo(path);
            }
        }
    }

    private void RegisterFileType()
    {
        try
        {
            FileAssociation.Register();
            MessageBox.Show(
                this,
                "FilePort is registered as an app that can open .prism files for your Windows account.\n\n"
                + "Choose FilePort in Settings > Apps > Default apps if Windows does not change the default automatically.",
                "File opening setup complete",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception error)
        {
            ShowError(error, "File opening setup failed");
        }
    }

    private void ShowError(Exception error, string title)
    {
        MessageBox.Show(this, error.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
