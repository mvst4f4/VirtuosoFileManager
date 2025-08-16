using System;
using System.Collections.Generic;
using System.IO;
using MemoryVirtuosoFileManager.Models;

namespace MemoryVirtuosoFileManager.Services
{
    public class FileService
    {
        public List<FileItem> ListFiles(string path)
        {
            var files = new List<FileItem>();
            try
            {
                foreach (var filePath in Directory.GetFiles(path))
                {
                    var info = new FileInfo(filePath);
                    files.Add(new FileItem(info.Name, info.Extension, info.Length.ToString()));
                }
            }
            catch { /* ignore access denied */ }
            return files;
        }
    }
}
