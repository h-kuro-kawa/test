using System;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace NotepadClone
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            MainForm form = new MainForm();
            if (args.Length > 0 && File.Exists(args[0]))
            {
                form.LoadOnStartup(args[0]);
            }
            Application.Run(form);
        }
    }

    public class MainForm : Form
    {
        private TextBox textBox;
        private MenuStrip menuStrip;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblLineCol;
        private ToolStripStatusLabel lblZoom;
        private ToolStripStatusLabel lblLineEnding;
        private ToolStripStatusLabel lblEncoding;

        private string currentFilePath = null;
        private Encoding currentEncoding = new UTF8Encoding(false);
        private bool isDirty = false;

        private float baseFontSize = 11f;
        private int zoomPercent = 100;

        private string lastFindText = "";
        private bool lastMatchCase = false;
        private bool lastSearchUp = false;

        private ToolStripMenuItem wordWrapMenuItem;
        private ToolStripMenuItem statusBarMenuItem;
        private ToolStripMenuItem goToMenuItem;
        private FindReplaceForm currentFindForm;

        public MainForm()
        {
            InitializeComponents();
        }

        private void InitializeComponents()
        {
            this.Text = "無題 - メモ帳";
            this.Width = 900;
            this.Height = 650;
            this.StartPosition = FormStartPosition.CenterScreen;

            textBox = new TextBox();
            textBox.Multiline = true;
            textBox.Dock = DockStyle.Fill;
            textBox.ScrollBars = ScrollBars.Vertical;
            textBox.WordWrap = true;
            textBox.AcceptsTab = true;
            textBox.Font = new Font("Consolas", baseFontSize);
            textBox.HideSelection = false;
            textBox.AllowDrop = true;
            textBox.TextChanged += TextBox_TextChanged;
            textBox.KeyUp += TextBox_KeyUp;
            textBox.MouseUp += TextBox_MouseUp;
            textBox.DragEnter += TextBox_DragEnter;
            textBox.DragDrop += TextBox_DragDrop;

            BuildMenu();
            BuildStatusStrip();

            this.Controls.Add(textBox);
            this.Controls.Add(menuStrip);
            this.Controls.Add(statusStrip);
            this.MainMenuStrip = menuStrip;

            goToMenuItem.Enabled = !textBox.WordWrap;

            this.FormClosing += MainForm_FormClosing;
            UpdateStatusBar();
        }

        // ---------- Menu construction ----------

        private void BuildMenu()
        {
            menuStrip = new MenuStrip();
            menuStrip.Dock = DockStyle.Top;

            ToolStripMenuItem fileMenu = new ToolStripMenuItem("ファイル(&F)");
            ToolStripMenuItem newItem = new ToolStripMenuItem("新規作成(&N)");
            newItem.ShortcutKeys = Keys.Control | Keys.N;
            newItem.Click += delegate { NewFile(); };

            ToolStripMenuItem openItem = new ToolStripMenuItem("開く(&O)...");
            openItem.ShortcutKeys = Keys.Control | Keys.O;
            openItem.Click += delegate { OpenFileAction(); };

            ToolStripMenuItem saveItem = new ToolStripMenuItem("上書き保存(&S)");
            saveItem.ShortcutKeys = Keys.Control | Keys.S;
            saveItem.Click += delegate { SaveFile(); };

            ToolStripMenuItem saveAsItem = new ToolStripMenuItem("名前を付けて保存(&A)...");
            saveAsItem.ShortcutKeys = Keys.Control | Keys.Shift | Keys.S;
            saveAsItem.Click += delegate { DoSaveAs(); };

            ToolStripMenuItem printItem = new ToolStripMenuItem("印刷(&P)...");
            printItem.ShortcutKeys = Keys.Control | Keys.P;
            printItem.Click += delegate { PrintDocumentNow(); };

            ToolStripMenuItem exitItem = new ToolStripMenuItem("終了(&X)");
            exitItem.Click += delegate { this.Close(); };

            fileMenu.DropDownItems.Add(newItem);
            fileMenu.DropDownItems.Add(openItem);
            fileMenu.DropDownItems.Add(saveItem);
            fileMenu.DropDownItems.Add(saveAsItem);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(printItem);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(exitItem);

            ToolStripMenuItem editMenu = new ToolStripMenuItem("編集(&E)");
            ToolStripMenuItem undoItem = new ToolStripMenuItem("元に戻す(&U)");
            undoItem.ShortcutKeys = Keys.Control | Keys.Z;
            undoItem.Click += delegate { if (textBox.CanUndo) textBox.Undo(); };

            ToolStripMenuItem cutItem = new ToolStripMenuItem("切り取り(&T)");
            cutItem.ShortcutKeys = Keys.Control | Keys.X;
            cutItem.Click += delegate { textBox.Cut(); };

            ToolStripMenuItem copyItem = new ToolStripMenuItem("コピー(&C)");
            copyItem.ShortcutKeys = Keys.Control | Keys.C;
            copyItem.Click += delegate { textBox.Copy(); };

            ToolStripMenuItem pasteItem = new ToolStripMenuItem("貼り付け(&P)");
            pasteItem.ShortcutKeys = Keys.Control | Keys.V;
            pasteItem.Click += delegate { textBox.Paste(); };

            ToolStripMenuItem deleteItem = new ToolStripMenuItem("削除(&L)");
            deleteItem.ShortcutKeys = Keys.Delete;
            deleteItem.Click += delegate { textBox.SelectedText = ""; };

            ToolStripMenuItem findItem = new ToolStripMenuItem("検索(&F)...");
            findItem.ShortcutKeys = Keys.Control | Keys.F;
            findItem.Click += delegate { ShowFind(false); };

            ToolStripMenuItem findNextItem = new ToolStripMenuItem("次を検索(&N)");
            findNextItem.ShortcutKeys = Keys.F3;
            findNextItem.Click += delegate
            {
                if (!string.IsNullOrEmpty(lastFindText)) FindNext(lastFindText, lastMatchCase, lastSearchUp);
                else ShowFind(false);
            };

            ToolStripMenuItem replaceItem = new ToolStripMenuItem("置換(&R)...");
            replaceItem.ShortcutKeys = Keys.Control | Keys.H;
            replaceItem.Click += delegate { ShowFind(true); };

            goToMenuItem = new ToolStripMenuItem("行へ移動(&G)...");
            goToMenuItem.ShortcutKeys = Keys.Control | Keys.G;
            goToMenuItem.Click += delegate { ShowGoTo(); };

            ToolStripMenuItem selectAllItem = new ToolStripMenuItem("すべて選択(&A)");
            selectAllItem.ShortcutKeys = Keys.Control | Keys.A;
            selectAllItem.Click += delegate { textBox.SelectAll(); };

            ToolStripMenuItem timeDateItem = new ToolStripMenuItem("時刻/日付(&D)");
            timeDateItem.ShortcutKeys = Keys.F5;
            timeDateItem.Click += delegate { InsertDateTime(); };

            editMenu.DropDownItems.Add(undoItem);
            editMenu.DropDownItems.Add(new ToolStripSeparator());
            editMenu.DropDownItems.Add(cutItem);
            editMenu.DropDownItems.Add(copyItem);
            editMenu.DropDownItems.Add(pasteItem);
            editMenu.DropDownItems.Add(deleteItem);
            editMenu.DropDownItems.Add(new ToolStripSeparator());
            editMenu.DropDownItems.Add(findItem);
            editMenu.DropDownItems.Add(findNextItem);
            editMenu.DropDownItems.Add(replaceItem);
            editMenu.DropDownItems.Add(goToMenuItem);
            editMenu.DropDownItems.Add(new ToolStripSeparator());
            editMenu.DropDownItems.Add(selectAllItem);
            editMenu.DropDownItems.Add(timeDateItem);

            editMenu.DropDownOpening += delegate
            {
                undoItem.Enabled = textBox.CanUndo;
                bool hasSel = textBox.SelectionLength > 0;
                cutItem.Enabled = hasSel;
                copyItem.Enabled = hasSel;
                deleteItem.Enabled = hasSel;
                pasteItem.Enabled = Clipboard.ContainsText();
            };

            ToolStripMenuItem formatMenu = new ToolStripMenuItem("書式(&O)");
            wordWrapMenuItem = new ToolStripMenuItem("右端で折り返す(&W)");
            wordWrapMenuItem.Checked = true;
            wordWrapMenuItem.Click += delegate { ToggleWordWrap(); };

            ToolStripMenuItem fontItem = new ToolStripMenuItem("フォント(&F)...");
            fontItem.Click += delegate { ShowFontDialog(); };

            formatMenu.DropDownItems.Add(wordWrapMenuItem);
            formatMenu.DropDownItems.Add(fontItem);

            ToolStripMenuItem viewMenu = new ToolStripMenuItem("表示(&V)");
            ToolStripMenuItem zoomMenu = new ToolStripMenuItem("拡大/縮小(&Z)");

            ToolStripMenuItem zoomInItem = new ToolStripMenuItem("拡大(&I)");
            zoomInItem.ShortcutKeys = Keys.Control | Keys.Oemplus;
            zoomInItem.Click += delegate { ApplyZoom(zoomPercent + 10); };

            ToolStripMenuItem zoomOutItem = new ToolStripMenuItem("縮小(&O)");
            zoomOutItem.ShortcutKeys = Keys.Control | Keys.OemMinus;
            zoomOutItem.Click += delegate { ApplyZoom(zoomPercent - 10); };

            ToolStripMenuItem zoomResetItem = new ToolStripMenuItem("既定のズーム(&D)");
            zoomResetItem.ShortcutKeys = Keys.Control | Keys.D0;
            zoomResetItem.Click += delegate { ApplyZoom(100); };

            zoomMenu.DropDownItems.Add(zoomInItem);
            zoomMenu.DropDownItems.Add(zoomOutItem);
            zoomMenu.DropDownItems.Add(zoomResetItem);

            statusBarMenuItem = new ToolStripMenuItem("ステータスバー(&S)");
            statusBarMenuItem.Checked = true;
            statusBarMenuItem.Click += delegate { ToggleStatusBar(); };

            viewMenu.DropDownItems.Add(zoomMenu);
            viewMenu.DropDownItems.Add(statusBarMenuItem);

            ToolStripMenuItem helpMenu = new ToolStripMenuItem("ヘルプ(&H)");
            ToolStripMenuItem aboutItem = new ToolStripMenuItem("メモ帳について(&A)");
            aboutItem.Click += delegate { ShowAbout(); };
            helpMenu.DropDownItems.Add(aboutItem);

            menuStrip.Items.Add(fileMenu);
            menuStrip.Items.Add(editMenu);
            menuStrip.Items.Add(formatMenu);
            menuStrip.Items.Add(viewMenu);
            menuStrip.Items.Add(helpMenu);
        }

        private void BuildStatusStrip()
        {
            statusStrip = new StatusStrip();
            statusStrip.Dock = DockStyle.Bottom;

            lblLineCol = new ToolStripStatusLabel();
            lblLineCol.Text = "行 1、列 1";
            lblLineCol.Spring = true;
            lblLineCol.TextAlign = ContentAlignment.MiddleLeft;

            lblZoom = new ToolStripStatusLabel();
            lblZoom.Text = "100%";
            lblZoom.BorderSides = ToolStripStatusLabelBorderSides.Left;
            lblZoom.AutoSize = true;

            lblLineEnding = new ToolStripStatusLabel();
            lblLineEnding.Text = "Windows (CRLF)";
            lblLineEnding.BorderSides = ToolStripStatusLabelBorderSides.Left;
            lblLineEnding.AutoSize = true;

            lblEncoding = new ToolStripStatusLabel();
            lblEncoding.Text = "UTF-8";
            lblEncoding.BorderSides = ToolStripStatusLabelBorderSides.Left;
            lblEncoding.AutoSize = true;

            statusStrip.Items.Add(lblLineCol);
            statusStrip.Items.Add(lblZoom);
            statusStrip.Items.Add(lblLineEnding);
            statusStrip.Items.Add(lblEncoding);
        }

        // ---------- File operations ----------

        public void LoadOnStartup(string path)
        {
            OpenFile(path);
        }

        private void NewFile()
        {
            if (!ConfirmSaveIfDirty()) return;
            textBox.Clear();
            currentFilePath = null;
            currentEncoding = new UTF8Encoding(false);
            isDirty = false;
            UpdateTitle();
            UpdateStatusBar();
        }

        private void OpenFileAction()
        {
            if (!ConfirmSaveIfDirty()) return;
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "テキスト ドキュメント (*.txt)|*.txt|すべてのファイル (*.*)|*.*";
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                OpenFile(dlg.FileName);
            }
        }

        private void OpenFile(string path)
        {
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                Encoding enc;
                int bomLength = 0;
                if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                {
                    enc = new UTF8Encoding(true);
                    bomLength = 3;
                }
                else if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                {
                    enc = Encoding.Unicode;
                    bomLength = 2;
                }
                else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                {
                    enc = Encoding.BigEndianUnicode;
                    bomLength = 2;
                }
                else
                {
                    enc = Encoding.Default;
                    bomLength = 0;
                }
                string text = enc.GetString(bytes, bomLength, bytes.Length - bomLength);
                textBox.Text = text;
                currentFilePath = path;
                currentEncoding = enc;
                isDirty = false;
                UpdateTitle();
                UpdateStatusBar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "ファイルを開けませんでした。\n" + ex.Message, "メモ帳", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveFile()
        {
            if (currentFilePath == null) DoSaveAs();
            else SaveToPath(currentFilePath);
        }

        private bool DoSaveAs()
        {
            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "テキスト ドキュメント (*.txt)|*.txt|すべてのファイル (*.*)|*.*";
            dlg.FileName = currentFilePath == null ? "無題.txt" : Path.GetFileName(currentFilePath);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                return SaveToPath(dlg.FileName);
            }
            return false;
        }

        private bool SaveToPath(string path)
        {
            try
            {
                File.WriteAllText(path, textBox.Text, currentEncoding);
                currentFilePath = path;
                isDirty = false;
                UpdateTitle();
                UpdateStatusBar();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "ファイルを保存できませんでした。\n" + ex.Message, "メモ帳", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private bool ConfirmSaveIfDirty()
        {
            if (!isDirty) return true;
            string name = currentFilePath == null ? "無題" : Path.GetFileName(currentFilePath);
            DialogResult res = MessageBox.Show(this, name + " への変更を保存しますか?", "メモ帳", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
            if (res == DialogResult.Yes)
            {
                if (currentFilePath == null) return DoSaveAs();
                return SaveToPath(currentFilePath);
            }
            if (res == DialogResult.No) return true;
            return false;
        }

        private void UpdateTitle()
        {
            string name = currentFilePath == null ? "無題" : Path.GetFileName(currentFilePath);
            this.Text = name + " - メモ帳";
        }

        // ---------- Edit helpers used by dialogs ----------

        public bool FindNext(string text, bool matchCase, bool searchUp)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string haystack = textBox.Text;
            StringComparison comp = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            int idx;
            if (!searchUp)
            {
                int start = textBox.SelectionStart + textBox.SelectionLength;
                if (start > haystack.Length) start = haystack.Length;
                idx = haystack.IndexOf(text, start, comp);
            }
            else
            {
                int searchEnd = textBox.SelectionStart;
                if (searchEnd <= 0) idx = -1;
                else idx = haystack.Substring(0, searchEnd).LastIndexOf(text, comp);
            }
            if (idx < 0)
            {
                MessageBox.Show(this, "'" + text + "' が見つかりません。", "メモ帳", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            textBox.Select(idx, text.Length);
            textBox.ScrollToCaret();
            lastFindText = text;
            lastMatchCase = matchCase;
            lastSearchUp = searchUp;
            UpdateStatusBar();
            return true;
        }

        public void ReplaceCurrent(string find, string replace, bool matchCase)
        {
            if (string.IsNullOrEmpty(find)) return;
            string sel = textBox.SelectedText;
            bool matches = matchCase ? sel == find : string.Equals(sel, find, StringComparison.OrdinalIgnoreCase);
            if (textBox.SelectionLength > 0 && matches)
            {
                textBox.SelectedText = replace;
            }
            FindNext(find, matchCase, false);
        }

        public int ReplaceAll(string find, string replace, bool matchCase)
        {
            if (string.IsNullOrEmpty(find)) return 0;
            string text = textBox.Text;
            StringComparison comp = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            StringBuilder sb = new StringBuilder();
            int count = 0;
            int pos = 0;
            while (true)
            {
                int idx = text.IndexOf(find, pos, comp);
                if (idx < 0)
                {
                    sb.Append(text.Substring(pos));
                    break;
                }
                sb.Append(text.Substring(pos, idx - pos));
                sb.Append(replace);
                pos = idx + find.Length;
                count++;
            }
            if (count > 0)
            {
                textBox.Text = sb.ToString();
                isDirty = true;
                UpdateStatusBar();
            }
            return count;
        }

        public void GoToLine(int line)
        {
            if (line < 1) line = 1;
            int totalLines = textBox.Lines.Length;
            if (totalLines == 0) totalLines = 1;
            if (line > totalLines) line = totalLines;
            int charIndex = textBox.GetFirstCharIndexFromLine(line - 1);
            if (charIndex < 0) charIndex = textBox.Text.Length;
            textBox.SelectionStart = charIndex;
            textBox.SelectionLength = 0;
            textBox.ScrollToCaret();
            textBox.Focus();
            UpdateStatusBar();
        }

        private void InsertDateTime()
        {
            textBox.SelectedText = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
        }

        // ---------- Dialogs ----------

        private void ShowFind(bool replaceMode)
        {
            if (currentFindForm != null && !currentFindForm.IsDisposed)
            {
                currentFindForm.Close();
            }
            currentFindForm = new FindReplaceForm(this, replaceMode);
            currentFindForm.Show(this);
        }

        private void ShowGoTo()
        {
            using (GoToForm f = new GoToForm(this))
            {
                f.ShowDialog(this);
            }
        }

        private void ShowFontDialog()
        {
            FontDialog fd = new FontDialog();
            fd.Font = textBox.Font;
            fd.ShowEffects = false;
            if (fd.ShowDialog(this) == DialogResult.OK)
            {
                baseFontSize = fd.Font.Size;
                zoomPercent = 100;
                textBox.Font = fd.Font;
                UpdateStatusBar();
            }
        }

        private void ShowAbout()
        {
            MessageBox.Show(this,
                "メモ帳 (ローカル版)\nWindows付属のメモ帳と同様の操作感で動作する、ローカル動作のみのテキストエディタです。",
                "メモ帳について", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ---------- Format / View ----------

        private void ToggleWordWrap()
        {
            textBox.WordWrap = !textBox.WordWrap;
            wordWrapMenuItem.Checked = textBox.WordWrap;
            textBox.ScrollBars = textBox.WordWrap ? ScrollBars.Vertical : ScrollBars.Both;
            goToMenuItem.Enabled = !textBox.WordWrap;
        }

        private void ToggleStatusBar()
        {
            statusStrip.Visible = !statusStrip.Visible;
            statusBarMenuItem.Checked = statusStrip.Visible;
        }

        private void ApplyZoom(int percent)
        {
            if (percent < 10) percent = 10;
            if (percent > 500) percent = 500;
            zoomPercent = percent;
            float newSize = baseFontSize * zoomPercent / 100f;
            if (newSize < 1f) newSize = 1f;
            Font oldFont = textBox.Font;
            textBox.Font = new Font(oldFont.FontFamily, newSize, oldFont.Style);
            UpdateStatusBar();
        }

        // ---------- Printing ----------

        private void PrintDocumentNow()
        {
            PrintDialog pd = new PrintDialog();
            PrintDocument doc = new PrintDocument();
            pd.Document = doc;
            if (pd.ShowDialog(this) != DialogResult.OK) return;

            string[] lines = textBox.Lines;
            int currentLine = 0;
            Font printFont = textBox.Font;

            doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
            {
                float yPos = e.MarginBounds.Top;
                float leftMargin = e.MarginBounds.Left;
                while (currentLine < lines.Length)
                {
                    SizeF size = e.Graphics.MeasureString(lines[currentLine], printFont);
                    if (yPos + size.Height > e.MarginBounds.Bottom)
                    {
                        e.HasMorePages = true;
                        return;
                    }
                    e.Graphics.DrawString(lines[currentLine], printFont, Brushes.Black, leftMargin, yPos);
                    yPos += size.Height;
                    currentLine++;
                }
                e.HasMorePages = false;
            };

            try
            {
                doc.Print();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "印刷に失敗しました。\n" + ex.Message, "メモ帳", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ---------- Status bar / events ----------

        private void UpdateStatusBar()
        {
            int idx = textBox.SelectionStart;
            int line = textBox.GetLineFromCharIndex(idx) + 1;
            int firstCharOfLine = textBox.GetFirstCharIndexOfCurrentLine();
            int col = idx - firstCharOfLine + 1;
            lblLineCol.Text = "行 " + line + "、列 " + col;
            lblZoom.Text = zoomPercent + "%";
            lblLineEnding.Text = "Windows (CRLF)";
            lblEncoding.Text = EncodingLabel(currentEncoding);
        }

        private string EncodingLabel(Encoding enc)
        {
            if (enc is UTF8Encoding) return "UTF-8";
            if (enc == Encoding.Unicode) return "UTF-16 LE";
            if (enc == Encoding.BigEndianUnicode) return "UTF-16 BE";
            return "ANSI";
        }

        private void TextBox_TextChanged(object sender, EventArgs e)
        {
            isDirty = true;
            UpdateStatusBar();
        }

        private void TextBox_KeyUp(object sender, KeyEventArgs e)
        {
            UpdateStatusBar();
        }

        private void TextBox_MouseUp(object sender, MouseEventArgs e)
        {
            UpdateStatusBar();
        }

        private void TextBox_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        }

        private void TextBox_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files != null && files.Length > 0)
            {
                if (!ConfirmSaveIfDirty()) return;
                OpenFile(files[0]);
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!ConfirmSaveIfDirty()) e.Cancel = true;
        }
    }

    public class GoToForm : Form
    {
        private TextBox txtLine;

        public GoToForm(MainForm owner)
        {
            this.Text = "行へ移動";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(300, 110);

            Label lbl = new Label();
            lbl.Text = "行番号(&L):";
            lbl.Left = 10;
            lbl.Top = 15;
            lbl.Width = 80;

            txtLine = new TextBox();
            txtLine.Left = 100;
            txtLine.Top = 12;
            txtLine.Width = 180;

            Button ok = new Button();
            ok.Text = "OK";
            ok.Left = 100;
            ok.Top = 50;
            ok.DialogResult = DialogResult.OK;

            Button cancel = new Button();
            cancel.Text = "キャンセル";
            cancel.Left = 185;
            cancel.Top = 50;
            cancel.DialogResult = DialogResult.Cancel;

            this.AcceptButton = ok;
            this.CancelButton = cancel;

            ok.Click += delegate
            {
                int line;
                if (int.TryParse(txtLine.Text.Trim(), out line))
                {
                    owner.GoToLine(line);
                    this.Close();
                }
                else
                {
                    MessageBox.Show(this, "正しい行番号を入力してください。", "メモ帳");
                }
            };

            this.Controls.Add(lbl);
            this.Controls.Add(txtLine);
            this.Controls.Add(ok);
            this.Controls.Add(cancel);
        }
    }

    public class FindReplaceForm : Form
    {
        private TextBox txtFind;
        private TextBox txtReplace;
        private CheckBox chkMatchCase;
        private RadioButton radUp;
        private RadioButton radDown;

        public FindReplaceForm(MainForm owner, bool replaceMode)
        {
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Text = replaceMode ? "置換" : "検索";
            this.ClientSize = new Size(420, replaceMode ? 200 : 160);

            Label lblFind = new Label();
            lblFind.Text = "検索する文字列(&N):";
            lblFind.Left = 10;
            lblFind.Top = 15;
            lblFind.Width = 140;

            txtFind = new TextBox();
            txtFind.Left = 155;
            txtFind.Top = 12;
            txtFind.Width = 170;

            Button btnFindNext = new Button();
            btnFindNext.Text = "次を検索(&F)";
            btnFindNext.Left = 335;
            btnFindNext.Top = 10;
            btnFindNext.Width = 75;
            btnFindNext.Click += delegate { owner.FindNext(txtFind.Text, chkMatchCase.Checked, radUp.Checked); };

            chkMatchCase = new CheckBox();
            chkMatchCase.Text = "大文字と小文字を区別する(&C)";
            chkMatchCase.Left = 10;
            chkMatchCase.Top = 45;
            chkMatchCase.Width = 250;

            GroupBox grpDir = new GroupBox();
            grpDir.Text = "方向";
            grpDir.Left = 270;
            grpDir.Top = 40;
            grpDir.Width = 140;
            grpDir.Height = 50;

            radUp = new RadioButton();
            radUp.Text = "上(&U)";
            radUp.Left = 10;
            radUp.Top = 20;
            radUp.Width = 50;

            radDown = new RadioButton();
            radDown.Text = "下(&D)";
            radDown.Left = 70;
            radDown.Top = 20;
            radDown.Width = 50;
            radDown.Checked = true;

            grpDir.Controls.Add(radUp);
            grpDir.Controls.Add(radDown);

            this.Controls.Add(lblFind);
            this.Controls.Add(txtFind);
            this.Controls.Add(btnFindNext);
            this.Controls.Add(chkMatchCase);
            this.Controls.Add(grpDir);

            if (replaceMode)
            {
                grpDir.Visible = false;

                Label lblReplace = new Label();
                lblReplace.Text = "置換後の文字列(&P):";
                lblReplace.Left = 10;
                lblReplace.Top = 80;
                lblReplace.Width = 140;

                txtReplace = new TextBox();
                txtReplace.Left = 155;
                txtReplace.Top = 77;
                txtReplace.Width = 170;

                Button btnReplace = new Button();
                btnReplace.Text = "置換(&R)";
                btnReplace.Left = 335;
                btnReplace.Top = 40;
                btnReplace.Width = 75;
                btnReplace.Click += delegate { owner.ReplaceCurrent(txtFind.Text, txtReplace.Text, chkMatchCase.Checked); };

                Button btnReplaceAll = new Button();
                btnReplaceAll.Text = "すべて置換(&A)";
                btnReplaceAll.Left = 335;
                btnReplaceAll.Top = 70;
                btnReplaceAll.Width = 75;
                btnReplaceAll.Click += delegate
                {
                    int n = owner.ReplaceAll(txtFind.Text, txtReplace.Text, chkMatchCase.Checked);
                    MessageBox.Show(this, n + " 個の項目を置換しました。", "メモ帳");
                };

                chkMatchCase.Top = 115;

                Button btnClose = new Button();
                btnClose.Text = "閉じる";
                btnClose.Left = 335;
                btnClose.Top = 100;
                btnClose.Width = 75;
                btnClose.Click += delegate { this.Close(); };

                this.Controls.Add(lblReplace);
                this.Controls.Add(txtReplace);
                this.Controls.Add(btnReplace);
                this.Controls.Add(btnReplaceAll);
                this.Controls.Add(btnClose);
            }
            else
            {
                Button btnCancel = new Button();
                btnCancel.Text = "キャンセル";
                btnCancel.Left = 335;
                btnCancel.Top = 45;
                btnCancel.Width = 75;
                btnCancel.Click += delegate { this.Close(); };
                this.Controls.Add(btnCancel);
            }
        }
    }
}
