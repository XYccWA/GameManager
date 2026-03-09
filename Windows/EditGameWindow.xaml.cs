using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GameManager.Models;
using GameManager.Helpers;

namespace GameManager.Windows
{
    public partial class EditGameWindow : Window
    {
        private GameItem _gameItem;
        private bool _isEditMode;
        private bool _isUpdatingFromAutoExtract = false;
        private string _tempIconPath;

        public GameItem GameItem
        {
            get { return _gameItem; }
        }

        public EditGameWindow(GameItem gameItem = null)
        {
            InitializeComponent();
            _isEditMode = gameItem != null;

            if (_isEditMode)
            {
                _gameItem = (GameItem)gameItem.Clone();
                this.Title = "编辑游戏信息";
            }
            else
            {
                _gameItem = new GameItem();
                this.Title = "添加新游戏";
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadGameData();
        }

        private void LoadGameData()
        {
            txtGameName.Text = _gameItem.DisplayName;
            txtGamePath.Text = _gameItem.FilePath;
            txtIconPath.Text = _gameItem.IconPath;
            txtDescription.Text = _gameItem.Description;
            chkAutoExtract.IsChecked = _gameItem.AutoExtractIcon;

            // 设置分类
            if (!string.IsNullOrEmpty(_gameItem.Category))
            {
                cmbCategory.Text = _gameItem.Category;
            }

            UpdateIconPreview();
            UpdateFileStatus();

            // 根据文件路径更新按钮状态
            btnExtractIcon.IsEnabled = !string.IsNullOrEmpty(txtGamePath.Text) &&
                                       File.Exists(txtGamePath.Text);
        }

        private void UpdateIconPreview()
        {
            ImageSource iconSource = null;

            if (!string.IsNullOrEmpty(txtIconPath.Text) && File.Exists(txtIconPath.Text))
            {
                iconSource = IconHelper.LoadImageFromFile(txtIconPath.Text);
                txtIconInfo.Text = "✅ 使用自定义图标";
                txtIconInfo.Foreground = System.Windows.Media.Brushes.Green;
            }
            else if (!string.IsNullOrEmpty(txtGamePath.Text) && File.Exists(txtGamePath.Text) &&
                     chkAutoExtract.IsChecked == true)
            {
                iconSource = IconHelper.GetExeDefaultIcon(txtGamePath.Text);
                txtIconInfo.Text = iconSource != null ?
                    "🔄 自动从exe提取图标" : "⚠️ 无法提取图标，将使用默认图标";
                txtIconInfo.Foreground = iconSource != null ?
                    System.Windows.Media.Brushes.Blue : System.Windows.Media.Brushes.Orange;
            }
            else
            {
                txtIconInfo.Text = "ℹ️ 将使用默认图标";
                txtIconInfo.Foreground = System.Windows.Media.Brushes.Gray;
            }

            imgIconPreview.Source = iconSource;
        }

        private void UpdateFileStatus()
        {
            if (!string.IsNullOrEmpty(txtGamePath.Text) && !File.Exists(txtGamePath.Text))
            {
                txtFileStatus.Visibility = Visibility.Visible;
            }
            else
            {
                txtFileStatus.Visibility = Visibility.Collapsed;
            }
        }

        private void BrowseFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "可执行文件 (*.exe)|*.exe|所有文件 (*.*)|*.*",
                Title = "选择游戏可执行文件",
                CheckFileExists = true
            };

            if (openFileDialog.ShowDialog() == true)
            {
                string oldPath = txtGamePath.Text;
                txtGamePath.Text = openFileDialog.FileName;
                btnExtractIcon.IsEnabled = true;
                UpdateFileStatus();

                // 如果游戏名称为空，自动填充文件名
                if (string.IsNullOrEmpty(txtGameName.Text))
                {
                    txtGameName.Text = Path.GetFileNameWithoutExtension(openFileDialog.FileName);
                }

                // 如果开启了自动提取图标，且路径发生变化，自动提取图标
                if (chkAutoExtract.IsChecked == true && oldPath != openFileDialog.FileName)
                {
                    AutoExtractIcon();
                }
            }
        }

        private void BrowseIcon_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "图片文件 (*.png;*.jpg;*.jpeg;*.ico;*.bmp)|*.png;*.jpg;*.jpeg;*.ico;*.bmp|所有文件 (*.*)|*.*",
                Title = "选择游戏图标",
                CheckFileExists = true
            };

            if (openFileDialog.ShowDialog() == true)
            {
                txtIconPath.Text = openFileDialog.FileName;
                UpdateIconPreview();
            }
        }

        private void ExtractIcon_Click(object sender, RoutedEventArgs e)
        {
            AutoExtractIcon();
        }

        private void AutoExtractIcon()
        {
            if (string.IsNullOrEmpty(txtGamePath.Text) || !File.Exists(txtGamePath.Text))
                return;

            try
            {
                _isUpdatingFromAutoExtract = true;

                // 提取图标
                var iconSource = IconHelper.GetExeDefaultIcon(txtGamePath.Text);

                if (iconSource != null)
                {
                    // 创建临时图标文件
                    string tempDir = Path.Combine(Path.GetTempPath(), "GameManager");
                    if (!Directory.Exists(tempDir))
                        Directory.CreateDirectory(tempDir);

                    _tempIconPath = Path.Combine(tempDir,
                        $"{Path.GetFileNameWithoutExtension(txtGamePath.Text)}_{DateTime.Now.Ticks}.png");

                    IconHelper.SaveImageSourceToFile(iconSource, _tempIconPath);
                    txtIconPath.Text = _tempIconPath;

                    txtIconInfo.Text = "✅ 已自动提取exe图标";
                    txtIconInfo.Foreground = System.Windows.Media.Brushes.Green;
                }
                else
                {
                    txtIconPath.Text = string.Empty;
                    txtIconInfo.Text = "⚠️ 无法从exe提取图标";
                    txtIconInfo.Foreground = System.Windows.Media.Brushes.Orange;
                }

                UpdateIconPreview();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"提取图标失败：{ex.Message}", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                _isUpdatingFromAutoExtract = false;
            }
        }

        private void chkAutoExtract_Checked(object sender, RoutedEventArgs e)
        {
            _gameItem.AutoExtractIcon = true;

            // 如果有游戏路径且没有自定义图标，自动提取图标
            if (!string.IsNullOrEmpty(txtGamePath.Text) &&
                File.Exists(txtGamePath.Text) &&
                string.IsNullOrEmpty(txtIconPath.Text))
            {
                AutoExtractIcon();
            }
            else
            {
                UpdateIconPreview();
            }
        }

        private void chkAutoExtract_Unchecked(object sender, RoutedEventArgs e)
        {
            _gameItem.AutoExtractIcon = false;
            UpdateIconPreview();
        }

        private void txtGamePath_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (!_isUpdatingFromAutoExtract)
            {
                UpdateIconPreview();
            }
            UpdateFileStatus();
        }

        private void OK_Click(object sender, RoutedEventArgs e)
        {
            // 验证输入
            if (string.IsNullOrWhiteSpace(txtGameName.Text))
            {
                MessageBox.Show("请输入游戏名称！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtGameName.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtGamePath.Text))
            {
                MessageBox.Show("请选择游戏文件！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!File.Exists(txtGamePath.Text))
            {
                var result = MessageBox.Show("游戏文件不存在，是否继续添加？", "提示",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.No)
                    return;
            }

            // 如果使用自定义图标，检查文件是否存在
            if (!string.IsNullOrEmpty(txtIconPath.Text) && !File.Exists(txtIconPath.Text))
            {
                var result = MessageBox.Show("图标文件不存在，是否继续？\n（将使用默认图标）", "提示",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.No)
                    return;

                txtIconPath.Text = string.Empty;
            }

            // 更新游戏信息
            _gameItem.DisplayName = txtGameName.Text.Trim();
            _gameItem.FilePath = txtGamePath.Text;
            _gameItem.IconPath = txtIconPath.Text;
            _gameItem.AutoExtractIcon = chkAutoExtract.IsChecked == true;
            _gameItem.Category = cmbCategory.Text;
            _gameItem.Description = txtDescription.Text;

            // 如果是临时图标，复制到应用数据目录
            if (!string.IsNullOrEmpty(_tempIconPath) && File.Exists(_tempIconPath))
            {
                string appDataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "GameManager",
                    "Icons"
                );

                if (!Directory.Exists(appDataDir))
                    Directory.CreateDirectory(appDataDir);

                string destPath = Path.Combine(appDataDir,
                    $"{Guid.NewGuid()}.png");

                try
                {
                    File.Copy(_tempIconPath, destPath, true);
                    _gameItem.IconPath = destPath;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"保存图标失败：{ex.Message}", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            // 清理临时文件
            if (!string.IsNullOrEmpty(_tempIconPath) && File.Exists(_tempIconPath))
            {
                try { File.Delete(_tempIconPath); } catch { }
            }
            base.OnClosed(e);
        }
    }
}