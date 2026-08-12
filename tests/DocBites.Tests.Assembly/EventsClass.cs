namespace DocBites.Tests.Assembly
{
    /// <summary>
    /// Represents the method that answers whether a file is taken.
    /// </summary>
    /// <param name="name">The name of the file.</param>
    /// <param name="size">The size of the file in bytes.</param>
    /// <returns>The answer of the reader.</returns>
    public delegate bool FileTakenDelegate(string name, long size);

    /// <summary>
    /// Represents the method that runs when a file is read.
    /// </summary>
    /// <param name="e">The file the reader has just read.</param>
    public delegate void FileReadDelegate(FileReadEventArgs e);

    /// <summary>
    /// Provides data for the file events.
    /// </summary>
    public class FileReadEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the name of the file.
        /// </summary>
        public string Name { get; set; }
    }
}
