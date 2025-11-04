using Microsoft.MixedReality.WebRTC;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace WebRtcWpfDemo
{
    public class WebRtcHandler : IDisposable
    {
        private PeerConnection _pc;
        private ClientWebSocket _ws;
        private int _frameIndex = 0;
        private readonly string _saveDir = "frames";
        private CancellationTokenSource _cts;

        public async Task InitAsync()
        {
            var config = new PeerConnectionConfiguration
            {
                IceServers = new List<IceServer>
                {
                    new IceServer{ Urls = { "stun:stun.l.google.com:19302" } }
                }
            };

            _pc = new PeerConnection();
            await _pc.InitializeAsync(config);

            _pc.IceStateChanged += state => Log($"ICE 状态: {state}");

            _pc.LocalSdpReadytoSend += async message =>
            {
                var msg = JsonSerializer.Serialize(new
                {
                    type = message.Type.ToString().ToLower(),
                    sdp = message.Content
                });
                await SendToSignalingServerAsync(msg);
            };

            _pc.IceCandidateReadytoSend += async candidate =>
            {
                var msg = JsonSerializer.Serialize(new
                {
                    type = "candidate",
                    candidate = candidate.Content,
                    sdpMid = candidate.SdpMid,
                    sdpMLineIndex = candidate.SdpMlineIndex
                });
                await SendToSignalingServerAsync(msg);
            };

            _pc.VideoTrackAdded += track =>
            {
                Console.WriteLine("远端视频轨已添加！");
                track.I420AVideoFrameReady += OnI420Frame;
            };

            if (!Directory.Exists(_saveDir))
                Directory.CreateDirectory(_saveDir);

            Log("PeerConnection 初始化完成");
        }

        public async Task ConnectSignalingServer(string url)
        {
            _cts = new CancellationTokenSource();
            _ws = new ClientWebSocket();

            await _ws.ConnectAsync(new Uri(url), CancellationToken.None);
            Log("已连接信令服务器");

            var buffer = new byte[16 * 1024];
            var receivedData = new ArraySegment<byte>(buffer);

            try
            {
                while (!_cts.IsCancellationRequested && _ws.State == WebSocketState.Open)
                {
                    using var ms = new MemoryStream();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await _ws.ReceiveAsync(receivedData, _cts.Token);
                        ms.Write(buffer, 0, result.Count);
                    }
                    while (!result.EndOfMessage);

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        var msg = Encoding.UTF8.GetString(ms.ToArray());
                        Log("收到信令消息:\n" + msg);
                        _ = Task.Run(async () => await OnSignalingMessageAsync(msg));
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Log($"WebSocket异常: {ex}");
            }
        }

        private async Task OnSignalingMessageAsync(string json)
        {
            try
            {
                var msg = JsonDocument.Parse(json).RootElement;
                var type = msg.GetProperty("type").GetString();

                if (type == "offer")
                {
                    var sdp = msg.GetProperty("sdp").GetString();
                    await _pc.SetRemoteDescriptionAsync(new SdpMessage
                    {
                        Type = SdpMessageType.Offer,
                        Content = sdp
                    });

                    bool answerCreated =  _pc.CreateAnswer();
                    Log(answerCreated ? "创建 Answer 成功" : "创建 Answer 失败");
                }
                else if (type == "candidate")
                {
                    var cand = new IceCandidate
                    {
                        SdpMid = msg.GetProperty("sdpMid").GetString(),
                        SdpMlineIndex = msg.GetProperty("sdpMLineIndex").GetInt32(),
                        Content = msg.GetProperty("candidate").GetString()
                    };
                    _pc.AddIceCandidate(cand);
                }
                else
                {
                    Log("未知的信令消息: " + msg);
                }
            }
            catch (Exception ex)
            {
                Log("信令处理异常: " + ex.ToString());
            }
        }

        private async Task SendToSignalingServerAsync(string sdp)
        {
            if (_ws != null && _ws.State == WebSocketState.Open)
            {
                var data = Encoding.UTF8.GetBytes(sdp);
                await _ws.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }

        private void OnI420Frame(I420AVideoFrame frame)
        {
            Log("OnI420Frame==========="); 
            var wb = YuvConverter.I420ToWriteableBitmap(frame); 
            wb.Freeze(); 
            App.Current.Dispatcher.BeginInvoke(() => { 
                MainWindow.Instance.VideoImage.Source = wb; 
            }); 
            if (_frameIndex % 10 == 0) { 
                var path = Path.Combine(_saveDir, $"frame_{_frameIndex:D5}.png"); 
                try { using var fs = new FileStream(path, FileMode.Create); 
                    var encoder = new PngBitmapEncoder(); 
                    encoder.Frames.Add(BitmapFrame.Create(wb)); 
                    encoder.Save(fs); 
                } catch (Exception ex) { 
                    Log($"保存帧异常: {ex}"); 
                } 
            } 
            _frameIndex++; 
        }

        private void Log(string message)
        {
            App.Current.Dispatcher.BeginInvoke(() =>
            {
                if (MainWindow.Instance.LogTextBox != null)
                {
                    MainWindow.Instance.LogTextBox.AppendText($"{DateTime.Now:HH:mm:ss} {message}\n");
                    MainWindow.Instance.LogTextBox.ScrollToEnd();
                }
            });
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _ws?.Abort();
            _ws?.Dispose();
            _pc?.Close();
            _pc?.Dispose();
        }
    }
}
