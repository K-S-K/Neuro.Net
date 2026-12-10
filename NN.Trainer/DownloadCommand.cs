using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;

using NN.Data;

namespace NN.Trainer;

/// <summary>
/// <c>download [--data data/mnist]</c> — fetch the four MNIST files and check their SHA-256.
/// </summary>
public static class DownloadCommand
{
    public static async Task<int> Run(CommandLine cl)
    {
        string dir = cl.GetString("data", Program.DefaultDataDir);
        cl.EnsureAllUsed();

        Directory.CreateDirectory(dir);
        using HttpClient http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };

        bool allOk = true;

        foreach (string file in MnistFiles.All)
        {
            string path = Path.Combine(dir, file);

            if (File.Exists(path))
            {
                Console.WriteLine($"  {file}: already present");
                allOk &= Verify(file, path);
                continue;
            }

            string url = MnistFiles.MirrorUrl + file;
            Console.Write($"  {file}: downloading from {url} ... ");

            string tmp = path + ".part";
            using (HttpResponseMessage resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
            {
                resp.EnsureSuccessStatusCode();
                await using FileStream fs = File.Create(tmp);
                await resp.Content.CopyToAsync(fs);
            }
            File.Move(tmp, path, overwrite: true);

            Console.WriteLine($"{new FileInfo(path).Length / 1024} KB");
            allOk &= Verify(file, path);
        }

        Console.WriteLine(allOk ? "Done." : "Some checksums did not match: delete those files and run download again.");
        return allOk ? 0 : 1;
    }

    private static bool Verify(string file, string path)
    {
        string actual = Sha256Of(path);

        if (!MnistFiles.Sha256.TryGetValue(file, out string expected))
        {
            Console.WriteLine($"    sha256 {actual} (not pinned)");
            return true;
        }

        bool ok = string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        Console.WriteLine(ok ? "    checksum OK" : $"    CHECKSUM MISMATCH: got {actual}, expected {expected}");
        return ok;
    }

    private static string Sha256Of(string path)
    {
        using FileStream fs = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(fs));
    }
}
