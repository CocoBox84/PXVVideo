using System;

namespace WXV.PXVVideo;

    public class VideoPlayer
    {
		private VideoBuffer videoBuffer;
		public VideoPlayer(string videoPath)
		{
			videoBuffer = VideoBuffer.ReadFromFile(videoPath);
		}

		public void Play(Action<VideoFrame, int> callback)
		{
			Play(videoBuffer, callback);
		}

        public void Play(VideoBuffer videoBuffer, Action<VideoFrame, int> callback)
        {
			// Get frame and send to callback
			int total = videoBuffer.maxFrames;
			for (int i = 0; i < total; i++) {
				Thread.Sleep(100); // Simulate frame delay
				callback(videoBuffer.GetFrame(i), i);
			}
        }
    }