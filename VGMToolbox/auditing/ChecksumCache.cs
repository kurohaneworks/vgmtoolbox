using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ICSharpCode.SharpZipLib.Zip.Compression;
using ICSharpCode.SharpZipLib.Zip.Compression.Streams;

namespace VGMToolbox.auditing
{
    internal static class ChecksumCache
    {
        // Zlib payload: "VGMC", version byte, Int32 count, UInt32 CRCs (little endian).
        private const uint Magic = 0x434D4756;
        private const byte Version = 1;
        private const int MaxEntries = 4000000;

        public static HashSet<string> Load(string path)
        {
            var values = new HashSet<string>();
            if (!File.Exists(path)) return values;
            using (var file = File.OpenRead(path))
            {
                if (file.Length == 0) return values;
                using (var input = new InflaterInputStream(file, new Inflater()))
                using (var reader = new BinaryReader(input))
                {
                    uint magic = reader.ReadUInt32();
                    if (magic == Magic)
                    {
                        Require(reader.ReadByte() == Version);
                        int count = ReadCount(reader);
                        for (int i = 0; i < count; i++)
                            values.Add(reader.ReadUInt32().ToString("X8", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        ReadLegacy(reader, magic, values);
                    }
                    Require(input.ReadByte() == -1);
                }
            }
            return values;
        }

        private static int ReadCount(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            Require(count >= 0 && count <= MaxEntries);
            return count;
        }

        // Accept only the exact legacy string[] record layout. Never resolve
        // types or instantiate objects described by data in a cache file.
        private static void ReadLegacy(BinaryReader reader, uint prefix, HashSet<string> values)
        {
            // SerializedStreamHeader: root 1, no header, version 1.0.
            Require(prefix == 0x100 && reader.ReadByte() == 0 && reader.ReadInt32() == -1 &&
                    reader.ReadInt32() == 1 && reader.ReadInt32() == 0);
            Require(reader.ReadByte() == 17 && reader.ReadInt32() == 1); // ArraySingleString
            int count = ReadCount(reader);
            for (int i = 0; i < count; i++)
            {
                // BinaryObjectString with sequential object ID and eight ASCII hex digits.
                Require(reader.ReadByte() == 6 && reader.ReadInt32() == i + 2 && reader.ReadByte() == 8);
                string crc = Encoding.ASCII.GetString(reader.ReadBytes(8));
                Require(crc.Length == 8);
                foreach (char digit in crc) Require(Uri.IsHexDigit(digit));
                values.Add(crc.ToUpperInvariant());
            }
            Require(reader.ReadByte() == 11); // MessageEnd
        }

        private static void Require(bool valid)
        {
            if (!valid) throw new InvalidDataException("Invalid or unsupported checksum cache.");
        }

        public static void Save(string path, HashSet<string> values)
        {
            Require(values.Count <= MaxEntries);
            // Finish compression before replacing the previous cache, including
            // on the first save after importing a legacy file.
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                using (var output = new DeflaterOutputStream(file, new Deflater(Deflater.BEST_COMPRESSION)))
                using (var writer = new BinaryWriter(output))
                {
                    writer.Write(Magic);
                    writer.Write(Version);
                    writer.Write(values.Count);
                    foreach (string crc in values)
                        writer.Write(UInt32.Parse(crc, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
                }
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally
            {
                File.Delete(temp);
            }
        }
    }
}
