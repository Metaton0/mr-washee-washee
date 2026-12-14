using System.Collections.Generic;

namespace MrWashee.Save
{
    /// <summary>Kayıt dosya işlemleri. Gerçeği <see cref="DiskSaveFileSystem"/>; testler bellekte sahtesini kullanır.</summary>
    public interface ISaveFileSystem
    {
        bool FileExists(string path);

        string ReadAllText(string path);

        /// <summary>UTF-8 (BOM'suz) yazar.</summary>
        void WriteAllText(string path, string contents);

        /// <summary><paramref name="sourcePath"/>'i hedefin yerine koyar (hedef varsa değiştirir, yoksa taşır).</summary>
        void ReplaceOrMove(string sourcePath, string destinationPath);

        void DeleteFile(string path);

        /// <summary>Klasördeki dosyaların tam yolları; klasör yoksa boş.</summary>
        IEnumerable<string> ListFiles(string directory);

        /// <summary>Klasördeki alt klasörlerin tam yolları; klasör yoksa boş.</summary>
        IEnumerable<string> ListDirectories(string directory);

        void EnsureDirectory(string directory);
    }
}
