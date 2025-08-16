namespace MemoryVirtuosoFileManager.Models
{
    public class FileItem
    {
        public string Name { get; }
        public string Type { get; }
        public string SizeString { get; }

        public FileItem(string name, string type, string size)
        {
            Name = name;
            Type = type;
            SizeString = size;
        }
    }
}
