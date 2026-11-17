using System;
using System.Buffers.Binary;
using System.Drawing;
using System.IO.Compression;

namespace WXV.PXVVideo;

public interface ISetter
{
	void Set(object? value);
	object Get();
}

/*
public static class MagicNumber
{
	public static readonly byte[] Value = { 0x70, 0x78, 0x76, 0x69, 0x64, 0x65, 0x6f };
}
*/

public static class MagicNumber
{
    public static readonly byte[] Value =
    {
        0x70, // p
        0x78, // x
        0x76, // v
        0x69, // i
        0x64, // d
        0x65, // e
        0x6F  // o
    };
}

public struct VideoBufferType { }

public class VideoBuffer
{
    private const byte Version = 3;

    public int Width { get; }

    public int Height { get; }

    public int FPS { get; set; }

    public int KeyframeInterval { get; set; } = 30;

    private readonly List<VideoFrame> _frames =
        new();

    public IReadOnlyList<VideoFrame> Frames =>
        _frames;

    public int FrameCount =>
        _frames.Count;

    public VideoBuffer(
        int width,
        int height,
        int fps)
    {
        Width = width;
        Height = height;
        FPS = fps;
    }

    public void AddFrame(VideoFrame frame)
    {
        if (frame.Size.X != Width ||
            frame.Size.Y != Height)
        {
            throw new InvalidOperationException(
                "Frame dimensions mismatch.");
        }

        _frames.Add(frame);
    }

    public VideoFrame GetFrame(int index)
    {
        return _frames[index];
    }

    public VideoFrame NewFrame()
    {
        return new VideoFrame(
            Width,
            Height);
    }

    public static void WriteToFile(
        VideoBuffer video,
        string path)
    {
        using FileStream fs =
            File.Create(path);

        using BinaryWriter bw =
            new(fs);

        //----------------------------------------
        // HEADER
        //----------------------------------------

        bw.Write(MagicNumber.Value);

        bw.Write(Version);

        bw.Write(video.Width);
        bw.Write(video.Height);

        bw.Write(video.FPS);

        bw.Write(video.FrameCount);

        bw.Write(video.KeyframeInterval);

        //----------------------------------------
        // FRAMES
        //----------------------------------------

        VideoFrame? previous = null;

        for (int i = 0;
             i < video.FrameCount;
             i++)
        {
            VideoFrame current =
                video._frames[i];

            bool keyframe =
                previous == null ||
                i % video.KeyframeInterval == 0;

            if (keyframe)
            {
                byte[] raw =
                    SerializeKeyframe(
                        current);

                byte[] compressed =
                    Compress(raw);

                bw.Write(
                    (byte)FrameType.Keyframe);

                bw.Write(raw.Length);

                bw.Write(compressed.Length);

                bw.Write(compressed);
            }
            else
            {
                List<PixelDelta> deltas =
                    BuildDelta(
                        previous!,
                        current);

                byte[] raw =
                    SerializeDelta(
                        deltas);

                byte[] compressed =
                    Compress(raw);

                bw.Write(
                    (byte)FrameType.Delta);

                bw.Write(raw.Length);

                bw.Write(compressed.Length);

                bw.Write(compressed);
            }

            previous = current;
        }
    }

    public static VideoBuffer ReadFromFile(
        string path)
    {
        using FileStream fs =
            File.OpenRead(path);

        using BinaryReader br =
            new(fs);

        byte[] magic =
            br.ReadBytes(
                MagicNumber.Value.Length);

        if (!magic.SequenceEqual(
                MagicNumber.Value))
        {
            throw new InvalidDataException(
                "Invalid PXV file.");
        }

        byte version =
            br.ReadByte();

        if (version != Version)
        {
            throw new InvalidDataException(
                $"Unsupported version {version}");
        }

        int width =
            br.ReadInt32();

        int height =
            br.ReadInt32();

        int fps =
            br.ReadInt32();

        int frameCount =
            br.ReadInt32();

        int keyframeInterval =
            br.ReadInt32();

        VideoBuffer video =
            new(width, height, fps);

        video.KeyframeInterval =
            keyframeInterval;

        VideoFrame? previous = null;

        for (int i = 0;
             i < frameCount;
             i++)
        {
            FrameType type =
                (FrameType)br.ReadByte();

            int rawLength =
                br.ReadInt32();

            int compressedLength =
                br.ReadInt32();

            byte[] compressed =
                br.ReadBytes(
                    compressedLength);

            byte[] raw =
                Decompress(
                    compressed);

            VideoFrame frame;

            if (type ==
                FrameType.Keyframe)
            {
                frame =
                    DeserializeKeyframe(
                        raw,
                        width,
                        height);
            }
            else
            {
                frame =
                    ApplyDelta(
                        previous!,
                        raw);
            }

            video.AddFrame(frame);

            previous = frame;
        }

        return video;
    }

    public void DisplayBytes()
    {
        int frameNumber = 0;

        foreach (var frame in _frames)
        {
            frameNumber++;

            Console.WriteLine(
                $"FRAME {frameNumber}");

            for (int y = 0;
                 y < frame.Size.Y;
                 y++)
            {
                for (int x = 0;
                     x < frame.Size.X;
                     x++)
                {
                    var p =
                        frame.Pixels[x, y];

                    Console.WriteLine(
                        $"ARGB({p.A},{p.R},{p.G},{p.B})");
                }
            }

            Console.WriteLine();
        }
    }

    //------------------------------------------------------
    // KEYFRAME SERIALIZATION
    //------------------------------------------------------

    private static byte[]
        SerializeKeyframe(
            VideoFrame frame)
    {
        byte[] bytes =
            new byte[
                frame.Size.X *
                frame.Size.Y *
                4];

        int offset = 0;

        for (int y = 0;
             y < frame.Size.Y;
             y++)
        {
            for (int x = 0;
                 x < frame.Size.X;
                 x++)
            {
                var p =
                    frame.Pixels[x, y];

                bytes[offset++] = p.A;
                bytes[offset++] = p.R;
                bytes[offset++] = p.G;
                bytes[offset++] = p.B;
            }
        }

        return bytes;
    }

    private static VideoFrame
        DeserializeKeyframe(
            byte[] data,
            int width,
            int height)
    {
        VideoFrame frame =
            new(width, height);

        int offset = 0;

        for (int y = 0;
             y < height;
             y++)
        {
            for (int x = 0;
                 x < width;
                 x++)
            {
                frame.Pixels[x, y].Set(
                    data[offset],
                    data[offset + 1],
                    data[offset + 2],
                    data[offset + 3]);

                offset += 4;
            }
        }

        return frame;
    }

    //------------------------------------------------------
    // DELTA
    //------------------------------------------------------

    private static List<PixelDelta>
        BuildDelta(
            VideoFrame previous,
            VideoFrame current)
    {
        List<PixelDelta> deltas =
            new();

        int index = 0;

        for (int y = 0;
             y < current.Size.Y;
             y++)
        {
            for (int x = 0;
                 x < current.Size.X;
                 x++)
            {
                var a =
                    previous.Pixels[x, y];

                var b =
                    current.Pixels[x, y];

                if (a.A != b.A ||
                    a.R != b.R ||
                    a.G != b.G ||
                    a.B != b.B)
                {
                    deltas.Add(
                        new PixelDelta
                        {
                            PixelIndex = index,
                            A = b.A,
                            R = b.R,
                            G = b.G,
                            B = b.B
                        });
                }

                index++;
            }
        }

        return deltas;
    }

    private static byte[]
        SerializeDelta(
            List<PixelDelta> deltas)
    {
        using MemoryStream ms =
            new();

        using BinaryWriter bw =
            new(ms);

        bw.Write(deltas.Count);

        foreach (var d in deltas)
        {
            bw.Write(d.PixelIndex);

            bw.Write(d.A);
            bw.Write(d.R);
            bw.Write(d.G);
            bw.Write(d.B);
        }

        return ms.ToArray();
    }

    private static VideoFrame
        ApplyDelta(
            VideoFrame previous,
            byte[] raw)
    {
        VideoFrame frame =
            previous.Clone();

        using MemoryStream ms =
            new(raw);

        using BinaryReader br =
            new(ms);

        int count =
            br.ReadInt32();

        for (int i = 0;
             i < count;
             i++)
        {
            int pixelIndex =
                br.ReadInt32();

            byte a =
                br.ReadByte();

            byte r =
                br.ReadByte();

            byte g =
                br.ReadByte();

            byte b =
                br.ReadByte();

            int x =
                pixelIndex %
                frame.Size.X;

            int y =
                pixelIndex /
                frame.Size.X;

            frame.Pixels[x, y]
                .Set(a, r, g, b);
        }

        return frame;
    }

    //------------------------------------------------------
    // COMPRESSION
    //------------------------------------------------------

    private static byte[] Compress(
        byte[] data)
    {
        using MemoryStream output =
            new();

        using (DeflateStream deflate =
            new(
                output,
                CompressionLevel.SmallestSize))
        {
            deflate.Write(data);
        }

        return output.ToArray();
    }

    private static byte[] Decompress(
        byte[] data)
    {
        using MemoryStream input =
            new(data);

        using DeflateStream deflate =
            new(
                input,
                CompressionMode.Decompress);

        using MemoryStream output =
            new();

        deflate.CopyTo(output);

        return output.ToArray();
    }
}

public enum FrameType : byte
{
    Keyframe = 0,
    Delta = 1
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

public struct PixelDelta
{
    public int PixelIndex;

    public byte A;
    public byte R;
    public byte G;
    public byte B;
}

public class VideoFrame
{
    public Point Size { get; }

    public ARGB[,] Pixels { get; }

    public VideoFrame(int width, int height)
    {
        Size = new Point(width, height);
        Pixels = new ARGB[width, height];
    }

    public VideoFrame Clone()
    {
        VideoFrame clone =
            new(Size.X, Size.Y);

        for (int y = 0; y < Size.Y; y++)
        {
            for (int x = 0; x < Size.X; x++)
            {
                clone.Pixels[x, y] =
                    Pixels[x, y];
            }
        }

        return clone;
    }
}