using System;
using System.Windows.Forms;

namespace GroupChatApp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.SystemAware);

            // Xử lý ngoại lệ không được bắt
            Application.ThreadException += (sender, e) =>
            {
                MessageBox.Show(
                    $"Lỗi không mong muốn:\n{e.Exception.Message}\n\n" +
                    $"Chi tiết: {e.Exception.StackTrace}",
                    "Lỗi Ứng Dụng",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                if (e.ExceptionObject is Exception ex)
                {
                    MessageBox.Show(
                        $"Lỗi nghiêm trọng:\n{ex.Message}",
                        "Lỗi Hệ Thống",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            };

            Application.Run(new FormLogin());
        }
    }
}
