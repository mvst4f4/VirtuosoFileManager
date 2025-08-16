using MemoryVirtuosoFileManager.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace MemoryVirtuosoFileManager.Services
{
    public class FileService
    {
        public List<FileItem> ListFiles(string path)
        {
            var items = new List<FileItem>(50);
            try
            {
                foreach (var file in Directory.GetFiles(path))
                {
                    try
                    {
                        var fi = new FileInfo(file);
                        items.Add(new FileItem(fi.Name, fi.Extension, $"{fi.Length / 1024} KB", fi.FullName));
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Error listing file {file}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error listing files in {path}: {ex.Message}");
            }
            return items;
        }
    }
}