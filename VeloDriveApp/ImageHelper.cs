using System;
using System.IO;
using System.Windows.Media.Imaging;

namespace VeloDriveApp
{
    /// <summary>
    /// Работа с фотографиями товаров, которые лежат в папке Images рядом с программой.
    /// </summary>
    public static class ImageHelper
    {
        public const int MaxWidth = 300;
        public const int MaxHeight = 200;

        private static string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        private static string ImagesDir
        {
            get { return Path.Combine(BaseDir, "Images"); }
        }

        private static string PlaceholderPath
        {
            get { return Path.Combine(ImagesDir, "picture.png"); }
        }

        /// <summary>Загружает фото по относительному пути; если файла нет, возвращает заглушку.</summary>
        public static BitmapImage Load(string relativePath)
        {
            string fullPath = null;
            if (!string.IsNullOrWhiteSpace(relativePath))
            {
                fullPath = Path.Combine(BaseDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
            }

            if (fullPath == null || !File.Exists(fullPath))
            {
                fullPath = PlaceholderPath;
            }

            return LoadFile(fullPath);
        }

        /// <summary>Загружает картинку так, чтобы файл не оставался заблокированным (его можно удалить).</summary>
        public static BitmapImage LoadFile(string fullPath)
        {
            BitmapImage image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            image.UriSource = new Uri(fullPath, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            return image;
        }

        /// <summary>Копирует выбранный файл в папку Images под уникальным именем и возвращает относительный путь.</summary>
        public static string SaveCopy(string sourceFile)
        {
            Directory.CreateDirectory(ImagesDir);
            string fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(sourceFile).ToLower();
            File.Copy(sourceFile, Path.Combine(ImagesDir, fileName));
            return "Images/" + fileName;
        }

        /// <summary>Удаляет старое фото из папки (заглушку не трогает).</summary>
        public static void DeleteFile(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            string fullPath = Path.GetFullPath(Path.Combine(BaseDir, relativePath.Replace('/', Path.DirectorySeparatorChar)));
            bool isInImages = fullPath.StartsWith(Path.GetFullPath(ImagesDir), StringComparison.OrdinalIgnoreCase);
            bool isPlaceholder = string.Equals(fullPath, Path.GetFullPath(PlaceholderPath), StringComparison.OrdinalIgnoreCase);
            if (isInImages && !isPlaceholder && File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
    }
}
