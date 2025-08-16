using System;

namespace MemoryVirtuosoFileManager.Models
{
    public class FileItem
    {
        public string Name { get; }
        public string Type { get; }
        public string SizeString { get; }
        public string FullPath { get; }

        public FileItem(string name, string type, string sizeString, string fullPath)
        {
            Name = name;
            Type = type;
            SizeString = sizeString;
            FullPath = fullPath;
        }
    }
}