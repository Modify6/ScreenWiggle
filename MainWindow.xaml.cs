using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.VisualBasic;

namespace ScreenWiggle
{
    public partial class MainWindow : Window
    {
        // Windows API 常量
        private const int ENUM_CURRENT_SETTINGS = -1;
        private const int CDS_UPDATEREGISTRY = 0x01;
        private const int CDS_TEST = 0x02;
        private const int DISP_CHANGE_SUCCESSFUL = 0;
        private const int DISP_CHANGE_RESTART = 1;
        private const int DISP_CHANGE_FAILED = -1;
        private const int DMDO_DEFAULT = 0;
        private const int DMDO_90 = 1;
        private const int DMDO_180 = 2;
        private const int DMDO_270 = 3;
        private const int ENUM_ALL_SETTINGS = -2;
        private const int CDS_SET_PRIMARY = 0x00000010;
        private const int CDS_FULLSCREEN = 0x00000004;
        private const int CDS_GLOBAL = 0x00000080;
        private const int CDS_NORESET = 0x10000000;

        // 显示器信息结构体
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct DISPLAY_DEVICE
        {
            [MarshalAs(UnmanagedType.U4)]
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceString;
            [MarshalAs(UnmanagedType.U4)]
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceKey;
        }

        // 显示器信息类
        public class MonitorInfo
        {
            public string DeviceName { get; set; }
            public string DeviceString { get; set; }
            public int StateFlags { get; set; }
            public string DeviceID { get; set; }
            public string DeviceKey { get; set; }

            public override string ToString()
            {
                return $"{DeviceString} ({DeviceName})";
            }
        }

        // 结构体定义
        [StructLayout(LayoutKind.Sequential)]
        public struct DEVMODE
        {
            private const int CCHDEVICENAME = 32;
            private const int CCHFORMNAME = 32;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCHDEVICENAME)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = CCHFORMNAME)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        // Windows API 函数
        [DllImport("user32.dll")]
        public static extern int EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

        [DllImport("user32.dll")]
        public static extern int ChangeDisplaySettings(ref DEVMODE lpDevMode, int dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, int dwflags, IntPtr lParam);

        // 模式存储路径
        private string modesFilePath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ScreenRotator", "modes.json");
        private Dictionary<string, Dictionary<string, int>> savedModes = new Dictionary<string, Dictionary<string, int>>();

        // 显示器信息列表
        private List<MonitorInfo> monitors = new List<MonitorInfo>();

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
            // 确保模式存储目录存在
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(modesFilePath));
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            EnumerateMonitors();
            CreateMonitorControls();
            LoadSavedModes();
        }

        // 枚举所有显示器
        private void EnumerateMonitors()
        {
            monitors.Clear();
            uint i = 0;
            DISPLAY_DEVICE displayDevice = new DISPLAY_DEVICE();
            displayDevice.cb = Marshal.SizeOf(displayDevice);

            while (EnumDisplayDevices(null, i, ref displayDevice, 0))
            {
                if ((displayDevice.StateFlags & 0x00000001) != 0) // DISPLAY_DEVICE_ACTIVE
                {
                    MonitorInfo monitor = new MonitorInfo
                    {
                        DeviceName = displayDevice.DeviceName,
                        DeviceString = displayDevice.DeviceString,
                        StateFlags = displayDevice.StateFlags,
                        DeviceID = displayDevice.DeviceID,
                        DeviceKey = displayDevice.DeviceKey
                    };
                    monitors.Add(monitor);
                }
                i++;
                displayDevice = new DISPLAY_DEVICE();
                displayDevice.cb = Marshal.SizeOf(displayDevice);
            }
        }

        // 为每个显示器创建控件
        private void CreateMonitorControls()
        {
            MonitorsStackPanel.Children.Clear();

            foreach (var monitor in monitors)
            {
                // 创建显示器容器
                StackPanel monitorPanel = new StackPanel();
                monitorPanel.Margin = new Thickness(10);
                monitorPanel.Width = 320;
                
                // 显示器名称
                TextBlock monitorNameText = new TextBlock();
                monitorNameText.Text = monitor.DeviceString;
                monitorNameText.FontSize = 14;
                monitorNameText.FontWeight = FontWeights.SemiBold;
                monitorNameText.Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51));
                monitorNameText.HorizontalAlignment = HorizontalAlignment.Center;
                monitorNameText.Margin = new Thickness(0, 0, 0, 10);
                monitorPanel.Children.Add(monitorNameText);

                // 屏幕可视化
                Border screenBorder = new Border();
                screenBorder.Width = 300;
                screenBorder.Height = 200;
                screenBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(224, 224, 224));
                screenBorder.BorderThickness = new Thickness(2);
                
                Grid screenGrid = new Grid();
                screenGrid.Background = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                
                // 屏幕旋转变换
                RotateTransform screenRotation = new RotateTransform();
                screenRotation.Angle = 0;
                screenRotation.CenterX = 150;
                screenRotation.CenterY = 100;
                screenGrid.RenderTransform = screenRotation;
                
                // 屏幕背景
                LinearGradientBrush backgroundBrush = new LinearGradientBrush();
                backgroundBrush.StartPoint = new System.Windows.Point(0, 0);
                backgroundBrush.EndPoint = new System.Windows.Point(1, 1);
                backgroundBrush.GradientStops.Add(new GradientStop(Color.FromRgb(248, 249, 250), 0));
                backgroundBrush.GradientStops.Add(new GradientStop(Color.FromRgb(233, 236, 239), 1));
                screenGrid.Background = backgroundBrush;
                
                // 屏幕行定义
                screenGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });
                screenGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                screenGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });
                
                // 屏幕顶部
                Grid topGrid = new Grid();
                Grid.SetRow(topGrid, 0);
                topGrid.Background = new SolidColorBrush(Color.FromRgb(224, 224, 224));
                
                StackPanel topButtons = new StackPanel();
                topButtons.Orientation = Orientation.Horizontal;
                topButtons.HorizontalAlignment = HorizontalAlignment.Left;
                topButtons.VerticalAlignment = VerticalAlignment.Center;
                
                Ellipse closeButton = new Ellipse();
                closeButton.Width = 8;
                closeButton.Height = 8;
                closeButton.Fill = new SolidColorBrush(Color.FromRgb(255, 82, 82));
                closeButton.Margin = new Thickness(10, 0, 5, 0);
                topButtons.Children.Add(closeButton);
                
                Ellipse minimizeButton = new Ellipse();
                minimizeButton.Width = 8;
                minimizeButton.Height = 8;
                minimizeButton.Fill = new SolidColorBrush(Color.FromRgb(255, 193, 7));
                minimizeButton.Margin = new Thickness(5, 0, 5, 0);
                topButtons.Children.Add(minimizeButton);
                
                Ellipse maximizeButton = new Ellipse();
                maximizeButton.Width = 8;
                maximizeButton.Height = 8;
                maximizeButton.Fill = new SolidColorBrush(Color.FromRgb(76, 175, 80));
                maximizeButton.Margin = new Thickness(5, 0, 10, 0);
                topButtons.Children.Add(maximizeButton);
                
                topGrid.Children.Add(topButtons);
                screenGrid.Children.Add(topGrid);
                
                // 屏幕内容
                Grid contentGrid = new Grid();
                Grid.SetRow(contentGrid, 1);
                contentGrid.Background = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                
                TextBlock screenText = new TextBlock();
                screenText.Text = "屏幕预览";
                screenText.FontSize = 18;
                screenText.FontWeight = FontWeights.Bold;
                screenText.Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102));
                screenText.TextAlignment = TextAlignment.Center;
                screenText.VerticalAlignment = VerticalAlignment.Center;
                contentGrid.Children.Add(screenText);
                
                TextBlock orientationLabel = new TextBlock();
                // 使用安全的名称生成方式
                string safeName = "OrientationLabel_" + new string(monitor.DeviceName.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
                orientationLabel.Name = safeName;
                orientationLabel.Text = "横向";
                orientationLabel.FontSize = 14;
                orientationLabel.Foreground = new SolidColorBrush(Color.FromRgb(153, 153, 153));
                orientationLabel.TextAlignment = TextAlignment.Center;
                orientationLabel.VerticalAlignment = VerticalAlignment.Bottom;
                orientationLabel.Margin = new Thickness(0, 0, 0, 20);
                contentGrid.Children.Add(orientationLabel);
                
                screenGrid.Children.Add(contentGrid);
                
                // 屏幕底部
                Grid bottomGrid = new Grid();
                Grid.SetRow(bottomGrid, 2);
                bottomGrid.Background = new SolidColorBrush(Color.FromRgb(224, 224, 224));
                
                TextBlock taskbarText = new TextBlock();
                taskbarText.Text = "任务栏";
                taskbarText.FontSize = 12;
                taskbarText.Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102));
                taskbarText.TextAlignment = TextAlignment.Center;
                taskbarText.VerticalAlignment = VerticalAlignment.Center;
                bottomGrid.Children.Add(taskbarText);
                screenGrid.Children.Add(bottomGrid);
                
                screenBorder.Child = screenGrid;
                monitorPanel.Children.Add(screenBorder);
                
                // 旋转按钮
                StackPanel rotateButtons = new StackPanel();
                rotateButtons.Orientation = Orientation.Horizontal;
                rotateButtons.HorizontalAlignment = HorizontalAlignment.Center;
                rotateButtons.Margin = new Thickness(0, 10, 0, 0);
                
                Button rotate0Button = new Button();
                rotate0Button.Content = "0°";
                rotate0Button.Width = 60;
                rotate0Button.Height = 30;
                rotate0Button.Margin = new Thickness(5);
                rotate0Button.Tag = new Tuple<string, int>(monitor.DeviceName, 0);
                rotate0Button.Click += RotateButton_Click;
                rotateButtons.Children.Add(rotate0Button);
                
                Button rotate90Button = new Button();
                rotate90Button.Content = "90°";
                rotate90Button.Width = 60;
                rotate90Button.Height = 30;
                rotate90Button.Margin = new Thickness(5);
                rotate90Button.Tag = new Tuple<string, int>(monitor.DeviceName, 90);
                rotate90Button.Click += RotateButton_Click;
                rotateButtons.Children.Add(rotate90Button);
                
                Button rotate180Button = new Button();
                rotate180Button.Content = "180°";
                rotate180Button.Width = 60;
                rotate180Button.Height = 30;
                rotate180Button.Margin = new Thickness(5);
                rotate180Button.Tag = new Tuple<string, int>(monitor.DeviceName, 180);
                rotate180Button.Click += RotateButton_Click;
                rotateButtons.Children.Add(rotate180Button);
                
                Button rotate270Button = new Button();
                rotate270Button.Content = "270°";
                rotate270Button.Width = 60;
                rotate270Button.Height = 30;
                rotate270Button.Margin = new Thickness(5);
                rotate270Button.Tag = new Tuple<string, int>(monitor.DeviceName, 270);
                rotate270Button.Click += RotateButton_Click;
                rotateButtons.Children.Add(rotate270Button);
                
                monitorPanel.Children.Add(rotateButtons);
                
                // 当前方向显示
                TextBlock currentOrientationText = new TextBlock();
                // 使用安全的名称生成方式
                string safeName2 = "CurrentOrientationText_" + new string(monitor.DeviceName.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
                currentOrientationText.Name = safeName2;
                currentOrientationText.Text = "当前方向: 横向";
                currentOrientationText.FontSize = 12;
                currentOrientationText.Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102));
                currentOrientationText.TextAlignment = TextAlignment.Center;
                currentOrientationText.Margin = new Thickness(0, 10, 0, 0);
                monitorPanel.Children.Add(currentOrientationText);
                
                MonitorsStackPanel.Children.Add(monitorPanel);
                
                // 更新当前方向
                UpdateMonitorOrientation(monitor.DeviceName);
            }
        }

        // 更新显示器方向信息
        private void UpdateMonitorOrientation(string deviceName)
        {
            DEVMODE devMode = new DEVMODE();
            devMode.dmSize = (short)Marshal.SizeOf(devMode);
            EnumDisplaySettings(deviceName, ENUM_CURRENT_SETTINGS, ref devMode);

            int rotation = devMode.dmDisplayOrientation;
            string orientationText = "";
            int angle = 0;

            switch (rotation)
            {
                case DMDO_DEFAULT:
                    orientationText = "横向";
                    angle = 0;
                    break;
                case DMDO_90:
                    orientationText = "纵向 (90°)";
                    angle = 90;
                    break;
                case DMDO_180:
                    orientationText = "横向 (180°)";
                    angle = 180;
                    break;
                case DMDO_270:
                    orientationText = "纵向 (270°)";
                    angle = 270;
                    break;
            }

            // 更新方向文本
            string orientationLabelName = "OrientationLabel_" + new string(deviceName.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
            string currentOrientationTextName = "CurrentOrientationText_" + new string(deviceName.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());

            foreach (var child in MonitorsStackPanel.Children)
            {
                if (child is StackPanel monitorPanel)
                {
                    foreach (var panelChild in monitorPanel.Children)
                    {
                        if (panelChild is TextBlock textBlock)
                        {
                            if (textBlock.Name == orientationLabelName)
                            {
                                textBlock.Text = orientationText;
                            }
                            else if (textBlock.Name == currentOrientationTextName)
                            {
                                textBlock.Text = $"当前方向: {orientationText}";
                            }
                        }
                        else if (panelChild is Border border && border.Child is Grid screenGrid)
                        {
                            foreach (var gridChild in screenGrid.Children)
                            {
                                if (gridChild is Grid contentGrid)
                                {
                                    foreach (var contentChild in contentGrid.Children)
                                    {
                                        if (contentChild is TextBlock contentTextBlock && contentTextBlock.Name == orientationLabelName)
                                        {
                                            contentTextBlock.Text = orientationText;
                                        }
                                    }
                                }
                            }
                            
                            // 更新旋转角度
                            if (screenGrid.RenderTransform is RotateTransform rotationTransform)
                            {
                                rotationTransform.Angle = angle;
                            }
                        }
                    }
                }
            }
        }

        private void RotateButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button != null && button.Tag != null)
            {
                // 处理每个显示器的独立控制按钮
                if (button.Tag is Tuple<string, int> monitorTag)
                {
                    string deviceName = monitorTag.Item1;
                    int angle = monitorTag.Item2;
                    RotateScreen(deviceName, angle);
                }
                // 处理全局旋转按钮
                else if (int.TryParse(button.Tag.ToString(), out int angle))
                {
                    // 对所有显示器应用旋转
                    foreach (var monitor in monitors)
                    {
                        RotateScreen(monitor.DeviceName, angle);
                    }
                }
            }
        }

        private void RotateScreen(string deviceName, int angle)
        {
            if (string.IsNullOrEmpty(deviceName))
            {
                StatusText.Text = "请先选择一个显示器";
                return;
            }

            // 参考Windows的显示设置逻辑
            // 获取当前显示设置
            DEVMODE devMode = new DEVMODE();
            devMode.dmSize = (short)Marshal.SizeOf(devMode);
            EnumDisplaySettings(deviceName, ENUM_CURRENT_SETTINGS, ref devMode);

            // 保存当前方向和分辨率
            int currentOrientation = devMode.dmDisplayOrientation;
            int currentWidth = devMode.dmPelsWidth;
            int currentHeight = devMode.dmPelsHeight;

            // 计算目标方向
            int targetOrientation = DMDO_DEFAULT;
            switch (angle)
            {
                case 0:
                    targetOrientation = DMDO_DEFAULT;
                    break;
                case 90:
                    targetOrientation = DMDO_90;
                    break;
                case 180:
                    targetOrientation = DMDO_180;
                    break;
                case 270:
                    targetOrientation = DMDO_270;
                    break;
            }

            // 确定目标分辨率
            // 参考Windows逻辑：当从纵向旋转回横向时，需要恢复原始分辨率
            int targetWidth = currentWidth;
            int targetHeight = currentHeight;

            // 检查当前方向和目标方向
            bool isCurrentPortrait = (currentOrientation == DMDO_90 || currentOrientation == DMDO_270);
            bool isTargetPortrait = (targetOrientation == DMDO_90 || targetOrientation == DMDO_270);

            // 如果方向类型改变（从横向到纵向或反之），交换分辨率
            if (isCurrentPortrait != isTargetPortrait)
            {
                targetWidth = currentHeight;
                targetHeight = currentWidth;
            }

            // 设置目标方向和分辨率
            devMode.dmDisplayOrientation = targetOrientation;
            devMode.dmPelsWidth = targetWidth;
            devMode.dmPelsHeight = targetHeight;
            devMode.dmFields = 0x00000080 | 0x00080000 | 0x00100000; // DM_DISPLAYORIENTATION | DM_PELSWIDTH | DM_PELSHEIGHT

            // 先测试更改是否可行
            int testResult = ChangeDisplaySettingsEx(deviceName, ref devMode, IntPtr.Zero, CDS_TEST, IntPtr.Zero);
            if (testResult == DISP_CHANGE_SUCCESSFUL)
            {
                // 测试成功，应用更改
                int result = ChangeDisplaySettingsEx(deviceName, ref devMode, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);

                if (result == DISP_CHANGE_SUCCESSFUL)
                {
                    StatusText.Text = $"{angle}°旋转成功";
                    UpdateMonitorOrientation(deviceName);
                }
                else
                {
                    StatusText.Text = $"{angle}°旋转失败，错误码: {result}";
                }
            }
            else
            {
                // 如果测试失败，尝试只改变方向，不改变分辨率
                devMode.dmPelsWidth = currentWidth;
                devMode.dmPelsHeight = currentHeight;
                devMode.dmFields = 0x00000080; // 只设置方向
                
                int result = ChangeDisplaySettingsEx(deviceName, ref devMode, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
                if (result == DISP_CHANGE_SUCCESSFUL)
                {
                    StatusText.Text = $"{angle}°旋转成功（仅方向）";
                    UpdateMonitorOrientation(deviceName);
                }
                else
                {
                    StatusText.Text = $"{angle}°旋转不可行，错误码: {testResult}";
                }
            }
        }

        private void SaveModeButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string modeName = Microsoft.VisualBasic.Interaction.InputBox("请输入模式名称:", "保存模式");
                if (!string.IsNullOrEmpty(modeName))
                {
                    if (monitors.Count > 0)
                    {
                        // 保存所有显示器的方向设置
                        Dictionary<string, int> monitorOrientations = new Dictionary<string, int>();
                        foreach (var monitor in monitors)
                        {
                            DEVMODE devMode = new DEVMODE();
                            devMode.dmSize = (short)Marshal.SizeOf(devMode);
                            EnumDisplaySettings(monitor.DeviceName, ENUM_CURRENT_SETTINGS, ref devMode);
                            monitorOrientations[monitor.DeviceName] = devMode.dmDisplayOrientation;
                        }

                        savedModes[modeName] = monitorOrientations;
                        SaveModes();
                        LoadSavedModes();
                        StatusText.Text = $"模式 '{modeName}' 保存成功";
                    }
                    else
                    {
                        StatusText.Text = "没有检测到显示器";
                    }
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = "保存模式失败: " + ex.Message;
            }
        }

        private void LoadModeButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (ModeComboBox.SelectedItem != null && monitors.Count > 0)
                {
                    string modeName = ModeComboBox.SelectedItem.ToString();
                    if (savedModes.ContainsKey(modeName))
                    {
                        Dictionary<string, int> monitorOrientations = savedModes[modeName];
                        // 对每个显示器应用对应的方向设置
                        foreach (var monitor in monitors)
                        {
                            if (monitorOrientations.ContainsKey(monitor.DeviceName))
                            {
                                int orientation = monitorOrientations[monitor.DeviceName];
                                int angle = 0;
                                switch (orientation)
                                {
                                    case DMDO_DEFAULT:
                                        angle = 0;
                                        break;
                                    case DMDO_90:
                                        angle = 90;
                                        break;
                                    case DMDO_180:
                                        angle = 180;
                                        break;
                                    case DMDO_270:
                                        angle = 270;
                                        break;
                                }
                                RotateScreen(monitor.DeviceName, angle);
                            }
                        }
                        StatusText.Text = $"模式 '{modeName}' 加载成功";
                    }
                    else
                    {
                        StatusText.Text = "模式不存在";
                    }
                }
                else
                {
                    StatusText.Text = "请先选择一个模式";
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = "加载模式失败: " + ex.Message;
            }
        }

        private void SaveModes()
        {
            try
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine("{");
                bool firstMode = true;
                foreach (var mode in savedModes)
                {
                    if (!firstMode)
                        sb.AppendLine(",");
                    sb.AppendLine($"  \"{mode.Key}\": {{");
                    bool firstMonitor = true;
                    foreach (var monitor in mode.Value)
                    {
                        if (!firstMonitor)
                            sb.AppendLine(",");
                        sb.AppendLine($"    \"{monitor.Key}\": {monitor.Value}");
                        firstMonitor = false;
                    }
                    sb.AppendLine("  }");
                    firstMode = false;
                }
                sb.AppendLine("}");
                System.IO.File.WriteAllText(modesFilePath, sb.ToString());
            }
            catch (Exception ex)
            {
                StatusText.Text = "保存模式失败: " + ex.Message;
            }
        }

        private void LoadSavedModes()
        {
            try
            {
                if (System.IO.File.Exists(modesFilePath))
                {
                    string content = System.IO.File.ReadAllText(modesFilePath);
                    // 简单解析 JSON
                    savedModes.Clear();
                    
                    // 移除外层大括号并修剪空白
                    content = content.Trim();
                    if (content.StartsWith("{") && content.EndsWith("}"))
                    {
                        content = content.Substring(1, content.Length - 2).Trim();
                        
                        // 分割模式
                        int modeStart = 0;
                        int braceCount = 0;
                        bool inQuotes = false;
                        char lastChar = ' ';
                        
                        for (int i = 0; i < content.Length; i++)
                        {
                            char c = content[i];
                            
                            if (c == '"' && lastChar != '\\')
                            {
                                inQuotes = !inQuotes;
                            }
                            else if (!inQuotes)
                            {
                                if (c == '{')
                                {
                                    braceCount++;
                                }
                                else if (c == '}')
                                {
                                    braceCount--;
                                    if (braceCount == 0 && i > modeStart)
                                    {
                                        // 提取模式
                                        string modeStr = content.Substring(modeStart, i - modeStart + 1).Trim();
                                        if (modeStr.EndsWith(","))
                                        {
                                            modeStr = modeStr.Substring(0, modeStr.Length - 1).Trim();
                                        }
                                        
                                        // 解析模式
                                        int colonIndex = modeStr.IndexOf(':');
                                        if (colonIndex > 0)
                                        {
                                            string modeName = modeStr.Substring(0, colonIndex).Trim().Replace("\"", "");
                                            string monitorsStr = modeStr.Substring(colonIndex + 1).Trim();
                                            
                                            if (monitorsStr.StartsWith("{") && monitorsStr.EndsWith("}"))
                                            {
                                                monitorsStr = monitorsStr.Substring(1, monitorsStr.Length - 2).Trim();
                                                Dictionary<string, int> monitorOrientations = new Dictionary<string, int>();
                                                
                                                // 分割显示器设置
                                                int monitorStart = 0;
                                                int monitorBraceCount = 0;
                                                bool monitorInQuotes = false;
                                                char monitorLastChar = ' ';
                                                
                                                for (int j = 0; j < monitorsStr.Length; j++)
                                                {
                                                    char monitorC = monitorsStr[j];
                                                    
                                                    if (monitorC == '"' && monitorLastChar != '\\')
                                                    {
                                                        monitorInQuotes = !monitorInQuotes;
                                                    }
                                                    else if (!monitorInQuotes)
                                                    {
                                                        if (monitorC == '{')
                                                        {
                                                            monitorBraceCount++;
                                                        }
                                                        else if (monitorC == '}')
                                                        {
                                                            monitorBraceCount--;
                                                        }
                                                        else if (monitorC == ',' && monitorBraceCount == 0)
                                                        {
                                                            // 提取显示器设置
                                                            string monitorStr = monitorsStr.Substring(monitorStart, j - monitorStart).Trim();
                                                            int monitorColonIndex = monitorStr.IndexOf(':');
                                                            if (monitorColonIndex > 0)
                                                            {
                                                                string monitorName = monitorStr.Substring(0, monitorColonIndex).Trim().Replace("\"", "");
                                                                string orientationStr = monitorStr.Substring(monitorColonIndex + 1).Trim();
                                                                if (int.TryParse(orientationStr, out int orientation))
                                                                {
                                                                    monitorOrientations[monitorName] = orientation;
                                                                }
                                                            }
                                                            monitorStart = j + 1;
                                                        }
                                                    }
                                                    monitorLastChar = monitorC;
                                                }
                                                
                                                // 处理最后一个显示器设置
                                                string lastMonitorStr = monitorsStr.Substring(monitorStart).Trim();
                                                if (!string.IsNullOrEmpty(lastMonitorStr))
                                                {
                                                    int monitorColonIndex = lastMonitorStr.IndexOf(':');
                                                    if (monitorColonIndex > 0)
                                                    {
                                                        string monitorName = lastMonitorStr.Substring(0, monitorColonIndex).Trim().Replace("\"", "");
                                                        string orientationStr = lastMonitorStr.Substring(monitorColonIndex + 1).Trim();
                                                        if (int.TryParse(orientationStr, out int orientation))
                                                        {
                                                            monitorOrientations[monitorName] = orientation;
                                                        }
                                                    }
                                                }
                                                
                                                savedModes[modeName] = monitorOrientations;
                                            }
                                        }
                                        
                                        modeStart = i + 1;
                                    }
                                }
                            }
                            lastChar = c;
                        }
                    }
                }
                UpdateModeComboBox();
            }
            catch (Exception ex)
            {
                StatusText.Text = "加载模式失败: " + ex.Message;
            }
        }

        private void UpdateModeComboBox()
        {
            ModeComboBox.Items.Clear();
            foreach (var mode in savedModes)
            {
                ModeComboBox.Items.Add(mode.Key);
            }
        }
    }
}