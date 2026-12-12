using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace CurSet
{
    public static class CursorManager
    {
        public static readonly Dictionary<string, string> CursorRoles = new()
        {
            { "Arrow", "Seleção Normal" },
            { "Help", "Seleção de Ajuda" },
            { "AppStarting", "Segundo Plano" },
            { "Wait", "Ocupado" },
            { "Crosshair", "Precisão" },
            { "IBeam", "Seleção de Texto" },
            { "NWPen", "Escrita à Mão" },
            { "No", "Não Disponível" },
            { "SizeNS", "Redim. Vertical" },
            { "SizeWE", "Redim. Horizontal" },
            { "SizeNWSE", "Diagonal 1" },
            { "SizeNESW", "Diagonal 2" },
            { "SizeAll", "Mover" },
            { "UpArrow", "Alternativo" },
            { "Hand", "Link / Mão" }
        };

        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern IntPtr LoadCursorFromFile(string lpFileName);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyCursor(IntPtr hCursor);

        private const uint SPI_SETCURSORS = 0x0057;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        public static readonly string AppDataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CurSet"
        );

        public static readonly string ThemesDirectory = Path.Combine(AppDataDirectory, "Themes");
        public static readonly string SavedAppIconPath = Path.Combine(AppDataDirectory, "app_icon.png");

        static CursorManager()
        {
            if (!Directory.Exists(AppDataDirectory))
                Directory.CreateDirectory(AppDataDirectory);

            if (!Directory.Exists(ThemesDirectory))
                Directory.CreateDirectory(ThemesDirectory);
        }

        public static string CreateEmptyTheme(string themeName)
        {
            string safeName = SanitizeFolderName(themeName);
            string themePath = Path.Combine(ThemesDirectory, safeName);
            if (!Directory.Exists(themePath))
                Directory.CreateDirectory(themePath);
            return safeName;
        }

        public static string ImportZipPack(string zipPath)
        {
            string packName = SanitizeFolderName(Path.GetFileNameWithoutExtension(zipPath));
            string extractPath = Path.Combine(ThemesDirectory, packName);

            if (Directory.Exists(extractPath))
                Directory.Delete(extractPath, true);

            Directory.CreateDirectory(extractPath);
            ZipFile.ExtractToDirectory(zipPath, extractPath);
            ConvertLooseImagesInFolder(extractPath);

            return packName;
        }

        public static string ImportFolderPack(string sourceFolderPath)
        {
            string packName = SanitizeFolderName(new DirectoryInfo(sourceFolderPath).Name);
            string destPath = Path.Combine(ThemesDirectory, packName);

            if (Directory.Exists(destPath))
                Directory.Delete(destPath, true);

            CopyDirectoryRecursive(sourceFolderPath, destPath);
            ConvertLooseImagesInFolder(destPath);

            return packName;
        }

        public static string SetManualCursorFile(string sourceFilePath, string themeName, string role)
        {
            string themePath = Path.Combine(ThemesDirectory, themeName);
            if (!Directory.Exists(themePath))
                Directory.CreateDirectory(themePath);

            foreach (var oldFile in Directory.GetFiles(themePath, $"{role.ToLower()}.*"))
            {
                try { File.Delete(oldFile); } catch { }
            }

            string ext = Path.GetExtension(sourceFilePath).ToLower();
            if (ext == ".cur" || ext == ".ani")
            {
                string destPath = Path.Combine(themePath, $"{role.ToLower()}{ext}");
                File.Copy(sourceFilePath, destPath, true);
                return destPath;
            }
            else
            {
                string destCurPath = Path.Combine(themePath, $"{role.ToLower()}.cur");
                using (Image img = Image.FromFile(sourceFilePath))
                using (Bitmap bmp = new Bitmap(img))
                {
                    ConvertBitmapToCur(bmp, destCurPath);
                }
                return destCurPath;
            }
        }

        public static void ConvertBitmapToCur(Bitmap source, string outputCurPath)
        {
            using (Bitmap resized = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(resized))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.Clear(Color.Transparent);
                    g.DrawImage(source, 0, 0, 32, 32);
                }

                using (MemoryStream pngStream = new MemoryStream())
                {
                    resized.Save(pngStream, ImageFormat.Png);
                    byte[] pngBytes = pngStream.ToArray();

                    using (FileStream fs = new FileStream(outputCurPath, FileMode.Create, FileAccess.Write))
                    using (BinaryWriter bw = new BinaryWriter(fs))
                    {
                        bw.Write((ushort)0);
                        bw.Write((ushort)2);
                        bw.Write((ushort)1);

                        bw.Write((byte)32);
                        bw.Write((byte)32);
                        bw.Write((byte)0);
                        bw.Write((byte)0);
                        bw.Write((ushort)0);
                        bw.Write((ushort)0);
                        bw.Write((uint)pngBytes.Length);
                        bw.Write((uint)22);

                        bw.Write(pngBytes);
                    }
                }
            }
        }

        public static bool ApplyCursorPack(string themeName)
        {
            string themePath = Path.Combine(ThemesDirectory, themeName);
            if (!Directory.Exists(themePath)) return false;

            var mapping = GetThemeMapping(themePath);
            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
            {
                if (key == null) return false;

                key.SetValue("", themeName, RegistryValueKind.String);

                foreach (var role in CursorRoles.Keys)
                {
                    if (mapping.TryGetValue(role, out string? file) && File.Exists(file))
                        key.SetValue(role, file, RegistryValueKind.ExpandString);
                    else
                        key.SetValue(role, "", RegistryValueKind.ExpandString);
                }
            }

            SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
            return true;
        }

        public static void RestoreDefaultCursors()
        {
            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors", true))
            {
                if (key != null)
                {
                    key.SetValue("", "Windows Default", RegistryValueKind.String);
                    foreach (var role in CursorRoles.Keys)
                    {
                        key.SetValue(role, "", RegistryValueKind.ExpandString);
                    }
                }
            }
            SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
        }

        public static Dictionary<string, string> GetThemeMapping(string themePath)
        {
            var mapping = new Dictionary<string, string>();
            if (!Directory.Exists(themePath)) return mapping;

            foreach (var role in CursorRoles.Keys)
            {
                string curFile = Path.Combine(themePath, $"{role.ToLower()}.cur");
                string aniFile = Path.Combine(themePath, $"{role.ToLower()}.ani");
                if (File.Exists(aniFile)) mapping[role] = aniFile;
                else if (File.Exists(curFile)) mapping[role] = curFile;
            }

            string[] infFiles = Directory.GetFiles(themePath, "*.inf", SearchOption.AllDirectories);
            if (infFiles.Length > 0)
            {
                ParseInfFile(infFiles[0], Path.GetDirectoryName(infFiles[0]) ?? themePath, mapping);
            }

            string[] allFiles = Directory.GetFiles(themePath, "*.*", SearchOption.AllDirectories);
            var candidates = new List<string>();
            foreach (var f in allFiles)
            {
                string ext = Path.GetExtension(f).ToLower();
                if (ext == ".cur" || ext == ".ani") candidates.Add(f);
            }

            foreach (var role in CursorRoles.Keys)
            {
                if (!mapping.ContainsKey(role))
                {
                    string match = FindMatchByKeywords(role, candidates);
                    if (!string.IsNullOrEmpty(match))
                        mapping[role] = match;
                }
            }

            return mapping;
        }

        private static void ParseInfFile(string infPath, string baseDir, Dictionary<string, string> mapping)
        {
            try
            {
                string[] lines = File.ReadAllLines(infPath);
                var strings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                bool inStrings = false;

                foreach (var line in lines)
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("[Strings]", StringComparison.OrdinalIgnoreCase))
                    {
                        inStrings = true;
                        continue;
                    }
                    if (trimmed.StartsWith("[") && inStrings) break;

                    if (inStrings && trimmed.Contains('='))
                    {
                        var parts = trimmed.Split('=', 2);
                        strings[parts[0].Trim()] = parts[1].Trim().Trim('"');
                    }
                }

                var infMap = new Dictionary<string, string[]>
                {
                    { "Arrow", new[] { "pointer", "arrow", "normal" } },
                    { "Help", new[] { "help", "ajuda" } },
                    { "AppStarting", new[] { "work", "appstarting", "bg" } },
                    { "Wait", new[] { "busy", "wait", "ocupado" } },
                    { "Crosshair", new[] { "cross", "precision" } },
                    { "IBeam", new[] { "text", "ibeam", "beam" } },
                    { "NWPen", new[] { "handwrite", "pen", "writing" } },
                    { "No", new[] { "unavail", "no", "forbidden" } },
                    { "SizeNS", new[] { "vert", "ns", "resize_ns" } },
                    { "SizeWE", new[] { "horz", "we", "resize_we" } },
                    { "SizeNWSE", new[] { "dgn1", "nwse", "diag1" } },
                    { "SizeNESW", new[] { "dgn2", "nesw", "diag2" } },
                    { "SizeAll", new[] { "move", "all", "sizeall" } },
                    { "UpArrow", new[] { "alternate", "alt", "up" } },
                    { "Hand", new[] { "link", "hand", "point" } }
                };

                foreach (var kv in infMap)
                {
                    if (mapping.ContainsKey(kv.Key)) continue;
                    foreach (var keyName in kv.Value)
                    {
                        if (strings.TryGetValue(keyName, out string? fileName) && !string.IsNullOrEmpty(fileName))
                        {
                            string fullPath = Path.Combine(baseDir, fileName);
                            if (File.Exists(fullPath))
                            {
                                mapping[kv.Key] = fullPath;
                                break;
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private static string FindMatchByKeywords(string role, List<string> files)
        {
            var keywords = role.ToLower() switch
            {
                "arrow" => new[] { "arrow", "normal", "default", "seta", "pointer", "left_ptr" },
                "help" => new[] { "help", "ajuda", "question" },
                "appstarting" => new[] { "work", "working", "appstarting", "segundo", "left_ptr_watch" },
                "wait" => new[] { "busy", "wait", "ocupado", "loading", "watch" },
                "crosshair" => new[] { "cross", "precision", "precisao", "mira" },
                "ibeam" => new[] { "ibeam", "text", "texto", "beam" },
                "nwpen" => new[] { "pen", "handwrite", "escrita", "caneta", "pencil" },
                "no" => new[] { "no", "unavail", "forbidden", "bloqueado", "indisponivel" },
                "sizens" => new[] { "ns", "vert", "vertical", "size_ns" },
                "sizewe" => new[] { "we", "horz", "horizontal", "size_we" },
                "sizenwse" => new[] { "nwse", "diag1", "diagonal1", "dgn1" },
                "sizenesw" => new[] { "nesw", "diag2", "diagonal2", "dgn2" },
                "sizeall" => new[] { "move", "all", "sizeall", "mover" },
                "uparrow" => new[] { "alternate", "up", "alt", "alternativo" },
                "hand" => new[] { "hand", "link", "mao", "point" },
                _ => Array.Empty<string>()
            };

            foreach (var kw in keywords)
            {
                foreach (var f in files)
                {
                    string name = Path.GetFileNameWithoutExtension(f).ToLower();
                    if (name.Contains(kw)) return f;
                }
            }

            return string.Empty;
        }

        private static void ConvertLooseImagesInFolder(string folder)
        {
            foreach (var file in Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(file).ToLower();
                if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp")
                {
                    string curTarget = Path.ChangeExtension(file, ".cur");
                    if (!File.Exists(curTarget))
                    {
                        try
                        {
                            using (Image img = Image.FromFile(file))
                            using (Bitmap bmp = new Bitmap(img))
                            {
                                ConvertBitmapToCur(bmp, curTarget);
                            }
                        }
                        catch { }
                    }
                }
            }
        }

        private static void CopyDirectoryRecursive(string sourceDir, string destinationDir)
        {
            Directory.CreateDirectory(destinationDir);
            foreach (var file in Directory.GetFiles(sourceDir))
            {
                string destFile = Path.Combine(destinationDir, Path.GetFileName(file));
                File.Copy(file, destFile, true);
            }
            foreach (var dir in Directory.GetDirectories(sourceDir))
            {
                string destSubDir = Path.Combine(destinationDir, Path.GetFileName(dir));
                CopyDirectoryRecursive(dir, destSubDir);
            }
        }

        private static string SanitizeFolderName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return string.IsNullOrWhiteSpace(name) ? "Pacote_Custom" : name.Trim();
        }

        public static void SetStartup(bool enable)
        {
            string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(runKey, true))
            {
                if (key != null)
                {
                    if (enable)
                    {
                        string appPath = $"\"{Environment.ProcessPath}\" --startup";
                        key.SetValue("CurSet", appPath);
                    }
                    else
                    {
                        key.DeleteValue("CurSet", false);
                    }
                }
            }
        }

        public static bool IsStartupEnabled()
        {
            string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(runKey, false))
            {
                return key?.GetValue("CurSet") != null;
            }
        }
    }
}