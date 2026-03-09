using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Xml.Serialization;
using Microsoft.Win32;
using GameManager.Models;
using GameManager.Windows;

namespace GameManager
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<GameItem> _games;
        private string _dataFilePath;
        private ICollectionView _gamesView;

        public MainWindow()
        {
            InitializeComponent();
            _games = new ObservableCollection<GameItem>();
            _dataFilePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "GameManager",
                "Data",
                "games.xml"
            );

            LoadGames();
            SetupFiltering();
            UpdateStatusBar();
        }

        private void SetupFiltering()
        {
            _gamesView = CollectionViewSource.GetDefaultView(_games);
            _gamesView.Filter = FilterGames;
        }

        private bool FilterGames(object item)
        {
            if (item is GameItem game)
            {
                // 搜索过滤
                bool matchesSearch = string.IsNullOrEmpty(txtSearch.Text) ||
                    game.DisplayName?.IndexOf(txtSearch.Text, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    game.FilePath?.IndexOf(txtSearch.Text, StringComparison.OrdinalIgnoreCase) >= 0;

                // 分类过滤
                bool matchesCategory = cmbCategoryFilter.SelectedItem is ComboBoxItem selectedItem &&
                    (selectedItem.Content.ToString() == "所有分类" ||
                     game.Category == selectedItem.Content.ToString());

                return matchesSearch && matchesCategory;
            }
            return false;
        }

        private void AddGame_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new EditGameWindow();
            if (editWindow.ShowDialog() == true)
            {
                _games.Add(editWindow.GameItem);
                SaveGames();
                UpdateStatusBar();
                _gamesView.Refresh();
                txtStatus.Text = $"游戏 '{editWindow.GameItem.DisplayName}' 已添加";
            }
        }

        private void EditGame_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var gameItem = button?.Tag as GameItem;

            if (gameItem != null)
            {
                var editWindow = new EditGameWindow(gameItem);
                if (editWindow.ShowDialog() == true)
                {
                    // 更新原对象
                    var index = _games.IndexOf(gameItem);
                    if (index >= 0)
                    {
                        _games[index] = editWindow.GameItem;
                    }

                    SaveGames();
                    _gamesView.Refresh();
                    txtStatus.Text = $"游戏 '{gameItem.DisplayName}' 已更新";
                }
            }
        }

        private void RemoveGame_Click(object sender, RoutedEventArgs e)
        {
            var selectedGame = lstGames.SelectedItem as GameItem;
            if (selectedGame != null)
            {
                var result = MessageBox.Show(
                    $"确定要删除游戏 '{selectedGame.DisplayName}' 吗？\n此操作不可恢复。",
                    "确认删除",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                );

                if (result == MessageBoxResult.Yes)
                {
                    _games.Remove(selectedGame);
                    SaveGames();
                    UpdateStatusBar();
                    _gamesView.Refresh();
                    txtStatus.Text = $"游戏 '{selectedGame.DisplayName}' 已删除";
                }
            }
            else
            {
                MessageBox.Show("请先选择一个游戏！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void LaunchGame_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var gameItem = button?.Tag as GameItem;

            if (gameItem != null)
            {
                try
                {
                    if (File.Exists(gameItem.FilePath))
                    {
                        Process.Start(gameItem.FilePath);
                        gameItem.RecordLaunch();
                        SaveGames();
                        UpdateStatusBar();
                        txtStatus.Text = $"正在启动 '{gameItem.DisplayName}'...";
                    }
                    else
                    {
                        var result = MessageBox.Show(
                            $"游戏文件不存在：\n{gameItem.FilePath}\n\n是否要重新选择文件路径？",
                            "文件不存在",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Error
                        );

                        if (result == MessageBoxResult.Yes)
                        {
                            EditGame_Click(sender, e);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"启动游戏时发生错误：{ex.Message}", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadGames();
            _gamesView.Refresh();
            txtStatus.Text = "列表已刷新";
        }

        private void txtSearch_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            _gamesView?.Refresh();
        }

        private void cmbCategoryFilter_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            _gamesView?.Refresh();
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

                lstGames.ItemsSource = _games;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载游戏列表失败：{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                _games = new ObservableCollection<GameItem>();
                lstGames.ItemsSource = _games;
            }
        }

        private void SaveGames()
        {
            try
            {
                // 确保目录存在
                string directory = Path.GetDirectoryName(_dataFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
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
                MessageBox.Show($"保存游戏列表失败：{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateStatusBar()
        {
            txtGameCount.Text = $"游戏数量: {_games.Count}";

            int totalLaunches = _games.Sum(g => g.LaunchCount);
            txtTotalLaunches.Text = $"总启动次数: {totalLaunches}";
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            SaveGames();
            base.OnClosing(e);
        }
    }
}