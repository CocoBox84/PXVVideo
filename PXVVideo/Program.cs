using System;

namespace PXVVideo;

public class Program
{
    public static void Main(string[] args)
    {
        string? input;
        input = "../../../../video.pxv";

        WriteVideo(input ?? "");
        // ReadVideo(input ?? "").DisplayBytes();
    }

    public static VideoBuffer ReadVideo(string filename)
    {
        VideoBuffer video = VideoBuffer.ReadFromFile(filename);
        return video;
    }

    public static void WriteVideo(string filename)
    {
        VideoBuffer video = new VideoBuffer(256, 256, 256); // Example dimensions and max frames
        VideoBuffer.WriteToFile(video, filename);
    }
}