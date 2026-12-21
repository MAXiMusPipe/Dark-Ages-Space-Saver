using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Text.RegularExpressions;
using Eternal;

namespace DarkAges
{
    internal sealed class Archive
    {
        internal const string IntroArchive = "gameresources_0_0_2.streamdb";
        internal const ulong IntroId = 0xB99AE7A8A09C82BBUL;
        internal const int IntroLength = 27455356;
        const string IntroHash = "E704DE5F4502D3E4D21A2512C2E2DA4DD0558E80E3A964A7A2A6E935E8B2880F";
        // Each set has three texture choices: unchanged, 2048, 1024.
        internal const int RemoveIntro = 3;
        internal long IntroOffset;
        byte[] shortIntro;
        internal string Path, Signature;
        internal HashSet<ulong> High = new HashSet<ulong>(), Medium = new HashSet<ulong>();
        internal long Size;
        internal int Count;
        internal long[] Savings = new long[2 * RemoveIntro];

        internal bool MatchesIntro(Stream input)
        {
            if (IntroOffset <= 0 || IntroOffset > input.Length - IntroLength) return false;
            input.Position = IntroOffset;
            using var reader = new BinaryReader(input, System.Text.Encoding.UTF8, true);
            using var sha = SHA256.Create();
            byte[] data = reader.ReadBytes(IntroLength);
            if (data.Length != IntroLength || BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "") != IntroHash)
                return false;

            // This verified KB2n file has one audio track. Keep its first keyframe
            // and the two offsets needed for a one-frame Bink index.
            const int index = 60;
            const int header = index + 8;
            int first = BitConverter.ToInt32(data, index) & ~1;
            int next = BitConverter.ToInt32(data, index + 4) & ~1;
            int length = next - first;
            shortIntro = new byte[header + length];
            Buffer.BlockCopy(data, 0, shortIntro, 0, header);
            Buffer.BlockCopy(data, first, shortIntro, header, length);
            using var writer = new BinaryWriter(new MemoryStream(shortIntro));
            writer.BaseStream.Position = 4;
            writer.Write(shortIntro.Length - 8);
            writer.Write(1);
            writer.Write(length);
            writer.Write(1);
            writer.BaseStream.Position = index;
            writer.Write(header | 1);
            writer.Write(shortIntro.Length);
            return true;
        }

        internal Layout Plan(Stream input, int option)
        {
            int textures = option % RemoveIntro;
            var drop = new HashSet<ulong>();
            if (textures > 0) drop.UnionWith(High);
            if (textures == 2) drop.UnionWith(Medium);
            byte[] video = option >= RemoveIntro && IntroOffset > 0 ? shortIntro : null;
            if ((drop.Count == 0 && video == null) || drop.Count == Count) return null;
            var profile = new Profile {
                Physical = true, Name = System.IO.Path.GetFileName(Path),
                High = drop, Mid = new HashSet<ulong>()
            };
            // Both tiers already have their complete selection. The shared writer uses
            // its 2048 path to avoid the Eternal-specific 1024 size reference.
            return new Layout(input, profile, 2048, replacementKey: IntroId, replacement: video);
        }

        internal void Rewrite(int option, Action guard, CancellationToken token)
        {
            if (Savings[option] == 0) return;
            string temp = Path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            bool owned = false;
            try {
                guard();
                using (var input = File.OpenRead(Path)) {
                    Layout.Require(StreamIndex.Inspect(Path, true) == Signature, Path);
                    if (option >= RemoveIntro && IntroOffset > 0)
                        Layout.Require(MatchesIntro(input), "Startup video / Заставка");
                    var plan = Plan(input, option);
                    Layout.Require(plan.Length == Size - Savings[option], Path);
                    if (new DriveInfo(System.IO.Path.GetPathRoot(Path)).AvailableFreeSpace < plan.Length + (64L << 20))
                        throw new IOException("Insufficient space / Недостаточно места");
                    using var output = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
                    owned = true;
                    plan.Transfer(input, output, false, _ => token.ThrowIfCancellationRequested());
                    output.Flush(true);
                    plan.Transfer(input, output, true, _ => token.ThrowIfCancellationRequested());
                }
                StreamIndex.Inspect(temp, true);
                guard();
                Layout.Require(StreamIndex.Inspect(Path, false) == Signature, Path);
                File.Replace(temp, Path, null);
                owned = false;
            } finally {
                if (owned) File.Delete(temp);
            }
        }
    }

    internal sealed class Scanner
    {
        internal readonly string Root, Build;
        internal readonly List<Archive> Files = new List<Archive>();
        internal bool Known, Cached;
        internal long Total;
        readonly string cache;
        static Stream Resource(string name) => Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        static string Field(string text, string key) =>
            Regex.Match(text, "\"" + key + "\"\\s+\"([^\"]+)\"").Groups[1].Value;

        string ReadBuild()
        {
            Layout.Require(File.Exists(Path.Combine(Root,"DOOMTheDarkAges.exe")), "DOOMTheDarkAges.exe");
            string path = Path.Combine(Root, @"..\..\appmanifest_3017860.acf");
            if (!File.Exists(path)) return null;
            string manifest = File.ReadAllText(path);
            string id = Field(manifest, "buildid");
            Layout.Require(Field(manifest,"appid") == "3017860" && Field(manifest,"StateFlags") == "4"
                && Field(manifest,"installdir").Equals(new DirectoryInfo(Root).Name, StringComparison.OrdinalIgnoreCase)
                && Regex.IsMatch(id, @"^\d{1,16}$"),
                "Check Steam installation / Проверьте установку Steam");
            return id;
        }

        internal Scanner(string root, IProgress<(double Fraction, string Name)> progress)
        {
            Root = Path.GetFullPath(root);
            Build = ReadBuild();
            cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DarkAgesSpaceSaver", "tables-v1-" + Build + ".txt");
            string folder = Path.Combine(Root, "base");
            var paths = Build == null ? new[]{Path.Combine(folder,Archive.IntroArchive)}
                : Directory.GetFiles(folder, "*.streamdb", SearchOption.AllDirectories);
            foreach (string path in paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase)) {
                Layout.Require(Path.GetDirectoryName(path) == folder, path);
                Files.Add(new Archive { Path = path, Signature = StreamIndex.Inspect(path,false), Size = new FileInfo(path).Length });
                progress.Report((Files.Count / (3.0 * paths.Length + 1), Path.GetFileName(path)));
            }
            Layout.Require(Files.Count > 0, folder);
            using var reference = new StreamReader(Resource("index"));
            Known = Build == "27066359" && Matches(reference.ReadToEnd());
            Cached = Build != null && !Known && File.Exists(cache) && Matches(File.ReadAllText(cache));
        }

        bool Matches(string data) => data.Split(new[]{'\r','\n'}, StringSplitOptions.RemoveEmptyEntries)
            .OrderBy(row => row,StringComparer.Ordinal).SequenceEqual(Files.Select(f => f.Signature)
            .OrderBy(row => row,StringComparer.Ordinal));

        sealed class Block
        {
            internal Archive File;
            internal int Length;
            internal bool Pinned;
        }

        // Group by resource pack and shard. The middle number selects the streaming tier.
        internal void Analyze(bool verifyTables, IProgress<(double Fraction, string Name)> progress)
        {
            // Three passes over the archives, then a final consistency check.
            int done = Files.Count;
            void Report(Archive file) => progress.Report((++done / (3.0 * Files.Count + 1), Path.GetFileName(file.Path)));
            var groups = new Dictionary<string,Dictionary<ulong,Block>>();
            foreach (var file in Files) {
                if (verifyTables || (!Known && !Cached))
                    Layout.Require(StreamIndex.Inspect(file.Path,true) == file.Signature,file.Path);
                Match match = Regex.Match(Path.GetFileName(file.Path), @"^gameresources_(\d+)_[012]_(\d+)\.streamdb$");
                if (!match.Success) {
                    Report(file);
                    continue;
                }
                string group = match.Groups[1].Value + "/" + match.Groups[2].Value;
                if (!groups.TryGetValue(group,out var blocks)) groups[group] = blocks = new Dictionary<ulong,Block>();
                using var reader = new BinaryReader(File.OpenRead(file.Path));
                reader.BaseStream.Position = 24;
                int count = reader.ReadInt32();
                file.Count = count;
                Layout.Require(count > 0 && count <= 200000 && reader.ReadInt32() == 3,file.Path);
                for (int i = 0; i < count; i++) {
                    ulong key = reader.ReadUInt64();
                    long offset = 16L * reader.ReadUInt32();
                    int length = reader.ReadInt32();
                    if (key == Archive.IntroId && length == Archive.IntroLength &&
                        Path.GetFileName(file.Path).Equals(Archive.IntroArchive,StringComparison.OrdinalIgnoreCase))
                        file.IntroOffset = offset;
                    if (blocks.ContainsKey(key)) blocks[key].Pinned = true;
                    else blocks.Add(key,new Block { File = file, Length = length });
                }
                int sets = reader.ReadInt32(), bytes = reader.ReadInt32();
                Layout.Require(sets >= 0 && sets <= 2 && bytes >= 8 + sets*16 && bytes <= 16777216,file.Path);
                reader.BaseStream.Position += 16 * sets;
                for (int i = 8 + 16*sets; i < bytes; i += 8) blocks[reader.ReadUInt64()].Pinned = true;
                Report(file);
            }

            using var catalog = new BinaryReader(Resource("mips"));
            while (Build != null && catalog.BaseStream.Position < catalog.BaseStream.Length) {
                int count = catalog.ReadByte();
                var chain = new (ulong Key, int Width, int Size)[count];
                for (int i = 0; i < count; i++)
                    chain[i] = (catalog.ReadUInt64(), catalog.ReadInt32(), catalog.ReadInt32());
                foreach (var blocks in groups.Values) {
                    // Require an intact low-resolution suffix. Missing top levels are
                    // allowed so a completed or interrupted reduction can be rescanned.
                    for (int i = count - 1; i >= 0; i--) {
                        var mip = chain[i];
                        if (!blocks.TryGetValue(mip.Key,out var block) || block.Length != mip.Size) break;
                        if (mip.Width <= 1024) continue;
                        if (block.Pinned) continue;
                        var selected = mip.Width > 2048 ? block.File.High : block.File.Medium;
                        selected.Add(mip.Key);
                    }
                }
            }
            foreach (var file in Files) {
                using var input = File.OpenRead(file.Path);
                if (file.IntroOffset > 0 && (groups["0/2"][Archive.IntroId].Pinned || !file.MatchesIntro(input)))
                    file.IntroOffset = 0;
                for (int option = 1; option < file.Savings.Length; option++) {
                    if (option >= Archive.RemoveIntro && file.IntroOffset == 0) {
                        file.Savings[option] = file.Savings[option - Archive.RemoveIntro];
                        continue;
                    }
                    var plan = file.Plan(input,option);
                    if (plan != null) file.Savings[option] = file.Size - plan.Length;
                }
                Report(file);
            }
            Total = Directory.EnumerateFiles(Root,"*",SearchOption.AllDirectories).Sum(p => new FileInfo(p).Length);
            Check(false);
            if (Build != null && !Known && !Cached) {
                Directory.CreateDirectory(Path.GetDirectoryName(cache));
                string temp = cache + Guid.NewGuid().ToString("N");
                try {
                    File.WriteAllLines(temp, Files.Select(f => f.Signature));
                    if (File.Exists(cache)) File.Replace(temp,cache,null);
                    else File.Move(temp,cache);
                } finally { File.Delete(temp); }
            }
        }

        internal void Check(bool writing)
        {
            Layout.Require(ReadBuild() == Build, "Steam Build ID");
            if (writing) {
                foreach (var name in new[]{"DOOMTheDarkAges","idTechLauncher"})
                    if (Process.GetProcessesByName(name).Length != 0) throw new IOException("Close / Закройте " + name);
                foreach (var path in Files.Select(f => f.Path).Concat(new[]{Root, Path.Combine(Root,"base")}))
                    Layout.Require((File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0,path);
            }
            Layout.Require(Files.All(f => StreamIndex.Inspect(f.Path,false) == f.Signature), "Rescan / Повторите проверку");
        }

        internal void Apply(int option, Action<string> progress, CancellationToken token)
        {
            void Guard()
            {
                token.ThrowIfCancellationRequested();
                Check(true);
                token.ThrowIfCancellationRequested();
            }
            Guard();
            foreach (var file in Files.Where(f => f.Savings[option] > 0)) {
                progress(Path.GetFileName(file.Path));
                file.Rewrite(option, Guard, token);
                file.Signature = StreamIndex.Inspect(file.Path,true);
            }
        }
    }
}
