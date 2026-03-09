using System;
using System.ComponentModel;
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

        public bool IsFileExists
        {
            get { return !string.IsNullOrEmpty(_filePath) && System.IO.File.Exists(_filePath); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public object Clone()
        {
            return new GameItem
            {
                DisplayName = this.DisplayName,
                FilePath = this.FilePath,
                IconPath = this.IconPath,
                DateAdded = this.DateAdded,
                AutoExtractIcon = this.AutoExtractIcon
            };
        }
    }
}