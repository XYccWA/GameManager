using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GameManager.Helpers
{
    public static class IconHelper
    {
        #region Windows API 定义

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr ExtractIcon(IntPtr hInst, string lpszExeFileName, int nIconIndex);

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern uint ExtractIconEx(string lpszFile, int nIconIndex, IntPtr[] phiconLarge, IntPtr[] phiconSmall, uint nIcons);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [StructLayout(LayoutKind.Sequential)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        private const uint SHGFI_ICON = 0x000000100;
        private const uint SHGFI_LARGEICON = 0x000000000;
        private const uint SHGFI_SMALLICON = 0x000000001;
        private const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;

        #endregion

        /// <summary>
        /// 从exe文件中提取图标
        /// </summary>
        public static ImageSource ExtractIconFromExe(string exePath)
        {
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                return null;

            try
            {
                IntPtr[] largeIcons = new IntPtr[1];
                IntPtr[] smallIcons = new IntPtr[1];

                uint extracted = ExtractIconEx(exePath, 0, largeIcons, smallIcons, 1);

                if (extracted > 0 && largeIcons[0] != IntPtr.Zero)
                {
                    using (Icon icon = Icon.FromHandle(largeIcons[0]))
                    {
                        ImageSource imageSource = Imaging.CreateBitmapSourceFromHIcon(
                            icon.Handle,
                            Int32Rect.Empty,
                            BitmapSizeOptions.FromEmptyOptions());

                        DestroyIcon(largeIcons[0]);

                        return imageSource;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"提取图标失败: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// 获取exe文件的默认图标（如果exe本身没有图标，则返回exe文件类型的默认图标）
        /// </summary>
        public static ImageSource GetExeDefaultIcon(string exePath)
        {
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                return null;

            try
            {
                // 首先尝试提取exe自身的图标
                var icon = ExtractIconFromExe(exePath);
                if (icon != null)
                    return icon;

                // 如果exe没有图标，提取exe文件类型的默认图标
                SHFILEINFO shinfo = new SHFILEINFO();
                IntPtr hImg = SHGetFileInfo(exePath, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo),
                    SHGFI_ICON | SHGFI_LARGEICON | SHGFI_USEFILEATTRIBUTES);

                if (hImg != IntPtr.Zero && shinfo.hIcon != IntPtr.Zero)
                {
                    using (Icon defaultIcon = Icon.FromHandle(shinfo.hIcon))
                    {
                        ImageSource imageSource = Imaging.CreateBitmapSourceFromHIcon(
                            defaultIcon.Handle,
                            Int32Rect.Empty,
                            BitmapSizeOptions.FromEmptyOptions());

                        DestroyIcon(shinfo.hIcon);
                        return imageSource;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"获取默认图标失败: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// 保存ImageSource到文件
        /// </summary>
        public static void SaveImageSourceToFile(ImageSource imageSource, string filePath)
        {
            if (imageSource == null || string.IsNullOrEmpty(filePath))
                return;

            try
            {
                var encoder = new PngBitmapEncoder();
                var bitmapSource = imageSource as BitmapSource;

                if (bitmapSource != null)
                {
                    encoder.Frames.Add(BitmapFrame.Create(bitmapSource));

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        encoder.Save(stream);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存图标失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 从文件加载ImageSource
        /// </summary>
        public static ImageSource LoadImageFromFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return null;

            try
            {
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(filePath);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 从字节数组加载ImageSource
        /// </summary>
        public static ImageSource LoadImageFromBytes(byte[] imageData)
        {
            if (imageData == null || imageData.Length == 0)
                return null;

            try
            {
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.StreamSource = new MemoryStream(imageData);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 将ImageSource转换为字节数组
        /// </summary>
        public static byte[] ImageSourceToBytes(ImageSource imageSource)
        {
            if (imageSource == null)
                return null;

            try
            {
                var encoder = new PngBitmapEncoder();
                var bitmapSource = imageSource as BitmapSource;

                if (bitmapSource != null)
                {
                    encoder.Frames.Add(BitmapFrame.Create(bitmapSource));

                    using (var stream = new MemoryStream())
                    {
                        encoder.Save(stream);
                        return stream.ToArray();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"转换图标失败: {ex.Message}");
            }

            return null;
        }
    }
}