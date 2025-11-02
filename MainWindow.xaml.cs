using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using NewOB.Pages; // 确保引用了 Pages 命名空间

namespace NewOB
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window
    {
        // 用来追踪当前显示的月份
        private DateTime _currentDate;

        // 补全缺失的字段定义：
        // 这两个字段将持有 HomePage 和服务器的唯一实例，确保整个应用生命周期内共享
        private readonly HomePage _homePage;
        private readonly HttpCommandServer _server;

        public MainWindow()
        {
            InitializeComponent();
            _currentDate = DateTime.Today;

            Console.WriteLine("[MainWindow] MainWindow 构造函数开始执行。");

            // 1. 创建 HomePage 和服务器的实例
            _homePage = new HomePage();
            _server = new HttpCommandServer(_homePage);

            // 2. 修正 Frame 控件的名称，并设置初始导航页面为已创建的 _homePage 实例
            MainContentFrame.Navigate(_homePage);

            // 3. 订阅窗口的 Loaded 事件，在窗口完全加载后再执行需要UI准备好的操作
            this.Loaded += MainWindow_Loaded;

            Console.WriteLine("[MainWindow] MainWindow 构造函数执行完毕。");

            // 4. 更新日历显示
            UpdateCalendar();
        }

        // 新增：窗口加载完成后的事件处理器，用于启动服务器
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                Console.WriteLine("[MainWindow] Window Loaded. 正在启动服务器...");
                _server.Start(); // 在这里启动服务器，确保UI已准备就绪
            }
            catch (Exception ex)
            {
                // 如果服务器启动失败（例如端口被占用），给用户一个明确的提示
                MessageBox.Show($"启动内部命令服务器失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 新增：实现 StopServer 方法，供 App.xaml.cs 在程序退出时调用
        public void StopServer()
        {
            Console.WriteLine("[MainWindow] 正在停止服务器...");
            _server?.Stop(); // 安全地停止服务器
        }

        private void NavigationMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MainContentFrame == null || NavigationMenu.SelectedItem == null)
            {
                return;
            }

            switch (NavigationMenu.SelectedIndex)
            {
                case 0: // 主页
                    // 优化：不再创建新的HomePage实例，而是导航到已存在的_homePage
                    // 这可以保持HomePage的状态，避免重复加载数据
                    MainContentFrame.Navigate(_homePage);
                    break;
                case 1: // 笔记
                    // 假设你有一个 NotesPage.xaml
                    // MainContentFrame.Navigate(new NotesPage());
                    break;
                case 2: // 设置
                    // 假设你有一个 SettingsPage.xaml
                    // MainContentFrame.Navigate(new SettingsPage());
                    break;
            }
        }

        // 转到上一个月
        private void PrevMonthButton_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = _currentDate.AddMonths(-1);
            UpdateCalendar();
        }

        // 转到下一个月
        private void NextMonthButton_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = _currentDate.AddMonths(1);
            UpdateCalendar();
        }

        // 核心方法：更新整个日历的显示 (此部分逻辑无需修改)
        private void UpdateCalendar()
        {
            CurrentMonthTextBlock.Text = _currentDate.ToString("yyyy年 MM月", new CultureInfo("zh-CN"));
            CalendarDaysControl.Items.Clear();

            var firstDayOfMonth = new DateTime(_currentDate.Year, _currentDate.Month, 1);
            var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
            int daysFromPrevMonth = (int)firstDayOfMonth.DayOfWeek;

            // 添加上个月的日期
            for (int i = daysFromPrevMonth; i > 0; i--)
            {
                var day = firstDayOfMonth.AddDays(-i);
                CalendarDaysControl.Items.Add(new CalendarDay
                {
                    DayNumber = day.Day,
                    IsInCurrentMonth = false
                });
            }

            // 添加本月的日期
            for (int i = 1; i <= lastDayOfMonth.Day; i++)
            {
                var day = new DateTime(_currentDate.Year, _currentDate.Month, i);
                CalendarDaysControl.Items.Add(new CalendarDay
                {
                    DayNumber = day.Day,
                    IsInCurrentMonth = true,
                    IsToday = (day.Date == DateTime.Today)
                });
            }

            // 添加下个月的日期
            int totalDaysShown = CalendarDaysControl.Items.Count;
            int remaining = totalDaysShown % 7;
            int daysToAddFromNextMonth = (remaining == 0) ? 0 : 7 - remaining;

            for (int i = 1; i <= daysToAddFromNextMonth; i++)
            {
                var day = lastDayOfMonth.AddDays(i);
                CalendarDaysControl.Items.Add(new CalendarDay
                {
                    DayNumber = day.Day,
                    IsInCurrentMonth = false
                });
            }
        }
    }

    /// <summary>
    /// 用于数据绑定的日历天模型 (此部分无需修改)
    /// </summary>
    public class CalendarDay
    {
        public int DayNumber { get; set; }
        public bool IsInCurrentMonth { get; set; }
        public bool IsToday { get; set; }
        public bool IsHoliday { get; set; } // 示例属性
        public bool HasEvents { get; set; } // 示例属性
    }
}