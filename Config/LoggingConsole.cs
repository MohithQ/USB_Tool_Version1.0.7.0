using System;
using System.Windows.Forms;
using Device_Config_Tool.Service;

namespace Device_Config_Tool.Config
{
    public partial class LoggingConsole : UserControl
    {
        // Method to handle continuous streaming data
        // Add this field to LoggingConsole
        private System.Windows.Forms.Timer? _streamingTimer;

        public void AppendStreamingData(Func<string?> dataProvider, int intervalMs = 200)
        {
            if (_streamingTimer != null)
            {
                _streamingTimer.Stop();
                _streamingTimer.Dispose();
            }
            _streamingTimer = new System.Windows.Forms.Timer();
            _streamingTimer.Interval = intervalMs;
            _streamingTimer.Tick += (s, e) =>
            {
                string? data = dataProvider();
                if (!string.IsNullOrWhiteSpace(data))
                {
                    AppendToConsole(data);
                }
            };
            _streamingTimer.Start();
        }
        public LoggingConsole()
        {
            InitializeComponent();
        }

        public void AppendToConsole(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }
            // Marshal back to UI thread if called from background thread
            if (txtConsole.InvokeRequired)
            {
                txtConsole.Invoke(new Action<string>(AppendToConsole), text);
                return;
            }

            txtConsole.AppendText(text + Environment.NewLine);
            txtConsole.SelectionStart = txtConsole.Text.Length;
            txtConsole.ScrollToCaret();
        }

        public void ClearConsole()
        {
            if (txtConsole.InvokeRequired)
            {
                txtConsole.Invoke(new Action(ClearConsole));
                return;
            }

            txtConsole.Clear();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            // Nothing to save if console is empty
            if (string.IsNullOrWhiteSpace(txtConsole.Text))
            {
                MessageBox.Show("Console is empty. Nothing to save.","Info",MessageBoxButtons.OK,MessageBoxIcon.Information);
                return;
            }

            try
            {
                using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                {
                    saveFileDialog.Filter = "Text Files (*.txt)|*.txt|Log Files (*.log)|*.log|All Files (*.*)|*.*";
                    saveFileDialog.DefaultExt = "txt";
                    saveFileDialog.FileName = $"ConsoleLog_{DateTime.Now:yyyyMMdd_HHmmss}.txt";

                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        System.IO.File.WriteAllText(saveFileDialog.FileName, txtConsole.Text);

                        MessageBox.Show("Console log saved successfully.","Success",MessageBoxButtons.OK,MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error saving file: {ex.Message}",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            // Nothing to clear if already empty
            if (string.IsNullOrWhiteSpace(txtConsole.Text))
            {
                return;
            }

            if (MessageBox.Show("Are you sure you want to clear the console?", "Confirm",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) == DialogResult.Yes)
            {
                ClearConsole();
            }
        }
    }
}