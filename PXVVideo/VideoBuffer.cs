using System;
using System.Drawing;

namespace PXVVideo;

public interface ISetter
{
	void Set(object? value);
	object Get();
}

public static class MagicNumber
{
	public static readonly byte[] Value = { 0x70, 0x78, 0x76, 0x69, 0x64, 0x65, 0x6f };
}

public struct VideoBufferType { }

public class VideoBuffer
{
	private const byte CurrentVersion = 1;

	public static VideoBuffer ReadFromFile(string path)
	{
		byte[] file = File.ReadAllBytes(path);
		int headerLength = MagicNumber.Value.Length + 4;
		if (file.Length < headerLength)
			throw new InvalidDataException("Video file is too short to contain a complete header.");

		if (!file.AsSpan(0, MagicNumber.Value.Length).SequenceEqual(MagicNumber.Value))
			throw new InvalidDataException("Magic number does not match!");

		int version = file[MagicNumber.Value.Length];
		int width = file[MagicNumber.Value.Length + 1];
		int height = file[MagicNumber.Value.Length + 2];
		int frameCount = file[MagicNumber.Value.Length + 3];

		// Older files used the frame count in place of the version byte.
		if (version != CurrentVersion && version != frameCount)
			throw new InvalidDataException($"Video version {version} is not supported.");

		long expectedLength = headerLength + (long)width * height * frameCount * 4;
		if (file.Length != expectedLength)
			throw new InvalidDataException($"Video data length is {file.Length}, expected {expectedLength} bytes.");

		VideoBuffer video = new(width, height, frameCount);
		int offset = headerLength;
		for (int frameIndex = 0; frameIndex < frameCount; frameIndex++)
		{
			VideoFrame frame = new(width, height);
			for (int x = 0; x < width; x++)
			{
				for (int y = 0; y < height; y++)
				{
					frame.frame[x, y].Set(file[offset], file[offset + 1], file[offset + 2], file[offset + 3]);
					offset += 4;
				}
			}
			video.frames[frameIndex] = frame;
		}

		return video;
	}

	public static void WriteToFile(VideoBuffer video, string path)
	{
		List<byte> file = new List<byte>();
		file.AddRange(MagicNumber.Value);
		file.Add(CurrentVersion);
		file.Add(ToHeaderByte(video.dimensions.X, nameof(video.dimensions.X)));
		file.Add(ToHeaderByte(video.dimensions.Y, nameof(video.dimensions.Y)));
		file.Add(ToHeaderByte(video.frames.Length, nameof(video.frames)));

		foreach (var f in video.frames)
		{
			var frame = f;
			if (frame == null) frame = new VideoFrame(video.dimensions.X, video.dimensions.Y);
			for (int i = 0; i < frame.size.X; i++)
			{
				for (int j = 0; j < frame.size.Y; j++)
				{
					file.Add(frame.frame[i, j].A);
					file.Add(frame.frame[i, j].R);
					file.Add(frame.frame[i, j].G);
					file.Add(frame.frame[i, j].B);
				}
			}
		}

		File.WriteAllBytes(path, file.ToArray());
	}

	private static byte ToHeaderByte(int value, string name)
	{
		if (value < 0 || value > byte.MaxValue)
			throw new ArgumentOutOfRangeException(name, value, "Video header values must be between 0 and 255.");
		return (byte)value;
	}

	public VideoBuffer(int width, int height, int maxframes)
	{
		dimensions = new Point(width, height);
		this.maxFrames = maxframes;
		frames = new VideoFrame[maxframes];
	}

	public int maxFrames;
	public Point dimensions;

	public VideoFrame[] frames;

	public VideoFrame NewFrame()
	{
		return new VideoFrame(dimensions.X, dimensions.Y);
	}

	public VideoFrame AddFrame(VideoFrame f)
	{
		int index = Array.FindIndex(frames, frame => frame == null);
		if (index < 0)
			throw new InvalidOperationException("The video buffer has no remaining frame slots.");
		frames[index] = f;
		return frames[index];
	}

	public VideoFrame AddNewFrame()
	{
		return AddFrame(NewFrame());
	}

	public void DisplayBytes()
	{
		int frameIndex = 0;
		foreach (var f in frames)
		{
			frameIndex++;
			Console.WriteLine($"Frame {frameIndex}:");
			var frame = f;
			if (f == null) frame = new VideoFrame(dimensions.X, dimensions.Y);
			for (int i = 0; i < frame.size.X; i++)
			{
				for (int j = 0; j < frame.size.Y; j++)
				{
					Console.WriteLine($"ARGB({frame.frame[i, j].A}, {frame.frame[i, j].R}, {frame.frame[i, j].G}, {frame.frame[i, j].B})");
				}
			}
			Console.WriteLine(); // Add a blank line between frames for readability.
		}
	}

	public VideoFrame GetFrame(int index)
	{
		if (index < 0 || index >= frames.Length)
			throw new ArgumentOutOfRangeException(nameof(index), index, "Frame index is out of range.");
		var frame = frames[index];
		if (frame == null) frame = new VideoFrame(dimensions.X, dimensions.Y);
		return frame;
	}
}

public class VideoFrame
{
	public Point size;
	public ARGB[,] frame;

	public VideoFrame(int width, int height)
	{
		// Create blank.
		size = new(width, height);
		frame = new ARGB[size.X, size.Y];

		// Create a default ARGB value for all pixels.
		for (int i = 0; i < size.X; i++)
		{
			for (int j = 0; j < size.Y; j++)
			{
				new Random().Next(0,255);
				frame[i, j].Set(255, (byte)new Random().Next(0,255), (byte)new Random().Next(0,255), (byte)new Random().Next(0,255));
			}
		}
	}
}

public struct ARGB
{
	public byte A;
	public byte R;
	public byte G;
	public byte B;

	public void Set(byte a, byte r, byte g, byte b)
	{
		A = a;
		R = r;
		G = g;
		B = b;
	}
}