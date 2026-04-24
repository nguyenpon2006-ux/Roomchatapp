using System;
using System.Drawing;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GroupChatApp
{
    public class FormImageViewer : Form
    {
        private readonly string _url;
        private readonly string _name;
        private PictureBox picBox = null!;
        private Label lblLoading = null!;
        private Button btnDownload = null!;

        public FormImageViewer(string url, string name)
        {
            _url = url;
            _name = name;
            InitUI();
            _ = LoadImageAsync();
        }

        private void InitUI()
        {
            Color bg = FormMain.ColorFromHex(AppConfig.COLOR_PRIMARY);
            Color accent = FormMain.ColorFromHex(AppConfig.COLOR_ACCENT);

            this.Text = $"🖼️ {_name}";
            this.Size = new Size(900, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = bg;
            this.MinimumSize = new Size(400, 300);

            // Toolbar
            var toolbar = new Panel
            {
                Dock = DockStyle.Top, Height = 45,
                BackColor = FormMain.ColorFromHex("#1A1D35"),
                Padding = new Padding(10, 5, 10, 5)
            };

            var lblTitle = new Label
            {
                Text = _name, Dock = DockStyle.Left, Width = 600,
                ForeColor = FormMain.ColorFromHex(AppConfig.COLOR_TEXT),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            btnDownload = new Button
            {
                Text = "⬇️ Tải xuống", Dock = DockStyle.Right, Width = 130,
                BackColor = accent, ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnDownload.FlatAppearance.BorderSize = 0;
            btnDownload.Click += BtnDownload_Click;

            toolbar.Controls.Add(lblTitle);
            toolbar.Controls.Add(btnDownload);

            // Loading label
            lblLoading = new Label
            {
                Text = "⏳ Đang tải ảnh...",
                Dock = DockStyle.Fill,
                ForeColor = FormMain.ColorFromHex(AppConfig.COLOR_TEXT_MUTED),
                Font = new Font("Segoe UI", 14f),
                TextAlign = ContentAlignment.MiddleCenter
            };

            // PictureBox
            picBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = bg,
                Visible = false
            };

            // Scroll panel
            var scrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = bg
            };
            scrollPanel.Controls.Add(picBox);
            scrollPanel.Controls.Add(lblLoading);

            this.Controls.Add(scrollPanel);
            this.Controls.Add(toolbar);
        }

        private async Task LoadImageAsync()
        {
            try
            {
                using var client = new HttpClient();
                var bytes = await client.GetByteArrayAsync(_url);
                using var ms = new System.IO.MemoryStream(bytes);
                var img = Image.FromStream(ms);

                this.Invoke(() =>
                {
                    picBox.Image = img;
                    picBox.Visible = true;
                    lblLoading.Visible = false;

                    
                    int w = Math.Min(img.Width + 40, 1200);
                    int h = Math.Min(img.Height + 90, 800);
                    this.Size = new Size(w, h);
                });
            }
            catch (Exception ex)
            {
                this.Invoke(() =>
                {
                    lblLoading.Text = $"❌ Không tải được ảnh\n{ex.Message}";
                    lblLoading.ForeColor = FormMain.ColorFromHex(AppConfig.COLOR_DANGER);
                });
            }
        }

        private async void BtnDownload_Click(object? sender, EventArgs e)
        {
            using var dlg = new SaveFileDialog
            {
                FileName = _name,
                Title = "Lưu ảnh"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                btnDownload.Text = "⏳ Đang tải...";
                btnDownload.Enabled = false;
                using var client = new HttpClient();
                var bytes = await client.GetByteArrayAsync(_url);
                await System.IO.File.WriteAllBytesAsync(dlg.FileName, bytes);
                MessageBox.Show($"✅ Đã lưu ảnh:\n{dlg.FileName}",
                    "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải ảnh: {ex.Message}",
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnDownload.Text = "⬇️ Tải xuống";
                btnDownload.Enabled = true;
            }
        }
    }
}
