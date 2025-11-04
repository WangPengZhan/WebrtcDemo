using Microsoft.MixedReality.WebRTC;
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WebRtcWpfDemo
{
    public static class YuvConverter
    {
        public static unsafe WriteableBitmap I420ToWriteableBitmap(I420AVideoFrame frame)
        {
            int width = (int)frame.width;
            int height = (int)frame.height;

            var wb = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgr24, null);
            wb.Lock();

            byte* dstBase = (byte*)wb.BackBuffer;
            int dstStride = wb.BackBufferStride;

            byte* yPlane = (byte*)frame.dataY;
            byte* uPlane = (byte*)frame.dataU;
            byte* vPlane = (byte*)frame.dataV;

            int yStride = (int)frame.strideY;
            int uStride = (int)frame.strideU;
            int vStride = (int)frame.strideV;

            for (int y = 0; y < height; y++)
            {
                byte* dstRow = dstBase + y * dstStride;
                byte* yRow = yPlane + y * yStride;
                byte* uRow = uPlane + (y / 2) * uStride;
                byte* vRow = vPlane + (y / 2) * vStride;

                for (int x = 0; x < width; x++)
                {
                    int Y = yRow[x];
                    int U = uRow[x / 2];
                    int V = vRow[x / 2];

                    int c = Y - 16;
                    int d = U - 128;
                    int e = V - 128;

                    int r = (298 * c + 409 * e + 128) >> 8;
                    int g = (298 * c - 100 * d - 208 * e + 128) >> 8;
                    int b = (298 * c + 516 * d + 128) >> 8;

                    r = Clamp(r);
                    g = Clamp(g);
                    b = Clamp(b);

                    int pixelIndex = x * 3;
                    dstRow[pixelIndex + 0] = (byte)b;
                    dstRow[pixelIndex + 1] = (byte)g;
                    dstRow[pixelIndex + 2] = (byte)r;
                }
            }

            wb.AddDirtyRect(new Int32Rect(0, 0, width, height));
            wb.Unlock();
            return wb;
        }

        private static int Clamp(int val) => val < 0 ? 0 : (val > 255 ? 255 : val);
    }
}
