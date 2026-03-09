using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;

namespace GameManager.Models
{
    public class GameItem : INotifyPropertyChanged, ICloneable
    {
        private string _displayName;
        private string _filePath;
        private string _iconPath;
        private DateTime _dateAdded;
        private bool _autoExtractIcon;
        private string _category;
        private string _description;
        private int _launchCount;
        private DateTime? _lastLaunched;

        public GameItem()
        {
            _dateAdded = DateTime.Now;
            _autoExtractIcon = true;
            _launchCount = 0;
        }

        public string DisplayName
        {
            get { return _displayName; }
            set
            {
                _displayName = value;
                OnPropertyChanged();
            }
        }

        public string FilePath
        {
            get { return _filePath; }
            set
            {
                _filePath = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsFileExists));
                OnPropertyChanged(nameof(FileExtension));
                OnPropertyChanged(nameof(FileName));
            }
        }

        public string IconPath
        {
            get { return _iconPath; }
            set
            {
                _iconPath = value;
                OnPropertyChanged();
            }
        }

        public DateTime DateAdded
        {
            get { return _dateAdded; }
            set
            {
                _dateAdded = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DateAddedFormatted));
            }
        }

        public bool AutoExtractIcon
        {
            get { return _autoExtractIcon; }
            set
            {
                _autoExtractIcon = value;
                OnPropertyChanged();
            }
        }

        public string Category
        {
            get { return _category; }
            set
            {
                _category = value;
                OnPropertyChanged();
            }
        }

        public string Description
        {
            get { return _description; }
            set
            {
                _description = value;
                OnPropertyChanged();
            }
        }

        public int LaunchCount
        {
            get { return _launchCount; }
            set
            {
                _launchCount = value;
                OnPropertyChanged();
            }
        }

        public DateTime? LastLaunched
        {
            get { return _lastLaunched; }
            set
            {
                _lastLaunched = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(LastLaunchedFormatted));
            }
        }

        // 计算属性
        public bool IsFileExists => !string.IsNullOrEmpty(_filePath) && File.Exists(_filePath);

        public string FileExtension => !string.IsNullOrEmpty(_filePath) ?
            Path.GetExtension(_filePath).ToUpper() : string.Empty;

        public string FileName => !string.IsNullOrEmpty(_filePath) ?
            Path.GetFileName(_filePath) : string.Empty;

        public string DateAddedFormatted => _dateAdded.ToString("yyyy-MM-dd HH:mm");

        public string LastLaunchedFormatted => _lastLaunched?.ToString("yyyy-MM-dd HH:mm") ?? "从未启动";

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public object Clone()
        {
            return new GameItem
            {
                DisplayName = this.DisplayName,
                FilePath = this.FilePath,
                IconPath = this.IconPath,
                DateAdded = this.DateAdded,
                AutoExtractIcon = this.AutoExtractIcon,
                Category = this.Category,
                Description = this.Description,
                LaunchCount = this.LaunchCount,
                LastLaunched = this.LastLaunched
            };
        }

        public void RecordLaunch()
        {
            LaunchCount++;
            LastLaunched = DateTime.Now;
        }
    }
}