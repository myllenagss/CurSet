using System;
using System.Threading;
using System.Windows.Forms;

namespace CurSet
{
    internal static class Program
    {
        private static readonly Mutex mutex = new Mutex(true, "{CurSet-Unique-Mutex-98721}");

        [STAThread]
        static void Main(string[] args)
        {
            if (!mutex.WaitOne(TimeSpan.Zero, true))
            {
                MessageBox.Show("O CurSet já está em execução na bandeja do sistema.", "CurSet", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ApplicationConfiguration.Initialize();

            bool startMinimized = false;
            foreach (var arg in args)
            {
                if (arg.Equals("--startup", StringComparison.OrdinalIgnoreCase) ||
                    arg.Equals("-s", StringComparison.OrdinalIgnoreCase))
                {
                    startMinimized = true;
                }
            }

            // Exibe a introdução apenas quando aberto manualmente (pula no boot silencioso)
            if (!startMinimized)
            {
                using (SplashForm splash = new SplashForm())
                {
                    splash.ShowDialog();
                }
            }

            MainForm mainForm = new MainForm(startMinimized);
            Application.Run(mainForm);
        }
    }
}