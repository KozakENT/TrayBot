using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.CSharp;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static System.Net.Mime.MediaTypeNames;
using System.Diagnostics;
using Microsoft.CodeAnalysis;
using System.Text;

namespace TrayBot
{
    public partial class TrayForm : Form
    {
        [DllImport("user32.dll")]
        protected static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll")]
        protected static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        private const int WM_CLIPBOARDUPDATE = 0x031D;

        public TrayForm()
        {
            InitializeComponent();

            System.Diagnostics.Debug.WriteLine("Clipboard updated");
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            notifyIcon1.Icon = SystemIcons.Exclamation;

            notifyIcon1.BalloonTipIcon = ToolTipIcon.Info;
            notifyIcon1.BalloonTipTitle = "TrayBot";
            notifyIcon1.BalloonTipText = "TrayBot activated";

            notifyIcon1.Visible = true;
            WindowState = FormWindowState.Minimized;
            ShowInTaskbar = false;
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
            {
                ShowInTaskbar = false;

                notifyIcon1.Visible = true;

                notifyIcon1.ShowBalloonTip(1000);
            }
        }

        private void RestoreFromTray()
        {
            ShowInTaskbar = true;
            notifyIcon1.Visible = false;
            WindowState = FormWindowState.Normal;
        }
        private void notifyIcon1_MouseClick(object sender, MouseEventArgs e)
        {
            Form RichTBoxForm = new Form();

            RichTBoxForm.ShowDialog();
        }
        private void notifyIcon1_MouseDoubleClick(object sender, MouseEventArgs e) => RestoreFromTray();
        private void openToolStripMenuItem_Click(object sender, EventArgs e) => RestoreFromTray();

        private void closedToolStripMenuItem_Click(object sender, EventArgs e)
        {
            notifyIcon1.Dispose();
            System.Windows.Forms.Application.Exit();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            AddClipboardFormatListener(this.Handle);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            RemoveClipboardFormatListener(this.Handle);
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_CLIPBOARDUPDATE && Clipboard.ContainsText())
            {
                string code = Clipboard.GetText();
                if (!string.IsNullOrWhiteSpace(code))
                {
                    var tree = CSharpSyntaxTree.ParseText(code);
                    var mscorlib = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
                    var compilation = CSharpCompilation.Create("TraybotCompilation",
                        syntaxTrees: new[] { tree }, references: new[] { mscorlib });
                    var semanticModel = compilation.GetSemanticModel(tree);

                    // получаем полноценный результат анализа
                    var result = AnalyzerEngine.Analyze(code, tree, semanticModel);

                    // показываем RichTextBox с описанием
                    CreateRichTextBox(result);
                }
            }

            base.WndProc(ref m);
        }

        public void CreateRichTextBox(CodeAnalysisResult result)
        {
            RichTextBox richTextBox1 = new RichTextBox();
            richTextBox1.Dock = DockStyle.Fill;

            if (richTextBox1 != null)
            {
                // richTextBox1.Text = $"{codeAnalysisResult.FixedCode}\n + {codeAnalysisResult.Errors}\n + {codeAnalysisResult.Description}" ;

                richTextBox1.SelectionFont = new Font("Verdana", 12, FontStyle.Bold);
                richTextBox1.SelectionColor = Color.Red;

                // Форматируем вывод
                var sb = new StringBuilder();
                sb.AppendLine("📌 Fixed Code:");
                sb.AppendLine(result.FixedCode);
                sb.AppendLine();
                sb.AppendLine("⚠️ Errors:");
                foreach (var e in result.Errors)
                    sb.AppendLine(" - " + e);
                sb.AppendLine();
                sb.AppendLine("🔎 Analysis:");
                foreach (var f in result.AnalysisFindings)
                    sb.AppendLine(" + " + f);

                richTextBox1.Text = sb.ToString();

                // создаём окно с результатом
                Form resultForm = new Form();
                resultForm.Text = "Анализ кода";
                resultForm.Size = new Size(800, 600);
                resultForm.Controls.Add(richTextBox1);
                resultForm.ShowDialog();
            }
        }
    }
}



