using GameManager.Models;
// using GameManager.Windows; // EditGameWindow removed; inline editor used instead
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Xml.Serialization;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;

namespace GameManager
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<GameItem> _games;
        private ObservableCollection<object> _displayItems;
        private readonly object _addPlaceholder = new object();
        private string _dataFilePath;
        private string _bgConfigPath;
        private string _currentBackgroundPath;

        public MainWindow()
        {
            InitializeComponent();
            // icon loading removed: left-top manager icon is no longer used
            _games = new ObservableCollection<GameItem>();
            _displayItems = new ObservableCollection<object>();

            _dataFilePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "GameManager",
                "games.xml"
            );

            // background config path
            _bgConfigPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "GameManager",
                "background.txt"
            );

            LoadGames();
            LoadBackground();
        }

        // Inline editor button handlers
        private void Inline_BrowseFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            dlg.Filter = "Executable files|*.exe;*.lnk|All files|*.*";
            if (dlg.ShowDialog() == true)
            {
                txtInlinePath.Text = dlg.FileName;
                btnInlineExtract.IsEnabled = File.Exists(dlg.FileName);
                if (chkInlineAutoExtract.IsChecked == true)
                {
                    var img = GameManager.Helpers.IconHelper.ExtractIconFromExe(dlg.FileName);
                    if (img != null)
                    {
                        imgInlineIcon.Source = img;
                        txtInlineIconInfo.Text = "自动提取图标";
                        txtInlineIconPath.Text = string.Empty;
                    }
                }
            }
        }

        private void Inline_ExtractIcon_Click(object sender, RoutedEventArgs e)
        {
            var path = txtInlinePath.Text;
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                var img = GameManager.Helpers.IconHelper.ExtractIconFromExe(path);
                if (img != null)
                {
                    imgInlineIcon.Source = img;
                    txtInlineIconInfo.Text = "已提取图标（自动）";
                    txtInlineIconPath.Text = string.Empty;
                }
            }
        }

        private void Inline_BrowseIcon_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            dlg.Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp;*.ico|All files|*.*";
            if (dlg.ShowDialog() == true)
            {
                txtInlineIconPath.Text = dlg.FileName;
                var img = GameManager.Helpers.IconHelper.LoadImageFromFile(dlg.FileName);
                if (img != null) imgInlineIcon.Source = img;
                txtInlineIconInfo.Text = "自定义图标";
                chkInlineAutoExtract.IsChecked = false;
            }
        }

        private void Inline_Save_Click(object sender, RoutedEventArgs e)
        {
            // validate
            var name = txtInlineName.Text?.Trim();
            var path = txtInlinePath.Text?.Trim();
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(path))
            {
                MessageBox.Show("请填写名称和路径。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!File.Exists(path))
            {
                MessageBox.Show("所选路径不存在。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (_editingItem == null)
            {
                // add new
                var newGame = new GameItem
                {
                    DisplayName = name,
                    FilePath = path,
                    IconPath = string.IsNullOrEmpty(txtInlineIconPath.Text) ? null : txtInlineIconPath.Text
                };

                // insert into saved games at front
                _games.Insert(0, newGame);
                SaveGames();

                int idx = _displayItems.IndexOf(_addPlaceholder);
                if (idx >= 0)
                {
                    _displayItems[idx] = newGame;
                    _displayItems.Insert(idx + 1, _addPlaceholder);
                }
                else
                {
                    _displayItems.Insert(0, newGame);
                    _displayItems.Insert(0, _addPlaceholder);
                }
            }
            else
            {
                // edit existing
                _editingItem.DisplayName = name;
                _editingItem.FilePath = path;
                _editingItem.IconPath = string.IsNullOrEmpty(txtInlineIconPath.Text) ? null : txtInlineIconPath.Text;
                CollectionViewSource.GetDefaultView(lstGames.ItemsSource).Refresh();
            }

            SaveGames();
            editorPanel.Visibility = Visibility.Collapsed;
        }

        private void Inline_Cancel_Click(object sender, RoutedEventArgs e)
        {
            editorPanel.Visibility = Visibility.Collapsed;
        }

        // Settings (hamburger) menu actions for selected item
        private void Settings_EditSelected_Click(object sender, RoutedEventArgs e)
        {
            var selected = lstGames.SelectedItem as GameItem;
            if (selected == null)
            {
                MessageBox.Show("请先选择一个游戏图标。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            ShowInlineEditorForEdit(selected);
        }

        private void Settings_DeleteSelected_Click(object sender, RoutedEventArgs e)
        {
            var selected = lstGames.SelectedItem as GameItem;
            if (selected == null)
            {
                MessageBox.Show("请先选择一个游戏图标。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"确定要删除游戏 '{selected.DisplayName}' 吗？",
                "确认删除",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question
            );

            if (result == MessageBoxResult.Yes)
            {
                _games.Remove(selected);
                _displayItems.Remove(selected);

                if (!_displayItems.Contains(_addPlaceholder))
                    _displayItems.Insert(0, _addPlaceholder);

                SaveGames();
            }
        }

        

        private void AddIcon_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                ShowInlineEditorForAdd();
                e.Handled = true;
            }
        }

        // Inline editor support
        private GameItem _editingItem = null; // null when adding

        private void ShowInlineEditorForAdd()
        {
            _editingItem = null;
            editorTitle.Text = "添加游戏";
            txtInlineName.Text = string.Empty;
            txtInlinePath.Text = string.Empty;
            txtInlineIconPath.Text = string.Empty;
            imgInlineIcon.Source = null;
            txtInlineIconInfo.Text = "将使用默认图标";
            btnInlineExtract.IsEnabled = false;
            chkInlineAutoExtract.IsChecked = true;
            editorPanel.Visibility = Visibility.Visible;
        }

        private void ShowInlineEditorForEdit(GameItem item)
        {
            if (item == null) return;
            _editingItem = item;
            editorTitle.Text = "编辑游戏";
            txtInlineName.Text = item.DisplayName;
            txtInlinePath.Text = item.FilePath;
            txtInlineIconPath.Text = item.IconPath ?? string.Empty;
            if (!string.IsNullOrEmpty(item.IconPath))
                imgInlineIcon.Source = GameManager.Helpers.IconHelper.LoadImageFromFile(item.IconPath) ?? GameManager.Helpers.IconHelper.ExtractIconFromExe(item.FilePath);
            else
                imgInlineIcon.Source = GameManager.Helpers.IconHelper.ExtractIconFromExe(item.FilePath);
            txtInlineIconInfo.Text = string.IsNullOrEmpty(item.IconPath) ? "自动提取图标" : "自定义图标";
            btnInlineExtract.IsEnabled = File.Exists(item.FilePath);
            chkInlineAutoExtract.IsChecked = string.IsNullOrEmpty(item.IconPath);
            editorPanel.Visibility = Visibility.Visible;
        }

        // EditGame_Click removed: inline editor replaces EditGameWindow usage

        // Allow dragging the window by the custom title bar; double-click toggles maximize
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            // Only allow dragging; disable double-click maximize to keep window size fixed
            if (e.ChangedButton == MouseButton.Left && e.ClickCount == 1)
            {
                try { this.DragMove(); } catch { }
            }
        }

        // Open settings menu on left click
        private void BtnSettings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (settingsPopup != null)
                {
                    // toggle popup
                    settingsPopup.PlacementTarget = btnSettings;
                    settingsPopup.IsOpen = !settingsPopup.IsOpen;
                }
            }
            catch { }
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        

        private void LaunchGame_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var gameItem = button?.Tag as GameItem;

            if (gameItem != null)
            {
                LaunchGameItem(gameItem);
            }
        }

        // 公用启动逻辑，以便图标双击和按钮都可使用
        private void LaunchGameItem(GameItem gameItem)
        {
            try
            {
                if (File.Exists(gameItem.FilePath))
                {
                    Process.Start(gameItem.FilePath);
                }
                else
                {
                    MessageBox.Show(
                        $"游戏文件不存在：\n{gameItem.FilePath}",
                        "错误",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"启动游戏时发生错误：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 图标：左键双击启动
        private void Icon_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.ClickCount == 2)
            {
                var fe = sender as FrameworkElement;
                var gameItem = fe?.DataContext as GameItem;
                if (gameItem != null)
                {
                    LaunchGameItem(gameItem);
                    e.Handled = true;
                }
            }
        }

        // 图标：右键打开编辑窗口（现在由 ContextMenu 管理）
        private void Icon_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Right)
            {
                // 标记为已处理，ContextMenu 会处理实际操作
                e.Handled = true;
            }
        }

        // ContextMenu 编辑项
        private void ContextMenu_Edit_Click(object sender, RoutedEventArgs e)
        {
            var mi = sender as MenuItem;
            var gameItem = mi?.CommandParameter as GameItem;
            if (gameItem == null) return;

            // open inline editor instead of separate window
            ShowInlineEditorForEdit(gameItem);
        }

        // ContextMenu 删除项
        private void ContextMenu_Delete_Click(object sender, RoutedEventArgs e)
        {
            var mi = sender as MenuItem;
            var gameItem = mi?.CommandParameter as GameItem;
            if (gameItem == null) return;

            var result = MessageBox.Show(
                $"确定要删除游戏 '{gameItem.DisplayName}' 吗？",
                "确认删除",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question
            );

            if (result == MessageBoxResult.Yes)
            {
                _games.Remove(gameItem);
                _displayItems.Remove(gameItem);
                // ensure there is a placeholder at the end
                if (!_displayItems.Contains(_addPlaceholder))
                    _displayItems.Add(_addPlaceholder);

                SaveGames();
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadGames();
        }

        private void LoadGames()
        {
            try
            {
                if (File.Exists(_dataFilePath))
                {
                    XmlSerializer serializer = new XmlSerializer(typeof(ObservableCollection<GameItem>));
                    using (StreamReader reader = new StreamReader(_dataFilePath))
                    {
                        _games = (ObservableCollection<GameItem>)serializer.Deserialize(reader);
                    }
                }
                else
                {
                    _games = new ObservableCollection<GameItem>();
                }

                // build display items so that games appear in the same order as the runtime
                // (oldest-added first), and the add-placeholder sits after the last game.
                _displayItems.Clear();
                // _games stores newest-first because we insert new games at index 0.
                // The visible order should be oldest-first, so reverse _games when building display.
                foreach (var g in System.Linq.Enumerable.Reverse(_games))
                    _displayItems.Add(g);

                // add the placeholder at the end
                _displayItems.Add(_addPlaceholder);

                lstGames.ItemsSource = _displayItems;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载游戏列表失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                _games = new ObservableCollection<GameItem>();
                _displayItems.Clear();
                _displayItems.Add(_addPlaceholder);
                lstGames.ItemsSource = _displayItems;
            }
        }

        private void SaveGames()
        {
            try
            {
                // 确保目录存在
                string directory = Path.GetDirectoryName(_dataFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                XmlSerializer serializer = new XmlSerializer(typeof(ObservableCollection<GameItem>));
                using (StreamWriter writer = new StreamWriter(_dataFilePath))
                {
                    serializer.Serialize(writer, _games);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存游戏列表失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 背景相关功能
        private void ChangeBackground_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            dlg.Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*";
            if (dlg.ShowDialog() == true)
            {
                var path = dlg.FileName;
                SetBackgroundFromPath(path);
                SaveBackground(path);
            }
        }

        private void ClearBackground_Click(object sender, RoutedEventArgs e)
        {
            _currentBackgroundPath = null;
            // set root border background to default color
            try { rootBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F0F0")); } catch { }
            try
            {
                if (File.Exists(_bgConfigPath)) File.Delete(_bgConfigPath);
            }
            catch { }
        }

        private void LoadBackground()
        {
            try
            {
                if (File.Exists(_bgConfigPath))
                {
                    var path = File.ReadAllText(_bgConfigPath).Trim();
                    if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    {
                        _currentBackgroundPath = path;
                        SetBackgroundFromPath(path);
                        return;
                    }
                }
            }
            catch { }

            // 默认背景
            try { rootBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F0F0")); } catch { }
        }

        private void SaveBackground(string path)
        {
            try
            {
                var dir = Path.GetDirectoryName(_bgConfigPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(_bgConfigPath, path ?? string.Empty);
            }
            catch { }
        }

        private void SetBackgroundFromPath(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    this.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F0F0"));
                    return;
                }

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.EndInit();

                var brush = new ImageBrush(bmp)
                {
                    Stretch = Stretch.UniformToFill,
                    AlignmentX = AlignmentX.Center,
                    AlignmentY = AlignmentY.Center
                };

                // set background on root border so rounded window shows it
                try { rootBorder.Background = brush; } catch { this.Background = brush; }
                _currentBackgroundPath = path;
            }
            catch
            {
                try { rootBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F0F0")); } catch { this.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0F0F0")); }
            }
        }
        // Note: GameItemTemplateSelector is implemented in GameItemTemplateSelector.cs
    }
}