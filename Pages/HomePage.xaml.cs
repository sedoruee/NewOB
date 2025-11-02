using NewOB.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace NewOB.Pages
{
    public partial class HomePage : Page, INotifyPropertyChanged
    {
        private List<ProjectItem> _allProjects = new List<ProjectItem>();
        public ObservableCollection<ProjectItem> Projects { get; set; }
        private DispatcherTimer _autoSaveTimer;
        private ProjectItem? _selectedProject;
        private object? _currentStatusFilter = ProjectStatus.Ongoing;

        public ProjectItem? SelectedProject
        {
            get => _selectedProject;
            set
            {
                if (_selectedProject != null) _selectedProject.PropertyChanged -= SelectedProject_PropertyChanged;
                _selectedProject = value;
                if (_selectedProject != null) _selectedProject.PropertyChanged += SelectedProject_PropertyChanged;
                OnPropertyChanged();
            }
        }

        public HomePage()
        {
            InitializeComponent();
            this.DataContext = this;
            Projects = new ObservableCollection<ProjectItem>();
            ProjectsControl.ItemsSource = Projects;

            _autoSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(750) };
            _autoSaveTimer.Tick += AutoSaveTimer_Tick;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e) { LoadAllProjects(); }
        private void SelectedProject_PropertyChanged(object? sender, PropertyChangedEventArgs e) { _autoSaveTimer.Stop(); _autoSaveTimer.Start(); }
        private void AutoSaveTimer_Tick(object? sender, EventArgs e) { _autoSaveTimer.Stop(); AutoSaveSelectedProject(); }

        private void LoadAllProjects()
        {
            _allProjects.Clear();
            SelectedProject = null;

            string notesDirectory = @"D:\Obsidian\藏书阁\阅读";
            string attachmentsDirectory = @"D:\Obsidian\藏书阁\阅读附件";
            if (!Directory.Exists(notesDirectory)) return;

            foreach (var mdFile in Directory.GetFiles(notesDirectory, "*.md"))
            {
                try
                {
                    var (yamlPart, _) = SplitYamlAndMarkdown(File.ReadAllText(mdFile));
                    if (string.IsNullOrWhiteSpace(yamlPart)) continue;

                    var project = new ProjectItem { FilePath = mdFile };
                    project.Id = ParseYamlValue(yamlPart, "ID");
                    project.Title = ParseYamlValue(yamlPart, "标题");
                    project.Link = ParseYamlValue(yamlPart, "链接");
                    project.Type = ParseYamlValue(yamlPart, "类型");
                    project.Category = ParseYamlValue(yamlPart, "种类");
                    project.Synopsis = ParseYamlValue(yamlPart, "简介");
                    project.Rating = ParseYamlValue(yamlPart, "评分");
                    project.TimeSpent = ParseYamlValue(yamlPart, "用时");
                    project.Evaluation = ParseYamlValue(yamlPart, "评价");

                    if (DateTime.TryParse(ParseYamlValue(yamlPart, "开始时间"), out var startTime)) project.StartTime = startTime;
                    if (DateTime.TryParse(ParseYamlValue(yamlPart, "结束时间"), out var endTime)) project.EndTime = endTime;

                    project.Tags = ParseYamlTagList(yamlPart);

                    if (!string.IsNullOrEmpty(project.Id) && !string.IsNullOrEmpty(project.Title))
                    {
                        project.ImagePath = FindFirstImageInDirectory(Path.Combine(attachmentsDirectory, project.Id));
                        _allProjects.Add(project);
                    }
                }
                catch (Exception ex) { Console.WriteLine($"处理文件 {Path.GetFileName(mdFile)} 时出错: {ex.Message}"); }
            }

            _allProjects = _allProjects.OrderByDescending(p => p.StartTime).ToList();
            PopulateFilterControls();
            ApplyFilters();
        }

        private void PopulateFilterControls()
        {
            var types = _allProjects.Select(p => p.Type).Where(t => !string.IsNullOrEmpty(t)).Distinct().OrderBy(t => t).ToList();
            var categories = _allProjects.Select(p => p.Category).Where(c => !string.IsNullOrEmpty(c)).Distinct().OrderBy(c => c).ToList();
            types.Insert(0, "所有类型");
            categories.Insert(0, "所有种类");
            TypeComboBox.ItemsSource = types;
            CategoryComboBox.ItemsSource = categories;
            TypeComboBox.SelectedIndex = 0;
            CategoryComboBox.SelectedIndex = 0;
        }

        private void ApplyFilters()
        {
            IEnumerable<ProjectItem> filteredList = _allProjects;

            // 1. 按搜索框文本筛选
            string searchText = SearchTextBox.Text;
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filteredList = filteredList.Where(p => p.Title != null && p.Title.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            // 2. 按状态筛选
            if (_currentStatusFilter is ProjectStatus status)
            {
                filteredList = filteredList.Where(p => p.Status == status);
            }

            // 3. 按类型筛选
            if (TypeComboBox.SelectedIndex > 0 && TypeComboBox.SelectedItem is string selectedType)
            {
                filteredList = filteredList.Where(p => p.Type == selectedType);
            }

            // 4. 按种类筛选
            if (CategoryComboBox.SelectedIndex > 0 && CategoryComboBox.SelectedItem is string selectedCategory)
            {
                filteredList = filteredList.Where(p => p.Category == selectedCategory);
            }

            Projects.Clear();
            foreach (var project in filteredList)
            {
                Projects.Add(project);
            }

            if (Projects.Any())
            {
                if (SelectedProject == null || !Projects.Contains(SelectedProject))
                {
                    SelectedProject = Projects.First();
                }
            }
            else
            {
                SelectedProject = null;
            }

            UpdateStatusButtonStyles();
        }

        #region Event Handlers

        private void StatusFilter_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button clickedButton)
            {
                _currentStatusFilter = clickedButton.Tag;
                if (clickedButton.Tag?.ToString() == "All")
                {
                    _currentStatusFilter = null;
                }
                ApplyFilters();
            }
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (this.IsLoaded)
            {
                ApplyFilters();
            }
        }

        // 新增：搜索框文本变化事件
        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (this.IsLoaded)
            {
                ApplyFilters();
            }
        }

        // 新增：日期选择器默认值事件处理
        private void DatePicker_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is DatePicker picker && picker.SelectedDate == null)
            {
                picker.SelectedDate = DateTime.Today;
            }
        }

        private void ProjectItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is ProjectItem clickedProject)
            {
                SelectedProject = clickedProject;
            }
        }

        #endregion

        private void UpdateStatusButtonStyles()
        {
            var buttons = new[] { BtnStatusAll, BtnStatusOngoing, BtnStatusCompleted, BtnStatusWishlist };
            foreach (var button in buttons)
            {
                bool isActive = (_currentStatusFilter == null && button.Tag?.ToString() == "All") ||
                                (_currentStatusFilter != null && _currentStatusFilter.Equals(button.Tag));

                button.Background = isActive ? new SolidColorBrush(Colors.DodgerBlue) : new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0));
                button.Foreground = isActive ? Brushes.White : Brushes.Black;
            }
        }

        #region Save & Parsers

        private void AutoSaveSelectedProject()
        {
            if (SelectedProject == null || string.IsNullOrEmpty(SelectedProject.FilePath)) return;
            try
            {
                string filePath = SelectedProject.FilePath;
                var (_, markdownPart) = SplitYamlAndMarkdown(File.ReadAllText(filePath));
                var yamlBuilder = new StringBuilder();
                yamlBuilder.AppendLine($"ID: {SelectedProject.Id}");
                yamlBuilder.AppendLine($"标题: {SelectedProject.Title}");
                yamlBuilder.AppendLine($"链接: {SelectedProject.Link}");
                yamlBuilder.AppendLine($"类型: {SelectedProject.Type}");
                yamlBuilder.AppendLine($"种类: {SelectedProject.Category}");
                yamlBuilder.AppendLine($"简介: {SelectedProject.Synopsis}");
                yamlBuilder.AppendLine($"评分: {SelectedProject.Rating}");
                yamlBuilder.AppendLine($"开始时间: {SelectedProject.StartTime?.ToString("yyyy-MM-dd")}");
                yamlBuilder.AppendLine($"结束时间: {SelectedProject.EndTime?.ToString("yyyy-MM-dd")}");
                yamlBuilder.AppendLine($"用时: {SelectedProject.TimeSpent}");
                yamlBuilder.AppendLine("tags:");
                if (SelectedProject.Tags != null)
                {
                    foreach (var tag in SelectedProject.Tags) { yamlBuilder.AppendLine($"  - {tag}"); }
                }
                yamlBuilder.AppendLine($"评价: {SelectedProject.Evaluation}");
                string newYamlPart = yamlBuilder.ToString();
                string newContent = $"---\n{newYamlPart}---\n{markdownPart}";
                File.WriteAllText(filePath, newContent);
                Console.WriteLine($"自动保存成功: {Path.GetFileName(filePath)}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"自动保存失败: {ex.Message}");
            }
        }

        private string ParseYamlValue(string yamlText, string key)
        {
            var match = Regex.Match(yamlText, $@"^{key}\s*:\s*(.*)", RegexOptions.Multiline);
            return match.Success ? match.Groups[1].Value.Trim() : string.Empty;
        }

        private List<string> ParseYamlTagList(string yamlText)
        {
            var tags = new List<string>();
            var match = Regex.Match(yamlText, @"^tags:\s*\r?\n((?:^\s+-\s*.*\r?\n?)*)", RegexOptions.Multiline);
            if (match.Success)
            {
                string tagBlock = match.Groups[1].Value;
                var tagLines = tagBlock.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in tagLines)
                {
                    var tagMatch = Regex.Match(line, @"^\s*-\s*(.*)");
                    if (tagMatch.Success) { tags.Add(tagMatch.Groups[1].Value.Trim()); }
                }
            }
            return tags;
        }

        private (string yaml, string markdown) SplitYamlAndMarkdown(string fileContent)
        {
            var match = Regex.Match(fileContent, @"^---\s*\r?\n(.*?)\r?\n---\s*\r?\n(.*)", RegexOptions.Singleline);
            if (match.Success)
            {
                return (match.Groups[1].Value.Trim(), match.Groups[2].Value.Trim());
            }
            return (string.Empty, fileContent);
        }

        private string? FindFirstImageInDirectory(string directoryPath)
        {
            if (!Directory.Exists(directoryPath)) return null;
            var imageExtensions = new[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif" };
            try
            {
                return Directory.EnumerateFiles(directoryPath).FirstOrDefault(file => imageExtensions.Contains(Path.GetExtension(file)?.ToLowerInvariant()));
            }
            catch { return null; }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }
}