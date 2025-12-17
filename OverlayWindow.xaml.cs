using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace EdgeLight.App
{
    /// <summary>
    /// Interaction logic for OverlayWindow.xaml
    /// </summary>
    public partial class OverlayWindow : Window
    {
        // Win32 API declarations for screen capture exclusion
        [DllImport("user32.dll")]
        private static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);

        // Win32 API declarations for click-through functionality
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;

        public OverlayWindow()
        {
            InitializeComponent();
            Loaded += OverlayWindow_Loaded;
        }

        private void OverlayWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var screenWidth = SystemParameters.PrimaryScreenWidth;
            var screenHeight = SystemParameters.PrimaryScreenHeight;

            Width = screenWidth;
            Height = screenHeight;
            Left = 0;
            Top = 0;

            // Make this window invisible to screen capture/sharing
            // This prevents the overlay from appearing in video calls, screen recordings, etc.
            try
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    // Apply screen capture exclusion
                    bool success = SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE);
                    if (!success)
                    {
                        // API call failed - likely running on Windows version < 2004
                        // Overlay will still work but will be visible in screen captures
                        System.Diagnostics.Debug.WriteLine("SetWindowDisplayAffinity failed - overlay may be visible in screen captures");
                    }

                    // Make window click-through (transparent to mouse input)
                    // This allows you to interact with apps underneath the overlay
                    int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
                    SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT);
                }
            }
            catch (Exception ex)
            {
                // Graceful fallback - overlay continues to work normally
                System.Diagnostics.Debug.WriteLine($"Failed to set display affinity: {ex.Message}");
            }
        }

        /// <summary>
        /// Update the light frame based on base color and intensity (0..1).
        /// </summary>
        public void UpdateLight(Color baseColor, double intensity)
        {
            intensity = Math.Clamp(intensity, 0.0, 1.0);

            byte a = (byte)(intensity * 255);
            var finalColor = Color.FromArgb(a, baseColor.R, baseColor.G, baseColor.B);

            LightFrame.BorderBrush = new SolidColorBrush(finalColor);
        }

        /// <summary>
        /// Update blur softness based on a normalized value (0..1).
        /// 0 = no blur (crisp), 1 = maximum blur.
        /// </summary>
        public void UpdateBlur(double blurAmount)
        {
            blurAmount = Math.Clamp(blurAmount, 0.0, 1.0);

            const double maxRadius = 40.0; // tweak max blur if you want
            double radius = blurAmount * maxRadius;

            if (LightBlurEffect != null)
            {
                LightBlurEffect.Radius = radius;
            }
        }
    }
}
