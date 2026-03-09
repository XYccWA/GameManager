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

        static IconPathConverter()
        {
            try
            {
                // 尝试加载默认图标
                var uri = new Uri("pack://application:,,,/Resources/default_game_icon.png");
                _defaultIcon = new BitmapImage(uri);
            }
            catch
            {
                _defaultIcon = null;
            }
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string? iconPath = value as string;

            if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
            {
                try
                {
                    // 如果是可执行文件，尝试使用 IconHelper 提取高质量图标
                    if (iconPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        var hi = GameManager.Helpers.IconHelper.ExtractIconFromExe(iconPath);
                        if (hi != null) return hi;
                    }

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

            return _defaultIcon ?? GetFallbackIcon();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        private ImageSource GetFallbackIcon()
        {
            // 创建一个简单的默认图标
            DrawingGroup drawingGroup = new DrawingGroup();
            drawingGroup.Children.Add(
                new GeometryDrawing(
                    Brushes.Gray,
                    new Pen(Brushes.DarkGray, 1),
                    new RectangleGeometry(new System.Windows.Rect(0, 0, 48, 48))
                )
            );

            // 添加一个简单的游戏手柄形状
            GeometryGroup gamepadGeometry = new GeometryGroup();
            gamepadGeometry.Children.Add(new RectangleGeometry(new System.Windows.Rect(8, 18, 32, 12)));
            gamepadGeometry.Children.Add(new EllipseGeometry(new System.Windows.Point(18, 24), 4, 4));
            gamepadGeometry.Children.Add(new EllipseGeometry(new System.Windows.Point(30, 24), 4, 4));

            drawingGroup.Children.Add(
                new GeometryDrawing(
                    Brushes.White,
                    new Pen(Brushes.White, 1),
                    gamepadGeometry
                )
            );

            return new DrawingImage(drawingGroup);
        }
    }

    public class IconSourceConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string? iconPath = value as string;

            if (string.IsNullOrEmpty(iconPath))
                return "使用默认图标";

            // 检查是否是自动提取的图标（存储在AppData目录中）
            if (iconPath.Contains("GameManager") && iconPath.Contains("Icons") && iconPath.EndsWith(".png"))
                return "自动提取图标";

            return "自定义图标";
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
            if (value is bool exists)
            {
                return exists ? "文件存在" : "文件不存在";
            }
            return "未知状态";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class FileExistsColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool exists && exists)
            {
                return new SolidColorBrush(Color.FromRgb(39, 174, 96)); // 绿色
            }
            return new SolidColorBrush(Color.FromRgb(231, 76, 60)); // 红色
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}