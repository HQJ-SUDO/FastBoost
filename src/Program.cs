using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace FastBoost
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            if (!IsAdmin())
            {
                if (SelfElevate()) return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show(e.Exception.ToString(), "FastBoost 未处理错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                MessageBox.Show(Convert.ToString(e.ExceptionObject), "FastBoost 未处理错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }

        private static bool IsAdmin()
        {
            try
            {
                System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent();
                System.Security.Principal.WindowsPrincipal p = new System.Security.Principal.WindowsPrincipal(id);
                return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // 不是管理员时，用 UAC 重新拉起自己；用户拒绝则按普通权限继续跑
        private static bool SelfElevate()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.UseShellExecute = true;
                psi.FileName = Application.ExecutablePath;
                psi.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
                psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
