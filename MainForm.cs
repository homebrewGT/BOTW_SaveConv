using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace BOTW_SaveConv
{
    internal class MainForm : Form
    {
        private readonly TextBox source, output;
        private readonly Button convert;
        private readonly Label status;

        public MainForm()
        {
            Text = "BOTW_SaveConv";
            ClientSize = new Size(500, 220);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            source = AddRow("Save folder (contains option.sav)", 10);
            output = AddRow("Output folder (new or empty)", 65);
            status = new Label { Location = new Point(10, 130), Size = new Size(480, 30) };
            convert = new Button { Location = new Point(10, 165), Size = new Size(480, 40) };
            convert.Click += (s, e) => Run();
            Controls.AddRange(new Control[] { status, convert });

            source.TextChanged += (s, e) =>
            {
                output.Text = source.Text == "" ? "" : Path.Combine(source.Text, "converted");
                ShowDirection();
            };
            if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "option.sav")))
                source.Text = AppDomain.CurrentDomain.BaseDirectory;
            ShowDirection();
        }

        // tells the user what will happen before they click
        private void ShowDirection()
        {
            convert.Enabled = false;
            convert.Text = "Convert";
            if (source.Text == "")
            {
                status.Text = "Choose your save folder. Wii U or Switch is detected automatically.";
                return;
            }
            try
            {
                bool wiiU = Converter.IsWiiU(source.Text);
                status.Text = "Detected a " + (wiiU ? "Wii U" : "Switch") + " save.";
                convert.Text = wiiU ? "Convert Wii U to Switch" : "Convert Switch to Wii U";
                convert.Enabled = true;
            }
            catch (Exception e)
            {
                status.Text = e.Message;
            }
        }

        private TextBox AddRow(string label, int y)
        {
            var box = new TextBox { Location = new Point(10, y + 20), Width = 390 };
            var browse = new Button { Text = "Browse...", Location = new Point(410, y + 18), Width = 80 };
            browse.Click += (s, e) =>
            {
                using (var dialog = new FolderBrowserDialog())
                    if (dialog.ShowDialog() == DialogResult.OK) box.Text = dialog.SelectedPath;
            };
            Controls.AddRange(new Control[] { new Label { Text = label, Location = new Point(10, y), AutoSize = true }, box, browse });
            return box;
        }

        private void Run()
        {
            try
            {
                var versions = Converter.DetectVersions(source.Text);
                string question = (Converter.IsWiiU(source.Text) ? "Wii U -> Switch" : "Switch -> Wii U") +
                    "\nGame version: " + string.Join(", ", versions) +
                    (versions.Contains("unknown") ? "\n\nThis version is not recognized. Conversion may fail." : "") +
                    "\n\nConvert?";
                if (MessageBox.Show(question, Text, MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                UseWaitCursor = true;
                Converter.ConvertFolder(source.Text, output.Text);
                MessageBox.Show("Done. Your original files were not changed.", Text);
            }
            catch (Exception e)
            {
                Program.Log(e);
                MessageBox.Show(e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { UseWaitCursor = false; }
        }
    }
}
