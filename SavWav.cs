using System.IO;
using UnityEngine;

public static class SavWav
{
    const int HEADER_SIZE = 44;

    public static bool Save(string filename, AudioClip clip)
    {
        if (!filename.ToLower().EndsWith(".wav"))
        {
            filename += ".wav";
        }

        var filepath = filename;

        // Make sure directory exists
        Directory.CreateDirectory(Path.GetDirectoryName(filepath));

        using (FileStream fileStream = new FileStream(filepath, FileMode.Create))
        {
            int sampleCount = clip.samples;
            int frequency = clip.frequency;
            int channelCount = 1; // Force mono
            float[] samples = new float[sampleCount];
            clip.GetData(samples, 0);

            // Write empty header
            fileStream.Seek(0, SeekOrigin.Begin);
            for (int i = 0; i < HEADER_SIZE; i++)
                fileStream.WriteByte(0);

            // Convert float samples to 16-bit PCM
            short[] intData = new short[samples.Length];
            byte[] bytesData = new byte[samples.Length * 2];
            int rescaleFactor = 32767;

            for (int i = 0; i < samples.Length; i++)
            {
                intData[i] = (short)(samples[i] * rescaleFactor);
                byte[] byteArr = System.BitConverter.GetBytes(intData[i]);
                byteArr.CopyTo(bytesData, i * 2);
            }

            fileStream.Write(bytesData, 0, bytesData.Length);

            // Write header
            fileStream.Seek(0, SeekOrigin.Begin);

            fileStream.Write(System.Text.Encoding.UTF8.GetBytes("RIFF"), 0, 4);
            fileStream.Write(System.BitConverter.GetBytes(fileStream.Length - 8), 0, 4);
            fileStream.Write(System.Text.Encoding.UTF8.GetBytes("WAVE"), 0, 4);
            fileStream.Write(System.Text.Encoding.UTF8.GetBytes("fmt "), 0, 4);
            fileStream.Write(System.BitConverter.GetBytes(16), 0, 4);
            fileStream.Write(System.BitConverter.GetBytes((short)1), 0, 2); // PCM
            fileStream.Write(System.BitConverter.GetBytes((short)channelCount), 0, 2);
            fileStream.Write(System.BitConverter.GetBytes(frequency), 0, 4);
            fileStream.Write(System.BitConverter.GetBytes(frequency * channelCount * 2), 0, 4); // byte rate
            fileStream.Write(System.BitConverter.GetBytes((short)(channelCount * 2)), 0, 2); // block align
            fileStream.Write(System.BitConverter.GetBytes((short)16), 0, 2); // bits per sample
            fileStream.Write(System.Text.Encoding.UTF8.GetBytes("data"), 0, 4);
            fileStream.Write(System.BitConverter.GetBytes(samples.Length * 2), 0, 4);
        }

        return true;
    }
}
