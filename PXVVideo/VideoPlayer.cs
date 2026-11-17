using System;

using System.Diagnostics;

namespace WXV.PXVVideo;

public class VideoPlayer
{
    private readonly VideoBuffer videoBuffer;

    public VideoPlayer(string videoPath)
    {
        videoBuffer = VideoBuffer.ReadFromFile(videoPath);
    }

    public void Play(Action<VideoFrame, int> callback)
    {
        Play(videoBuffer, callback);
    }

    public static void Play(
        VideoBuffer videoBuffer,
        Action<VideoFrame, int> callback)
    {
        Stopwatch stopwatch =
            Stopwatch.StartNew();

        double frameTime =
            1000.0 / videoBuffer.FPS;

        for (int i = 0;
             i < videoBuffer.FrameCount;
             i++)
        {
            callback(
                videoBuffer.GetFrame(i),
                i);

            double targetTime =
                (i + 1) * frameTime;

            while (stopwatch.Elapsed.TotalMilliseconds <
                   targetTime)
            {
                Thread.Yield();
            }
        }
    }
}