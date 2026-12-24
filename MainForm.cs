using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class MainForm : Form
{
    readonly FontListBox fontList = new FontListBox();
    readonly List<FontEntry> entries = new List<FontEntry>();
    readonly HashSet<string> addedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly DropZone dropZone;
    readonly Card listCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(10, 8, 10, 10) };
    readonly TableLayoutPanel content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
    readonly FontPreview preview = new FontPreview { Dock = DockStyle.Fill };
    readonly Label previewInfo = new Label();
    readonly Label listStatus = new Label();
    readonly TextBox sample = new TextBox();
    readonly RoundButton languageButton = new RoundButton(ButtonKind.Quiet);
    readonly RoundCheckBox allUsers = new RoundCheckBox();
    readonly RoundButton addFiles = new RoundButton(ButtonKind.Normal);
    readonly RoundButton addFolder = new RoundButton(ButtonKind.Normal);
    readonly RoundButton clear = new RoundButton(ButtonKind.Quiet);
    readonly RoundButton selectAll = new RoundButton(ButtonKind.Quiet);
    readonly RoundButton selectNone = new RoundButton(ButtonKind.Quiet);
    readonly RoundButton install = new RoundButton(ButtonKind.Primary);
    readonly FlowLayoutPanel addButtons = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
    readonly TableLayoutPanel footer = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 62, ColumnCount = 4, RowCount = 1, Padding = new Padding(16, 6, 16, 14) };
    UiLanguage language;
    bool handedOffToElevated;
    bool loading;
    readonly Queue<string> pendingSources = new Queue<string>();
    readonly List<ArchiveProblem> loadProblems = new List<ArchiveProblem>();
    readonly List<string> loadEmpty = new List<string>();

    public MainForm(UiLanguage initialLanguage)
    {
        language = initialLanguage;
        SuspendLayout();
        Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 9.75F);
        BackColor = Theme.Ground;
        ForeColor = Theme.Ink;
        DoubleBuffered = true;
        dropZone = new DropZone(Font) { Dock = DockStyle.Fill };
        Text = Texts.Get("Title", language);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        ClientSize = new Size(920, 580);
        MinimumSize = new Size(760, 480);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;
        DragEnter += OnDragEnter;
        DragDrop += OnDragDrop;
        DragLeave += delegate { SetHot(false); };
        BuildLayout();
        ApplyLanguage();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ResumeLayout(false);
        PerformLayout();
        FormClosed += delegate
        {
            preview.ShowMessage("");
            if (!handedOffToElevated) FontDiscovery.DeleteSessionFolder(FontDiscovery.SessionTemp);
        };
    }

    void BuildLayout()
    {
        Panel header = new Panel { Dock = DockStyle.Top, Height = 62 };
        header.Paint += PaintLogotype;
        languageButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        languageButton.Click += delegate
        {
            language = language == UiLanguage.Japanese ? UiLanguage.English : UiLanguage.Japanese;
            ApplyLanguage();
        };
        header.Controls.Add(languageButton);
        header.Layout += delegate { languageButton.Location = new Point(header.Width - languageButton.Width - Theme.Px(14), (header.Height - languageButton.Height) / 2); };

        // Left: the fonts.
        fontList.Dock = DockStyle.Fill;
        fontList.AllowDrop = true;
        fontList.DragEnter += OnDragEnter;
        fontList.DragDrop += OnDragDrop;
        fontList.DragLeave += delegate { SetHot(false); };
        fontList.SelectedIndexChanged += delegate { UpdatePreview(); };
        fontList.ItemCheck += delegate { if (IsHandleCreated) BeginInvoke((Action)UpdateSelectionStatus); };
        selectAll.Click += delegate { SetAllChecked(true); };
        selectNone.Click += delegate { SetAllChecked(false); };
        listStatus.Dock = DockStyle.Fill;
        listStatus.TextAlign = ContentAlignment.MiddleLeft;
        listStatus.AutoEllipsis = true;
        listStatus.ForeColor = Theme.Muted;
        TableLayoutPanel listHeader = new TableLayoutPanel { Dock = DockStyle.Top, Height = 36, ColumnCount = 3, RowCount = 1, Padding = new Padding(4, 0, 0, 0) };
        listHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        listHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        listHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        listHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        listHeader.Controls.Add(listStatus, 0, 0);
        listHeader.Controls.Add(selectAll, 1, 0);
        listHeader.Controls.Add(selectNone, 2, 0);
        listCard.Controls.Add(fontList);
        listCard.Controls.Add(listHeader);

        // Right: what the selected font looks like.
        sample.Dock = DockStyle.Top;
        sample.BorderStyle = BorderStyle.None;
        sample.BackColor = Theme.Surface;
        sample.ForeColor = Theme.Ink;
        sample.TextChanged += delegate { preview.Text = sample.Text; };
        Panel sampleBox = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(8, 8, 8, 0) };
        sampleBox.Paint += PaintSampleLine;
        sample.GotFocus += delegate { sampleBox.Invalidate(); };
        sample.LostFocus += delegate { sampleBox.Invalidate(); };
        sampleBox.Controls.Add(sample);
        previewInfo.Dock = DockStyle.Bottom;
        previewInfo.Height = 30;
        previewInfo.TextAlign = ContentAlignment.MiddleLeft;
        previewInfo.Padding = new Padding(5, 0, 5, 0);
        previewInfo.AutoEllipsis = true;
        previewInfo.UseMnemonic = false;
        previewInfo.ForeColor = Theme.Muted;
        Card previewCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 8) };
        previewCard.Controls.Add(preview);
        previewCard.Controls.Add(previewInfo);
        previewCard.Controls.Add(sampleBox);
        listCard.Margin = new Padding(0, 0, 5, 0);
        previewCard.Margin = new Padding(5, 0, 0, 0);
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Controls.Add(listCard, 0, 0);
        content.Controls.Add(previewCard, 1, 0);

        addFiles.Click += delegate { SelectFiles(); };
        addFolder.Click += delegate { SelectFolder(); };
        clear.Click += delegate { ClearList(); };
        install.Click += delegate { StartInstall(); };
        addButtons.Controls.Add(addFiles);
        addButtons.Controls.Add(addFolder);
        addButtons.Anchor = AnchorStyles.Left;
        addButtons.Margin = new Padding(0);
        allUsers.Anchor = AnchorStyles.Right;
        allUsers.Margin = new Padding(0, 0, 14, 0);
        install.Anchor = AnchorStyles.Right;
        install.Margin = new Padding(0);
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        footer.Controls.Add(clear, 1, 0);
        footer.Controls.Add(allUsers, 2, 0);
        footer.Controls.Add(install, 3, 0);

        dropZone.Layout += delegate
        {
            if (addButtons.Parent == dropZone)
                addButtons.Location = new Point((dropZone.Width - addButtons.Width + Theme.Px(8)) / 2, dropZone.ContentBottom);
        };
        Panel body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 0, 16, 6) };
        body.Controls.Add(dropZone);
        body.Controls.Add(content);
        Controls.Add(body);
        Controls.Add(header);
        Controls.Add(footer);
        UpdateView();
    }

    // An empty list shows the drop zone; otherwise the list, the preview and the install button.
    void UpdateView()
    {
        bool empty = entries.Count == 0;
        Control home = empty ? (Control)dropZone : footer;
        if (addButtons.Parent != home)
        {
            if (empty) dropZone.Controls.Add(addButtons);
            else footer.Controls.Add(addButtons, 0, 0);
        }
        dropZone.Visible = empty;
        content.Visible = !empty;
        clear.Visible = allUsers.Visible = install.Visible = !empty;
        footer.Visible = !empty;
        dropZone.PerformLayout();
    }

    void PaintLogotype(object sender, PaintEventArgs e)
    {
        Control header = (Control)sender;
        if (Theme.Logotype == null)
        {
            using (Font font = new Font(Font.FontFamily, 16F, FontStyle.Bold))
                TextRenderer.DrawText(e.Graphics, "FontDrop", font, new Rectangle(Theme.Px(18), 0, header.Width / 2, header.Height), Theme.Ink, TextFormatFlags.VerticalCenter);
            return;
        }
        int height = Theme.Px(34), width = height * Theme.Logotype.Width / Theme.Logotype.Height;
        e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        e.Graphics.DrawImage(Theme.Logotype, new Rectangle(Theme.Px(20), (header.Height - height) / 2 + Theme.Px(3), width, height));
    }

    void PaintSampleLine(object sender, PaintEventArgs e)
    {
        Control box = (Control)sender;
        RectangleF line = new RectangleF(Theme.Px(8), box.Height - Theme.Px(2), box.Width - Theme.Px(16), Theme.Px(sample.Focused ? 2 : 1));
        if (sample.Focused) using (Brush ink = Theme.InkBrush(line, 0F)) e.Graphics.FillRectangle(ink, line);
        else using (Brush gray = new SolidBrush(Theme.Line)) e.Graphics.FillRectangle(gray, line);
    }

    void SetHot(bool hot)
    {
        dropZone.Hot = hot;
        listCard.Hot = hot;
    }

    void ApplyLanguage()
    {
        Text = Texts.Get("Title", language);
        UpdateDropText();
        addFiles.Text = Texts.Get("Files", language);
        addFolder.Text = Texts.Get("Folder", language);
        clear.Text = Texts.Get("Clear", language);
        selectAll.Text = Texts.Get("SelectAll", language);
        selectNone.Text = Texts.Get("SelectNone", language);
        install.Text = Texts.Get("Install", language);
        allUsers.Text = Texts.Get("AllUsers", language);
        languageButton.Text = language == UiLanguage.Japanese ? "English" : "日本語";
        fontList.AccessibleName = Texts.Get("FontList", language);
        sample.AccessibleName = Texts.Get("SampleText", language);
        if (String.IsNullOrEmpty(sample.Text) || sample.Text == Texts.Get("Sample", language == UiLanguage.Japanese ? UiLanguage.English : UiLanguage.Japanese))
            sample.Text = Texts.Get("Sample", language);
        UpdatePreview();
        UpdateSelectionStatus();
    }

    void UpdateDropText()
    {
        dropZone.SetText(Texts.Get("DropHint", language), Texts.Get("DropHint2", language));
    }

    void SelectFiles()
    {
        using (OpenFileDialog dialog = new OpenFileDialog { Multiselect = true, Filter = Texts.Get("FontFilter", language) })
            if (dialog.ShowDialog(this) == DialogResult.OK) AddSources(dialog.FileNames);
    }

    void SelectFolder()
    {
        using (FolderBrowserDialog dialog = new FolderBrowserDialog { Description = Texts.Get("SelectFolder", language) })
            if (dialog.ShowDialog(this) == DialogResult.OK) AddSources(new[] { dialog.SelectedPath });
    }

    void OnDragEnter(object sender, DragEventArgs e)
    {
        e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        SetHot(e.Effect != DragDropEffects.None);
    }

    void OnDragDrop(object sender, DragEventArgs e)
    {
        SetHot(false);
        AddSources((string[])e.Data.GetData(DataFormats.FileDrop));
    }

    // Sources are read one at a time on a worker thread so that large archives do not freeze the window.
    // Anything added while a read is running waits in this queue.
    void AddSources(IEnumerable<string> paths)
    {
        foreach (string path in paths)
        {
            if (!File.Exists(path) && !Directory.Exists(path)) continue;
            string source = Path.GetFullPath(path);
            if (addedSources.Add(source)) pendingSources.Enqueue(source);
        }
        if (!loading) ReadNextSource();
    }

    void ReadNextSource()
    {
        if (pendingSources.Count == 0)
        {
            FinishLoading();
            return;
        }
        if (!loading)
        {
            loading = true;
            SetBusy(true);
        }
        string source = pendingSources.Dequeue();
        string status = String.Format(Texts.Get("Loading", language), Path.GetFileName(source.TrimEnd(Path.DirectorySeparatorChar)));
        listStatus.Text = status;
        dropZone.SetText(status, "");
        Task.Factory.StartNew(() => FontDiscovery.Inspect(source)).ContinueWith(task =>
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (task.IsFaulted) OnSourceFailed(source, task.Exception.GetBaseException());
                    else OnSourceRead(source, task.Result);
                    ReadNextSource();
                });
            }
            catch (InvalidOperationException) { }
        });
    }

    void OnSourceRead(string source, DiscoveryResult found)
    {
        fontList.BeginUpdate();
        foreach (FontEntry entry in found.Fonts)
        {
            if (entries.Any(item => item.SourcePath.Equals(entry.SourcePath, StringComparison.OrdinalIgnoreCase)
                || item.DisplayName.Equals(entry.DisplayName, StringComparison.OrdinalIgnoreCase))) continue;
            entries.Add(entry);
            fontList.Items.Add(entry, true);
        }
        fontList.EndUpdate();
        UpdateView();
        if (fontList.SelectedIndex < 0 && entries.Count > 0) fontList.SelectedIndex = 0;
        // Let the same source be added again; fonts already listed are not repeated.
        if (found.Problems.Count > 0) addedSources.Remove(source);
        loadProblems.AddRange(found.Problems);
        if (found.Fonts.Count == 0 && found.Problems.Count == 0) loadEmpty.Add(Path.GetFileName(source));
    }

    void OnSourceFailed(string source, Exception error)
    {
        addedSources.Remove(source);
        loadProblems.Add(new ArchiveProblem(Path.GetFileName(source), "ArchiveFailed", error.Message));
    }

    void FinishLoading()
    {
        loading = false;
        SetBusy(false);
        UpdateDropText();
        UpdateSelectionStatus();
        List<string> empty = new List<string>(loadEmpty);
        List<ArchiveProblem> problems = new List<ArchiveProblem>(loadProblems);
        loadEmpty.Clear();
        loadProblems.Clear();
        if (empty.Count > 0) MessageBox.Show(this, Texts.Get("NoFonts", language) + String.Join(", ", empty), Texts.Get("Title", language));
        if (problems.Count > 0) ShowArchiveProblems(problems);
    }

    void ShowArchiveProblems(List<ArchiveProblem> problems)
    {
        const int shown = 5;
        StringBuilder text = new StringBuilder(Texts.Get("ArchiveProblems", language));
        foreach (ArchiveProblem problem in problems.Take(shown))
        {
            text.Append("\r\n\r\n").Append(problem.DisplayName).Append("\r\n").Append(Texts.Get(problem.Reason, language));
            if (!String.IsNullOrEmpty(problem.Detail)) text.Append("\r\n(").Append(problem.Detail).Append(")");
        }
        if (problems.Count > shown) text.Append("\r\n\r\n").Append(String.Format(Texts.Get("AndMore", language), problems.Count - shown));
        MessageBox.Show(this, text.ToString(), Texts.Get("Title", language), MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    void ClearList()
    {
        entries.Clear();
        addedSources.Clear();
        fontList.Items.Clear();
        UpdatePreview();
        UpdateView();
        UpdateSelectionStatus();
        FontDiscovery.DeleteSessionFolder(FontDiscovery.SessionTemp);
    }

    void SetAllChecked(bool value)
    {
        for (int i = 0; i < fontList.Items.Count; i++) fontList.SetItemChecked(i, value);
        UpdateSelectionStatus();
    }

    void UpdateSelectionStatus()
    {
        if (loading) return;
        listStatus.Text = String.Format(Texts.Get("Count", language), entries.Count, fontList.CheckedItems.Count);
    }

    void UpdatePreview()
    {
        int index = fontList.SelectedIndex;
        previewInfo.Text = "";
        if (index < 0 || index >= entries.Count)
        {
            preview.ShowMessage(Texts.Get("PreviewPlaceholder", language));
            return;
        }
        previewInfo.Text = entries[index].DisplayName;
        try { preview.ShowFont(entries[index].SourcePath); }
        catch (Exception ex) { preview.ShowMessage(Texts.Get("PreviewError", language) + ex.Message); }
    }

    void StartInstall()
    {
        string[] selected = entries.Where((entry, index) => fontList.GetItemChecked(index)).Select(entry => entry.SourcePath).ToArray();
        if (selected.Length == 0) { MessageBox.Show(this, Texts.Get("NoSelection", language), Texts.Get("Title", language)); return; }
        if (allUsers.Checked) { StartElevated(selected); return; }
        SetBusy(true);
        Task.Factory.StartNew<InstallResult>(delegate { return FontInstaller.Install(selected, false); }).ContinueWith(task =>
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    SetBusy(false);
                    if (task.IsFaulted) ShowError(task.Exception.GetBaseException().Message);
                    else ShowResult(task.Result, false);
                });
            }
            catch (InvalidOperationException) { }
        });
    }

    void StartElevated(string[] selected)
    {
        string manifest = Path.Combine(Path.GetTempPath(), "FontDrop-" + Guid.NewGuid().ToString("N") + ".txt");
        try
        {
            File.WriteAllLines(manifest, selected, Encoding.UTF8);
            System.Diagnostics.ProcessStartInfo info = new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath, "--elevated \"" + manifest + "\" " + Texts.Code(language) + " \"" + FontDiscovery.SessionTemp + "\"") { Verb = "runas", UseShellExecute = true };
            System.Diagnostics.Process.Start(info);
            handedOffToElevated = true;
            Close();
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            TryDelete(manifest);
            if (ex.NativeErrorCode == 1223) MessageBox.Show(this, Texts.Get("AdminCancelled", language), Texts.Get("Title", language));
            else ShowError(ex.Message);
        }
    }

    void SetBusy(bool busy)
    {
        addFiles.Enabled = !busy;
        addFolder.Enabled = !busy;
        clear.Enabled = !busy;
        selectAll.Enabled = !busy;
        selectNone.Enabled = !busy;
        install.Enabled = !busy;
        allUsers.Enabled = !busy;
        languageButton.Enabled = !busy;
        Cursor = busy && loading ? Cursors.AppStarting : Cursors.Default;
    }

    void ShowResult(InstallResult result, bool allUsersScope)
    {
        MessageBox.Show(this, result.ToMessage(language, allUsersScope), Texts.Get("Title", language), MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    void ShowError(string message)
    {
        MessageBox.Show(this, message, Texts.Get("Title", language), MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }
}
