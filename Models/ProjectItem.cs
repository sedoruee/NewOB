using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace NewOB.Models
{
    public enum ProjectStatus { Wishlist, Ongoing, Completed }

    public class ProjectItem : INotifyPropertyChanged
    {
        private string? _id;
        private string? _title;
        private string? _link;
        private string? _type;
        private string? _category;
        private string? _synopsis;
        private string? _rating;
        private DateTime? _startTime;
        private DateTime? _endTime;
        private string? _timeSpent;
        private List<string> _tags = new List<string>();
        private string? _evaluation;
        private string? _imagePath;
        private string? _filePath;

        public string? Id { get => _id; set => SetProperty(ref _id, value); }
        public string? Title { get => _title; set => SetProperty(ref _title, value); }
        public string? Link { get => _link; set => SetProperty(ref _link, value); }
        public string? Type { get => _type; set => SetProperty(ref _type, value); }
        public string? Category { get => _category; set => SetProperty(ref _category, value); }
        public string? Synopsis { get => _synopsis; set => SetProperty(ref _synopsis, value); }
        public string? Rating { get => _rating; set => SetProperty(ref _rating, value); }
        public string? TimeSpent { get => _timeSpent; set => SetProperty(ref _timeSpent, value); }
        public string? Evaluation { get => _evaluation; set => SetProperty(ref _evaluation, value); }
        public string? ImagePath { get => _imagePath; set { _imagePath = value; OnPropertyChanged(); } }
        public string? FilePath { get => _filePath; set { _filePath = value; OnPropertyChanged(); } }
        public List<string> Tags { get => _tags; set => SetProperty(ref _tags, value); }

        public DateTime? StartTime
        {
            get => _startTime;
            set
            {
                if (SetProperty(ref _startTime, value))
                {
                    OnPropertyChanged(nameof(Status));
                }
            }
        }

        public DateTime? EndTime
        {
            get => _endTime;
            set
            {
                if (SetProperty(ref _endTime, value))
                {
                    OnPropertyChanged(nameof(Status));
                }
            }
        }

        public ProjectStatus Status
        {
            get
            {
                if (EndTime.HasValue) return ProjectStatus.Completed;
                if (StartTime.HasValue) return ProjectStatus.Ongoing;
                return ProjectStatus.Wishlist;
            }
        }

        public string TagsAsYamlString
        {
            get
            {
                if (Tags == null || !Tags.Any()) return string.Empty;
                return string.Join("\n", Tags.Select(t => $"  - {t}"));
            }
            set
            {
                var newTags = value.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                                   .Select(line => line.Trim())
                                   .Where(line => line.StartsWith("-"))
                                   .Select(line => line.Substring(1).Trim())
                                   .ToList();

                if (!Tags.SequenceEqual(newTags))
                {
                    Tags = newTags;
                    OnPropertyChanged(nameof(Tags));
                    OnPropertyChanged(nameof(TagsAsYamlString));
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected bool SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string propertyName = "")
        {
            if (EqualityComparer<T>.Default.Equals(backingStore, value)) return false;
            backingStore = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}