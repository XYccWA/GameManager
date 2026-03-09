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
        // Windows API 函数声明
        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr ExtractIcon(IntPtr hInst, string lpszExeFileName, int nIconIndex);

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern uint ExtractIconEx(string lpszFile, int nIconIndex, IntPtr[] phiconLarge, IntPtr[] phiconSmall, uint nIcons);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        /// <summary>
        /// 从exe文件中提取图标
        /// </summary>
        /// <param name="exePath">exe文件路径</param>
        /// <returns>提取的图标，如果没有图标则返回null</returns>
        public static ImageSource ExtractIconFromExe(string exePath)
        {
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                return null;

            try
            {
                // 首先尝试获取资源中所有图标句柄，选择最大尺寸的图标以获得更高的清晰度
                int count = (int)ExtractIconEx(exePath, -1, null, null, 0);
                if (count > 0)
                {
                    IntPtr[] largeIcons = new IntPtr[count];
                    IntPtr[] smallIcons = new IntPtr[count];
                    uint extracted = ExtractIconEx(exePath, 0, largeIcons, smallIcons, (uint)count);

                    Icon bestIcon = null;
                    int bestSize = 0;

                    for (int i = 0; i < extracted; i++)
                    {
                        IntPtr h = largeIcons[i];
                        if (h == IntPtr.Zero) continue;

                        try
                        {
                            using (Icon ico = Icon.FromHandle(h))
                            {
                                int size = Math.Max(ico.Width, ico.Height);
                                if (size > bestSize)
                                {
                                    bestSize = size;
                                    // clone icon to keep it after DestroyIcon
                                    bestIcon = (Icon)ico.Clone();
                                }
                            }
                        }
                        catch { }
                        finally
                        {
                            // 释放从 ExtractIconEx 返回的句柄，克隆的副本保存在 bestIcon
                            DestroyIcon(h);
                        }
                    }

                    if (bestIcon != null)
                    {
                        try
                        {
                            // 根据需要设置目标像素大小（使用较大的尺寸以保证清晰度）
                            int target = Math.Max(100, bestSize); // 至少100，或者使用资源原始尺寸
                            ImageSource imageSource = Imaging.CreateBitmapSourceFromHIcon(
                                bestIcon.Handle,
                                Int32Rect.Empty,
                                BitmapSizeOptions.FromWidthAndHeight(target, target));

                            bestIcon.Dispose();
                            return imageSource;
                        }
                        catch { bestIcon.Dispose(); }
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
                IntPtr hImg = SHGetFileInfo(exePath, 0, ref shinfo, (uint)Marshal.SizeOf(shinfo), SHGFI_ICON | SHGFI_LARGEICON);

                if (hImg != IntPtr.Zero && shinfo.hIcon != IntPtr.Zero)
                {
                    Icon defaultIcon = Icon.FromHandle(shinfo.hIcon);
                    ImageSource imageSource = Imaging.CreateBitmapSourceFromHIcon(
                        defaultIcon.Handle,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());

                    DestroyIcon(shinfo.hIcon);
                    return imageSource;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"获取默认图标失败: {ex.Message}");
            }

            return null;
        }

        // Windows API 结构体和常量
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

        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        private const uint SHGFI_ICON = 0x000000100;
        private const uint SHGFI_LARGEICON = 0x000000000;
        private const uint SHGFI_SMALLICON = 0x000000001;
    }
}