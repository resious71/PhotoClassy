using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace PhotoClassy.Services
{
    /// <summary>제목 표시줄을 창 배경색과 맞춘다 (Windows 11). 지원하지 않는 버전에서는 기본 모양을 유지한다.</summary>
    public static class WindowTheme
    {
        private const int DwmCaptionColor = 35;
        private const int DwmTextColor = 36;

        public static void Apply(Window window)
        {
            window.SourceInitialized += (s, e) =>
            {
                if (SystemParameters.HighContrast)
                    return;
                var handle = new WindowInteropHelper(window).Handle;
                SetColor(handle, DwmCaptionColor, window.Background);
                SetColor(handle, DwmTextColor, window.Foreground);
            };
        }

        private static void SetColor(IntPtr handle, int attribute, Brush brush)
        {
            if (!(brush is SolidColorBrush solid))
                return;
            var c = solid.Color;
            var value = c.R | (c.G << 8) | (c.B << 16);
            DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int)); // 실패 코드는 무시
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);
    }
}
