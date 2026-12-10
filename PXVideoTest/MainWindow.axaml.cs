using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using WXV.PXVVideo;

namespace WXV.PXVideoTest;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        Loaded += async (_, _) =>
            await StartPlaybackAsync();
    }

    private async Task StartPlaybackAsync()
    {
        PlaybackStatus.Text =
            "Loading video...";

        PlaybackStatus.IsVisible =
            true;

        try
        {
            string videoPath =
                Path.Combine(
                    AppContext.BaseDirectory,
                    "../../../../",
                    "video.pxv");

            await Task.Run(
                () => PlayVideo(videoPath));

            PlaybackStatus.IsVisible =
                false;
        }
        catch (
            Exception exception)
            when (
                exception is IOException ||
                exception is InvalidDataException ||
                exception is ArgumentException)
        {
            Console.Error.WriteLine(
                exception);

            PlaybackStatus.Text =
                $"Unable to play video: {exception.Message}";
        }
    }

    private void PlayVideo(string videoPath)
    {
        VideoPlayer player =
            new(videoPath);

        player.Play(
            (VideoFrame frame, int index) =>
            {
                ARGB[,] data =
                    frame.Pixels;

                int width =
                    frame.Size.X;

                int height =
                    frame.Size.Y;

                bool hasAlpha =
                    false;

                for (
                    int y = 0;
                    y < height && !hasAlpha;
                    y++)
                {
                    for (
                        int x = 0;
                        x < width;
                        x++)
                    {
                        if (
                            data[x, y].A != 0)
                        {
                            hasAlpha =
                                true;

                            break;
                        }
                    }
                }

                Console.WriteLine(
                    $"Processing frame {index} ({width}x{height})");

                var bitmap =
                    new WriteableBitmap(
                        new PixelSize(
                            width,
                            height),

                        new Vector(
                            96,
                            96),

                        PixelFormat.Bgra8888,

                        AlphaFormat.Premul);

                Dispatcher.UIThread.Post(
                    () =>
                    {
                        RenderOptions.SetBitmapInterpolationMode(
                            VideoImage,
                            BitmapInterpolationMode.None);
                    });

                using (
                    var framebuffer =
                        bitmap.Lock())
                {
                    for (
                        int y = 0;
                        y < height;
                        y++)
                    {
                        for (
                            int x = 0;
                            x < width;
                            x++)
                        {
                            ARGB pixel =
                                data[x, y];

                            byte alpha =
                                hasAlpha
                                    ? pixel.A
                                    : byte.MaxValue;

                            int offset =
                                y *
                                framebuffer.RowBytes
                                + x * 4;

                            Marshal.WriteByte(
                                framebuffer.Address,
                                offset,
                                (byte)(
                                    pixel.B *
                                    alpha /
                                    255));

                            Marshal.WriteByte(
                                framebuffer.Address,
                                offset + 1,
                                (byte)(
                                    pixel.G *
                                    alpha /
                                    255));

                            Marshal.WriteByte(
                                framebuffer.Address,
                                offset + 2,
                                (byte)(
                                    pixel.R *
                                    alpha /
                                    255));

                            Marshal.WriteByte(
                                framebuffer.Address,
                                offset + 3,
                                alpha);
                        }
                    }
                }

                Dispatcher.UIThread.Post(
                    () =>
                    {
                        VideoImage.Source =
                            bitmap;
                    });
            });
    }
}