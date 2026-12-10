using System;
using System.IO;

namespace WXV.PXVVideo;

public class Program
{
    public static void Main(string[] args)
    {
        string output = Path.GetFullPath(
            args.Length > 0
                ? args[0]
                : Path.Combine(AppContext.BaseDirectory, "../../../../", "video.pxv"));

        WriteVideo(output);

        Console.WriteLine(
            $"Video written to {output}");

        VideoBuffer loaded =
            ReadVideo(output);

        Console.WriteLine(
            $"Loaded {loaded.FrameCount} frames.");
    }

    public static VideoBuffer ReadVideo(
        string filename)
    {
        return VideoBuffer.ReadFromFile(
            filename);
    }

    public static void WriteVideo(
        string filename)
    {
        const int width = 20;
        const int height = 20;
        const int frameCount = 50;
        const int fps = 10;

        VideoBuffer video =
            new(width, height, fps);

        for (int frameIndex = 0;
             frameIndex < frameCount;
             frameIndex++)
        {
            VideoFrame frame =
                video.NewFrame();

            //----------------------------------
            // Black background
            //----------------------------------

            for (int y = 0;
                 y < height;
                 y++)
            {
                for (int x = 0;
                     x < width;
                     x++)
                {
                    frame.Pixels[x, y].Set(
                        255, // A
                        0,   // R
                        0,   // G
                        0);  // B
                }
            }

            //----------------------------------
            // Moving red square
            //----------------------------------

            int squareX =
                frameIndex %
                (width - 4);

            int squareY =
                height / 2 - 2;

            for (int y = squareY;
                 y < squareY + 4;
                 y++)
            {
                for (int x = squareX;
                     x < squareX + 4;
                     x++)
                {
                    frame.Pixels[x, y].Set(
                        255,
                        255,
                        0,
                        0);
                }
            }

            video.AddFrame(frame);
        }

        VideoBuffer.WriteToFile(
            video,
            filename);
    }
}