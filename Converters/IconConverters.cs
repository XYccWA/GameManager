using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GameManager.Converters
{
    public class IconPathConverter : IValueConverter
    {
        private static BitmapImage? _defaultIcon;
        private static readonly object _lock = new object();

        private static BitmapImage DefaultIcon
        {
            get
            {
                lock (_lock)
                {
                    if (_defaultIcon == null)
                    {
                        try
                        {
                            _defaultIcon = new BitmapImage();
                            _defaultIcon.BeginInit();
                            _defaultIcon.UriSource = new Uri("pack://application:,,,/Resources/default_game_icon.png");
                            _defaultIcon.CacheOption = BitmapCacheOption.OnLoad;
                            _defaultIcon.EndInit();
                        }
                        catch
                        {
                            _defaultIcon = CreateFallbackIcon();
                        }
                    }
                    return _defaultIcon;
                }
            }
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string iconPath = value as string;

            if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
            {
                try
                {
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(iconPath);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    return bitmap;
                }
                catch
                {
                    // 加载失败时返回默认图标
                }
            }

            return DefaultIcon;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        private static BitmapImage CreateFallbackIcon()
        {
            // 创建一个简单的默认图标
            var drawingVisual = new DrawingVisual();
            using (var context = drawingVisual.RenderOpen())
            {
                context.DrawRectangle(
                    Brushes.Gray,
                    new System.Windows.Media.Pen(Brushes.DarkGray, 1),
                    new System.Windows.Rect(0, 0, 48, 48)
                );

                // 添加游戏手柄图案
                context.DrawEllipse(
                    Brushes.LightGray,
                    null,
                    new System.Windows.Point(24, 24),
                    15, 15
                );
            }

            var bitmap = new RenderTargetBitmap(48, 48, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(drawingVisual);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                stream.Position = 0;

                var result = new BitmapImage();
                result.BeginInit();
                result.StreamSource = stream;
                result.CacheOption = BitmapCacheOption.OnLoad;
                result.EndInit();
                return result;
            }
        }
    }

    public class IconSourceConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string iconPath = value as string;

            if (string.IsNullOrEmpty(iconPath))
                return "使用默认图标";

            if (iconPath.Contains("GameManager") && iconPath.Contains("Icons") && iconPath.EndsWith(".png"))
                return "自动提取图标";

            if (File.Exists(iconPath))
            {
                string ext = Path.GetExtension(iconPath).ToLower();
                return ext switch
                {
                    ".ico" => "自定义图标 (.ico)",
                    ".png" => "自定义图标 (.png)",
                    ".jpg" or ".jpeg" => "自定义图标 (.jpg)",
                    ".bmp" => "自定义图标 (.bmp)",
                    _ => "自定义图标"
                };
            }

            return "图标文件不存在";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class FileExistsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string filePath = value as string;
            return !string.IsNullOrEmpty(filePath) && File.Exists(filePath);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}