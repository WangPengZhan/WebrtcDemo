using System;
using System.Net.WebSockets;
using System.Reflection.Metadata;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace WebRtcWpfDemo
{
    public partial class MainWindow : Window
    {
        public static MainWindow Instance { get; private set; }
        private readonly WebRtcHandler _handler = new WebRtcHandler();

        public MainWindow()
        {
            InitializeComponent();
            Instance = this;
            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await _handler.InitAsync();
            await _handler.ConnectSignalingServer("ws://localhost:8080");
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            _handler.Dispose();
            base.OnClosing(e);
        }
    }
}
