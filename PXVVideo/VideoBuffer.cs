using System;
using System.Buffers.Binary;
using System.Drawing;

namespace WXV.PXVVideo;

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
	private const byte CurrentVersion = 2;
	private const byte LegacyVersion = 1;

	public static VideoBuffer ReadFromFile(string path)
	{
		byte[] file = File.ReadAllBytes(path);
		int versionOffset = MagicNumber.Value.Length;
		int legacyHeaderLength = versionOffset + 4;
		if (file.Length < legacyHeaderLength)
			throw new InvalidDataException("Video file is too short to contain a complete header.");

		if (!file.AsSpan(0, MagicNumber.Value.Length).SequenceEqual(MagicNumber.Value))
			throw new InvalidDataException("Magic number does not match!");

		int version = file[versionOffset];
		int width;
		int height;
		int frameCount;
		int headerLength;

		if (version == CurrentVersion)
		{
			headerLength = versionOffset + 1 + 3 * sizeof(int);
			if (file.Length < headerLength)
				throw new InvalidDataException("Video file is too short to contain a complete header.");

			width = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(versionOffset + 1, sizeof(int)));
			height = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(versionOffset + 1 + sizeof(int), sizeof(int)));
			frameCount = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(versionOffset + 1 + 2 * sizeof(int), sizeof(int)));
		}
		else
		{
			headerLength = legacyHeaderLength;
			width = file[versionOffset + 1];
			height = file[versionOffset + 2];
			frameCount = file[versionOffset + 3];

			// Older files used the frame count in place of the version byte.
			if (version != LegacyVersion && version != frameCount)
				throw new InvalidDataException($"Video version {version} is not supported.");
		}

		if (width <= 0 || height <= 0 || frameCount < 0)
			throw new InvalidDataException("Video dimensions must be positive and frame count cannot be negative.");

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
		AddInt32LittleEndian(file, video.dimensions.X);
		AddInt32LittleEndian(file, video.dimensions.Y);
		AddInt32LittleEndian(file, video.frames.Length);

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

	private static void AddInt32LittleEndian(List<byte> destination, int value)
	{
		Span<byte> bytes = stackalloc byte[sizeof(int)];
		BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
		for (int i = 0; i < bytes.Length; i++)
			destination.Add(bytes[i]);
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
				new Random().Next(0, 255);
				frame[i, j].Set((byte)new Random().Next(255, 255), (byte)new Random().Next(0, 255), (byte)new Random().Next(0, 255), (byte)new Random().Next(0, 255));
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