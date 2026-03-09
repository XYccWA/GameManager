using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace GameManager
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 创建必要的目录
            CreateApplicationDirectories();

            // 处理未捕获的异常
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
        }

        private void CreateApplicationDirectories()
        {
            try
            {
                string appDataPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "GameManager"
                );

                string iconsPath = Path.Combine(appDataPath, "Icons");
                string dataPath = Path.Combine(appDataPath, "Data");

                Directory.CreateDirectory(appDataPath);
                Directory.CreateDirectory(iconsPath);
                Directory.CreateDirectory(dataPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"创建应用目录失败：{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show($"发生未处理的异常：{e.Exception.Message}\n\n详细信息：{e.Exception.StackTrace}",
                "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }

        private void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                MessageBox.Show($"发生致命错误：{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}