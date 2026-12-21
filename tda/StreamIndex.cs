using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Eternal;

namespace DarkAges
{
    public static class StreamIndex
    {
        // Fingerprint only the index. A match says nothing about payload integrity.
        public static string Inspect(string path, bool validate)
        {
            using var input = File.OpenRead(path);
            using var reader = new BinaryReader(input);
            string name = Path.GetFileName(path);
            byte[] head = reader.ReadBytes(32);
            Layout.Require(head.Length == 32, name);
            int count = BitConverter.ToInt32(head, 24);
            long start = BitConverter.ToInt64(head, 8);
            Layout.Require(count > 0 && count <= 200000 && start >= 40 + 16L * count
                && start <= 16 * 1024 * 1024 && start <= input.Length, name);
            input.Position = 0;
            byte[] index = reader.ReadBytes((int)start);
            Layout.Require(index.Length == start, name);

            if (validate)
            {
                // An empty selection exercises the original layout parser without dropping data.
                var profile = new Profile {
                    Name = name, Physical = true,
                    High = new HashSet<ulong>(), Mid = new HashSet<ulong>()
                };
                var layout = new Layout(input, profile, 2048);
                Layout.Require(layout.Length == input.Length, name);
                CheckBlocks(index, count, input.Length, name);
            }
            using var sha = SHA256.Create();
            string digest = BitConverter.ToString(sha.ComputeHash(index)).Replace("-", "");
            return $"{input.Length} {count} {digest} {name}";
        }

        static void CheckBlocks(byte[] index, int count, long length, string name)
        {
            var blocks = new (long Offset, int Size)[count];
            ulong previous = 0;
            for (int i = 0; i < count; i++)
            {
                int at = 32 + 16 * i;
                ulong key = BitConverter.ToUInt64(index, at);
                Layout.Require(i == 0 || key > previous, name);
                previous = key;
                blocks[i] = (16L * BitConverter.ToUInt32(index, at + 8),
                             BitConverter.ToInt32(index, at + 12));
            }
            Array.Sort(blocks);
            long end = index.Length;
            foreach (var block in blocks)
            {
                Layout.Require(block.Size > 0 && block.Offset == ((end + 15) & ~15L), name);
                end = block.Offset + block.Size;
            }
            Layout.Require(end == length, name);
        }
    }
}
