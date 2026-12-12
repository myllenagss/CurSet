using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace CurSet
{
    public class SplashForm : Form
    {
        private readonly PictureBox pictureBox;
        private readonly System.Windows.Forms.Timer closeTimer;
        private MemoryStream? gifStream;

        public SplashForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.Size = new Size(640, 360);
            this.ShowInTaskbar = false;
            this.TopMost = true;

            pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White
            };

            pictureBox.Paint += (s, e) =>
            {
                using Pen p = new Pen(Color.FromArgb(218, 224, 232), 1);
                e.Graphics.DrawRectangle(p, 0, 0, pictureBox.Width - 1, pictureBox.Height - 1);
            };

            pictureBox.Click += (s, e) => this.Close();
            this.Controls.Add(pictureBox);

            // Tempo em milissegundos da animação (~2,45s)
            closeTimer = new System.Windows.Forms.Timer
            {
                Interval = 2450
            };
            closeTimer.Tick += (s, e) =>
            {
                closeTimer.Stop();
                this.Close();
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (LoadEmbeddedGif())
            {
                closeTimer.Start();
            }
            else
            {
                this.Close();
            }
        }

        private bool LoadEmbeddedGif()
        {
            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                string? resourceName = null;

                foreach (string name in assembly.GetManifestResourceNames())
                {
                    if (name.EndsWith("intro.gif", StringComparison.OrdinalIgnoreCase))
                    {
                        resourceName = name;
                        break;
                    }
                }

                if (resourceName == null) return false;

                using Stream? resourceStream = assembly.GetManifestResourceStream(resourceName);
                if (resourceStream == null) return false;

                gifStream = new MemoryStream();
                resourceStream.CopyTo(gifStream);
                gifStream.Position = 0;

                pictureBox.Image = Image.FromStream(gifStream);
                return true;
            }
            catch
            {
                return false;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            closeTimer.Stop();
            closeTimer.Dispose();
            pictureBox.Image?.Dispose();
            gifStream?.Dispose();
            base.OnFormClosed(e);
        }
    }
}