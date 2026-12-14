using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MrWashee.Save
{
    /// <summary>Gerçek disk (<c>System.IO</c>). Yollar <c>Application.persistentDataPath</c> altındadır.</summary>
    public sealed class DiskSaveFileSystem : ISaveFileSystem
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public bool FileExists(string path) => File.Exists(path);

        public string ReadAllText(string path) => File.ReadAllText(path, Utf8NoBom);

        public void WriteAllText(string path, string contents) => File.WriteAllText(path, contents, Utf8NoBom);

        public void ReplaceOrMove(string sourcePath, string destinationPath)
        {
            if (File.Exists(destinationPath))
            {
                File.Replace(sourcePath, destinationPath, null);
            }
            else
            {
                File.Move(sourcePath, destinationPath);
            }
        }

        public void DeleteFile(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        public IEnumerable<string> ListFiles(string directory) =>
            Directory.Exists(directory) ? Directory.GetFiles(directory) : new string[0];

        public IEnumerable<string> ListDirectories(string directory) =>
            Directory.Exists(directory) ? Directory.GetDirectories(directory) : new string[0];

        public void EnsureDirectory(string directory) => Directory.CreateDirectory(directory);
    }
}
