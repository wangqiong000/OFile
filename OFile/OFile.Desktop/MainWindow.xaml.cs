using Microsoft.Win32;
using OFile.Core;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace OFile.Desktop;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private string _ipAddress = "127.0.0.1";
    public string IpAddress
    {
        get => _ipAddress;
        set
        {
            _ipAddress = value;
            OnPropertyChanged(nameof(IpAddress));
        }
    }

    private bool _hasFiles = false;
    public bool HasFiles
    {
        get => _hasFiles;
        set
        {
            _hasFiles = value;
            OnPropertyChanged(nameof(HasFiles));
        }
    }

    public ObservableCollection<FileItem> Files { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        FileListView.ItemsSource = Files;
        LoadIpAddresses();
        LoadFiles();
    }

    private void LoadIpAddresses()
    {
        var ipAddresses = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            .Where(nic => nic.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
            .SelectMany(nic => nic.GetIPProperties().UnicastAddresses)
            .Where(ip => ip.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            .Select(ip => "http://"+ip.Address+":5000").Where(ip=>!ip.ToString().Contains("127.0.0.1"))
            .ToList();

        if (ipAddresses.Count > 0)
        {
            IpAddress = string.Join(",",ipAddresses);
        }
    }

    private void LoadFiles()
    {
        Files.Clear();
        var fileService = App.FileService;
        
        if (fileService != null)
        {
            var fileList = fileService.GetFiles();
            foreach (var file in fileList)
            {
                var iconInfo = GetIconInfo(file.Extension);
                    Files.Add(new FileItem
                    {
                        Name = file.Name,
                        Size = FormatSize(file.Size),
                        LastModified = file.LastModified.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                        IconEmoji = iconInfo.Item1,
                        IconColor = iconInfo.Item2
                    });
            }
            HasFiles = Files.Count > 0;
        }
    }

    private string FormatSize(long bytes)
    {
        if (bytes == 0) return "0 B";
        var k = 1024;
        var sizes = new[] { "B", "KB", "MB", "GB" };
        var i = (int)Math.Floor(Math.Log(bytes) / Math.Log(k));
        return $"{(bytes / Math.Pow(k, i)):F2} {sizes[i]}";
    }

    private (string, Brush) GetIconInfo(string extension)
    {
        return extension.ToLower() switch
        {
            ".txt" => ("📄", new SolidColorBrush(Color.FromRgb(200, 200, 200))),
            ".doc" or ".docx" => ("📝", new SolidColorBrush(Color.FromRgb(43, 87, 154))),
            ".xls" or ".xlsx" => ("📊", new SolidColorBrush(Color.FromRgb(30, 136, 56))),
            ".pdf" => ("📕", new SolidColorBrush(Color.FromRgb(191, 38, 38))),
            ".zip" or ".rar" or ".7z" => ("🗜️", new SolidColorBrush(Color.FromRgb(100, 100, 100))),
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" => ("🖼️", new SolidColorBrush(Color.FromRgb(255, 152, 0))),
            ".mp4" or ".avi" or ".mov" => ("🎬", new SolidColorBrush(Color.FromRgb(156, 39, 176))),
            ".mp3" or ".wav" or ".flac" => ("🎵", new SolidColorBrush(Color.FromRgb(233, 30, 99))),
            ".exe" => ("⚙️", new SolidColorBrush(Color.FromRgb(33, 150, 243))),
            ".dll" => ("📦", new SolidColorBrush(Color.FromRgb(63, 81, 181))),
            ".json" => ("📋", new SolidColorBrush(Color.FromRgb(255, 193, 7))),
            ".xml" => ("📜", new SolidColorBrush(Color.FromRgb(0, 150, 136))),
            ".html" or ".htm" => ("🌐", new SolidColorBrush(Color.FromRgb(255, 107, 4))),
            ".css" => ("🎨", new SolidColorBrush(Color.FromRgb(33, 150, 243))),
            ".js" => ("📜", new SolidColorBrush(Color.FromRgb(247, 223, 30))),
            ".cs" => ("💻", new SolidColorBrush(Color.FromRgb(33, 150, 243))),
            ".py" => ("🐍", new SolidColorBrush(Color.FromRgb(52, 111, 164))),
            ".java" => ("☕", new SolidColorBrush(Color.FromRgb(244, 114, 28))),
            ".sql" => ("📊", new SolidColorBrush(Color.FromRgb(0, 121, 191))),
            ".log" => ("📝", new SolidColorBrush(Color.FromRgb(120, 120, 120))),
            _ => ("📄", new SolidColorBrush(Color.FromRgb(180, 180, 180)))
        };
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadFiles();
    }

    private async void Upload_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Multiselect = true,
            Filter = "所有文件 (*.*)|*.*"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            var fileService = App.FileService;
            if (fileService != null)
            {
                foreach (var filePath in openFileDialog.FileNames)
                {
                    using var stream = File.OpenRead(filePath);
                    await fileService.UploadFileAsync(stream, Path.GetFileName(filePath));
                }
                LoadFiles();
                MessageBox.Show("上传成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }

    private async void Download_Click(object sender, RoutedEventArgs e)
    {
        var button = sender as Button;
        var fileName = button?.Tag as string;
        
        if (!string.IsNullOrEmpty(fileName))
        {
            var saveFileDialog = new SaveFileDialog
            {
                FileName = fileName,
                Filter = "所有文件 (*.*)|*.*"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                var fileService = App.FileService;
                if (fileService != null)
                {
                    try
                    {
                        using var stream = await fileService.DownloadFileAsync(fileName);
                        using var fileStream = File.Create(saveFileDialog.FileName);
                        await stream.CopyToAsync(fileStream);
                        MessageBox.Show("下载成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (FileNotFoundException)
                    {
                        MessageBox.Show("文件不存在", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var button = sender as Button;
        var fileName = button?.Tag as string;
        
        if (!string.IsNullOrEmpty(fileName))
        {
            var result = MessageBox.Show($"确定要删除文件 \"{fileName}\" 吗？", "确认删除", 
                MessageBoxButton.YesNo, MessageBoxImage.Warning);
            
            if (result == MessageBoxResult.Yes)
            {
                var fileService = App.FileService;
                if (fileService != null)
                {
                    fileService.DeleteFile(fileName);
                    LoadFiles();
                    MessageBox.Show("删除成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }
    }

    private void CopyIp_Click(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText($"http://{IpAddress}:5000");
        MessageBox.Show("访问地址已复制到剪贴板", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}

public class FileItem
{
    public string Name { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;
    public string LastModified { get; set; } = string.Empty;
    public string IconEmoji { get; set; } = string.Empty;
    public Brush IconColor { get; set; } = Brushes.LightGray;
}

public class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        return !(bool)value;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        return !(bool)value;
    }
}
